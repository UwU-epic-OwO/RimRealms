using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using UnityEngine;

namespace RimDND;

internal sealed partial class GuildErrand
{
    internal string Order(int i)=>kind switch{
        GuildJob.Watch when done==0=>"RR_ErrandDelivery",
        GuildJob.Salvage when !Has(i)=>"RR_ErrandMark",
        GuildJob.Dispatch when i==0 && !Has(0)=>"RR_ErrandCopyRoute",
        GuildJob.Seal when i<3 && Count<2 && !Has(i) && !Has(3)=>"RR_ErrandExamine",
        GuildJob.Seal when i>=3 && Count>=2 && !Has(3)=>"RR_ErrandStamp",
        _=>null
    };

    internal bool Allowed(GuildErrandPost target,Pawn worker){
        var g=GuildLedger.CurrentLedger;
        int i=posts.IndexOf(target);
        return g.errand==this && g.stage==GuildStage.Assault && GuildLedger.Now<g.deadline &&
            worker.Map==target.Map && target.Spawned && worker.IsColonistPlayerControlled && !worker.Downed &&
            g.party.Contains(worker) && worker.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
            i>=0 && Order(i)!=null;
    }

    internal bool Finish(GuildErrandPost post,Pawn p,Job order){
        if(!Allowed(post,p) || !p.CanReachImmediate(post,PathEndMode.Touch))return false;
        var g=GuildLedger.CurrentLedger;
        int i=posts.IndexOf(post);
        switch(kind){
            case GuildJob.Watch:
                if(!Deliver(post,p,order))return false;
                done=1;
                Messages.Message("RR_ErrandFed".Translate(),p,MessageTypeDefOf.PositiveEvent);
                return true;
            case GuildJob.Seal when i>=3:
                if(post.Card!=answer){
                    Ambush(post.Map,g);
                    Messages.Message("RR_ErrandWrong".Translate(),post,MessageTypeDefOf.NegativeEvent);
                    return true;
                }
                done|=8;
                Messages.Message("RR_ErrandCorrect".Translate(),p,MessageTypeDefOf.PositiveEvent);
                return true;
            case GuildJob.Dispatch:Ambush(post.Map,g);break;
        }
        done|=1<<i;
        Messages.Message(Progress,p,MessageTypeDefOf.PositiveEvent);
        return true;
    }

    internal string Inspect(int i){
        if(kind==GuildJob.Seal && i>=3 && Count<2)return "RR_ErrandNeedClues".Translate();
        if(kind==GuildJob.Survey && !Has(i))return "RR_ErrandObserving".Translate(survey[i]*100/Observation);
        if((kind==GuildJob.Survey || kind==GuildJob.Salvage || kind==GuildJob.Seal && i<3) && Has(i))
            return "RR_ErrandDone".Translate();
        if(kind==GuildJob.Roadblock)return Lane(i%2);
        return null;
    }
}

public sealed class GuildErrandPost : Building
{
    internal int Card=>def.defName switch{
        "RR_ErrandSunTower"=>0,"RR_ErrandMoonWave"=>1,"RR_ErrandSunWave"=>2,"RR_ErrandMoonTower"=>3,_=>-1
    };
    GuildErrand Mission=>Current.Game?.GetComponent<GuildLedger>()?.errand;

    public override void Destroy(DestroyMode mode=DestroyMode.Vanish){
        if(Spawned)Mission?.Removed(this,mode==DestroyMode.KillFinalize);
        base.Destroy(mode);
    }

    public override string GetInspectString(){
        var e=Mission;
        int index=e?.posts.IndexOf(this)??-1;
        if(index<0)return base.GetInspectString();
        return string.Join("\n",new[]{base.GetInspectString(),e.Inspect(index),e.Progress}.Where(s=>!s.NullOrEmpty()));
    }

    public override void DrawGUIOverlay(){
        base.DrawGUIOverlay();
        if(!Spawned || Position.Fogged(Map))return;
        var e=Mission;
        int i=e?.posts.IndexOf(this)??-1;
        if(i<0)return;
        if(e.kind==GuildJob.Roadblock && i<2 && e.posts[i+2]?.Spawned==true)
            GenDraw.DrawRadiusRing(e.posts[i+2].Position,1.5f,Color.yellow);
        if(e.kind is GuildJob.Survey || (e.kind==GuildJob.Dispatch && i==1 && e.Has(0))){
            int r=e.kind==GuildJob.Survey?GuildErrand.SurveyRadius:GuildErrand.DispatchRadius;
            if(!e.Has(i))GenDraw.DrawRadiusRing(Position,r,Color.cyan);
        }
        string label=e.Inspect(i);
        if(label==null && e.kind==GuildJob.Dispatch && i==1 && e.Has(0))label=e.Progress;
        if(label!=null && (i<3 || e.kind!=GuildJob.Seal))GenMapUI.DrawThingLabel(this,label);
    }

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn){
        foreach(var option in base.GetFloatMenuOptions(pawn))yield return option;
        var e=Mission;
        int i=e?.posts.IndexOf(this)??-1;
        if(i<0)yield break;
        bool Ready()=>e.Allowed(this,pawn) && pawn.CanReserveAndReach(this,PathEndMode.Touch,Danger.Deadly);
        if(e.kind==GuildJob.Seal && i>=3 && e.Order(i)==null){
            yield return new FloatMenuOption("RR_ErrandNeedClues".Translate(),null);
            yield break;
        }
        if(!Ready())yield break;
        foreach(int units in e.kind==GuildJob.Watch?new[]{4,40}:new[]{0}){
            var label=units==0?e.Order(i).Translate():(units==4?"RR_ErrandMeals":"RR_ErrandPemmican").Translate();
            if(units!=0 && e.CargoAt(this,pawn,units)==null){
                yield return new FloatMenuOption(label+" · "+"RR_ErrandMissing".Translate(),null);
                continue;
            }
            yield return new FloatMenuOption(label,()=>{
                if(!Ready())return;
                var order=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_GuildErrandWork"),this);
                if(units!=0){
                    order.targetQueueB=e.CargoAt(this,pawn,units);
                    if(order.targetQueueB==null)return;
                    order.count=units;
                }
                pawn.jobs.TryTakeOrderedJob(order);
            });
        }
    }
}

public sealed class GuildErrandDriver : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed){
        if(!pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed))return false;
        if(job.targetQueueB!=null)
            foreach(var t in job.targetQueueB)
                if(t.Thing?.Spawned==true && !pawn.Reserve(t,job,1,-1,null,errorOnFailed))return false;
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils(){
        var target=job.targetA.Thing as GuildErrandPost;
        this.FailOn(()=>target==null || GuildLedger.CurrentLedger.errand?.Allowed(target,pawn)!=true);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch);
        yield return Toils_General.Wait(GuildErrand.WorkTicks,TargetIndex.A)
            .FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>{
            if(GuildLedger.CurrentLedger.errand?.Finish(target,pawn,job)!=true)EndJobWith(JobCondition.Incompletable);
        });
    }
}
