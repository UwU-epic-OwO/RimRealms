using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimDND;

internal sealed partial class GuildRelief
{
    static bool Standing(Pawn p,Map map)=>p!=null && p.Map==map && p.IsFreeColonist && !p.Downed &&
        p.Awake() && p.GetPosture()==PawnPosture.Standing;
    bool Eligible(Pawn p,Thing t)=>Ledger.relief==this && Ledger.stage==GuildStage.Assault &&
        GuildLedger.Now<Ledger.deadline && t?.Spawned==true && p?.Map==t.Map &&
        p.IsColonistPlayerControlled && !p.Downed && Ledger.party.Contains(p) &&
        p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

    internal bool Matches(Thing t)=>t==left || t==right || t==post || t==crate;
    internal string Action(Pawn p,Thing t){
        if(!Eligible(p,t))return null;
        if(Job==GuildJob.Siege && (t==left || t==right))return "RR_ReliefCut";
        if(Job==GuildJob.Stores && t==post && !started)return "RR_ReliefOpen";
        if(t is Pawn q && charges.Contains(q) && AliveHere(q,p.Map)){
            if(Job==GuildJob.RescuePorters && p.carryTracker.CarriedThing==null)return "RR_ReliefCarry";
            if(Job==GuildJob.Crossing && Handler(p))return "RR_ReliefLead";
        }
        if(Job==GuildJob.Fold){
            if(gate==0 && (t==left || t==right))return "RR_ReliefGateOrder";
            if(gate!=0 && t==post && Handler(p))return "RR_ReliefCall";
        }
        return null;
    }
    internal FloatMenuOption Order(Pawn p,Thing t){
        var key=Action(p,t);
        if(key==null || !p.CanReserveAndReach(t,PathEndMode.Touch,Danger.Deadly))return null;
        return new FloatMenuOption(key.Translate(),()=>{
            if(Action(p,t)!=key || !p.CanReserveAndReach(t,PathEndMode.Touch,Danger.Deadly))return;
            var job=JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("RR_ReliefWork"),t);
            if(key=="RR_ReliefCarry")job.targetB=post;
            p.jobs.TryTakeOrderedJob(job);
        });
    }
    internal void Complete(Pawn p,Thing t){
        if(Action(p,t)==null || !p.CanReachImmediate(t,PathEndMode.Touch))return;
        if(Job==GuildJob.Siege){Disarm((GuildReliefPost)t);t.Destroy();}
        else if(Job==GuildJob.Stores)Breach(t.Map);
        else if(Job==GuildJob.Fold && t!=post){
            gate=t==left?-1:1;
            if(t==left)left=null;else right=null;
            t.DeSpawn();
            OpenLane(p.Map);
            Messages.Message(Progress,post,MessageTypeDefOf.NeutralEvent);
        }else{
            guide=p;
            if(!started && Job==GuildJob.Crossing)OpenLane(p.Map);
            started=true;
            Messages.Message(Progress,t,MessageTypeDefOf.NeutralEvent);
        }
    }
}

public sealed class GuildReliefOrders : FloatMenuOptionProvider
{
    protected override bool Drafted=>true;
    protected override bool Undrafted=>true;
    protected override bool Multiselect=>false;
    protected override bool RequiresManipulation=>true;

    protected override FloatMenuOption GetSingleOptionFor(Pawn target,FloatMenuContext context)=>
        GuildLedger.CurrentLedger?.relief?.Order(context.FirstSelectedPawn,target);

    protected override FloatMenuOption GetSingleOptionFor(Thing target,FloatMenuContext context){
        if(target is not Fire fire)return null;
        var p=context.FirstSelectedPawn;
        var r=GuildLedger.CurrentLedger?.relief;
        if(r?.CanFight(p,fire)!=true || !p.CanReserveAndReach(fire,PathEndMode.Touch,Danger.Deadly))return null;
        return new FloatMenuOption("RR_ReliefBeat".Translate(),()=>{
            if(r.CanFight(p,fire))p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.BeatFire,fire));
        });
    }
}

