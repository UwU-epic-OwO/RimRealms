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
    TrainingDummy rayTarget;
    Pawn inspectTarget;
    void InspectionFrame(Action<bool,string> check,Action<string> report,Action<string> shot){
        var map=pilotCaster.Map;
        Find.ScreenshotModeHandler.Active=false;
        if(frames==15){
            bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
            check("RR_VisitorDetails".Translate().ToString()==(chinese?"职业详情":"Class details"),"Inspection language");
            check(DisplayText.Get(" (Permanent) ").Trim()==(chinese?"(永久)":"(Permanent)"),"Know Your Enemy duration localized");
            RimDndMod.Settings.showVisitorBuilds=false;
            inspectTarget=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(inspectTarget,pilotSite,map);
            check(inspectTarget.GetComp<OriginComp>().MakeAdventurer(PathClass.Wizard,20,"Evocation"),"Visitor fixture");
            Find.Selector.ClearSelection();Find.Selector.Select(inspectTarget);
        }
        if(frames==20)shot("Summary");
        if(frames==24){
            var tab=(AttributeTab)InspectPaneUtility.OpenTab(typeof(AttributeTab));
            HarmonyLib.AccessTools.Field(typeof(AttributeTab),"page").SetValue(tab,4);
        }
        if(frames==32)shot("Locked");
        if(frames==34)pilotCaster.GetComp<OriginComp>().CheckVisitor(inspectTarget.GetComp<OriginComp>(),check);
        if(frames==45)shot("Revealed");
        if(frames==50){report("Inspection complete");UnityEngine.Application.Quit();}
    }
    readonly string[] pilotIds=GenCommandLine.CommandLineArgPassed("rrrays")
        ?new[]{"magicMissile","iceKnife","acidSplash","chainLightning","disintegrate","tollDead","shockGrasp"}
        :GenCommandLine.CommandLineArgPassed("rrfields")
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
            if(GenCommandLine.CommandLineArgPassed("rrrays")){
                rayTarget=(TrainingDummy)ThingMaker.MakeThing(ThingDef.Named("RimRealms_TrainingDummy"));
                rayTarget.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(rayTarget,pilotSite,map);
                for(int i=0;i<rayTarget.Defenses.saves.Length;i++)rayTarget.Defenses.saves[i]=-10;
                Find.CameraDriver.SetRootPosAndSize((pilotSite+IntVec3.West*5).ToVector3Shifted(),9f);
            }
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
        if(GenCommandLine.CommandLineArgPassed("rrfollowups")){
            Find.ScreenshotModeHandler.Active=false;
            if(frames==15)Find.Selector.Select(pilotCaster);
            pilotCaster.GetComp<OriginComp>().ProbeFollowUps(frames,pilotSite,check,report,shot);
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrinspection")){InspectionFrame(check,report,shot);return;}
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
            rayTarget?.ClearReadings();
            comp.PilotStart(id,pilotLanding,check,report,rayTarget);
        }else{
            for(int i=0;i<3;i++){
                Find.TickManager.DoSingleTick();
                // Chain Lightning ignites the ground on some seeds. A later
                // fire tick is credited to the caster, so it can add a second
                // reading on this wooden dummy. Measure the actual release,
                // then isolate it from environmental DoT for the rest of the shot.
                if(rayTarget!=null && id=="chainLightning" && pilotSite.ContainsStaticFire(map)){
                    report("Chain Lightning ignited the dummy's tile at "+GenTicks.TicksGame);
                    check(rayTarget.Impacts==1 && rayTarget.Total==SpellBalance.Damage(id,54),
                        "One full lightning impact before ground fire");
                    pilotSite.GetThingList(map).First(t=>t.def==ThingDefOf.Fire).Destroy();
                }
            }
            // A paused probe advances jobs without the real-time pawn tween.
            // Sample the path root so the touch cast appears at actual reach.
            if(rayTarget!=null)pilotCaster.Drawer.tweener.ResetTweenedPosToRoot();
        }
        if(frame==90){
            check(!comp.CastingSpell && comp.PilotPaid(id),"Released "+id);
            if(rayTarget!=null){
                report(rayTarget.GetInspectString());
                check(rayTarget.Impacts==(id=="magicMissile"?3:1),id+" practice impact count "+rayTarget.Impacts);
                if(id=="chainLightning")check(rayTarget.Total==SpellBalance.Damage(id,54),"No extra lightning or fire damage");
            }
            if(id=="misty")check(pilotCaster.Position==pilotLanding,"Caster arrived on the chosen Misty Step cell");
        }
        if(GenCommandLine.CommandLineArgPassed("rrclip") || frame%5==0 ||
           rayTarget!=null && frame is 17 or 22 or 72 or 77)shot(id+frame.ToString("D3"));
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
    internal void PilotStart(string id,IntVec3 cell,Action<bool,string> check,Action<string> report,TrainingDummy rayTarget=null){
        if(GenCommandLine.CommandLineArgPassed("rrfields"))EndConcentration();
        build=AdventurerDraft(id is "fireStorm" or "strike" or "sun"?PathClass.Cleric:PathClass.Wizard,20,false,GeneratedScores().Scores);
        usedCharges=null;spells=new SpellState();divineReady=null;toLearn=new();policies=new();
        unprepared=new(Pages.Select(p=>p.id));Invalidate();Caster.stances.SetStance(new Stance_Mobile());ResetPreparation();
        int i=SpellLists.Index(id),rank=Pages[i].rank;
        check(PlanFor(i).Fit(i,true),"Prepared "+id);
        unprepared.Remove(id);
        bool started=rayTarget!=null && !StrikeGroundCast(id)?OrderCast(id,rank,rayTarget):
            StrikeGroundCast(id)?BeginSpell(id,rank,aimCell:cell):BeginGround(id,rank,cell);
        check(started,"Begin "+id+(started?"":" "+CastProblem(id,rank)));
        report(id+(Approaching?" approaching touch range":" warmup "+(spells.release-PowerTick)));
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
