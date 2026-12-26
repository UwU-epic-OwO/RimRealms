using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    // Run paused in the disposable colony. Send real movement clamor to a
    // sleeping colonist, then test two ordinary sources at the same tick.
    internal void ProbeServantSleep(Action<bool,string> check){
        var map=Caster.Map;
        var cells=GenRadial.RadialCellsAround(Caster.Position,20,false).Where(c=>
            c.InBounds(map) && c.Standable(map) && !c.Fogged(map) && c.GetFirstPawn(map)==null).Take(3).ToArray();
        check(cells.Length==3 && !HasServant,"Free site for sleep and movement checks");
        var sleeper=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
            fixedBiologicalAge:25));
        SummonedPawn fey=null;
        try{
            GenSpawn.Spawn(sleeper,cells[0],map);
            sleeper.health.Reset();
            sleeper.jobs.StartJob(JobMaker.MakeJob(JobDefOf.LayDown,cells[0]),JobCondition.InterruptForced);
            sleeper.jobs.curDriver.asleep=true;
            var memories=sleeper.needs.mood.thoughts.memories;
            var last=AccessTools.Field(typeof(Pawn),"lastSleepDisturbedTick");
            int before=GenTicks.TicksGame-301;
            void Reset(){
                last.SetValue(sleeper,before);
                memories.RemoveMemoriesOfDef(ThoughtDefOf.SleepDisturbed);
            }
            int Count()=>memories.Memories.Count(m=>m.def==ThoughtDefOf.SleepDisturbed);
            Reset();
            check(!sleeper.Awake() && !sleeper.Downed && Count()==0,"Sleeper can receive a disturbance");
            check(SummonServant() && unseenServant.Spawned,"Unseen Servant present");
            sleeper.HearClamor(unseenServant,ClamorDefOf.Movement);
            check(Count()==0 && (int)last.GetValue(sleeper)==before,"Servant leaves sleep and cooldown untouched");
            // Vanilla exempts bonded sources, even if the sleeper is unrelated.
            var walker=map.mapPawns.FreeColonistsSpawned.First(p=>p!=sleeper &&
                !p.relations.DirectRelations.Any(r=>r.def==PawnRelationDefOf.Bond));
            sleeper.HearClamor(walker,ClamorDefOf.Movement);
            check(Count()==1 && (int)last.GetValue(sleeper)==GenTicks.TicksGame,"Ordinary footsteps still disturb immediately");
            sleeper.HearClamor(unseenServant,ClamorDefOf.Movement);
            check(Count()==1,"Servant does not erase an existing disturbance");
            Reset();
            fey=SummonedPawn.CallFey(Caster,cells.First(c=>c.GetFirstPawn(map)==null));
            sleeper.HearClamor(fey,ClamorDefOf.Movement);
            check(Count()==1,"Other summons retain vanilla movement noise");
        }finally{
            fey?.Dissolve();
            unseenServant?.Dissolve();
            if(sleeper.Spawned)sleeper.DeSpawn();
        }
    }
}