public sealed class GuildReliefPost : Building
{
    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn pawn){
        foreach(var item in base.GetFloatMenuOptions(pawn))yield return item;
        var option=GuildLedger.CurrentLedger.relief?.Order(pawn,this);
        if(option!=null)yield return option;
    }
    public override void Destroy(DestroyMode mode=DestroyMode.Vanish){
        if(Spawned && mode==DestroyMode.KillFinalize)GuildLedger.CurrentLedger.relief?.Destroyed(this);
        base.Destroy(mode);
    }
    public override string GetInspectString(){
        var g=GuildLedger.CurrentLedger;
        return g.relief?.Matches(this)==true?(base.GetInspectString()+"\n"+g.ReliefProgress).Trim():base.GetInspectString();
    }
    public override void DrawGUIOverlay(){
        base.DrawGUIOverlay();
        var g=GuildLedger.CurrentLedger;
        if(g.relief==null || !Spawned || Position.Fogged(Map))return;
        var r=g.relief;
        if(r.post==this || (g.job==GuildJob.Stores && r.started && (r.crate?.Spawned==true?r.crate:r.left)==this))
            GenMapUI.DrawThingLabel(this,g.ReliefProgress);
    }
}

public sealed class GuildReliefWork : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>
        pawn.Reserve(job.targetA,job,1,-1,null,errorOnFailed);
    protected override IEnumerable<Toil> MakeNewToils(){
        var t=job.targetA.Thing;
        var g=GuildLedger.CurrentLedger;
        var r=g.relief;
        this.FailOn(()=>r==null || g.relief!=r || g.stage!=GuildStage.Assault || GuildLedger.Now>=g.deadline);
        yield return Toils_Goto.GotoThing(TargetIndex.A,PathEndMode.Touch)
            .FailOn(()=>r.Action(pawn,t)==null);
        if(job.targetB.IsValid){
            yield return Toils_General.Do(()=>{
                if(r.Action(pawn,t)==null || !pawn.CanReachImmediate(t,PathEndMode.Touch)){
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                var here=t.Position;
                t.DeSpawn();
                if(pawn.carryTracker.TryStartCarry(t))return;
                GenSpawn.Spawn(t,here,pawn.Map);
                EndJobWith(JobCondition.Incompletable);
            });
            yield return Toils_Goto.GotoThing(TargetIndex.B,PathEndMode.Touch)
                .FailOn(()=>pawn.carryTracker.CarriedThing!=t || r.post?.Spawned!=true);
            yield return Toils_General.Do(()=>r.HandOver(pawn,(Pawn)t));
            yield break;
        }
        yield return Toils_General.Wait(g.job==GuildJob.Siege?240:60,TargetIndex.A)
            .FailOn(()=>r.Action(pawn,t)==null).FailOnCannotTouch(TargetIndex.A,PathEndMode.Touch)
            .WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(()=>r.Complete(pawn,t));
    }
}

public sealed class GuildReliefArea : MapComponent
{
    public GuildReliefArea(Map map):base(map){}
    public override void MapComponentUpdate(){
        var g=GuildLedger.CurrentLedger;
        if(g.relief?.post is not {Spawned:true} p || p.Map!=map || map!=Find.CurrentMap || p.Position.Fogged(map))return;
        if(g.job==GuildJob.Siege){
            GenDraw.DrawRadiusRing(p.Position,GuildRelief.YardRadius,Color.yellow);
            // A short moving shaft previews each active engine's next impact.
            // No shot state to restore or secondary projectile damage.
            int remaining=g.relief.nextVolley-GuildLedger.Now;
            if(remaining<=0 || remaining>24)return;
            void Bolt(GuildReliefPost engine){
                if(engine?.Map!=map)return;
                var tip=Vector3.Lerp(engine.DrawPos,p.DrawPos,1f-remaining/24f);
                if(tip.ToIntVec3().Fogged(map))return;
                GenDraw.DrawLineBetween(tip,tip+(engine.DrawPos-p.DrawPos).normalized*1.7f,SimpleColor.Orange,.17f);
            }
            Bolt(g.relief.left);
            Bolt(g.relief.right);
        }
        else if(g.job!=GuildJob.Stores)GenDraw.DrawRadiusRing(p.Position,GuildRelief.SafeRadius,Color.cyan);
    }
}
