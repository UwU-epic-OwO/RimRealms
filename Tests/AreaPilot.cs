using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    IntVec3 pilotSite;
    Pawn pilotCaster;
    IntVec3 pilotLanding;
    readonly string[] pilotIds=GenCommandLine.CommandLineArgPassed("rrfields")
        ?new[]{"daggers","web","tentacles","cloudkill","wallFire","sleetStorm","meteorSwarm","misty"}
        :new[]{"fireStorm","strike","sun","meteorSwarm"};
    void PilotFrame(Action<bool,string> check,Action<string> report,Action<string> shot){
        var map=Find.CurrentMap;
        Find.TickManager.Pause();
        if(++frames<15)return;
        Find.ScreenshotModeHandler.Active=true;
        foreach(var window in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog).ToArray())Find.WindowStack.TryRemove(window,false);
        if(frames==15){
            pilotSite=GenRadial.RadialCellsAround(map.Center,65,true).First(p=>
                (p+new IntVec3(-10,0,0)).Standable(map) && GenRadial.RadialCellsAround(p,8,true).All(c=>c.InBounds(map) && !c.Fogged(map) && c.GetEdifice(map)==null && !c.Roofed(map) && c.GetFirstPawn(map)==null));
            foreach(var c in GenRadial.RadialCellsAround(pilotSite,8,true)){
                if(!c.Standable(map))map.terrainGrid.SetTerrain(c,TerrainDefOf.Soil);
                if(c.GetPlant(map) is Plant plant && plant.def.plant.IsTree)plant.Destroy();
            }
            pilotCaster=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
            bool geometry=GenCommandLine.CommandLineArgPassed("rrgeometry");
            GenSpawn.Spawn(pilotCaster,geometry?pilotSite:pilotSite+new IntVec3(-10,0,0),map);
            pilotCaster.health.Reset();
            pilotCaster.drafter.Drafted=true;
            pilotCaster.Rotation=Rot4.East;
            Find.Selector.ClearSelection();
            Find.CameraDriver.SetRootPosAndSize(pilotSite.ToVector3Shifted(),12f);
            var origin=pilotCaster.GetComp<OriginComp>();
            origin.TestAreas(pilotSite,check);
            if(geometry){
                map.GetComponent<SpellBursts>().CheckSchoolSigns(check);
                origin.ProbeBlastGeometry(check);
                origin.ProbeStrikeGeometry(check);
                origin.ProbeZoneGeometry(check);
                origin.ProbeControlGeometry(check);
                origin.ProbeProjectionIndex(check);
                origin.ProbeSpellInventory(check,report);
                origin.ProbeTrayGeometry(check,report);
                report("Geometry complete");
                UnityEngine.Application.Quit();
                return;
            }
        }
        if(frames<26)return;
        int index=(frames-26)/95, frame=(frames-26)%95;
        if(index>=pilotIds.Length){
            if(index==pilotIds.Length && frame==0)report("Area pilot complete");
            if(frame==8)UnityEngine.Application.Quit();
            return;
        }
        var comp=pilotCaster.GetComp<OriginComp>();
        string id=pilotIds[index];
        if(frame==0){
            foreach(var fire in map.listerThings.ThingsOfDef(ThingDefOf.Fire).ToArray())fire.Destroy();
            // The clearing can be occupied again after seven live casts.
            pilotLanding=id=="misty"
                ?GenRadial.RadialCellsAround(pilotSite,3,true).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null &&
                    !c.ContainsStaticFire(map) && pilotCaster.Position.InHorDistOf(c,12) && GenSight.LineOfSight(pilotCaster.Position,c,map))
                :pilotSite;
            comp.PilotStart(id,pilotLanding,check,report);
        }else{
            for(int i=0;i<3;i++)Find.TickManager.DoSingleTick();
        }
        if(frame==90){
            check(!comp.CastingSpell && comp.PilotPaid(id),"Released "+id);
            if(id=="misty")check(pilotCaster.Position==pilotLanding,"Caster arrived on the chosen Misty Step cell");
        }
        if(GenCommandLine.CommandLineArgPassed("rrclip") || frame%5==0)shot(id+frame.ToString("D3"));
    }
}

