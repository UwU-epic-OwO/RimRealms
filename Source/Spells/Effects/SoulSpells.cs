using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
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
            if(p==null || p.Discarded || !p.Dead || p.Corpse!=null && p.Corpse.timeOfDeath!=e.death)continue;
            p.GetComp<OriginComp>()?.TryCloneReturn(map);
        }
    }
}

public sealed partial class OriginComp
{
    internal static (string id,string name,int rank,int icon,string school,string detail)[] SoulPages=>new (string,string,int,int,string,string)[]{
        ("clone","Clone",8,706,"Necromancy","You grow a clone of a willing colonist in a vessel near you. One second after they die, they return beside the installed vessel, even from another map or a caravan. The vessel is consumed. Implants remain intact and dropped gear stays behind. Reinstall the vessel to move it. A packed vessel cannot recall its subject."),
        ("magicJar","Magic Jar",6,707,"Necromancy","Enter a trance and seize a Humanoid foe’s body. Your own body remains helpless. Use Direct to move, equip gear or attack with the host’s weapons. The spell never changes the host’s faction. Release concentration to return to your body.")
    };
    internal static bool SoulSpell(string id)=>id is "clone" or "magicJar";
    internal static string SoulClasses(string id)=>SoulSpell(id)?"Wizard":"";
    static int SoulRange(string id)=>id=="clone"?2:12;
    static string SoulDuration(string id)=>id=="clone"?"Until the next death":"30 seconds";
    // Keep coordinate anchors for existing saves only. A lost vessel must never
    // fall back to a previously recorded position.
    bool cloneBound,physicalClone;
    CloneVessel vessel;
    bool HasClone=>cloneBound && (!physicalClone || vessel is {Destroyed:false});
    internal bool LinkedTo(CloneVessel building)=>HasClone && physicalClone && vessel==building;
    int cloneMap=-1;
    IntVec3 cloneAnchor=IntVec3.Invalid;
    void ExposeSoul(){
        Scribe_Values.Look(ref physicalClone,"rrPhysicalClone");
        if(Scribe.mode==LoadSaveMode.Saving && vessel?.Destroyed==true)vessel=null;
        Scribe_References.Look(ref vessel,"rrVessel");
        Scribe_Values.Look(ref cloneBound,"rrCloneBound");
        Scribe_Values.Look(ref cloneMap,"rrCloneMap",-1);
        Scribe_Values.Look(ref cloneAnchor,"rrCloneAnchor",IntVec3.Invalid);
    }
    bool SoulTarget(string id,Pawn p){
        if(!VisiblePawn(p) || !p.RaceProps.Humanlike || p is SummonedPawn ||
            p.GetComp<OriginComp>() is not OriginComp target || target.HasForm || p.IsMutant ||
            !RimDndMod.Included(p))return false;
        if(id=="clone")return CorpseEligible(id,p) && Friendly(p) && p.IsFreeNonSlaveColonist && !p.Downed && p.Awake() && !p.InMentalState && !target.HasClone && CloneVessel.Site(Caster).IsValid;
        return id=="magicJar" && target.IsPerson && p.RaceProps.IsFlesh && OffensiveCandidate(p) && !p.InMentalState && !target.ControlPhased && target.CanInfluence(false);
    }
    void CastSoul(string id,Pawn p,int rank){
        if(!SoulTarget(id,p))return;
        var target=p.GetComp<OriginComp>();
        if(id=="clone"){
            var shell=(CloneVessel)ThingMaker.MakeThing(ThingDef.Named("RimRealms_CloneVessel"));
            shell.subject=p;
            shell.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(shell,CloneVessel.Site(Caster),Caster.Map,Rot4.North);
            target.vessel=shell;
            target.cloneBound=target.physicalClone=true;
            target.cloneAnchor=IntVec3.Invalid;
            target.cloneMap=-1;
            SpellBursts.SoulAt(p,shell,SpellBursts.SoulBeat.Bind);
            MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get("Clone bound"));
            return;
        }
        EndConcentration();
        if(SpellSaved(id,p) || !p.mindState.mentalStateHandler.TryStartMentalState(
            DefDatabase<MentalStateDef>.GetNamed("RR_Charmed"),forced:true,otherPawn:Caster,transitionSilently:true,causedByPsycast:true) ||
            p.MentalState is not CombatMind hostMind){
            SpellBursts.SoulAt(Caster,p,SpellBursts.SoulBeat.Repel);
            return;
        }
        hostMind.causedByPawn=Caster;
        hostMind.until=PowerTick+1800;
        target.CancelCast();
        target.EndConcentration();
        controlId=id;
        controlEnd=PowerTick+1800;
        controlDC=SpellDC(id);
        controlPulse=PowerTick;
        entranced=new List<Entranced>{new Entranced{pawn=p,retry=PowerTick+target.RetryTicks}};
        SpellBursts.SoulAt(Caster,p,SpellBursts.SoulBeat.Enter);
        TickSoul();
        TickControlSpells();
    }
    void ReleaseJarSign(Pawn host){
        if(host!=null && !Caster.Dead)SpellBursts.SoulAt(host,Caster,SpellBursts.SoulBeat.Release);
    }
    void TickSoul(){
        if(controlId!="magicJar")return;
        var host=entranced?.FirstOrDefault()?.pawn;
        if(!Ready || PowerTick>=controlEnd || host==null || host.Dead || host.Downed || !host.Spawned || host.Map!=Caster.Map ||
            !host.HostileTo(Caster) || !OwnedMind(host) || host.GetComp<OriginComp>() is not OriginComp target ||
            target.HasForm || target.MindImmune(false) || target.ControlPhased){
            EndControlSpell();
            return;
        }
        // Keep the trance short so releasing the focus leaves unrelated stuns intact.
        int span=Math.Min(controlEnd-PowerTick,12);
        if(Caster.stances.stunner.StunTicksLeft<=4)Caster.stances.stunner.StunFor(span,Caster,false,false);

    }
    void SoulDied(Map map){
        if(!cloneBound)return;
        if(physicalClone){
            if(vessel?.Spawned!=true)return;
            map=vessel.Map;
        }
        cloneBound=false;
        // Forms are cleared later in this death callback. Check the actual
        // corpse at resolution rather than treating the borrowed body as final.
        if(map!=null)map.GetComponent<CloneReturns>()?.Queue(Caster);
    }
    internal bool TryCloneReturn(Map map){
        var p=Caster;
        var corpse=p.Corpse;
        if(map==null || !p.Dead || p.Discarded || p is SummonedPawn || p.IsMutant || p.Faction!=Faction.OfPlayer ||
            corpse is UnnaturalCorpse || corpse!=null && (corpse.InnerPawn!=p || corpse.GetRotStage()!=RotStage.Fresh ||
            corpse.GetComp<ReposeComp>()?.Bound==true) || !CorpseEligible("clone",p))return false;
        if(physicalClone){
            if(vessel?.Spawned!=true || vessel.Map!=map || vessel.subject!=p || cloneBound)return false;
            var arrival=GenRadial.RadialCellsAround(vessel.Position,12,false).FirstOrDefault(c=>c.InBounds(map) &&
                !c.Fogged(map) && c.Standable(map) && !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null &&
                c.GetEdifice(map)==null && GenSight.LineOfSight(vessel.Position,c,map),IntVec3.Invalid);
            if(!arrival.IsValid)arrival=vessel.Position;
            var origin=SpellBursts.SoulOrigin(corpse,vessel);
            if(!ReturnPlan(p,true,out var plan) || !RebuildBody(p,plan,true))return false;
            if(p.IsWorldPawn())Find.WorldPawns.RemovePawn(p);
            SpellBursts.SoulAt(origin,vessel,SpellBursts.SoulBeat.Recall);
            vessel.Destroy();
            vessel=null;
            physicalClone=false;
            GenSpawn.Spawn(p,arrival,map);
        }else if(corpse?.Spawned!=true || corpse.Map!=map || cloneMap>=0 && cloneMap!=map.uniqueID ||
            !ReturnPlan(p,true,out var restore) || !RebuildBody(p,restore))return false;
        if(p.Spawned && cloneMap==map.uniqueID && cloneAnchor.IsValid && cloneAnchor.InBounds(map)){
            var spot=GenRadial.RadialCellsAround(cloneAnchor,3,true).FirstOrDefault(c=>c.InBounds(map) && !c.Fogged(map) &&
                c.Standable(map) && !c.ContainsStaticFire(map) && c.GetFirstPawn(map)==null,IntVec3.Invalid);
            if(spot.IsValid)Transport(p,spot);
        }
        cloneMap=-1;
        cloneAnchor=IntVec3.Invalid;
        ApparelCare.ClearTaint(p);
        if(p.Spawned){
            SpellBursts.RestoreAt(p,"clone");
            MoteMaker.ThrowText(p.DrawPos,p.Map,DisplayText.Get("Clone · life restored"));
        }
        return true;
    }
}
