using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed class FrontierPost : Building
{
    internal int Duration(Pawn p){
        var skill=def.defName switch{
            "RR_FrontierParley" or "RR_FrontierTruce"=>SkillDefOf.Social,
            "RR_FrontierSurvey"=>SkillDefOf.Intellectual,
            "RR_FrontierRefuge"=>SkillDefOf.Mining,
            "RR_FrontierKey"=>SkillDefOf.Intellectual,
            _=>SkillDefOf.Construction};
        int basis=skill==SkillDefOf.Social?1200:360;
        var c=p.GetComp<OriginComp>();
        if(def.defName is "RR_FrontierKey" or "RR_FrontierCache" && c?.HasHeritage("Goblin")==true ||
            def.defName is "RR_FrontierSwitch" or "RR_FrontierSurvey" && c?.HasHeritage("Kobold")==true)basis/=2;
        return basis*10/(10+(p.skills?.GetSkill(skill)?.Level??0));
    }

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn){
        foreach(var option in base.GetFloatMenuOptions(pawn))yield return option;
        bool Ready()=>GuildLedger.CurrentLedger.frontier?.Can(this,pawn)==true &&
            pawn.CanReserveAndReach(this,PathEndMode.Touch,Danger.Deadly);
        if(!Ready())yield break;
        yield return new FloatMenuOption((def.defName+"Action").Translate(Duration(pawn).ToStringTicksToPeriod()),()=>{
            if(Ready())pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_FrontierUse"),this));
        });
    }
    public override string GetInspectString(){
        string text=base.GetInspectString();
        var run=GuildLedger.CurrentLedger.frontier;
        if(run==null || !run.posts.Contains(this))return text;
        return (text+"\n"+(run.Finished(this)?"RR_FrontierDone".Translate(LabelCap).ToString():run.Progress)).Trim();
    }
}

public sealed class FrontierDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        var target=job.targetA.Thing as FrontierPost;
        var run=GuildLedger.CurrentLedger.frontier;
        this.FailOn(()=>target==null || run?.Can(target,pawn)!=true);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(target?.Duration(pawn)??1,TargetIndex.A).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch)
            .WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            if(!run.Finish(target,pawn))EndJobWith(JobCondition.Incompletable);
        });
    }
}