public sealed partial class OriginComp
{
    internal void TestAreas(IntVec3 center,Action<bool,string> check){
        var map=Caster.Map;
        var wall=GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel),center+new IntVec3(2,0,0),map);
        foreach(var rule in new[]{AreaRule.FireStorm,AreaRule.FlameStrike,AreaRule.Sunburst,AreaRule.MeteorSwarm}){
            int radius=rule.Id switch{"fireStorm"=>7,"strike"=>4,"meteorSwarm"=>3,_=>8};
            bool strike=rule.Id is "fireStorm" or "meteorSwarm";
            check(strike?StrikeGroundCast(rule.Id) && !AreaPrayer(rule.Id):
                AreaPrayer(rule.Id) && !StrikeGroundCast(rule.Id),"Cast route "+rule.Id);
            var actual=rule.Resolve(map,center);
            var old=GenRadial.RadialCellsAround(center,radius,true).Where(c=>AreaReaches(center,c,map));
            var expected=old.Where(c=>strike || FieldReaches(center,c,map));
            if(rule==AreaRule.MeteorSwarm){
                var mask=MeteorPattern.Landings(map,center);
                var union=MeteorPattern.Sites.Where((m,i)=>(mask&(1<<i))!=0)
                    .SelectMany(m=>rule.Resolve(map,center+m.Offset).Cells).ToHashSet();
                var preview=StrikeEffectCells(rule.Id,center);
                check(union.SetEquals(preview) && union.Count==preview.Count,"Meteor preview matches union of craters behind cover");
                check((mask&2)==0 && (mask&1)==1,"Blocked landing skipped independently");
            }
            check(old.SequenceEqual(actual.Terrain) && actual.Cells.SequenceEqual(expected) &&
                !actual.Contains(center+new IntVec3(4,0,0)) && actual.Contains(center),"Blocked area and terrain parity "+rule.Id);
            foreach(var cue in new[]{rule.Charge,rule.Impact})
                check(DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(cue).sound)!=null,"Sound "+cue);
        }
        wall.Destroy();
        foreach(var rule in new[]{AreaRule.FireStorm,AreaRule.FlameStrike,AreaRule.Sunburst,AreaRule.MeteorSwarm}){
            var area=rule.Resolve(map,center);
            if(rule==AreaRule.MeteorSwarm)
                {
                    var cells=StrikeEffectCells(rule.Id,center);
                    check(MeteorPattern.Sites.All(m=>cells.Contains(center+m.Offset)) &&
                        !cells.Contains(center+new IntVec3(0,0,-8)) && cells.Contains(center+IntVec3.East*8),
                        "Meteor Swarm reaches separate sites while leaving gaps");
                }
            check(area.Cells.Count==GenRadial.NumCellsInRadius(rule.Radius) &&
                area.Contains(center+new IntVec3(rule.Radius,0,0)) &&
                !area.Contains(center+new IntVec3(rule.Radius+1,0,0)),"Open radius "+rule.Id+" "+area.Cells.Count);
        }
    }
    internal bool PilotPaid(string id)=>divineReady?.ContainsKey(id)==true;
    internal void PilotStart(string id,IntVec3 cell,Action<bool,string> check,Action<string> report){
        if(GenCommandLine.CommandLineArgPassed("rrfields"))EndConcentration();
        build=AdventurerDraft(id is "fireStorm" or "strike" or "sun"?PathClass.Cleric:PathClass.Wizard,20,false,GeneratedScores().Scores);
        usedCharges=null;spells=new SpellState();divineReady=null;toLearn=new();policies=new();
        unprepared=new(Pages.Select(p=>p.id));Invalidate();Caster.stances.SetStance(new Stance_Mobile());ResetPreparation();
        int i=SpellLists.Index(id),rank=Pages[i].rank;
        check(PlanFor(i).Fit(i,true),"Prepared "+id);
        unprepared.Remove(id);
        bool started=StrikeGroundCast(id)?BeginSpell(id,rank,aimCell:cell):BeginGround(id,rank,cell);
        check(started,"Begin "+id+(started?"":" "+CastProblem(id,rank)));
        report(id+" warmup "+(spells.release-PowerTick));
    }
}

public sealed partial class SpellBursts
{
    internal void CheckSchoolSigns(Action<bool,string> check){
        var schools=OriginComp.Pages.Select(p=>p.school).Distinct().ToArray();
        check(schools.Length==8 && schools.Select(Seal).Distinct().Count()==8 && schools.All(s=>Seal(s)>=0),
            "Each school owns a distinct casting sign");
        foreach(var cue in new[]{BattleCue.Unfold,BattleCue.Temper,BattleCue.Glimpse,BattleCue.Undertone,BattleCue.Focus,BattleCue.Release})
            check(DefDatabase<SoundDef>.GetNamedSilentFail(CombatFeedback.Style(cue).sound)!=null,"School sound "+cue);
        int before=CombatFeedback.SoundSequence;
        FinishSign("invisibility",2,default);
        check(before==CombatFeedback.SoundSequence && releases.Count==0,"Unseen release has no fallback");
        foreach(var page in OriginComp.Pages){
            checkSchool(page.id,page.school);
        }
        void checkSchool(string id,string school){
            if(OriginComp.SchoolOf(id)!=school || ResolutionCue(id,school)==BattleCue.Cast)
                throw new Exception("Incorrect fire fallback or school for "+id);
        }
        check(true,"Every spell resolves to its registered school without the Fire Bolt fallback");
    }
}
