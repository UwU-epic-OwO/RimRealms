using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

// CanResurrectAsShambler honors a pending death refusal. This marker only
// participates in that eligibility check. Never start a resurrection or offer one.
public sealed class ReposeWard : Hediff_DeathRefusal
{
    public override void PostAdd(DamageInfo? dinfo){AIEnabled=false; usesLeft=1;}
    public override bool Visible=>false;
    public override IEnumerable<Gizmo> GetGizmos(){yield break;}
    public override void Notify_PawnDied(DamageInfo? dinfo,Hediff culprit){}
    public override void TickInterval(int delta){}
}

public sealed partial class ReposeComp
{
    Pawn master;
    int until;
    internal SummonedPawn Servant;
    internal bool Bound=>Servant!=null && !Servant.Destroyed && !Servant.Dead && master!=null && !master.Destroyed && !master.Dead && master.Faction==Faction.OfPlayer && (Servant.Sustained || until>GenTicks.TicksGame);
    internal bool Bind(Pawn caster,int days=1){
        var body=(Corpse)parent;
        if(body.InnerPawn is not Pawn p || !p.Dead || !OriginComp.CorpseEligible("animate",p))return false;
        int expiry=GenTicks.TicksGame+60000*days;
        Servant=SummonedPawn.Raise(caster,body,expiry);
        if(Servant==null)return false;
        master=caster;
        until=expiry;
        SyncWard();
        return true;
    }
    internal void Unbind(){
        var old=Servant;
        master=null;
        Servant=null;
        until=0;
        old?.Dissolve();
        SyncWard();
    }
    public override void PostDestroy(DestroyMode mode,Map previousMap){
        if(master!=null)Unbind();
    }
    public override void PostSpawnSetup(bool respawningAfterLoad){
        if(end!=0 || until!=0)SyncWard();
    }
    public override void PostDeSpawn(Map map,DestroyMode mode){
        // No dust off-map. A Death Refusal effecter would require a live map.
        if(end!=0 || until!=0)SyncWard(true);
    }
    public override void PostDraw(){
        if(Bound && parent.Spawned && !parent.Position.Fogged(parent.Map))OriginComp.DrawBinding(parent.DrawPos);
    }
    void SyncWard(bool removing=false){
        if(parent is not Corpse body || body.InnerPawn is not Pawn p || !p.Dead)return;
        var current=p.health.hediffSet.GetFirstHediff<Hediff_DeathRefusal>();
        if(!removing && body.Spawned && ModsConfig.AnomalyActive && (ActiveAt(GenTicks.TicksGame) || Bound)){
            if(current==null)p.health.AddHediff(DefDatabase<HediffDef>.GetNamed("RimRealms_ReposeWard"));
        }else if(current is ReposeWard)p.health.RemoveHediff(current);
    }
}
