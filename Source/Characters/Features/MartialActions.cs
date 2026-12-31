using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using C = RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    static readonly string[] Techniques = { "quickToss", "parry", "precision", "lunge" };
    static readonly string[] TechniqueNames = { "Quick Toss", "Parry", "Precision Attack", "Lunging Attack" };
    List<string> extraTechniques;
    int favoriteTechnique=-1;
    int priestReady, guidedUntil, tossReady, lungeReady, preciseReady, parryUntil, preciseUntil;
    Verb preciseVolley;
    int pursueUntil, pursuitJob, approachJob, approachUntil, nextMartialCheck;
    bool autoApproach, autoPrecision, striking, lunging;
    Pawn approachTarget;
    IntVec3 approachGoal, approachEnemy;
    Thing approachWeapon;
    int guideRefresh;
    HashSet<OriginComp> guidedAllies, guidedBy;

    bool WarCleric => build?.Subclass(C.Cleric) == "War";
    bool BattleMaster => build?.Subclass(C.Fighter) == "Battle Master";
    int DieMax => Fighter >= 15 ? 6 : Fighter >= 7 ? 5 : 4;
    int DiePower => Fighter >= 18 ? 12 : Fighter >= 10 ? 10 : 8;
    int PriestMax => Math.Max(1,((Read()?.Scores[4] ?? 10)-10)/2);
    int SurgeMax => Fighter >= 17 ? 2 : 1;
    int DiceLeft => Charges("dice",DieMax);
    bool ArmedPrecision => preciseUntil > PowerTick;
    bool Guarding => parryUntil > PowerTick;
    bool ValidMartialUser => Ready && !Caster.stances.stunner.Stunned;
    bool Knows(int i)
    {
        if (!BattleMaster) return false;
        if (extraTechniques?.Contains(Techniques[i]) == true) return true;
        for (int level=1; level<=Build.Level; level++)
            if (Build.ClassAt(level)==C.Fighter && Build.Pick(level)==TechniqueNames[i]) return true;
        return false;
    }
    internal int ManeuversToLearn
    {
        get
        {
            if (!BattleMaster) return 0;
            int n = Fighter >= 7 ? 4 : 3;
            for(int i=0;i<Techniques.Length;i++) if(Knows(i)) n--;
            return Math.Max(0,n);
        }
    }

    public void ExposeMartial()
    {
        ExposeMartialFinish();
        Scribe_Values.Look(ref favoriteTechnique,"rrFavoriteTechnique",-1);
        Scribe_Collections.Look(ref extraTechniques,"rimDndTechniques",LookMode.Value);
        Scribe_Values.Look(ref priestReady,"rimDndPriestReady");
        Scribe_Values.Look(ref guidedUntil,"rimDndGuidedUntil");
        Scribe_Values.Look(ref tossReady,"rimDndTossReady");
        Scribe_Values.Look(ref lungeReady,"rimDndLungeReady");
        Scribe_Values.Look(ref preciseReady,"rimDndPreciseReady");
        Scribe_Values.Look(ref parryUntil,"rimDndParryUntil");
        Scribe_Values.Look(ref preciseUntil,"rimDndPreciseUntil");
        Scribe_References.Look(ref preciseVolley,"rimDndPreciseVolley");
        Scribe_Values.Look(ref autoPrecision,"rimDndAutoPrecision");
        Scribe_Values.Look(ref pursueUntil,"rimDndPursueUntil");
        Scribe_Values.Look(ref pursuitJob,"rimDndPursuitJob");
        Scribe_Values.Look(ref autoApproach,"rimDndAutoApproach");
        Scribe_Values.Look(ref approachJob,"rimDndApproachJob");
        Scribe_Values.Look(ref approachUntil,"rimDndApproachUntil");
        Scribe_Values.Look(ref approachGoal,"rimDndApproachGoal");
        Scribe_Values.Look(ref approachEnemy,"rimDndApproachEnemy");
        Scribe_References.Look(ref approachTarget,"rimDndApproachTarget");
        Scribe_References.Look(ref approachWeapon,"rimDndApproachWeapon");
    }

    // Guided Strike is an additive rating. Multiple sources never multiply or stack.
    public int MartialOffset(string stat)=>MartialOffset(stat,null);
    internal int MartialOffset(string stat,StatNotes notes)
    {
        if (stat != "ShootingAccuracyPawn" && stat != "MeleeHitChance") return 0;
        int rating = 0;
        if (guidedBy != null)
            foreach (var g in guidedBy)
                if (g.guidedUntil > PowerTick && g.Caster.Spawned && g.Caster.Map == Caster.Map && g.Caster.Faction==Caster.Faction && !Caster.IsPrisoner && g.Ready)
                { rating = 4; break; }
        int precision=0;
        if (stat=="ShootingAccuracyPawn" && preciseVolley?.Bursting==true)precision=volleyPower;
        else if (!lunging && ArmedPrecision && DefensiveDice > 0 && !CastingSpell &&
            (!autoPrecision || Auto("precision",1,DefensiveDice==1)))precision=PrecisionPower;
        notes?.Offset("Guided Strike",rating);
        notes?.Offset("Precision Attack",precision);
        notes?.Offset("Bless",BlessBonus);
        return rating+BlessBonus+precision;
    }

    internal void ClearMartialMap()
    {
        pursueUntil = guidedUntil = parryUntil = 0;
        preciseVolley=null;
        EndApproach(false);
        if (preciseUntil != 0) CancelPrecision();
        if (guidedAllies != null) RefreshGuide();
        if (guidedBy != null)
        {
            foreach (var owner in guidedBy) owner.guidedAllies?.Remove(this);
            guidedBy.Clear();
            Invalidate();
        }
    }

    void RefreshGuide()
    {
        bool live = guidedUntil > PowerTick && WarCleric && Ready;
        if (!live) guidedUntil = 0;
        if (guidedAllies != null)
            foreach (var ally in guidedAllies)
            {
                ally.guidedBy?.Remove(this);
                ally.Invalidate();
            }
        guidedAllies?.Clear();
        if (!live) return;
        guideRefresh = PowerTick+20;
        foreach (var pawn in MartialAllies())
        {
            if (pawn.IsPrisoner || !pawn.Position.InHorDistOf(Caster.Position,9) || pawn.HostileTo(Caster) ||
                (pawn != Caster && !GenSight.LineOfSight(Caster.Position,pawn.Position,Caster.Map,true))) continue;
            if (pawn.GetComp<OriginComp>() is not OriginComp ally) continue;
            (guidedAllies ??= new()).Add(ally);
            (ally.guidedBy ??= new()).Add(this);
            ally.Invalidate();
        }
    }

    void CancelPrecision()
    {
        preciseUntil = 0;
        autoPrecision = false;
        Invalidate();
    }
    // Vanilla dispatches this on the firing pawn after a successful release, including misses.
    // Consume once for a burst and keep the rating for subsequent shots of that same verb.
    public override void Notify_UsedVerb(Pawn pawn,Verb verb)
    {
        base.Notify_UsedVerb(pawn,verb);
        if(pawn==Caster && thiefHiddenUntil>PowerTick)thiefHiddenUntil=0;
        if(pawn==Caster && (verb.IsMeleeAttack || ExtendedCombat.FiresProjectile(verb) && verb.EquipmentSource!=null))
            AlertAvengers(pawn);
        if (pawn!=Caster || !ArmedPrecision || lunging || !Active || !Knows(2) ||
            !(verb.IsMeleeAttack || ExtendedCombat.FiresProjectile(verb) && verb.EquipmentSource!=null) ||
            autoPrecision && !Auto("precision",1,DefensiveDice==1)) return;
        int power=PrecisionPower;
        if (SpendManeuver())
        {
            preciseReady=PowerTick+360;
            if (!verb.IsMeleeAttack && verb.BurstShotCount>1){preciseVolley=verb;volleyPower=power;}
        }
        CancelPrecision();
    }
    public bool TryParry(ref DamageInfo hit)
    {
        if (reactionUntil > PowerTick || !Knows(1) || !ValidMartialUser || hit.Amount <= 0 ||
            hit.Def.isRanged || hit.Instigator is not Pawn source || source == Caster || !source.Spawned ||
            source.Map != Caster.Map || !source.Position.AdjacentTo8WayOrInside(Caster.Position) ||
            !hit.Def.ExternalViolenceFor(Caster) || hit.Weapon?.IsRangedWeapon == true ||
            hit.Def.armorCategory?.defName is not ("Sharp" or "Blunt")) return false;
        int left = DefensiveDice - (ArmedPrecision ? 1 : 0) - (approachJob != 0 ? 1 : 0);
        int threshold = ParryMinimum(hit.Amount);
        bool raider=HostileAdventurer && AdventurerFoe(source) && threshold<=2;
        if (left <= 0 || !Guarding && !raider && (threshold > 3 || !Auto("parry",threshold,left==1))) return false;
        int strength=ParryPower;
        if (!SpendManeuver()) return false;
        parryUntil=0;
        reactionUntil=PowerTick+360;
        float block=Math.Min(strength,hit.Amount);
        hit.SetAmount(hit.Amount-block);
        Respond(Motion.Bind,source,glancing:hit.Amount>0);
        MartialLabel(hit.Amount<=0?$"Parried {block:0.#}":$"Parry −{block:0.#} · {hit.Amount:0.#} left");
        return true;
    }

    // A normal melee verb rejects FullBodyBusy, even for noninterrupting casts. During the
    // synchronous attack only, mirror the existing recovery and let this single verb run.
    // Never cancel or advance the held stance, or undo a genuine interruption.
    sealed class BonusRecovery : Stance_Cooldown
    {
        public override bool StanceBusy => false;
        public BonusRecovery(Stance_Cooldown held)
        {
            ticksLeft=held.ticksLeft; startedTick=held.startedTick; verb=held.verb;
            focusTarg=held.focusTarg; stanceTracker=held.stanceTracker;
        }
    }
    bool BusyForStrike => striking || CastingSpell || Caster.pather.Moving ||
        Caster.stances.curStance is Stance_Busy and not Stance_Cooldown ||
        Caster.stances.curStance is Stance_Cooldown cd && cd.verb?.Bursting == true ||
        Caster.equipment?.PrimaryEq?.PrimaryVerb?.Bursting == true;

    bool MartialEnemy(Pawn p,int reach) => p != null && p != Caster && p.Spawned && Caster.Spawned &&
        p.Map==Caster.Map && !p.Dead && !p.Downed && p.HostileTo(Caster) && !p.Position.Fogged(Caster.Map) &&
        p.Position.InHorDistOf(Caster.Position,reach) && GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true);

    Verb LegalSwing(Pawn victim)
    {
        if (!MartialEnemy(victim,2) || !Caster.Position.AdjacentTo8WayOrInside(victim.Position)) return null;
        var v = Caster.meleeVerbs.TryGetMeleeVerb(victim);
        return v is Verb_MeleeAttack && v.Available() && v.WarmupTime <= 0 && !v.Bursting &&
            v.BurstShotCount == 1 && v.castCompleteCallback == null && v.CanHitTarget(victim) ? v : null;
    }

    Verb PriestAttack(Pawn victim)
    {
        var v=Caster.equipment?.PrimaryEq?.PrimaryVerb;
        if(v!=null && !v.IsMeleeAttack && MartialEnemy(victim,(int)Math.Ceiling(v.verbProps.range)) &&
            !v.Bursting && ExtendedCombat.Loaded(v) && v.Available() && v.CanHitTarget(victim))return v;
        return LegalSwing(victim);
    }
    bool ExtraSwing(string id,Pawn victim)
    {
        if (id=="surge" || Blocked(id) != null || (id=="warpriest"?PriestAttack(victim):LegalSwing(victim)) is not Verb v) return false;
        var tracker = Caster.stances;
        var held = tracker.curStance as Stance_Cooldown;
        var mirror = held == null ? null : new BonusRecovery(held);
        striking=true;
        lunging=id=="lunge";
        try
        {
            if (mirror != null) tracker.curStance=mirror;
            if (!v.TryStartCastOn(victim,nonInterruptingSelfCast:true)) return false;
            MarkCombat(victim);
            if(lunging)Respond(Motion.Thrust,victim);
            else Cue(id=="warpriest"?BattleCue.Grace:BattleCue.Strike);
            if (id=="warpriest") { SpendCharge("warpriest",PriestMax); priestReady=PowerTick+360; }
            else if(id=="battleMagic")battleMagicUntil=0;
            else { SpendCharge("dice",DieMax); lungeReady=PowerTick+360; }
            if (v.IsMeleeAttack && ArmedPrecision && !lunging)
            {
                SpendManeuver();
                preciseReady=PowerTick+360;
                CancelPrecision();
            }
            return true;
        }
        finally
        {
            if (mirror != null && tracker.curStance==mirror) tracker.curStance=held;
            striking=lunging=false;
        }
    }

    bool SafeCell(IntVec3 cell)=>SafeCell(cell,Danger.None);
    bool SafeCell(IntVec3 cell,Danger maxDanger)
    {
        var map=Caster.Map;
        return cell.InBounds(map) && cell.Standable(map) && cell.GetEdifice(map)==null &&
            !cell.IsForbidden(Caster) && !cell.Fogged(map) && cell.GetDangerFor(Caster,map)<=maxDanger &&
            !cell.ContainsStaticFire(map) && (cell==Caster.Position || cell.GetFirstPawn(map)==null) &&
            !cell.GetThingList(map).Exists(t=>t is Building_Trap);
    }

    bool Approach(Pawn p,int reach,out IntVec3 goal)
    {
        goal=Caster.Position;
        if (!MartialEnemy(p,reach)) return false;
        if (Caster.Position.AdjacentTo8WayOrInside(p.Position)) return LegalSwing(p)!=null;
        foreach (var cell in GenSight.PointsOnLineOfSight(Caster.Position,p.Position))
        {
            if (cell==p.Position || cell==Caster.Position) continue;
            if (!SafeCell(cell)) return false;
            if (cell.x!=goal.x && cell.z!=goal.z &&
                (!SafeCell(new IntVec3(cell.x,0,goal.z)) || !SafeCell(new IntVec3(goal.x,0,cell.z)))) return false;
            goal=cell;
        }
        return goal.AdjacentTo8WayOrInside(p.Position) && Caster.CanReach(goal,PathEndMode.OnCell,Danger.None);
    }

    bool BeginLunge(Pawn target,int reach,bool automatic)
    {
        if (Blocked("lunge")!=null || !Approach(target,reach,out var goal)) return false;
        if (goal==Caster.Position) return ExtraSwing("lunge",target);
        if (Caster.stances.FullBodyBusy || Caster.jobs.jobQueue.Count>0) return false;
        var job=JobMaker.MakeJob(JobDefOf.Goto,goal);
        job.expiryInterval=240;
        if (!Caster.jobs.TryTakeOrderedJob(job,requestQueueing:false) || Caster.CurJob!=job) return false;
        approachJob=job.loadID;
        approachGoal=goal;
        approachEnemy=target.Position;
        approachTarget=target;
        approachWeapon=Caster.equipment?.Primary;
        approachUntil=PowerTick+240;
        autoApproach=automatic;
        return true;
    }

    void EndApproach(bool stop)
    {
        bool ours=approachJob!=0 && Caster.CurJob?.loadID==approachJob && Caster.CurJob.def==JobDefOf.Goto;
        approachJob=0;
        approachTarget=null;
        approachWeapon=null;
        autoApproach=false;
        if(stop && ours && Caster.Spawned) Caster.jobs.EndCurrentJob(JobCondition.InterruptForced);
    }

    void ContinueLunge()
    {
        var target=approachTarget;
        bool arrived=Caster.Position==approachGoal;
        bool ours=Caster.CurJob?.loadID==approachJob;
        if (!ValidMartialUser || !Caster.Drafted || CastingSpell || PowerTick>=approachUntil ||
            !Knows(3) || DiceLeft==0 || Caster.jobs.jobQueue.Count>0 ||
            !MartialEnemy(target,4) || target.Position!=approachEnemy || Caster.equipment?.Primary!=approachWeapon ||
            autoApproach && !Auto("lunge",1,DiceLeft==1) || (!ours && (!arrived || Caster.CurJob?.playerForced==true)) ||
            !arrived && (!SafeCell(approachGoal) || (Caster.pather.Moving && !SafeCell(Caster.pather.nextCell))))
        { EndApproach(true); return; }
        if (!arrived || Caster.pather.Moving) return;
        EndApproach(false);
        ExtraSwing("lunge",target);
    }

    public void EnemyDefeated(Pawn victim)
    {
        FeatDefeat(victim);
        if (lunging || !Knows(3) || !Auto("lunge",1,DiceLeft==1) || CastingSpell ||
            Caster.CurJob?.def!=JobDefOf.AttackMelee || Caster.CurJob.targetA.Thing!=victim ||
            Caster.jobs.jobQueue.Count!=0 || !Caster.Position.AdjacentTo8WayOrInside(victim.Position)) return;
        pursueUntil=PowerTick+180;
        pursuitJob=Caster.CurJob.loadID;
    }

    internal void CancelAutoMartial(string id=null)
    {
        if (id==null || id=="lunge")
        {
            pursueUntil=0;
            if (autoApproach) EndApproach(true);
        }
        if ((id==null || id=="precision") && autoPrecision) CancelPrecision();
    }

    bool ClearToss(Pawn target)
    {
        if (!MartialEnemy(target,8)) return false;
        foreach(var c in GenSight.PointsOnLineOfSight(Caster.Position,target.Position))
            foreach(var t in c.GetThingList(Caster.Map))
                if (t is Pawn other && other!=Caster && other!=target) return false;
        return true;
    }
    bool Toss(Pawn target)
    {
        if (Blocked("quickToss")!=null || !ClearToss(target)) return false;
        var def=DefDatabase<ThingDef>.GetNamedSilentFail("Pilum_Thrown");
        if(ExtendedCombat.ThrowPilum(def,Caster,target)==null)return false;
        SpendCharge("dice",DieMax);
        tossReady=PowerTick+360;
        Cue(BattleCue.Dash);
        MarkCombat(target);
        return true;
    }

    int Balance(string id) => id switch
    {
        "battleMagic"=>battleMagicUntil>PowerTick?1:0,
        "surge" => Charges("surge",SurgeMax),
        "warpriest" => Charges("warpriest",PriestMax),
        "guidedStrike" => Charges("channel",ChannelMax),
        "precision" or "parry"=>DefensiveDice,
        _ => DiceLeft
    };
    int LockUntil(string id) => id switch
    {
        "battleMagic"=>0,
        "surge"=>surgeReady,"warpriest"=>priestReady,"guidedStrike"=>guidedUntil,
        "parry"=>reactionUntil,"precision"=>preciseReady,"lunge"=>lungeReady,_=>tossReady
    };
    bool Unlocked(string id) => id switch
    {
        "battleMagic"=>BardFeature("Valor",14),
        "surge"=>Fighter>=2,"warpriest" or "guidedStrike"=>WarCleric,
        _=>Array.IndexOf(Techniques,id) is int i && i>=0 && Knows(i)
    };
    string Blocked(string id)
    {
        if (!ValidMartialUser || !Unlocked(id)) return "Requires an able, conscious user.";
        if (id=="precision" && ArmedPrecision || id=="parry" && Guarding) return null;
        if (LockUntil(id)>PowerTick) return (id=="guidedStrike" ? "Aura active " : "Ready in ")+Remaining(LockUntil(id));
        if (Balance(id)<=0) return "No uses left.";
        if (id=="parry")
            return DefensiveDice <= (ArmedPrecision?1:0)+(approachJob!=0?1:0) ? "Last die committed." : null;
        // Action Surge is an instant self buff: it needs no target and does not
        // interrupt a spell, movement, recovery or burst already in progress.
        if(id=="surge") return null;
        if (CastingSpell) return "Casting a spell.";
        if (id=="guidedStrike") return null;
        if (Caster.WorkTagIsDisabled(WorkTags.Violent)) return "Incapable of violence.";
        if (!Caster.Drafted && !(HostileAdventurer && id is ("quickToss" or "precision" or "warpriest"))) return "Draft to attack.";
        if (approachJob!=0) return "Approaching for Lunging Attack.";
        if (BusyForStrike) return "Wait for movement, warmup or burst to finish.";
        if (id is "precision" or "quickToss" or "lunge" && Guarding && DiceLeft <= 1) return "Cancel Parry first.";
        if (ArmedPrecision && id is "quickToss" or "lunge") return "Cancel Precision Attack first.";
        return null;
    }
    bool Immediate(string id,bool automatic=false)
    {
        if (Blocked(id)!=null) return false;
        switch (id)
        {
            case "surge":
                if(!StartTimedCharge("surge",SurgeMax,360,ref surgeUntil))return false;
                surgeReady=surgeUntil;
                ArmArcaneCharge();
                BannerRally(true);
                SpellBursts.AccentAt(Signature.Surge,Caster);
                MartialLabel("Action Surge");
                Invalidate();
                break;
            case "guidedStrike":
                if(!StartTimedCharge("channel",ChannelMax,600,ref guidedUntil))return false;
                Cue(BattleCue.Grace);
                RefreshGuide();
                break;
            case "parry":
                parryUntil=Guarding ? 0 : PowerTick+180;
                if(Guarding)Cue(BattleCue.Guard);
                break;
            case "precision":
                if (ArmedPrecision) { if(!automatic) CancelPrecision(); return false; }
                preciseUntil=PowerTick+600;

                autoPrecision=automatic;
                Cue(BattleCue.Guard);
                Invalidate();
                break;
            default: return false;
        }
        return true;
    }

    void SelectMartial(string id)
    {
        if (Blocked(id)!=null) return;
        if (id is "surge" or "guidedStrike" or "parry" or "precision") { Immediate(id); return; }
        bool Valid(Pawn p) => id switch
        {
            "lunge"=>Approach(p,3,out _),"quickToss"=>ClearToss(p),"warpriest"=>PriestAttack(p)!=null,_=>LegalSwing(p)!=null
        };
        Find.Targeter.BeginTargeting(new TargetingParameters {
            canTargetPawns=true,canTargetBuildings=false,validator=t=>Valid(t.Thing as Pawn)
        },t=>{
            if(t.Thing is not Pawn victim) return;
            if(id=="lunge") BeginLunge(victim,3,false);
            else if(id=="quickToss") Toss(victim);
            else ExtraSwing(id,victim);
        }, t=>{
            if (!Caster.Spawned || Find.CurrentMap!=Caster.Map) return;
            GenDraw.DrawRadiusRing(Caster.Position,id=="lunge"?3f:id=="quickToss"?8f:id=="warpriest"?Math.Max(1.45f,Caster.equipment?.PrimaryEq?.PrimaryVerb?.verbProps.range??0):1.45f);
            if (t.Thing is Pawn victim && victim.Spawned && victim.Map==Caster.Map) {
                GenDraw.DrawLineBetween(Caster.DrawPos,victim.DrawPos);
                if (id=="lunge" && Approach(victim,3,out var goal)) GenDraw.DrawTargetHighlight(goal);
            }
        },null,Caster);
    }

    CombatAction Maneuver(string id,string name,string text,string policy,int icon)
    {
        int max=id switch { "surge"=>SurgeMax,"warpriest"=>PriestMax,"guidedStrike"=>ChannelMax,_=>DieMax };
        string pool=id switch { "guidedStrike"=>"channel", "surge" or "warpriest"=>id, _=>"dice" };
        string cost=id switch { "guidedStrike"=>"Channel Divinity", "surge" or "warpriest"=>"use", _=>"Superiority Die" };
        bool cancel=id=="parry" && Guarding || id=="precision" && ArmedPrecision;
        return new CombatAction {
            Id=id, Name=name, Description=text+" Cost: 1 "+cost+".\n"+ChargeForecast(pool),
            Count=(id is ("parry" or "precision") && RelentlessReady?DisplayText.Get("Relentless · d6"):
                id is "surge" or "guidedStrike"?ChargeCount(pool,max):$"{Balance(id)}/{max}") + (cancel ? " · "+Remaining(id=="parry"?parryUntil:preciseUntil) : ""),
            Kind=id=="parry"?TrayKind.Reactions:TrayKind.Martial, Icon=icon, Policy=policy,
            Use=()=>{if(!(id=="parry" && Guarding || id=="precision" && ArmedPrecision))SelectMartial(id);},
            Disabled=cancel?"Armed.":Blocked(id), CanReserve=true
        };
    }

    internal IEnumerable<CombatAction> MartialActions()
    {
        const string attackPolicy="Engaged target only. Cautious below half health, Balanced in recovery, Eager whenever legal.";
        if(Fighter>=2) yield return Maneuver("surge","Action Surge",
            "For 6 seconds, move and work twice as fast. Halve melee recovery. Aim and ranged recovery take up to 50% less time depending on weapon type. Does not interrupt an action already in progress.\nCooldown   ·   6 seconds","Engaged hostile in combat. Use whenever available.",FeatureArt.Surge);
        if(WarCleric)
        {
            yield return Maneuver("warpriest","War Priest","Make a bonus attack with your equipped weapon or strike in melee. Ranged weapons use their normal aiming and burst rules.\nCooldown   ·   6 seconds",attackPolicy,FeatureArt.Attack);
            yield return Maneuver("guidedStrike","Guided Strike","10s moving aura. You and free colonists in sight within 9 cells gain +4 melee and shooting ratings. Does not stack.",
                "In combat with at least 3 / 2 / 1 colonists in sight and range, including self.",FeatureArt.Slot);
        }
        if(!BattleMaster) yield break;
        for(int order=-1;order<Techniques.Length;order++)
        {
            int i=order<0?favoriteTechnique:order;
            if(i<0 || i>=Techniques.Length || order>=0 && i==favoriteTechnique)continue;
            int index=i;
            string id=Techniques[i],name=TechniqueNames[i];
            if (!Knows(i))
            {
                if (ManeuversToLearn>0) yield return new CombatAction {
                    Id="learn."+id,Name="Learn "+name,Description=ClassCatalog.Choice(name).Description+" Permanent selection.",
                    Count=$"{ManeuversToLearn} picks",CanAuto=false,Icon=FeatureArt.Training,Kind=TrayKind.Martial,
                    Use=()=>{if(CanAdvance && ManeuversToLearn>0 && !Knows(index)) (extraTechniques??=new()).Add(id);}
                };
                continue;
            }
            yield return id switch
            {
                "quickToss"=>Maneuver(id,name,"Throw a pilum up to 8 cells. Technique supplies the projectile. No inventory ammo consumed. Clear lane required. Moving allies risk interception. 6s cooldown.",
                    "Engaged foe in clear lane within 4 / 6 / 8 cells.",FeatureArt.Ray),
                "parry"=>Maneuver(id,name,$"You guard for 3 seconds and block up to {ParryPower} melee damage. You spend a die only if struck.\nReaction cooldown   ·   6 seconds",
                    "Block melee hits of at least 20 / 12 / 5 damage after wards.",FeatureArt.Attack),
                "precision"=>Maneuver(id,name,$"Arm or cancel +{PrecisionPower} accuracy rating for the next weapon attack in 10s. Spend on release, even on a miss. 6s cooldown.",attackPolicy,FeatureArt.Style),
                _=>Maneuver(id,name,"Approach a foe within 3 cells and swing. Spend at the strike. No automatic chains. 6s cooldown.",
                    "After a melee defeat pursue an engaged enemy within 2 / 3 / 4 cells.",FeatureArt.Haste)
            };
        }
        yield return new CombatAction{
            Id="pinManeuver",Name="Favorite Maneuver",Icon=FeatureArt.Training,Kind=TrayKind.Martial,CanAuto=false,
            Count=favoriteTechnique>=0 && favoriteTechnique<Techniques.Length?TechniqueNames[favoriteTechnique]:"None",
            Description="Place a learned maneuver first among your Battle Master techniques.",
            Use=()=>{
                var options=new List<FloatMenuOption>();
                for(int i=0;i<Techniques.Length;i++){
                    int index=i;
                    if(Knows(index))options.Add(new FloatMenuOption(DisplayText.Get(TechniqueNames[index]),()=>favoriteTechnique=index));
                }
                options.Add(new FloatMenuOption(DisplayText.Get("Clear favorite"),()=>favoriteTechnique=-1));
                Find.WindowStack.Add(ChoiceMenu.Create(options));
            }
        };
    }

    bool FightingUs(Pawn p) => p.LastAttackTargetTick>0 && PowerTick-p.LastAttackTargetTick<=600 &&
        p.LastAttackedTarget.Thing is Pawn ally && ally.Faction==Caster.Faction ||
        p.CurJob?.targetA.Thing is Pawn current && current.Faction==Caster.Faction &&
        p.CurJob.def==JobDefOf.AttackMelee;

    void Pursue()
    {
        if(pursueUntil<=PowerTick || !Auto("lunge",1,DiceLeft==1) || Caster.jobs.jobQueue.Count>0 ||
            Caster.CurJob?.loadID!=pursuitJob && (Caster.CurJob?.playerForced==true || Caster.pather.Moving) ||
            CastingSpell) { pursueUntil=0;return; }
        if (BusyForStrike || Caster.stances.FullBodyBusy) return;
        if (Caster.CurJob?.loadID!=pursuitJob && Caster.CurJob!=null &&
            Caster.CurJob.def!=JobDefOf.Wait_Combat && Caster.CurJob.def!=JobDefOf.Wait) { pursueUntil=0; return; }
        pursueUntil=0;
        int radius=(int)Mode("lunge")+1;
        Pawn best=null;
        float nearest=float.MaxValue;
        foreach(var thing in GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,radius,false))
        {
            if(thing is not Pawn p || !FightingUs(p) || !Approach(p,radius,out _)) continue;
            float dist=p.Position.DistanceToSquared(Caster.Position);
            if(dist<nearest || dist==nearest && p.thingIDNumber<best.thingIDNumber) {best=p;nearest=dist;}
        }
        if(best!=null) BeginLunge(best,radius,true);
    }

    public void TickMartial(int delta)
    {
        if (guidedUntil!=0 && (PowerTick>=guideRefresh || PowerTick>=guidedUntil || !Ready)) RefreshGuide();
        if (preciseVolley!=null && !preciseVolley.Bursting) { preciseVolley=null; Invalidate(); }
        if (preciseUntil!=0 && (!ArmedPrecision || !ValidMartialUser || DefensiveDice==0 ||
            autoPrecision && !Auto("precision",1,DefensiveDice==1))) CancelPrecision();
        if (parryUntil!=0 && (!Guarding || !ValidMartialUser)) parryUntil=0;
        if (approachJob!=0) { ContinueLunge(); return; }
        if (pursueUntil!=0) { Pursue(); return; }
        if (PowerTick<nextMartialCheck || !Delegated && policies?.Count is not >0 || AutoPaused || !Caster.Drafted ||
            CastingSpell || !ValidMartialUser || BusyForStrike || Caster.jobs.jobQueue.Count>0) return;
        nextMartialCheck=PowerTick+15;
        Pawn foe=Caster.CurJob?.targetA.Thing as Pawn;
        int reach=WarCleric?Math.Max(24,(int)Math.Ceiling(Caster.equipment?.PrimaryEq?.PrimaryVerb?.verbProps.range??0)):24;
        if (!MartialEnemy(foe,reach)) foe=Caster.LastAttackedTarget.Thing as Pawn;
        if (!MartialEnemy(foe,reach) || !(FightingUs(foe) || Caster.LastAttackTargetTick>0 &&
            PowerTick-Caster.LastAttackTargetTick<600 && Caster.LastAttackedTarget.Thing==foe)) return;
        if (WarCleric && Auto("guidedStrike",1,Balance("guidedStrike")==1) && Blocked("guidedStrike")==null)
        {
            int allies=0;
            foreach (var p in Caster.Map.mapPawns.FreeColonistsSpawned)
                if (!p.Downed && p.Position.InHorDistOf(Caster.Position,9) &&
                    (p==Caster || GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map,true))) allies++;
            if (allies>=4-(int)Mode("guidedStrike") && Immediate("guidedStrike",true)) return;
        }
        int minimum=Caster.health.summaryHealth.SummaryHealthPercent<.5f ? 1 :
            Caster.stances.curStance is Stance_Cooldown ? 2 : 3;
        if(Knows(2) && Auto("precision",minimum,DefensiveDice==1) && !ArmedPrecision && Immediate("precision",true)) return;
        if(Fighter>=2 && Auto("surge",1,Balance("surge")==1) && Immediate("surge",true)) return;
        if(WarCleric && Auto("warpriest",minimum,Balance("warpriest")==1) && ExtraSwing("warpriest",foe)) return;
        if(Knows(0) && Auto("quickToss",1,DiceLeft==1) &&
            Caster.Position.InHorDistOf(foe.Position,2+2*(int)Mode("quickToss"))) Toss(foe);
    }
}
