using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using C=RimDND.PathClass;

namespace RimDND;

[Flags]
internal enum Condition {
    None=0, Frightened=1, Charmed=2, Restrained=4, Grappled=8, Prone=16,
    Stunned=32, Incapacitated=64, Blinded=128, Invisible=256, Fleeing=512, Silenced=1024, Veiled=2048, Halted=4096
}

// The native state owns the mind effect. Never try to recover a replacement state.
public sealed class CombatMind : MentalState
{
    internal int until;
    internal bool drawNear;
    internal bool Fear=>def.defName=="RR_Frightened";
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref drawNear,"rrDrawNear");
        Scribe_Values.Look(ref until,"rrControlUntil");
    }
    internal void CheckEnd(){
        if(pawn.MentalState==this && (until<=GenTicks.TicksGame || pawn.Downed ||
            causedByPawn?.Spawned!=true || causedByPawn.Map!=pawn.Map ||
            pawn.GetComp<OriginComp>()?.MindImmune(Fear)==true))RecoverFromState();
    }
}

public sealed class JobGiver_CombatMind : ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn){
        if(pawn.MentalState is not CombatMind mind)return null;
        if(mind.causedByPawn?.GetComp<OriginComp>()?.DirectedJob(pawn,mind) is Job order)return order;
        if(pawn.GetComp<OriginComp>()?.OrderedRetreat(mind) is Job withdrawal)return withdrawal;
        if(mind.Fear && mind.causedByPawn is { Spawned:true } source && source.Map==pawn.Map &&
           FleeUtility.FleeJob(pawn,source,12) is Job flee){
            flee.exitMapOnArrival=false;
            return flee;
        }
        var wait=JobMaker.MakeJob(JobDefOf.Wait);
        wait.expiryInterval=30;
        return wait;
    }
}

public sealed partial class OriginComp
{
    int haltEnd,rootEnd,gripEnd,proneEnd;
    Pawn grappler;
    bool ownsLock,twistEnabled=true;
    void ExposeConditions(){
        Scribe_Values.Look(ref haltEnd,"rrHaltEnd");
        ExposeHooks();
        Scribe_Values.Look(ref rootEnd,"rrRootEnd");
        Scribe_Values.Look(ref gripEnd,"rrGripEnd");
        Scribe_Values.Look(ref proneEnd,"rrProneEnd");
        Scribe_Values.Look(ref ownsLock,"rrOwnsPathLock");
        Scribe_References.Look(ref grappler,"rrGrappler");
        Scribe_Values.Look(ref twistEnabled,"rrBeguilingTwist",true);
    }
    const Condition PhysicalLocks=Condition.Halted|Condition.Restrained|Condition.Grappled|Condition.Prone;
    const Condition Openings=PhysicalLocks|Condition.Stunned|Condition.Frightened|Condition.Charmed|
        Condition.Incapacitated|Condition.Blinded|Condition.Fleeing;
    internal bool Controlled(Condition mask){
        var p=Caster;
        if((mask&Condition.Halted)!=0 && haltEnd>PowerTick || (mask&Condition.Restrained)!=0 && rootEnd>PowerTick ||
           (mask&Condition.Grappled)!=0 && gripEnd>PowerTick && GripValid ||
           (mask&Condition.Prone)!=0 && proneEnd>PowerTick)return true;
        if((mask&Condition.Silenced)!=0 && Silenced || (mask&Condition.Veiled)!=0 && cloakEnd>PowerTick)return true;
        if((mask&Condition.Stunned)!=0 && p.stances?.stunner?.Stunned==true)return true;
        if((mask&Condition.Incapacitated)!=0 && (p.Downed || !p.Awake() || p.stances?.stunner?.Stunned==true || p.MentalState is CombatMind {Fear:false}))return true;
        if(p.MentalState is CombatMind mind && (mask&(mind.Fear?Condition.Frightened:Condition.Charmed))!=0)return true;
        if((mask&Condition.Fleeing)!=0 && (p.CurJobDef==JobDefOf.Flee || p.MentalStateDef==MentalStateDefOf.PanicFlee))return true;
        return (mask&Condition.Blinded)!=0 && !p.health.capacities.CapableOf(PawnCapacityDefOf.Sight) ||
            (mask&Condition.Invisible)!=0 && p.IsPsychologicallyInvisible();
    }
    bool GripValid=>grappler is {Spawned:true,Downed:false,Dead:false} && Caster.Spawned && grappler.Map==Caster.Map &&
        grappler.Position.AdjacentTo8WayOrInside(Caster.Position) && grappler.Awake() &&
        grappler.stances?.stunner?.Stunned!=true && grappler.equipment?.Primary==null && grappler.HostileTo(Caster);
    internal bool MindImmune(bool fear)=>MindBlankBoon || (fear?FearlessBoon:PureBoon) || !LostTraining && PathIs(C.Barbarian,6,"Berserker") && Raging ||
        (fear?HasAura(10):HasAura(7,DevotionOath));
    bool CanInfluence(bool fear)=>Caster.Spawned && !Caster.Dead &&
        (!Caster.Downed && Caster.Awake() || ManualAllowsDowned(Caster)) &&
        Caster.RaceProps.IsFlesh && Caster.GetStatValue(StatDefOf.PsychicSensitivity)>0 &&
        (!Caster.InMentalState || Caster.MentalState is CombatMind m && m.Fear==fear) && !MindImmune(fear);

