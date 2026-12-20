using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    void SkyChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Find.CurrentMap;
        var handler=map.mapPawns.FreeColonistsSpawned.First(p=>p.Awake());
        var kind=PawnKindDef.Named(SkywyrmComp.Race);
        var entry=DefDatabase<IncidentDef>.GetNamed("RimRealms_SkywyrmArrival");
        var parms=new IncidentParms{target=map};
        var site=GenRadial.RadialCellsAround(handler.Position,60,true).First(c=>Enumerable.Range(-5,11).All(x=>{
            var t=c+new IntVec3(x,0,0);
            return t.InBounds(map) && !t.Roofed(map) && t.Standable(map) && !t.Fogged(map) && t.GetFirstPawn(map)==null && t.GetEdifice(map)==null;
        }));
        Pawn dragon;
        if(!reload){
            RimDndMod.Settings.wildDragons=false;
            check(!entry.Worker.TryExecute(parms),"World rule blocks visits");
            RimDndMod.Settings.wildDragons=true;
            check(entry.Worker.TryExecute(parms),"Visitor on home map at "+map.mapTemperature.OutdoorTemp);
            dragon=map.mapPawns.AllPawnsSpawned.Single(p=>p.def==kind.race);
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
                var child=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,null,tile:map.Tile,
                    forceGenerateNewPawn:true,fixedBiologicalAge:age,canGeneratePawnRelations:false));
                GenSpawn.Spawn(child,site+new IntVec3(age<1?-4:-2,0,0),map);
                check(child.ageTracker.CurLifeStageIndex==(int)age && child.GetComp<SkywyrmComp>().FlightBlock!=null &&
                    Creatures.Of(child).CombatPower<Creatures.Of(dragon).CombatPower,"Life stage "+age);
                child.Rotation=Rot4.East;
            }
            dragon.Rotation=Rot4.East;
        }else{
            dragon=map.mapPawns.AllPawnsSpawned.Single(p=>p.def==kind.race && p.Faction==Faction.OfPlayer);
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
