using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    // Zero is the 0.6 behavior. Radius values are in cells, -1 permits pursuit.
    int delegateMovement,delegatePriority,delegateStep,delegateMap=-1;
    IntVec3 delegatePost=IntVec3.Invalid;
    internal static readonly int[] PatrolOptions={0,4,8,12,-1};

    void ExposeDelegateTactics(){
        Scribe_Values.Look(ref delegateMovement,"rrDelegateMovement");
        Scribe_Values.Look(ref delegatePriority,"rrDelegatePriority");
        Scribe_Values.Look(ref delegatePost,"rrDelegatePost",IntVec3.Invalid);
        Scribe_Values.Look(ref delegateMap,"rrDelegateMap",-1);
        Scribe_Values.Look(ref delegateStep,"rrDelegateStep");
        if(Scribe.mode==LoadSaveMode.PostLoadInit){
            if(Array.IndexOf(PatrolOptions,delegateMovement)<0)delegateMovement=0;
            if(delegatePriority is <0 or >3)delegatePriority=0;
        }
    }

    void SetMovement(int radius){
        if(Array.IndexOf(PatrolOptions,radius)<0)return;
        ResetDelegatePost();
        delegateMovement=radius;
        nextDelegateAction=0;
    }

    void SetPriority(int choice){
        if(choice is <0 or >3)return;
        delegatePriority=choice;
        delegateThreat=null;
        nextDelegateScan=nextDelegateAction=0;
    }

    int DelegateScore(Pawn p,int d)=>delegatePriority switch {
        1=>-d,
        2=>SpellThreat(p,AttackingParty(p))*600-d,
        3=>-(int)(p.health.summaryHealth.SummaryHealthPercent*1000)*600-d,
        _=>(d<=2?20000:0)+SpellThreat(p,FightingUs(p))*600-d
    };

    internal bool PreferShot(Pawn target,Verb verb)=>delegatePriority!=0 && Delegated && CanAutomate &&
        Caster.jobs.jobQueue.Count==0 && verb.verbProps.ai_AvoidFriendlyFireRadius<=0 &&
        target==DelegateTarget() && SafeShot(target,false);

    bool MobileCleric=>delegateMovement!=0 && Build.Rank(PathClass.Cleric)>0;
    // A new Wait_Combat can start another weapon warmup before the pawn's next
    // tick. Give movement one decision first, without interrupting an existing shot.
    internal bool ChoosingDelegateStep=>delegateMovement!=0 && Delegated && CanAutomate &&
        Caster.CurJobDef==JobDefOf.Wait_Combat && !Caster.CurJob.playerForced &&
        Caster.jobs.jobQueue.Count==0 && !CastingSpell && !Approaching && !BusyForStrike &&
        (delegateStep!=0 || PowerTick>=nextDelegateAction);
    bool OwnStep=>delegateStep!=0 && Caster.CurJob is Job j && j.loadID==delegateStep &&
        j.def==JobDefOf.Goto && !j.playerForced;

    void StopDelegateStep(){
        bool cancel=OwnStep;
        delegateStep=0;
        if(cancel && Caster.Spawned)Caster.jobs.EndCurrentJob(JobCondition.InterruptForced);
    }

    internal void ResetDelegatePost(){
        StopDelegateStep();
        delegatePost=IntVec3.Invalid;
        delegateMap=-1;
    }

    // Only our own one-cell job can be stopped. Direct movement establishes a new post
    // on arrival. A completed attack order must never cause a walk back across the map.
    bool DelegateStepReady(){
        if(delegateMovement==0 && delegateStep==0)return true;
        if(Caster.CurJob?.playerForced==true)delegatePost=IntVec3.Invalid;
        if(!Delegated || !CanAutomate || Caster.jobs.jobQueue.Count>0){
            StopDelegateStep();
            return false;
        }
        if(OwnStep){
            var to=Caster.CurJob.targetA.Cell;
            if(!InsidePost(to) || !PatrolCell(to) || !Caster.Position.AdjacentTo8WayOrInside(to) ||
                CastingSpell || Approaching)StopDelegateStep();
            return false;
        }
        delegateStep=0;
        if(Caster.CurJob?.playerForced==true || Caster.pather.Moving)return true;
        if(delegateMap!=Caster.Map.uniqueID || !delegatePost.IsValid || !InsidePost(Caster.Position)){
            delegatePost=Caster.Position;
            delegateMap=Caster.Map.uniqueID;
        }
        return true;
    }

    // A drafted fighter already outside in mild cold can cross equally cold
    // ground. Never enter greater danger or allow a deadly step.
    Danger PatrolDanger=>Caster.Position.GetDangerFor(Caster,Caster.Map)==Danger.None?Danger.None:Danger.Some;
    bool PatrolCell(IntVec3 cell)=>SafeCell(cell,PatrolDanger);

    bool InsidePost(IntVec3 cell)=>delegateMovement<0 ||
        delegatePost.IsValid && cell.InHorDistOf(delegatePost,delegateMovement);

    // Only follow a visible teammate in combat, or a wounded patient we can help.
    Pawn DelegatePatient(bool fighting,out float follow){
        follow=5;
        if(!MobileCleric)return null;
        Pawn best=null;
        int score=0;
        foreach(var ally in Caster.Map.mapPawns.FreeColonistsSpawned){
            if(ally==Caster || !ally.Position.InHorDistOf(Caster.Position,24) || !Friendly(ally) ||
                !GenSight.LineOfSight(Caster.Position,ally.Position,Caster.Map,true))continue;
            int need=MendPriority(ally);
            if(need==0 && (!fighting || !ally.Drafted))continue;
            int value=(need+1)*600-ally.Position.DistanceToSquared(Caster.Position);
            if(value<=score)continue;
            score=value;
            best=ally;
        }
        if(best==null || MendPriority(best)==0)return best;
        foreach(string id in Triage){
            if(Mode(id)==AutoMode.Off || !DivineCandidate(id,best,true) || RaidReserved(best,id))continue;
            int rank=Pages[DivineIndex(id)].rank;
            if(Auto(id,1,rank>0 && LastCastUse(id,rank)) && CastProblem(id,rank,automatic:true)==null){
                follow=Reach(id);
                return best;
            }
        }
        return fighting && best.Drafted?best:null;
    }

    float DelegateRange(){
        var gun=Caster.equipment?.PrimaryEq?.PrimaryVerb;
        if(gun!=null && !gun.IsMeleeAttack)return Math.Min(22f,gun.EffectiveRange);
        if(!HasBook || FormBlocksCasting || Raging || Build.ClassAt(1) is
            PathClass.Fighter or PathClass.Barbarian or PathClass.Rogue or PathClass.Monk or PathClass.Paladin)return 0;
        foreach(var id in OrderCantrips.Ids)
            if(Mode(id)!=AutoMode.Off && Prepared(id) && ManualRange(id)>2)return Math.Min(20f,ManualRange(id));
        return Build.ClassAt(1) is PathClass.Cleric or PathClass.Wizard or PathClass.Sorcerer or
            PathClass.Warlock or PathClass.Bard or PathClass.Druid?12:0;
    }

    bool PatrolEdge(IntVec3 from,IntVec3 delta){
        var to=from+delta;
        return InsidePost(to) && PatrolCell(to) &&
            (delta.x==0 || delta.z==0 || PatrolCell(from+new IntVec3(delta.x,0,0)) &&
                PatrolCell(from+new IntVec3(0,0,delta.z)));
    }

    // A packed front can require moving sideways or away first. Search only
    // the local scrum and commit one step, since the target may move next tick.
    IntVec3 AroundFront(IntVec3 target){
        var here=Caster.Position;
        var map=Caster.Map;
        var seen=new HashSet<IntVec3>{here};
        var open=new Queue<(IntVec3 cell,IntVec3 first,int depth)>();
        open.Enqueue((here,here,0));
        while(open.Count>0){
            var (from,first,depth)=open.Dequeue();
            foreach(var delta in GenAdj.AdjacentCells){
                var cell=from+delta;
                if(seen.Contains(cell) || !PatrolEdge(from,delta) ||
                    !map.pawnDestinationReservationManager.CanReserve(cell,Caster,false) ||
                    !GenSight.LineOfSight(cell,target,map,true))continue;
                if(depth==0 && !Caster.CanReserveAndReach(cell,PathEndMode.OnCell,PatrolDanger))continue;
                seen.Add(cell);
                var step=depth==0?cell:first;
                if(cell.AdjacentTo8WayOrInside(target))return step;
                if(depth<5)open.Enqueue((cell,step,depth+1));
            }
        }
        return here;
    }

    bool TryDelegateStep(Pawn foe){
        if(Caster.CurJob?.playerForced==true || Caster.CurJobDef!=JobDefOf.Wait_Combat ||
            Caster.stances.FullBodyBusy || Approaching || Caster.IsCarryingPawn() || Caster.InMentalState ||
            Caster.WorkTagIsDisabled(WorkTags.Violent) && !MobileCleric)return false;
        var here=Caster.Position;
        var ally=DelegatePatient(foe!=null,out float follow);
        bool returning=foe==null && ally==null;
        if(returning && (delegateMovement<0 || here==delegatePost))return false;
        float range=foe==null?0:DelegateRange();
        bool melee=range==0 && foe!=null;
        if(melee && here.AdjacentTo8WayOrInside(foe.Position))return false;
        var map=Caster.Map;
        var flank=IntVec3.Invalid;
        if(melee && Build.Rank(PathClass.Rogue)>0){
            foreach(var offset in GenAdj.AdjacentCells){
                var friend=foe.Position+offset;
                if(friend.InBounds(map) && friend.GetFirstPawn(map) is Pawn p && Friendly(p) && !p.Downed){
                    flank=foe.Position-offset;
                    break;
                }
            }
        }
        float Score(IntVec3 cell){
            if(returning)return -cell.DistanceTo(delegatePost);
            float score=ally==null?0:-Math.Max(0,cell.DistanceTo(ally.Position)-follow)*2;
            if(foe==null)return score;
            float d=cell.DistanceTo(foe.Position);
            if(melee)return flank.IsValid?-cell.DistanceTo(flank):-d;
            // A band of acceptable distances prevents oscillation while aiming.
            float minimum=Math.Min(6f,range*.55f);
            score-=Math.Max(0,minimum-d)*4+Math.Max(0,d-range)*3;
            var edge=cell+new IntVec3(Math.Sign(foe.Position.x-cell.x),0,Math.Sign(foe.Position.z-cell.z));
            if(edge.GetCover(map) is Thing cover && cover.def.Fillage==FillCategory.Partial)
                score+=cover.def.fillPercent;
            return score;
        }
        if(foe!=null && DragonRiding.Mount(Caster) is {} dragon && dragon.FlightBlock==null){
            // Fly only for a meaningful gain over walking, within the rider's patrol.
            float gain=Score(here)+(melee?4f:12f);
            var landing=IntVec3.Invalid;
            foreach(var cell in GenRadial.RadialCellsAround(here,15,false)){
                if(!cell.InBounds(map) || !InsidePost(cell) || cell.InHorDistOf(here,4))continue;
                float score=Score(cell);
                if(score<=gain || !PatrolCell(cell) || !map.pawnDestinationReservationManager.CanReserve(cell,Caster,false) ||
                    !GenSight.LineOfSight(cell,foe.Position,map,true) || !dragon.CanLand(cell,Caster))continue;
                landing=cell;
                gain=score;
            }
            if(landing.IsValid && dragon.Fly(landing,Caster))return true;
        }
        IntVec3 goal=here;
        float best=Score(here)+.05f;
        foreach(var delta in GenAdj.AdjacentCells){
            var cell=here+delta;
            if(!PatrolEdge(here,delta) || melee && !map.pawnDestinationReservationManager.CanReserve(cell,Caster,false))continue;
            float score=Score(cell);
            if(score<=best || foe!=null && !GenSight.LineOfSight(cell,foe.Position,map,true) ||
                !Caster.CanReserveAndReach(cell,PathEndMode.OnCell,PatrolDanger))continue;
            best=score;
            goal=cell;
        }
        if(melee && here.InHorDistOf(foe.Position,5) && !goal.AdjacentTo8WayOrInside(foe.Position) &&
            (goal==here || !flank.IsValid && GenAdj.AdjacentCells.Any(d=>
                (foe.Position+d).InBounds(map) && (foe.Position+d).GetFirstPawn(map) is Pawn other && Friendly(other)))){
            var detour=AroundFront(foe.Position);
            if(detour!=here)goal=detour;
        }
        if(goal==here)return false;
        var step=JobMaker.MakeJob(JobDefOf.Goto,goal);
        step.locomotionUrgency=LocomotionUrgency.Jog;
        step.expiryInterval=120;
        int id=step.loadID;
        Caster.jobs.StartJob(step,JobCondition.InterruptForced);
        if(Caster.CurJob?.loadID!=id)return false;
        delegateStep=id;
        nextDelegateAction=PowerTick+1;
        return true;
    }
}