    bool AffectMind(Pawn source,bool fear,int ticks,int dc,string effect,bool allowTwist=true){
        if(!CanInfluence(fear) || !source.Spawned || source.Map!=Caster.Map)return false;
        if(RollSave(source.thingIDNumber,source.LabelShort,Ability.WIS,dc,effect,fear:fear)){
            if(allowTwist)TriggerTwist();
            return false;
        }
        if(Caster.MentalState is CombatMind current){
            if(current.until<PowerTick+ticks){current.until=PowerTick+ticks;current.causedByPawn=source;}
            return true;
        }
        var def=DefDatabase<MentalStateDef>.GetNamed(fear?"RR_Frightened":"RR_Charmed");
        if(Caster.InMentalState || !Caster.mindState.mentalStateHandler.TryStartMentalState(def,forced:true,
            otherPawn:source,transitionSilently:true,causedByPsycast:true) || Caster.MentalState is not CombatMind state)return false;
        state.causedByPawn=source;
        state.until=PowerTick+ticks;
        return true;
    }
    void TriggerTwist(){
        foreach(var ally in Caster.Map.mapPawns.FreeColonistsSpawned){
            var c=ally.GetComp<OriginComp>();
            if(c==null || !c.twistEnabled || !c.PathIs(C.Ranger,7,"Fey Wanderer") || !c.CanAutomate ||
               c.reactionUntil>PowerTick || !InSight(ally,Caster,12))continue;
            // Redirect to a different hostile. Never bounce another Twist.
            foreach(var foe in c.PrayerEnemies(ally,12)){
                if(foe==Caster || foe.GetComp<OriginComp>() is not OriginComp target || !target.CanInfluence(true))continue;
                c.reactionUntil=PowerTick+360;
                if(target.AffectMind(ally,true,180,8+c.Proficiency+c.SaveMod(Ability.WIS),"Beguiling Twist",false))
                    SpellBursts.AccentAt(Signature.Twist,foe,ally);
                else SpellBursts.AccentAt(Signature.Mind,foe);
                return;
            }
        }
    }
    void ApplyControl(Condition kind,int ticks,Pawn source){
        if(kind==Condition.Prone && SureFootedBoon)return;
        if((kind is Condition.Restrained or Condition.Grappled) && (FreeMoveBoon || GuildArmor.Find(Caster,"Freedom")!=null))return;
        if(!Caster.Spawned || Caster.Dead || Caster.Downed || ticks<=0)return;
        int end=PowerTick+ticks;
        switch(kind){
            case Condition.Halted:haltEnd=Math.Max(haltEnd,end);break;
            case Condition.Restrained:rootEnd=Math.Max(rootEnd,end);break;
            case Condition.Grappled:
                if(end<gripEnd && GripValid)return;
                grappler=source;gripEnd=end;break;
            case Condition.Prone:
                proneEnd=Math.Max(proneEnd,end);
                Caster.stances?.CancelBusyStanceSoft();break;
            case Condition.Stunned:Caster.stances?.stunner?.StunFor(ticks,source);return;
            default:return;
        }
        SyncLock();Invalidate();
    }
    // Suspend only the path follower. The current job, weapon warmup and unrelated
    // stances survive restraint. Release only a suspension we acquired ourselves.
    void SyncLock(){
        if(Caster.pather is not { } path)return;
        if(haltEnd>PowerTick || rootEnd>PowerTick || proneEnd>PowerTick || gripEnd>PowerTick && GripValid){
            if(!path.debugDisabled){path.debugDisabled=true;ownsLock=true;}
        }else if(ownsLock){path.debugDisabled=false;ownsLock=false;}
    }
    void TickConditions(){
        // Hearing is cached on the victim. Even an animal or classless pawn
        // needs to invalidate its capacity when the caster stops renewing it.
        if(deafUntil!=0)CheckHearing();
        if(geasBacklash)TickGeas();
        if(Caster.MentalState is CombatMind m)m.CheckEnd();
        if((haltEnd|rootEnd|gripEnd|proneEnd)==0 && !ownsLock)return;
        bool changed=false;
        int now=PowerTick;
        if(haltEnd!=0 && haltEnd<=now){haltEnd=0;changed=true;}
        if(rootEnd!=0 && rootEnd<=now){rootEnd=0;changed=true;}
        if(proneEnd!=0 && proneEnd<=now){proneEnd=0;changed=true;}
        if(gripEnd!=0 && (gripEnd<=now || !GripValid)){gripEnd=0;grappler=null;changed=true;}
        SyncLock();
        if(changed)Invalidate();
    }
    void ClearConditions(){
        if((rootEnd|proneEnd)!=0)Invalidate();
        haltEnd=rootEnd=gripEnd=proneEnd=0;grappler=null;
        SyncLock();
        if(Caster.MentalState is CombatMind m && !Caster.Dead)m.RecoverFromState();
    }
    internal int ControlPenalty=>rootEnd>PowerTick || proneEnd>PowerTick?-4:0;
    string ConditionSummary(){
        var title=FormTitle;
        if(CompanionOwner!=null)title="Companion of "+handler.LabelShortCap;
        if(GuildCompany.Member(Caster.Faction))title=(title==null?"":title+"   ·   ")+"RR_Guild".Translate();
        if(!FocusFree)title=(title==null?"":title+"   ·   ")+FocusStatus;
        if(TempHP>0)title=(title==null?"":title+"   ·   ")+TempSummary;
        void Info(string label,int end){
            if(end>PowerTick)title=(title==null?"":title+"   ·   ")+label+" "+Remaining(end);
        }
        Info("Geas",geasEnd);Info("Halted",haltEnd);Info("Restrained",rootEnd);Info("Grappled",gripEnd);Info("Prone",proneEnd);
        if(Caster.MentalState is CombatMind m)Info(m.Fear?"Frightened":"Charmed",m.until);
        return title;
    }
    bool SneakOpening(Pawn victim){
        if(!victim.Spawned)return false;
        if(victim.GetComp<OriginComp>()?.Controlled(Openings)==true)return true;
        if(victim.stances?.curStance is Stance_Warmup aim && aim.focusTarg.Thing is Pawn aiming){
            if(aiming!=Caster)return true;
        }else if(victim.LastAttackTargetTick<=0 || PowerTick-victim.LastAttackTargetTick>300 ||
           victim.LastAttackedTarget.Thing is Pawn previous && previous!=Caster)return true;
        foreach(var dir in GenAdj.AdjacentCells){
            var pos=victim.Position+dir;
            if(!pos.InBounds(victim.Map) || pos.GetFirstPawn(victim.Map) is not Pawn ally || ally==Caster ||
               ally.Faction!=Caster.Faction || ally.Downed || !ally.Awake() || ally.WorkTagIsDisabled(WorkTags.Violent) || !ally.HostileTo(victim) ||
               ally.stances?.stunner?.Stunned==true || ally.InMentalState)continue;
            return true;
        }
        return false;
    }
}
