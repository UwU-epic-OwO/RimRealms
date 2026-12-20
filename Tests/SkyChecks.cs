using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal float BreathDefense(DamageFamily family)=>Protection().Factor(family);
}

public sealed partial class GameProbe
{
    void SkyChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Find.CurrentMap;
        var handler=map.mapPawns.FreeColonistsSpawned.First(p=>p.Awake());
        var kinds=new[]{SkywyrmComp.Race,SkywyrmComp.Frost,SkywyrmComp.Storm,SkywyrmComp.Venom};
        var climates=new[]{("Desert",32),("Tundra",-10),("TemperateForest",16),("TropicalSwamp",28)};
        for(int i=0;i<kinds.Length;i++){
            var (biome,temp)=climates[i];
            check(kinds.OrderByDescending(k=>SkywyrmArrival.Weight(k,biome,temp)).First()==kinds[i],"Habitat "+biome);
        }
        check(!DragonBody.InBreath(IntVec3.East,new IntVec3(4,0,2),DamageFamily.Lightning) &&
            DragonBody.InBreath(IntVec3.East,new IntVec3(4,0,2),DamageFamily.Fire),"Line and cone targeting differ");
        var entry=DefDatabase<IncidentDef>.GetNamed("RimRealms_SkywyrmArrival");
        var parms=new IncidentParms{target=map};
        var site=GenRadial.RadialCellsAround(handler.Position,60,true).First(c=>Enumerable.Range(0,55).All(index=>{
            var t=c+new IntVec3(index%11-5,0,index/11);
            return t.InBounds(map) && !t.Roofed(map) && t.Standable(map) && !t.Fogged(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null && !t.GetThingList(map).Any(o=>o.def.plant?.IsTree==true);
        }));
        Pawn dragon;
        if(!reload){
            RimDndMod.Settings.wildDragons=false;
            check(!entry.Worker.TryExecute(parms),"World rule blocks visits");
            RimDndMod.Settings.wildDragons=true;
            check(entry.Worker.TryExecute(parms),"Visitor on home map at "+map.mapTemperature.OutdoorTemp);
            dragon=map.mapPawns.AllPawnsSpawned.Single(p=>SkywyrmComp.IsNative(p));
            check(!entry.Worker.TryExecute(parms) && dragon.mindState.exitMapAfterTick>GenTicks.TicksGame &&
                TameUtility.CanTame(dragon) && Creatures.Of(dragon).CanReward,"Single wild visitor · tamable, migrating, eligible for defeat XP");
            dragon.Position=site;
            dragon.Notify_Teleported();
            var d=dragon.GetComp<SkywyrmComp>();
            InteractionWorker_RecruitAttempt.DoRecruit(handler,dragon);
            check(dragon.Faction==Faction.OfPlayer && dragon.mindState.exitMapAfterTick<=GenTicks.TicksGame &&
                !Creatures.Of(dragon).CanReward && d.FlightBlock!=null && d.BreathBlock!=null,
                "Taming ends migration and changes reward eligibility · "+dragon.mindState.exitMapAfterTick);
            dragon.training.Train(TrainableDefOf.Obedience,handler,true);
            dragon.stances.CancelBusyStanceHard();
            check(d.FlightBlock==null && d.BreathBlock!=null,"Guard unlocks flight · "+d.FlightBlock);
            dragon.training.Train(TrainableDefOf.Release,handler,true);
            check(d.BreathBlock==null && dragon.GetGizmos().OfType<Command_Toggle>().Any(g=>g.defaultLabel=="Auto breath"),
                "Attack unlocks breath · "+d.BreathBlock);
            check(d.Fly(site+IntVec3.East),"Directed flight");
            var flyer=(site+IntVec3.East).GetThingList(map).OfType<PawnFlyer>().First(f=>f.FlyingPawn==dragon);
            for(int tick=0;tick<240 && flyer.Spawned;tick++)flyer.DoTick();
            check(dragon.Spawned && dragon.Position==site+IntVec3.East && d.FlightBlock!=null,"Land with flight cooldown");
            var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(foe,site+new IntVec3(4,0,0),map);
            d.manualOnly=true;
            dragon.mindState.enemyTarget=foe;
            d.CompTickInterval(40);
            check(d.BreathBlock==null && !d.Fire(handler) && d.Fire(foe) && !d.Fire(foe),"Manual aim ignores allies and respects cooldown");
            dragon.mindState.enemyTarget=null;
            if(foe.Spawned)foe.Destroy();
            foreach(float age in new[]{.5f,1.5f}){
                var child=PawnGenerator.GeneratePawn(new PawnGenerationRequest(dragon.kindDef,null,tile:map.Tile,
                    forceGenerateNewPawn:true,fixedBiologicalAge:age,canGeneratePawnRelations:false));
                GenSpawn.Spawn(child,site+new IntVec3(age<1?-4:-2,0,0),map);
                check(child.ageTracker.CurLifeStageIndex==(int)age && child.GetComp<SkywyrmComp>().FlightBlock!=null &&
                    Creatures.Of(child).CombatPower<Creatures.Of(dragon).CombatPower,"Life stage "+age);
                child.Rotation=Rot4.East;
            }
            dragon.Rotation=Rot4.East;
            for(int i=0;i<kinds.Length;i++){
                var k=PawnKindDef.Named(kinds[i]);
                var grown=PawnGenerator.GeneratePawn(new PawnGenerationRequest(k,null,tile:map.Tile,
                    forceGenerateNewPawn:true,fixedBiologicalAge:5f,canGeneratePawnRelations:false));
                var origin=site+new IntVec3(i*3-5,0,3);
                GenSpawn.Spawn(grown,origin,map);
                grown.Rotation=Rot4.East;
                var comp=grown.GetComp<SkywyrmComp>();
                var family=new[]{DamageFamily.Fire,DamageFamily.Cold,DamageFamily.Lightning,DamageFamily.Poison}[i];
                check(comp.Element==family && Creatures.Of(grown).profile?.resistance==family && comp.BreathBlock==null &&
                    grown.kindDef.lifeStages.Count==3 && grown.AllComps.OfType<SkywyrmComp>().Count()==1,"Element and anatomy "+k.label);
                check(grown.GetComp<OriginComp>().BreathDefense(family)==.5f &&
                    grown.GetComp<OriginComp>().BreathDefense(DamageFamily.Force)==1f,"Half damage only for matching element "+k.label);
                var victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
                GenSpawn.Spawn(victim,origin+IntVec3.North,map);
                victim.apparel.DestroyAll();
                float before=victim.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h=>h.Severity);
                DragonBody.Exhale(grown,victim,new[]{victim},24,comp.Element);
                check(i==3?victim.health.hediffSet.HasHediff(HediffDefOf.ToxicBuildup):
                    victim.Dead || victim.health.hediffSet.hediffs.OfType<Hediff_Injury>().Sum(h=>h.Severity)>before,"Impact "+k.label);
                if(i==1 && !victim.Dead){
                    int duration=UnityEngine.Mathf.RoundToInt(120*victim.GetStatValue(StatDefOf.StaggerDurationFactor));
                    check(victim.stances.stagger.StaggerTicksLeft>=duration,"Frost slow · "+victim.stances.stagger.StaggerTicksLeft+" ticks, expected "+duration);
                }
                if(victim.Spawned)victim.Destroy();
            }
            // Keep blood from synthetic targets out of the lineup capture.
            foreach(var cell in GenRadial.RadialCellsAround(site,9,true).Where(c=>c.InBounds(map)))
                foreach(var stain in cell.GetThingList(map).Where(t=>t.def==ThingDefOf.Filth_Blood).ToList())stain.Destroy();
        }else{
            dragon=map.mapPawns.AllPawnsSpawned.Single(p=>SkywyrmComp.IsNative(p) && p.Faction==Faction.OfPlayer);
            var d=dragon.GetComp<SkywyrmComp>();
            check(d.manualOnly && d.BreathBlock?.StartsWith("Ready")==true && d.FlightBlock?.StartsWith("Ready")==true &&
                dragon.training.HasLearned(TrainableDefOf.Release),"Taming, training, manual breath and cooldowns persist");
            var wing=dragon.RaceProps.body.AllParts.First(part=>part.def.defName=="RR_DrakeWing");
            dragon.health.AddHediff(HediffDefOf.MissingBodyPart,wing);
            check(!d.Wings && d.BreathOrgans && DragonBody.Plumage(dragon,"RR_DrakeWing")=="_leftgone","Injury grounds the dragon without blocking breath");
        }
        subject=dragon;
        Find.Selector.ClearSelection();
        Find.CameraDriver.SetRootPosAndSize(dragon.DrawPos-UnityEngine.Vector3.right*2,7f);
    }
}
