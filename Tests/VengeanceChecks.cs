using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeVengeance(Action<bool,string> check){
        var state=(build,pledgeEnd,vowedFoe,pursuitEnd,counterWindow,reactionUntil,pausedAutomation,counteringVow);
        var stance=Caster.stances.curStance;
        bool drafted=Caster.Drafted;
        Pawn foe=null;
        try{
            Caster.drafter.Drafted=true;
            Caster.stances.SetStance(new Stance_Mobile());
            pausedAutomation=false;
            reactionUntil=0;
            var cell=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(Caster.Map) &&
                c.GetFirstPawn(Caster.Map)==null && !c.Fogged(Caster.Map) && GenSight.LineOfSight(Caster.Position,c,Caster.Map,true));
            foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,Caster.Map.Tile);
            GenSpawn.Spawn(foe,cell,Caster.Map);
            build=new Progression{XP=355000};
            void Train(int rank){
                while(build.Level<rank)
                    if(!build.Take(PathClass.Paladin,build.NeedsTraining(PathClass.Paladin)?
                        build.AvailableTrainings(PathClass.Paladin).First():"","",build.Level==2?VengeanceOath:""))
                        throw new Exception("Vengeance training "+rank);
                Invalidate();
            }
            Train(7);
            StartVow(foe);
            pledgeEnd=PowerTick+1800;
            PursueVow(Caster);
            check(DivineReviewFactor("MoveSpeed")==1 && !CanCounterVow(foe),"Unmarked hits give no pursuit and rank 7 cannot counter");
            PursueVow(foe);
            check(DivineReviewFactor("MoveSpeed")==1.3 && pursuitEnd==PowerTick+240,"Marked hits grant four seconds of pursuit");
            StartVow(null);
            check(DivineReviewFactor("MoveSpeed")==1,"Vow transfer ends pursuit");
            Train(15);
            StartVow(foe);
            counteringVow=true;
            AlertAvengers(foe);
            check(counterWindow==0,"Counterattacks cannot chain");
            counteringVow=false;
            AlertAvengers(foe);
            check(counterWindow>PowerTick,"Adjacent marked attack queues a counter");
            pausedAutomation=true;
            TickVengeance(1);
            check(counterWindow==0 && reactionUntil==0,"Pause cancels a pending counter");
            pausedAutomation=false;
            AlertAvengers(foe);
            TickVengeance(1);
            check(reactionUntil==PowerTick+360 && !counteringVow && !CanCounterVow(foe),"Counter spends the shared reaction");
        }finally{
            if(foe?.Spawned==true)foe.Destroy();
            (build,pledgeEnd,vowedFoe,pursuitEnd,counterWindow,reactionUntil,pausedAutomation,counteringVow)=state;
            Caster.drafter.Drafted=drafted;
            Caster.stances.SetStance(stance);
            Invalidate();
        }
    }
}
