using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// The pawn's body is not guaranteed to exist inside Notify_Killed. Delay the
// attempt until vanilla has finished death processing and dropped equipment.
public sealed class CloneReturns : MapComponent
{
    sealed class Pending : IExposable
    {
        internal Pawn subject;
        internal int death;
        public void ExposeData(){
            Scribe_References.Look(ref subject,"subject",true);
            Scribe_Values.Look(ref death,"death");
        }
    }
    List<Pending> pending=new();
    public CloneReturns(Map map):base(map){}
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Collections.Look(ref pending,"rrCloneReturns",LookMode.Deep);
        pending??=new();
    }
    internal void Queue(Pawn subject){
        pending.RemoveAll(e=>e==null || e.subject==null || e.subject==subject);
        pending.Add(new Pending{subject=subject,death=GenTicks.TicksGame});
    }
    public override void MapComponentTick(){
        if(pending.Count>0)ResolveDue(GenTicks.TicksGame);
    }
    internal void ResolveDue(int now){
        for(int i=pending.Count-1;i>=0;i--){
            var e=pending[i];
            if(e!=null && now-e.death<60)continue;
            pending.RemoveAt(i);
            var p=e?.subject;
            if(p==null || p.Discarded || !p.Dead || p.Corpse==null || p.Corpse.timeOfDeath!=e.death)continue;
            p.GetComp<OriginComp>()?.TryCloneReturn(map);
        }
    }
}

public sealed partial class OriginComp
{
    internal static (string id,string name,int rank,int icon,string school,string detail)[] SoulPages=>new (string,string,int,int,string,string)[]{
        ("clone","Clone",8,706,"Necromancy","Bind a willing colonist’s soul to its own body. One second after their next death, the bond attempts to restore life. It requires a fresh, unbound corpse on the same map with viable vital anatomy. Death consumes the bond, even if the body cannot return. Lost limbs and dropped possessions do not return."),
        ("magicJar","Magic Jar",6,707,"Necromancy","Enter a trance and seize a humanlike foe’s body. Neither of you can act. Every 3 seconds the possessed foe channels a strike for 24 psychic damage against another enemy within 8 cells. The spell never changes the host’s faction. Release concentration to return to your body.")
    };
    internal static bool SoulSpell(string id)=>id is "clone" or "magicJar";
    internal static string SoulClasses(string id)=>SoulSpell(id)?"Wizard":"";
    static int SoulRange(string id)=>id=="clone"?2:12;
    static string SoulDuration(string id)=>id=="clone"?"Until the next death":"30 seconds";
    bool cloneBound;
    void ExposeSoul()=>Scribe_Values.Look(ref cloneBound,"rrCloneBound");
    bool SoulTarget(string id,Pawn p){
        if(!VisiblePawn(p) || !p.RaceProps.Humanlike || !p.RaceProps.IsFlesh || p is SummonedPawn ||
            p.GetComp<OriginComp>() is not OriginComp target || target.HasForm || p.IsMutant ||
            !RimDndMod.Included(p))return false;
        if(id=="clone")return Friendly(p) && p.IsFreeNonSlaveColonist && !p.Downed && p.Awake() && !p.InMentalState && !target.cloneBound;
        return id=="magicJar" && OffensiveCandidate(p) && !p.InMentalState && !target.ControlPhased && target.CanInfluence(false);
    }
    void CastSoul(string id,Pawn p,int rank){
        if(!SoulTarget(id,p))return;
        var target=p.GetComp<OriginComp>();
        if(id=="clone"){
            target.cloneBound=true;
            CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map);
            MoteMaker.ThrowText(p.DrawPos,p.Map,"Clone bound");
            return;
        }
        EndConcentration();
        if(SpellSaved(id,p))return;
        target.CancelCast();
        target.EndConcentration();
        controlId=id;
        controlEnd=PowerTick+1800;
        controlDC=SpellDC(id);
        controlPulse=PowerTick;
        entranced=new List<Entranced>{new Entranced{pawn=p,retry=PowerTick+target.RetryTicks}};
        TickSoul();
        TickControlSpells();
    }
    void TickSoul(){
        if(controlId!="magicJar")return;
        var host=entranced?.FirstOrDefault()?.pawn;
        if(!Ready || PowerTick>=controlEnd || host==null || host.Dead || host.Downed || !host.Spawned || host.Map!=Caster.Map ||
            !host.HostileTo(Caster) || host.InMentalState || host.GetComp<OriginComp>() is not OriginComp target ||
            target.HasForm || target.MindImmune(false) || target.ControlPhased){
            EndControlSpell();
            return;
        }
        // Keep the trance short so releasing the focus leaves unrelated stuns intact.
        int span=Math.Min(controlEnd-PowerTick,12);
        if(Caster.stances.stunner.StunTicksLeft<=4)Caster.stances.stunner.StunFor(span,Caster,false,false);
        if(host.stances.stunner.StunTicksLeft<=4)host.stances.stunner.StunFor(span,Caster,false,false);
    }
    void SoulDied(Map map){
        if(!cloneBound)return;
        cloneBound=false;
        if(map!=null)map.GetComponent<CloneReturns>()?.Queue(Caster);
    }
    internal bool TryCloneReturn(Map map){
        var p=Caster;
        var corpse=p.Corpse;
        if(map==null || !p.Dead || p.Discarded || p is SummonedPawn || p.IsMutant || p.Faction!=Faction.OfPlayer ||
            corpse==null || !corpse.Spawned || corpse.Map!=map || corpse is UnnaturalCorpse || corpse.InnerPawn!=p ||
            corpse.GetRotStage()!=RotStage.Fresh || corpse.GetComp<ReposeComp>()?.Bound==true ||
            !ReturnPlan(p,false,out _))return false;
        if(!ResurrectionUtility.TryResurrect(p,new ResurrectionParams{restoreMissingParts=false,gettingScarsChance=0f}))return false;
        ApparelCare.ClearTaint(p);
        if(p.Spawned){
            CombatFeedback.Play(BattleCue.Grace,p.DrawPos,p.Map);
            MoteMaker.ThrowText(p.DrawPos,p.Map,"Clone · life restored");
        }
        return true;
    }
}
