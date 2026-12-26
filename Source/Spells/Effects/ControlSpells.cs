using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Non-concentration effects are stored on each recipient. The caster owns
    // renewable conditions, so releasing a spell cannot undo unrelated stuns.
    sealed class Entranced : IExposable
    {
        internal Pawn pawn;
        internal int retry,damageAtStart;
        public void ExposeData(){
            Scribe_References.Look(ref pawn,"target");
            Scribe_Values.Look(ref retry,"retry");
            Scribe_Values.Look(ref damageAtStart,"wounds");
        }
    }
    List<Entranced> entranced;
    string controlId;
    int controlEnd,controlPulse,controlDC;
    int sliverEnd,mockeryEnd,staticEnd,controlWounds,charmWakeEnd;
    int curseEnd,baneEnd,blindEnd,befuddleEnd,illusionGuardEnd,slowEnd,phaseEnd,hexReady;
    int geasEnd,geasReady;
    bool geasBacklash;
    bool Cursable=>geasEnd>PowerTick || curseEnd>PowerTick || baneEnd>PowerTick;
    void BreakCurses(){
        geasEnd=geasReady=curseEnd=baneEnd=0;
        geasBacklash=false;
    }
    // Resolve retaliation outside the original damage stack, even on unclassed raiders.
    void TickGeas(){
        if(!geasBacklash)return;
        geasBacklash=false;
        if(!Caster.Spawned || Caster.Dead || Caster.Downed)return;
        MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Geas · backlash"));
        SpellBursts.MindAt("geas",Caster);
        CombatFeedback.Play(BattleCue.Sever,Caster.DrawPos,Caster.Map,particles:false);
        SpellHit(Caster,"geas",new DamageInfo(RadiantDamage,24,.3f,-1,Caster));
    }
    bool ControlPhased=>phaseEnd>PowerTick;
    bool BlockedByConfusion=>befuddleEnd>PowerTick;
    internal double ControlFactor(string stat){
        if(Deafened && stat=="MeleeDodgeChance")return .5;
        if(slowEnd>PowerTick){
            if(stat=="MoveSpeed")return .5;
            if(stat is "AimingDelayFactor" or "MeleeCooldownFactor" or "RangedCooldownFactor")return 1.5;
        }
        if(blindEnd>PowerTick && stat is "MeleeHitChance" or "ShootingAccuracyPawn")return .4;
        return 1;
    }
    void ControlRider(Pawn victim,ref DamageInfo hit){
        if(controlId!="hex" || controlEnd<=PowerTick || hexReady>PowerTick || hit.Amount<=0 ||
            entranced?.Any(e=>e?.pawn==victim)!=true)return;
        hexReady=PowerTick+60;
        hit.SetAmount(hit.Amount+6);
    }
    bool ControlFocused=>controlId!=null;
    string ControlFocusName=>ControlFocused?Pages[DivineIndex(controlId)].name:"";
    CombatAction ControlDismiss()=>new(){
        Id="endControlMagic",Name="End "+ControlFocusName,Kind=TrayKind.Spells,
        Icon=Pages[DivineIndex(controlId)].icon,CanAuto=false,Count=Remaining(controlEnd),
        Description="Release your concentration and end this spell on all its targets.",Use=EndConcentration
    };
    void ExposeControlSpells(){
        ExposeOrders();
        ExposeDirectives();
        Scribe_References.Look(ref focusedImage,"rrFocusedImage");
        Scribe_Values.Look(ref curseEnd,"rrControlcurseEnd");
        Scribe_Values.Look(ref baneEnd,"rrControlbaneEnd");
        Scribe_Values.Look(ref blindEnd,"rrControlblindEnd");
        Scribe_Values.Look(ref befuddleEnd,"rrControlbefuddleEnd");
        // Older saves used the same one-hit ward for Geas and Programmed Illusion.
        Scribe_Values.Look(ref illusionGuardEnd,"rrControlgeasEnd");
        Scribe_Values.Look(ref geasEnd,"rrGeasUntil");
        Scribe_Values.Look(ref geasReady,"rrGeasReady");
        Scribe_Values.Look(ref geasBacklash,"rrGeasBacklash");
        Scribe_Values.Look(ref slowEnd,"rrControlslowEnd");
        Scribe_Values.Look(ref phaseEnd,"rrControlphaseEnd");
        Scribe_Values.Look(ref hexReady,"rrControlhexReady");
        Scribe_Values.Look(ref sliverEnd,"rrSliverEnd");
        Scribe_Values.Look(ref mockeryEnd,"rrMockeryEnd");
        Scribe_Values.Look(ref staticEnd,"rrStaticEnd");
        Scribe_Values.Look(ref charmWakeEnd,"rrCharmWakeEnd");
        Scribe_Values.Look(ref controlWounds,"rrControlWounds");
        Scribe_Values.Look(ref controlId,"rrControlId");
        Scribe_Values.Look(ref controlEnd,"rrControlEnd");
        Scribe_Values.Look(ref controlPulse,"rrControlPulse");
        Scribe_Values.Look(ref controlDC,"rrControlDC");
        Scribe_Collections.Look(ref entranced,"rrEntranced",LookMode.Deep);
    }
    void WakeFromControl(){
        controlWounds++;
        if(charmWakeEnd>PowerTick && Caster.MentalState is CombatMind mind && !mind.Fear &&
            mind.until==charmWakeEnd)mind.RecoverFromState();
        charmWakeEnd=0;
    }
    int ConsumeSliver(){
        int penalty=(curseEnd>PowerTick?4:0)+(baneEnd>PowerTick?Rand.RangeInclusive(1,4):0);
        if(sliverEnd<=PowerTick)return -penalty;
        sliverEnd=0;
        return -penalty-Rand.RangeInclusive(1,4);
    }
    void ControlAttack(ref DamageInfo hit){
        if(hit.Amount<=0)return;
        if(geasEnd>PowerTick && geasReady<=PowerTick){
            geasReady=PowerTick+360;
            geasBacklash=true;
            hit.SetAmount(0);
            return;
        }
        if(illusionGuardEnd>PowerTick){
            illusionGuardEnd=0;
            hit.SetAmount(0);
            return;
        }
        if(curseEnd>PowerTick)hit.SetAmount(hit.Amount*.5f);
        if(baneEnd>PowerTick)hit.SetAmount(hit.Amount*.75f);
        if(mockeryEnd>PowerTick){
            mockeryEnd=0;
            hit.SetAmount(hit.Amount*.5f);
        }
        if(staticEnd>PowerTick)hit.SetAmount(hit.Amount*.65f);
    }

    static bool FearSpell(string id)=>id is "antipathy" or "majorImage" or "fear" or "compulsion" or "eyebite" or "whispers" or "phantasmalKiller";
    static bool Domination(string id)=>id is "dominatePerson" or "dominateMonster" or "dominateBeast";
    static bool CharmSpell(string id)=>Domination(id) || id is "projectImage" or "enthrall" or "massSuggestion" or "suggestion" or "charmMonster" or "charmPerson" or "hypnoticPattern";
    bool ControlTarget(string id,Pawn p){
        if(id=="sequester")return p!=Caster && VisiblePawn(p) && Friendly(p) && p.RaceProps.IsFlesh && !p.InMentalState && p.GetComp<OriginComp>() is {ControlPhased:false};
        if(id=="modifyMemory")return CanRewrite(p) && SelectedMemoryValid(p);
        if(!OffensiveCandidate(p) || p.GetComp<OriginComp>() is not OriginComp target || target.ControlPhased)return false;
        if(id is "forcecage" or "imprisonment" or "entangle" or "slow" or "banishment" or "maze" or "bestowCurse" or "hex" or "bane")return true;
        if(!Creatures.Of(p).LivingBody || p.GetStatValue(StatDefOf.PsychicSensitivity)<=0)return false;
        if(id=="dominateBeast" && !target.IsBeast)return false;
        if(id is "dominatePerson" or "charmPerson" && !target.IsPerson || id=="command" && !target.FormHumanlike)return false;
        if(id is "hypnoticPattern" or "colorSpray" && !p.health.capacities.CapableOf(PawnCapacityDefOf.Sight))return false;
        if((id=="sleep" || id=="eyebite" && sleepGaze) && target.HasHeritage("Elf"))return false;
        if(CharmSpell(id) || FearSpell(id))return !p.InMentalState && target.CanInfluence(FearSpell(id));
        return id!="sleep" || p.Awake();
    }
    static int ControlRadius(string id)=>id switch{
        "mirageArcane" or "antipathy"=>8,"majorImage"=>4,"forcecage"=>3,
        "programmedIllusion" or "projectImage" or "hallucinatoryTerrain"=>5,
        "symbol" or "massSuggestion"=>6,"compulsion" or "enthrall" or "eyebite"=>5,"entangle" or "colorSpray" or "sleep"=>3,
        "slow" or "bane" or "fear" or "hypnoticPattern" or "confusion" or "synapticStatic"=>4,
        "psychicScream"=>8,_=>0
    };
    static bool ControlCone(string id)=>id is "colorSpray" or "fear";
    static bool ControlGroundCast(string id)=>ControlCone(id) || id is
        "slow" or "antipathy" or "sleep" or "entangle" or "hypnoticPattern" or "confusion" or "synapticStatic" or "forcecage";

    List<IntVec3> ControlCells(string id,IntVec3 aim,Map map,List<IntVec3> buffer=null)=>ControlCone(id)
        ? SpellGeometry.Cone(map,Caster.Position,aim,ControlRange(id),buffer)
        : SpellGeometry.Disc(map,aim,ControlRadius(id),buffer:buffer);

    bool ControlPointValid(string id,IntVec3 cell)=>ControlGroundCast(id) &&
        VisibleAim(cell,ControlRange(id),!ControlCone(id));

    void AimControlAtPoint(string id,int rank){
        var targets=PointTargets();
        targets.validator=t=>Caster.Spawned && t.IsValid && t.Map==Caster.Map && ControlPointValid(id,t.Cell);
        TargetSpell(id,targets,t=>{
            if(!BeginSpell(id,rank,null,aimCell:t.Cell))RejectSpell(id,rank);
        },preview:t=>{
            if(Find.CurrentMap==Caster.Map && t.IsValid)PreviewControlPoint(id,t.Cell);
        });
    }

    void PreviewControlPoint(string id,IntVec3 cell){
        if(!ControlPointValid(id,cell))return;
        var map=Caster.Map;
        using var preview=SpellGeometry.Preview();
        var cells=ControlCells(id,cell,map,preview.Cells);
        bool danger=!ZoneFriendly(id) && PreviewRisk(cells);
        if(cells.Count>0)GenDraw.DrawFieldEdges(cells,danger?Color.red:Color.yellow);
    }

    bool ReleaseControlAtPoint(string id,int rank){
        var cell=spells.destination;
        bool valid=ControlGroundCast(id) && CastProblem(id,rank,true)==null && ControlPointValid(id,cell);
        if(!CommitPointCast(id,rank,valid,out int effective))return false;
        CastControl(id,null,effective,cell);
        return true;
    }

    int ControlDamage(string id,bool saved){
        int dice=Build.Level>=17?4:Build.Level>=11?3:Build.Level>=5?2:1;
        return id switch{
            "mockery"=>saved?0:6*dice,"mindSliver"=>saved?0:5*dice,
            "symbol"=>saved?24:48,"befuddlement"=>saved?15:30,"whispers"=>saved?7:14,"synapticStatic"=>saved?17:34,"psychicScream"=>saved?36:72,_=>0
        };
    }

    void CastControl(string id,Pawn p,int rank,IntVec3? groundPoint=null){
        if(id=="modifyMemory"){Forget(p);return;}
        bool focus=ControlConcentration(id);
        if(focus)EndConcentration();
        if(id=="antipathy")attract=nextAttract;
        if(id=="eyebite"){sleepGaze=nextSleepGaze;gazeNext=PowerTick+360;}
        int dc=SpellDC(id),end=PowerTick+(id=="imprisonment"?2500:60*ControlSeconds(id));
        int radius=ControlRadius(id);
        if(Wizard>=14 && Enchants(id))end+=(end-PowerTick)/2;
        var map=Caster.Map;
        var center=groundPoint??p.Position;
        Pawn[] targets;
        if(ControlCone(id)){
            var footprint=ControlCells(id,center,map);
            map.GetComponent<SpellBursts>().Spread(id,Caster,center,footprint);
            var cells=new HashSet<IntVec3>(footprint);
            targets=map.mapPawns.AllPawnsSpawned.Where(x=>x!=Caster && cells.Contains(x.Position) && ControlTarget(id,x)).ToArray();
        }else if(radius==0)targets=SplitControl(id,p);
        else targets=(groundPoint.HasValue
            ? map.mapPawns.AllPawnsSpawned.Where(x=>x!=Caster && !x.Dead && !x.Downed && !x.Position.Fogged(map) && x.HostileTo(Caster) &&
                SpellGeometry.Contains(map,center,x.Position,radius))
            : PrayerEnemies(p,radius)).Where(x=>ControlTarget(id,x)).OrderByDescending(x=>x==p)
            .Take(id switch{"psychicScream"=>10,"massSuggestion"=>12,"eyebite" or "bane"=>3,"slow"=>6,_=>int.MaxValue}).ToArray();
        if(radius>0 && !ControlCone(id))
            map.GetComponent<SpellBursts>().ControlRipple(id,center,radius);
        if(groundPoint.HasValue && TrainingDummy.OnRange(Caster,map)){
            foreach(var cell in ControlCells(id,center,map)){
                if(cell.GetEdifice(map) is not TrainingDummy d || !d.Simulates(Caster))continue;
                bool saved=PracticeSave(d,id,dc);
                int damage=ControlDamage(id,saved);
                if(damage>0)PracticeHit(d,id,RadiantDamage,damage);
            }
        }
        var affected=focus?new List<Entranced>():null;
        bool attempted=false,resisted=true;
        var point=center.ToVector3Shifted();
        var castMap=map;
        foreach(var victim in targets){
            if(!ControlTarget(id,victim))continue;
            attempted=true;
            var target=victim.GetComp<OriginComp>();
            bool mind=CharmSpell(id) || FearSpell(id);
            bool saved=mind?!target.AffectMind(Caster,OrdersFear(id),end-PowerTick,dc+MartialSpellDC(victim)+PatronDC(victim),Pages[DivineIndex(id)].name):
                id is not ("maze" or "sequester" or "irresistibleDance") && SpellSaved(id,victim,false,dc);
            int damage=ControlDamage(id,saved);
            if(!saved)resisted=false;
            // Capture the visible contact before a fatal strike or phase change.
            // Ground and cone shapes already show their own extent at release.
            bool targeted=!groundPoint.HasValue && !ControlCone(id);
            if(targeted && (saved || id is not ("phantasmalForce" or "phantasmalKiller")))
                SpellBursts.MindAt(id,victim,radius==0?Caster:null,saved,damage>0,
                    id=="blindness" && sensePick==1 || id=="eyebite" && sleepGaze);
            if(damage>0)PrayerHit(victim,id,RadiantDamage,damage,allowDowned:ManualAllowsDowned(victim),customContact:targeted);
            if(saved || victim.Dead || !victim.Spawned || victim.Downed && id!="sequester" && !MindControlDowned(id))continue;
            if(!targeted && damage==0 && victim!=p)CombatFeedback.Play(BattleCue.Curse,victim.DrawPos,victim.Map,false);
            if((id=="enthrall" || id=="antipathy" && attract) && victim.MentalState is CombatMind drawn)drawn.drawNear=true;
            if(CharmSpell(id))target.charmWakeEnd=Domination(id)?0:end;
            switch(id){
                case "programmedIllusion":target.illusionGuardEnd=end;break;
                case "geas":target.geasEnd=end;target.geasReady=0;break;
                case "colorSpray":target.blindEnd=Math.Max(target.blindEnd,end);target.Invalidate();break;
                case "befuddlement":target.befuddleEnd=end;target.CancelCast();break;
                case "minorIllusion":case "mockery":target.mockeryEnd=end;break;
                case "mindSliver":target.sliverEnd=end;break;
                case "synapticStatic":target.staticEnd=end;break;
                case "command":case "suggestion":case "massSuggestion":Obey(victim,target,id,end);break;
                case "symbol":case "psychicScream":
                    target.CancelCast();
                    target.ApplyControl(Condition.Stunned,end-PowerTick,Caster);
                    break;
            }
            if(focus){
                if(id=="eyebite" && sleepGaze || id is "forcecage" or "sequester" or "imprisonment" or "sleep" or "laughter" or "holdMonster" or "banishment" or "maze" or "irresistibleDance" || Domination(id))target.CancelCast();
                affected.Add(new Entranced{pawn=victim,retry=PowerTick+(id is "irresistibleDance" or "maze"?180:target.RetryTicks),damageAtStart=target.controlWounds});
            }
        }
        // Cones have already played a single directional cue at release.
        if(!ControlCone(id))CombatFeedback.Play(ControlCue(id,attempted,resisted),point,castMap,particles:groundPoint.HasValue);
        if(!focus || affected.Count==0)return;
        if(id=="blindness")deafFocus=sensePick==1;
        controlId=id;
        controlDC=dc;
        controlEnd=end;
        controlPulse=PowerTick;
        entranced=affected;
        TickControlSpells();
    }
    bool OwnedMind(Pawn victim)=>victim?.MentalState is CombatMind mind &&
        mind.causedByPawn==Caster && mind.until==controlEnd && mind.Fear==OrdersFear(controlId);
    void ReleaseControlTarget(Pawn victim){
        if(controlId=="magicJar")ReleaseJarSign(victim);
        if(victim!=null && controlId is "sequester" or "imprisonment"){
            victim.Map?.GetComponent<StillTime>()?.Free(victim);
            if(victim.GetComp<OriginComp>() is OriginComp freed)freed.phaseEnd=0;
        }
        if((CharmSpell(controlId) || FearSpell(controlId) || controlId=="magicJar") && OwnedMind(victim) && !victim.Dead)
            victim.MentalState.RecoverFromState();
    }
    bool IsControlling(Pawn p)=>p!=null && entranced?.Any(e=>e?.pawn==p)==true;
    void DispelControlled(Pawn p){
        if(!IsControlling(p))return;
        ReleaseControlTarget(p);
        entranced.RemoveAll(e=>e?.pawn==p);
        if(entranced.Count==0)EndControlSpell();
    }
    void EndControlSpell(){
        if(focusedImage?.Spawned==true)focusedImage.Destroy();
        focusedImage=null;
        if(entranced!=null)foreach(var entry in entranced)ReleaseControlTarget(entry?.pawn);
        order=MindOrder.Hunt;orderTarget=null;
        entranced=null;
        controlId=null;
        controlEnd=controlPulse=controlDC=0;
    }
    void TickControlSpells(){
        if(chosenMemory!=null && spells?.cast!="modifyMemory" && !Approaching){
            chosenMemory=null;memoryDef=null;
        }
        if(!ControlFocused)return;
        if(focusedImage!=null){
            if(!LineageReady || !focusedImage.Spawned || focusedImage.Map!=Caster.Map || PowerTick>=controlEnd)EndControlSpell();
            return;
        }
        if(!LineageReady || entranced==null || PowerTick>=controlEnd){EndControlSpell();return;}
        string id=controlId;
        if(id=="eyebite")GazeAgain();
        if(entranced==null)return;
        bool pulse=PowerTick>=controlPulse;
        if(pulse)controlPulse=PowerTick+180;
        for(int i=entranced.Count-1;i>=0 && entranced!=null;i--){
            var entry=entranced[i];
            var victim=entry?.pawn;
            var target=victim?.GetComp<OriginComp>();
            if(target==null || victim.Dead || victim.Downed && id!="sequester" || !victim.Spawned || victim.Map!=Caster.Map ||
                (CharmSpell(id) || FearSpell(id) || id=="magicJar") && !OwnedMind(victim) ||
                (id is "sleep" or "laughter" || id=="eyebite" && sleepGaze) && target.controlWounds!=entry.damageAtStart ||
                (ControlRetry(id) || id=="magicJar") && PowerTick>=entry.retry && SpellSaved(id,victim,true,controlDC)){
                ReleaseControlTarget(victim);
                entranced.RemoveAt(i);
                continue;
            }
            if(PowerTick>=entry.retry)entry.retry=PowerTick+target.RetryTicks;
            int renewed=Math.Min(PowerTick+12,controlEnd);
            switch(id){
                case "mirageArcane":
                    target.blindEnd=Math.Max(target.blindEnd,renewed);
                    goto case "slow";
                case "hallucinatoryTerrain":case "slow":
                    if(target.slowEnd<=PowerTick)target.Invalidate();
                    target.slowEnd=Math.Max(target.slowEnd,renewed);break;
                case "blindness" when deafFocus:target.RenewDeafness(renewed);break;
                case "eyebite" when sleepGaze:break;
                case "silentImage":case "blindness":case "eyebite":
                    if(target.blindEnd<=PowerTick)target.Invalidate();
                    target.blindEnd=Math.Max(target.blindEnd,renewed);break;
                case "mislead":case "bestowCurse":target.curseEnd=Math.Max(target.curseEnd,renewed);break;
                case "bane":target.baneEnd=Math.Max(target.baneEnd,renewed);break;
                case "sequester":case "imprisonment":
                    victim.Map.GetComponent<StillTime>().Seal(victim,renewed);
                    goto case "forcecage";
                case "forcecage":case "banishment":case "maze":target.phaseEnd=Math.Max(target.phaseEnd,renewed);break;
                case "fleshStone":case "entangle":
                    if(target.rootEnd<=PowerTick+4)target.ApplyControl(Condition.Restrained,renewed-PowerTick,Caster);
                    break;
            }
            if(id=="eyebite" && sleepGaze || id is "forcecage" or "sequester" or "imprisonment" or "sleep" or "laughter" or "holdMonster" or "banishment" or "maze" or "irresistibleDance" || id=="fleshStone" && controlEnd-PowerTick<=1440){
                if(victim.stances.stunner.StunTicksLeft<=4)
                    victim.stances.stunner.StunFor(Math.Min(12,controlEnd-PowerTick),Caster,false,false);
                if(id=="holdMonster")target.MarkHold(controlEnd);
                continue;
            }
            if(!pulse)continue;
            if(id=="confusion"){
                var state=Rand.RangeInclusive(0,3);
                if(state!=0)target.ApplyControl(state==1?Condition.Stunned:state==2?Condition.Halted:Condition.Prone,120,Caster);
            }
            if(id is "phantasmalKiller" or "phantasmalForce"){
                if(id=="phantasmalForce")target.ApplyControl(Condition.Stunned,45,Caster);
                // The first pulse occurs in the release frame. Each actual
                // pulse draws one nightmare, even if the damage is lethal.
                SpellBursts.MindAt(id,victim);
                PrayerHit(victim,id,RadiantDamage,id=="phantasmalKiller"?18:8,customContact:true);
            }
        }
        if(entranced?.Count==0)EndControlSpell();
    }
}
