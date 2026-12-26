using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    internal bool Approaching => Caster.jobs?.curDriver is CastApproachDriver;

    internal bool MayApproach(string id,int rank,Thing target,int remedy,string form=null) =>
        id!=null && target!=null && target.Spawned && target.Map==Caster.Map &&
        CastProblem(id,rank)==null && ManualTarget(id,target) &&
        (!FormSpell(id) || target is Pawn subject && ValidForm(id,subject,form)) &&
        (remedy<0 || target is Pawn p && Array.Exists(Remedies(id,p),h=>h.loadID==remedy));

    internal bool AtRange(string id,Thing target) => InCastPosition(id,target);

    internal bool OrderCast(string id,int rank,Thing target,int remedy=-1,string form=null)
    {
        if(!MayApproach(id,rank,target,remedy,form)){RejectSpell(id,rank);return false;}
        if(InCastPosition(id,target)){
            if(Approaching)Caster.jobs.StopAll();
            if(StartOnArrival(id,rank,target,remedy,form))return true;
            RejectSpell(id,rank);
            return false;
        }
        var goal=IntVec3.Invalid;
        int best=int.MaxValue;
        foreach(var cell in GenRadial.RadialCellsAround(target.Position,ManualRange(id),false)){
            int distance=(cell-Caster.Position).LengthHorizontalSquared;
            if(distance==0 || distance>=best || !SafeCell(cell) ||
                !GenSight.LineOfSight(cell,target.Position,Caster.Map,true) ||
                !Caster.CanReach(cell,PathEndMode.OnCell,Danger.None))continue;
            goal=cell;
            best=distance;
        }
        if(!goal.IsValid){
            Messages.Message(DisplayText.Get("No reachable casting position."),Caster,MessageTypeDefOf.RejectInput,false);
            return false;
        }
        var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RimRealms_CastApproach"),goal,target);
        if(!Caster.jobs.TryTakeOrderedJob(job,requestQueueing:false) || Caster.CurJob!=job ||
            Caster.jobs.curDriver is not CastApproachDriver driver){RejectSpell(id,rank);return false;}
        driver.spell=id;
        driver.rank=rank;
        driver.remedy=remedy;
        driver.form=form;
        driver.hostileForm=form!=null && target.HostileTo(Caster);
        driver.drafted=Caster.Drafted;
        return true;
    }

    internal bool StartOnArrival(string id,int rank,Thing target,int remedy,string form=null) =>
        target is Corpse body ? BeginReturn(id,rank,body,remedy==NewAncestry)
            : BeginSpell(id,rank,target as Pawn,remedy:remedy,form:form,objectTarget:target is Pawn?null:target);
}

public sealed class CastApproachDriver : JobDriver
{
    internal string spell,form;
    internal int rank,remedy=-1;
    internal bool drafted,hostileForm;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref spell,"spell");
        Scribe_Values.Look(ref form,"rrFormOrder");
        Scribe_Values.Look(ref hostileForm,"rrHostileForm");
        Scribe_Values.Look(ref rank,"rank");
        Scribe_Values.Look(ref remedy,"remedy",-1);
        Scribe_Values.Look(ref drafted,"drafted");
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        var comp=pawn.GetComp<OriginComp>();
        bool Valid() => pawn.Drafted==drafted && (form==null || job.targetB.Thing?.HostileTo(pawn)==hostileForm) &&
            comp.MayApproach(spell,rank,job.targetB.Thing,remedy,form);
        var walk=Toils_Goto.GotoCell(TargetIndex.A,PathEndMode.OnCell);
        walk.AddPreTickAction(()=>{
            if(!Valid())EndJobWith(JobCondition.Incompletable);
            else if(comp.AtRange(spell,job.targetB.Thing)){
                pawn.pather.StopDead();
                ReadyForNextToil();
            }
        });
        yield return walk;
        // One destination per order. A moving target cannot lead the caster across the map.
        var cast=Toils_General.Wait(3000,TargetIndex.None);
        cast.initAction=()=>{
            pawn.pather.StopDead();
            if(!Valid() || !comp.AtRange(spell,job.targetB.Thing) ||
                !comp.StartOnArrival(spell,rank,job.targetB.Thing,remedy,form))
                EndJobWith(JobCondition.Incompletable);
        };
        cast.AddPreTickAction(()=>{if(!comp.CastingSpell)ReadyForNextToil();});
        cast.AddFinishAction(()=>comp.CancelCast());
        yield return cast;
    }
}
