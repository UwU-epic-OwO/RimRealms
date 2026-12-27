using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

internal sealed partial class GuildRelief
{
    void Charge(Map map,string kind,int x,int z){
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(kind),GuildCompany.Register(),
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,allowFood:false,
            fixedBiologicalAge:kind=="Villager"?30:3,developmentalStages:DevelopmentalStage.Adult));
        p.inventory?.innerContainer.ClearAndDestroyContents();
        p.equipment?.DestroyAllEquipment();
        GenSpawn.Spawn(p,map.Center+new IntVec3(x,0,z),map);
        if(kind=="Villager"){
            p.health.AddHediff(HediffDef.Named("RR_PorterExhaustion"));
        }else{
            if(kind=="Donkey")p.Name=new NameSingle("RR_ReliefMule".Translate());
            Drive(p,IntVec3.Invalid);
        }
        charges.Add(p);
    }

    static bool AliveHere(Pawn p,Map map)=>p!=null && !p.Dead && !p.Destroyed && p.MapHeld==map &&
        GuildCompany.Member(p.Faction) && !p.IsPrisoner;
    bool Handler(Pawn p)=>Standing(p,post.Map) && Ledger.party.Contains(p) &&
        !p.WorkTypeIsDisabled(WorkTypeDefOf.Handling) && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);
    bool Calling=>post?.Spawned==true && Handler(guide) && guide.Position.InHorDistOf(post.Position,SafeRadius);
    bool Following=>post?.Spawned==true && Handler(guide) && charges.Count==1 && charges[0]?.Spawned==true &&
        charges[0].Position.InHorDistOf(guide.Position,6);
    internal void HandOver(Pawn p,Pawn porter){
        if(post?.Spawned!=true || !p.Position.InHorDistOf(post.Position,SafeRadius) ||
            !Ledger.party.Contains(p) || p.carryTracker.CarriedThing!=porter ||
            !AliveHere(porter,post.Map) || !charges.Remove(porter))return;
        rescued++;
        p.carryTracker.DestroyCarriedThing();
        Messages.Message(Progress,post,MessageTypeDefOf.PositiveEvent);
    }
    static void Retire(Pawn p){
        if(p==null)return;
        if(p.Dead){
            if(p.Corpse is {Destroyed:false} corpse)corpse.Destroy();
            return;
        }
        if(p.Destroyed)return;
        if(p.ParentHolder is Pawn_CarryTracker carry && carry.CarriedThing==p)carry.DestroyCarriedThing();
        else p.Destroy();
    }
    internal void Release(){
        foreach(var p in charges)Retire(p);
        charges.Clear();
    }
    // Pen animals cannot open unowned crypt doors. Open the stock route on
    // release, including the two screened cloister walks for the pack animal.
    void OpenLane(Map map){
        var center=map.Center;
        foreach(var door in map.listerThings.ThingsOfDef(ThingDefOf.Door).ToArray()){
            var delta=door.Position-center;
            if(delta.x==0 || Job==GuildJob.Crossing && (delta.z==17 || delta.z==-17))door.Destroy();
        }
    }
    static void Drive(Pawn p,IntVec3 target){
        if(p.Downed || p.InMentalState || !p.Spawned)return;
        bool wait=!target.IsValid;
        if(wait && p.CurJobDef==JobDefOf.Wait || !wait && p.CurJobDef==JobDefOf.Goto && p.CurJob.targetA.Cell==target)return;
        var order=wait?JobMaker.MakeJob(JobDefOf.Wait):JobMaker.MakeJob(JobDefOf.Goto,target);
        order.expiryInterval=1200;
        order.locomotionUrgency=LocomotionUrgency.Jog;
        p.jobs.StartJob(order,JobCondition.InterruptForced);
    }
    void Wolves(Map map){
        for(int i=0;i<2;i++){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("Wolf_Timber"),enemy,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:4));
            GenSpawn.Spawn(p,map.Center+new IntVec3(-gate*(Side>0?12:14),0,i),map);
            var target=charges.Where(q=>AliveHere(q,map)).OrderBy(q=>q.PositionHeld.DistanceToSquared(p.Position)).ElementAt(i);
            var attack=JobMaker.MakeJob(JobDefOf.AttackMelee,target);
            attack.expiryInterval=1800;
            p.jobs.StartJob(attack,JobCondition.InterruptForced);
        }
    }
    bool MoveCharges(Map map){
        if(Job==GuildJob.RescuePorters)return rescued==2;
        bool fold=Job==GuildJob.Fold;
        bool moving=fold?Calling:Following;
        for(int i=charges.Count-1;i>=0;i--){
            var p=charges[i];
            if(!AliveHere(p,map)){
                Retire(p);
                charges.RemoveAt(i);
                continue;
            }
            if(!p.Spawned)continue;
            if(moving && !attacked && p.Position.z<=map.Center.z+(fold?6:0)){
                attacked=true;
                if(fold)Wolves(map);
                else{
                    Guard(map,Side*17,0,PathClass.Rogue,true);
                    Guard(map,-Side*17,0,PathClass.Fighter,true);
                }
                Messages.Message("RR_ReliefAttack".Translate(),p,MessageTypeDefOf.ThreatSmall);
            }
            if(moving && p.Position.InHorDistOf(post.Position,SafeRadius)){
                charges.RemoveAt(i);
                rescued++;
                Retire(p);
                Messages.Message("RR_ReliefSafe".Translate(),post,MessageTypeDefOf.PositiveEvent);
                continue;
            }
            var target=!moving?IntVec3.Invalid:fold?post.Position:
                p.Position.InHorDistOf(guide.Position,1.5f)?IntVec3.Invalid:guide.Position;
            if(!target.IsValid || checkedAt%15==0)Drive(p,target);
        }
        return rescued>=(fold?3:1);
    }
}
