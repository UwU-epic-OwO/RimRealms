using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

// A normal busy stance prevents weapon attacks during warmup. Replacing this stance cancels the cast.
public sealed class SpellWarmup : Stance_Busy
{
    public SpellWarmup() {}
    // The ledger releases on the first pawn update at or after the deadline.
    // Leave room for batched updates so the native stance cannot expire first.
    public SpellWarmup(int ticks, Pawn focus) : base(ticks+30)
    {
        neverAimWeapon = true;
        focusTarg = focus;
    }
}

public sealed partial class OriginComp
{
    internal bool CastingSpell => spells?.cast != null;
    // The giver owns concentration. A recipient keeps the matching deadline so
    // a later Haste cast on somebody else cannot revive an interrupted grant.
    bool Hasted => spells!=null && spells.grantedHasteUntil>PowerTick && Active && !LostTraining && !Raging &&
        (spells.hasteSource==null || spells.hasteSource==Caster ? spells.hasteUntil==spells.grantedHasteUntil :
         spells.hasteSource.GetComp<OriginComp>() is OriginComp source && source.Active && !source.LostTraining &&
         source.Ready && source.spells?.hasteUntil==spells.grantedHasteUntil);
    const int HasteTicks=1200;
    bool HasteConcentrationActive=>spells?.hasteUntil>PowerTick;
    bool Shielded => spells?.shield > 0 && spells.shieldUntil > PowerTick;
    internal bool SculptsFire=>Active && Wizard>=6 && Evoker;
    bool Evoker => Wizard >= 3 && Build.Subclass(PathClass.Wizard) == "Evocation";
    bool SpellReady => LineageReady && !FormBlocksCasting && !Raging && Caster.stances?.stunner?.Stunned != true;
    int nextSpellCheck;
    bool HasIntCasting => Wizard>0 || ArcaneFighter>0 || ArcaneRogue>0;
    bool HasChaBolt => Sorcerer>0 || build?.Rank(PathClass.Bard)>=10;
    bool UseCharisma => HasChaBolt && (!HasIntCasting || spells?.charisma==true);
    int SpellDamage(bool ray)
    {
        if(echoLevel>0)return ray?echoRay:echoBolt;
        if (ray) return RayDamage + EvocationBonus;
        int score = Read()?.Scores[UseCharisma ? 5 : 3] ?? 10;
        if(LineageSpell("bolt") || Initiated("bolt"))score=10+2*SpellCastingMod("bolt");
        int dice = Build.Level switch { >=17=>4, >=11=>3, >=5=>2, _=>1 };
        return Math.Max(1,16 + (int)Math.Floor((score-10)/2d) + 8*(dice-1)) + EvocationBonus + CraftBonus("bolt");
    }

    internal void EndConcentration()
    {
        EndZoneFocus();
        EndStrikeFocus();
        EndControlSpell();
        EndBoonFocus();
        EndFormFocus();
        EndMark();
        held=twinHeld=null;
        ClearFocusField();
        if (spells == null || spells.hasteUntil == 0) return;
        spells.hasteUntil = 0;
        if(spells.hasteSource==Caster || spells.hasteSource==null)spells.grantedHasteUntil=0;
        Invalidate();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode)
    {
        ForgetDouble(map);
        if(lockedDoor!=null)map.GetComponent<DoorSeals>().Forget(this);
        ClearHalo();
        // A short airborne transfer stays on this map. It is not a departure.
        if(launchingLeap){base.PostDeSpawn(map,mode);return;}
        OrderSpells(null);
        ClearConditions();
        ClearForms();
        greaseField=null;
        ClearMartialMap();
        CancelCast();
        EndConcentration();
        base.PostDeSpawn(map,mode);
    }

    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo,totalDamageDealt);
        if(totalDamageDealt>0)WakeFromControl();
        if(totalDamageDealt>0 && opportunitySource!=null && dinfo.Instigator==opportunitySource &&
           !dinfo.Def.isRanged && !dinfo.Def.isExplosive){
            ApplyControl(Condition.Halted,120,opportunitySource);
            if(Controlled(Condition.Halted))SpellBursts.AccentAt(Signature.Stop,Caster);
        }
        if(totalDamageDealt>0 && dinfo.Instigator is Pawn attacker && attacker!=Caster &&
           dinfo.Def.armorCategory?.defName is "Sharp" or "Blunt" && dinfo.Weapon!=null && !dinfo.Def.isExplosive && !TypedResistance.IsSpellImpact(Caster,dinfo))
        {
            RelicContact(attacker,Caster,dinfo);
            attacker.GetComp<OriginComp>()?.GiantStrike(Caster);
            attacker.GetComp<OriginComp>()?.WeaponMagic(Caster,!dinfo.Def.isRanged &&
                !dinfo.Weapon.IsRangedWeapon && attacker.Position.AdjacentTo8WayOrInside(Caster.Position));
        }
        if(totalDamageDealt>0 && dinfo.Instigator is SummonedPawn spirit)spirit.SpiritHit(Caster,dinfo);
        if(totalDamageDealt>0)InstinctImpact(dinfo);
        CheckMarkDamage(totalDamageDealt);
        CheckConcentration(totalDamageDealt);
        RecordRebuke(dinfo,totalDamageDealt);
    }
    int FocusDifficulty(float damage){
        int difficulty=Math.Clamp((int)(damage/2),10,30);
        if(StarDragon)difficulty-=GroveRank>=10?10:5;
        if(build?.Selected("Eldritch Mind")==true)difficulty-=3;
        return Math.Max(1,difficulty);
    }
    internal void CheckConcentration(float totalDamageDealt)
    {
        if ((!ZoneFocused && !StrikeFocused && !ControlFocused && !BoonFocused && !HasteConcentrationActive && focusField==null && held==null && formFocus==null) || totalDamageDealt <= 0) return;
        string name=FocusName;
        if(School("Conjurer",10) && LineageReady){
            string id=ZoneFocused?zoneId:StrikeFocused?strikeId:ControlFocused?controlId:BoonFocused?boonFocus:focusField?.id;
            if(id!=null && SpellLists.Index(id) is int i && i>=0 && Pages[i].school=="Conjuration")return;
        }
        int dc=FocusDifficulty(totalDamageDealt);
        if (!(formFocus!=null?CanFocusOnBody:LineageReady) || !RollSave(Caster.thingIDNumber,Caster.LabelShort,Ability.CON,dc,"Concentration · "+name)){
            FocusBroken(name);
            EndConcentration();
        }
    }

    static bool DirectImpact(DamageInfo hit) => hit.Amount > 0 && hit.Def.harmsHealth &&
        (hit.Def.isRanged || hit.Def.isExplosive || hit.Instigator is Pawn && hit.Def.armorCategory != null);

    string ShieldProblem()
    {
        if(InAntimagic)return "Inside an antimagic field";
        if(ComponentProblem("shield") is string problem)return problem;
        if (!SpellReady || !AvailablePage(2)) return "Requires a caster with Shield outside Rage";
        if (!Prepared("shield")) return "Shield is not prepared";
        if (Shielded) return $"Blocking {spells.shield:0.#} for {Remaining(spells.shieldUntil)}";
        if (reactionUntil > PowerTick) return "Reactions in " + Remaining(reactionUntil);
        if (spells?.shieldReady > PowerTick) return "Shield in " + Remaining(spells.shieldReady);
        return CastSlots("shield",1) == 0 ? "Requires a rank 1 slot" : null;
    }
    bool RaiseShield(float incoming=0)
    {
        if (ShieldProblem() != null) return false;
        StartSpellCooldown("shield",PayCast("shield",1));
        Ledger.shield = ShieldCapacity;
        spells.shieldUntil = reactionUntil = PowerTick+360;
        // An auto reaction which immediately shatters has no sustained
        // protection to announce. Its actual break owns the sound and label.
        if(incoming<ShieldCapacity && ShowMotion){
            RaiseProtection(GuardLayer.Shield);
            CombatFeedback.Play(BattleCue.Raise,Caster.DrawPos,Caster.Map,particles:false);
            lastWardSound=PowerTick;
            MartialLabel($"Shield +{ShieldCapacity}",priority:true);
        }
        return true;
    }
    static int ShieldMinimum(float damage) => damage >= 24 ? 1 : damage >= 16 ? 2 : damage >= 12 ? 3 : 4;

    // Existing wards were checked by Absorb. A new barrier must include this very impact.
    internal void ShieldHit(ref DamageInfo hit,ref bool absorbed,bool allowAuto)
    {
        if (!allowAuto || absorbed || !DirectImpact(hit))return;
        if(HostileAdventurer){
            if(!RaidShieldTrigger(hit))return;
        }else if(hit.Amount<12 || Mode("shield")==AutoMode.Off ||
            !Auto("shield",ShieldMinimum(hit.Amount),LastCastUse("shield",1)))return;
        if(!RaiseShield(hit.Amount))return;
        BlockImpact(ref hit,ref absorbed,ref spells.shield,"Shield");
    }

    static int BaseWarmup(string id) => id switch {
        "clone"=>600,"magicJar"=>180,"rebuke"=>10,"reincarnate"=>300,"createUndead"=>180,"magicalSilence"=>5, "weather"=>360,"growth" or "stoneShape"=>180, "pwk" or "pws" or "pwh"=>30, "truePoly" or "shapechange"=>120, "circle"=>360, "hand"=>30, "earth" or "gate" or "teleport"=>120, "misty"=>15, "door" or "tentacles" or "cloudkill"=>90, "animate"=>180, "chill"=>30, "blight"=>90, "revivify"=>90, "raise"=>240, "resurrect"=>360, "trueReturn"=>480,
        "lifePrayer" or "food"=>180, "sun" or "strike"=>120, "fireball" or "iceStorm" or "lightningBolt"=>90, "thunderwave"=>30,
        "word" or "massWord"=>15, "cure" or "regenerate"=>90,
        "bolt" or "spare" or "sacred"=>30, "armor"=>45, _=>60
    };
    string CastName=>Array.Find(Pages,page=>page.id==spells.cast).name??spells.cast;
    static string CastId(string id,int rank) => id!="ray" || rank<=2?id:rank switch{
        3=>"ray3",4=>"ray4",5=>"ray5",6=>"ray6",7=>"ray7",8=>"ray8",9=>"ray9",_=>"ray"+rank
    };
    int Cooldown(string id) => spells==null ? 0 : id switch
    {
        "bolt"=>spells.boltReady, "ray"=>spells.rayReady,
        "armor"=>spells.armorReady, _=>spells.hasteReady
    };

    string CastProblem(string id,int rank,bool releasing=false,bool automatic=false)
    {
        if((automatic || releasing && (spells?.automatic==true || spells?.adventurerCast==true)) &&
            !FocusFree && Concentration(id))return "RR_KeepFocus".Translate();
        if(InAntimagic)return "Inside an antimagic field";
        if(HostileAdventurer && (rank>EnemyTuning.SpellCap || !EnemySpellAllowed(id)))return "RR_HostileRankBlocked".Translate();
        if(id=="pwk" && !(HostileAdventurer && EnemySpellAllowed(id)) && (automatic || Caster.Faction!=Faction.OfPlayer))return "Manual player casting only";
        if (ComponentProblem(id) is string problem)return problem;
        if (!SpellReady) return Raging ? "Cannot cast while raging" : "Caster unavailable";
        if(DivineIndex(id)>=0)return DivineProblem(id,rank,releasing,automatic);
        if (!AvailablePage(SpellLists.Index(id))) return "Class rank too low";
        if (!Prepared(id)) return "Spell is not prepared";
        if (!releasing && CastingSpell) return "Casting " + CastName + " · " + Remaining(spells.release);
        if (!releasing && Caster.stances.FullBodyBusy &&
            !((automatic || CanWeave(id)) && id is ("bolt" or "ray") && WeaponRecovery)) return "Busy with another action";
        if (Cooldown(id) > PowerTick) return "Ready in " + Remaining(Cooldown(id));
        if (rank>0 && (rank>9 || GiftCast(id,rank,false)==null && !PactAvailable(id,rank) && Capacity(rank) <= SharedUnavailable(rank))) return $"Requires a rank {rank} slot";
        if (id is "bolt" or "ray" && Caster.WorkTagIsDisabled(WorkTags.Violent)) return "Incapable of violence";
        if (id=="haste" && spells?.hasteUntil>PowerTick) return "Concentrating · " + Remaining(spells.hasteUntil);
        return null;
    }

    bool ValidSpellObject(Thing target)=>ValidAttackObject("bolt",target);
    bool ValidSpellTarget(Pawn target) => target != null && target != Caster && target.Spawned &&
        Caster.Spawned && target.Map == Caster.Map && !target.Dead && CanPerceive(target) && target.Position != Caster.Position &&
        !target.Position.Fogged(Caster.Map) && Caster.Position.InHorDistOf(target.Position,ManualRange("bolt")) &&
        GenSight.LineOfSight(Caster.Position,target.Position,Caster.Map,true);

    void AimSpell(string id,int rank)
    {
        if (CastProblem(id,rank)!=null) return;
        if(ProjectileAttack(id) || StrikeGroundCast(id)){AimAttackSpell(id,rank);return;}
        // Projectile and ground choices have already branched above. Reuse the
        // pawn picker and its walk-into-range hint for buffs and choice spells.
        TargetSpell(id,PrayerTargets(id),t=>OrderCast(id,rank,t.Thing));
    }
    internal bool TryCast(bool ray,Pawn target) => BeginSpell(ray?"ray":"bolt",ray?2:0,target);
    void ApplyMageArmor(){
        armorUntil=PowerTick+15000;
        Invalidate();
    }
    internal bool TryArmor() => BeginSpell("armor",1);

    bool HasteTarget(Pawn p)=>VisiblePawn(p) && (p==Caster || Friendly(p) && p.RaceProps.Humanlike) &&
        p.GetComp<OriginComp>() is OriginComp target && target.Active && !target.LostTraining && !target.Hasted;
    bool ArmorTarget(Pawn p)=>VisiblePawn(p) && RimDndMod.Included(p) && (p==Caster || Friendly(p) && p.RaceProps.Humanlike) &&
        p.GetComp<OriginComp>() is OriginComp target && !target.PlateProtection;
    bool ValidBuffRecipient(string id,Pawn target,bool automatic)=>
        (id=="haste"?(!automatic || AutoHasteRecipient(target)) && HasteTarget(target):ArmorTarget(target)) &&
        InCastPosition(id,target);
    bool BeginSpell(string id,int rank,Pawn target=null,bool automatic=false,int remedy=-1,string form=null,bool adventurer=false,Thing objectTarget=null,IntVec3? aimCell=null)
    {
        if(id is "haste" or "armor"){
            // Only an initial self-cast can omit a recipient. A lost reference
            // during warmup or load must cancel the cast, never redirect it.
            target??=Caster;
            if(!ValidBuffRecipient(id,target,automatic))return false;
        }
        bool groundAttack=aimCell.HasValue && target==null && (!automatic || RaidField(id)) &&
            (!adventurer || id=="meteorSwarm" || RaidField(id) || objectTarget is Building_Turret && StrikeProjectile(id));
        if(ProjectileAttack(id) && !automatic && !adventurer){
            if(objectTarget!=null){if(!ValidAttackObject(id,objectTarget))return false;}
            else if(target!=null){if(!ValidSpellTarget(target))return false;}
            else if(!groundAttack || !ValidAttackCell(id,aimCell.Value))return false;
        }
        if (CastProblem(id,rank,automatic:automatic || adventurer)!=null) return false;
        var dummy=objectTarget as TrainingDummy;
        bool practice=dummy!=null && PracticeSpell(id);
        if(practice && (target!=null || automatic || adventurer || !PracticeTarget(id,dummy) ||
            !InCastPosition(id,dummy)))return false;
        bool aimedStrike=groundAttack && StrikeGroundCast(id) && StrikePointValid(id,aimCell.Value);
        bool aimedControl=groundAttack && ControlGroundCast(id) && ControlPointValid(id,aimCell.Value);
        if(DivineIndex(id)>=0 && !aimedStrike && !aimedControl && !practice){
            // Keep manual downed eligibility through the start of warmup as well as selection and release.
            if(!automatic && !adventurer && target?.Downed==true){
                if(!ManualTarget(id,target) || !InCastPosition(id,target))return false;
            }else if(!DivineTarget(id,target,automatic))return false;
        }
        if(FormSpell(id) && !ValidForm(id,target,form))return false;
        if(id is "restore" or "greater"){
            var options=Remedies(id,target);
            if(remedy==-1)remedy=options[0].loadID;
            else if(!Array.Exists(options,h=>h.loadID==remedy))return false;
        }
        var s = Ledger;
        s.chosenForm=form;
        s.remedy=remedy;
        s.target=target;
        s.objectTarget=objectTarget;
        s.aimedAtObject=objectTarget!=null;
        s.destination=aimCell??IntVec3.Invalid;
        s.hostile=target!=null && target.HostileTo(Caster);
        bool quick=target!=null && CanWeave(id);
        bool weave=(target!=null || aimedControl) && (automatic || adventurer || TouchCast(id) || id is "magicalSilence" or "rebuke" || quick) && WeaponRecovery;
        LocalTargetInfo focus=groundAttack?aimCell.Value:objectTarget??target??Caster;
        StartWarmup(id,rank,focus,id is "bolt" or "ray"?BattleCue.Kindle:BattleCue.Focus,target,automatic,adventurer,weave,quick);
        return true;
    }

    internal void CancelAutoSpell(string id=null)
    {
        if (CastingSpell && spells.automatic && (id==null || id==CastId(spells.cast,spells.rank))) CancelCast();
    }
    internal void CancelCast(bool released=false)
    {
        if (!CastingSpell) return;
        if(!released && spells.cast=="messenger")deliveryTarget=null;
        if(!released && spells.cast=="wish")wishPatient=null;
        if(!released && Caster.Spawned)Cue(BattleCue.Release);
        spells.meta=spells.metaPrice=0;
        spells.twin=null;
        spells.cast = null;
        spells.target = null;
        spells.objectTarget = null;
        spells.aimedAtObject=false;
        spells.body = null;
        spells.handItem=null;
        spells.worldTile=RimWorld.Planet.PlanetTile.Invalid;
        spells.party=null;
        spells.destination=spells.passengerLanding=IntVec3.Invalid;
        spells.chosenForm=null;
        spells.remedy=-1;
        spells.rank = spells.release = 0;
        spells.adventurerCast = spells.automatic = spells.hostile = spells.weaving = false;
        if (Caster.stances?.curStance is SpellWarmup) Caster.stances.SetStance(new Stance_Mobile());
    }

    bool ResolveSpell(){
        targetHints=null;
        var id=spells.cast;
        // A suppressed cue on a concealed target must stay suppressed. Snapshot
        // visibility before release, as a lethal hit can despawn the recipient.
        var fallback=ReleasePoint();
        int rank=spells.rank, sound=CombatFeedback.SoundSequence;
        if(!ResolveSpellEffect())return false;
        // A school sign confirms release only. A bespoke impact or save owns its cue.
        if(sound==CombatFeedback.SoundSequence)SpellBursts.FinishSign(id,rank,fallback);
        return true;
    }
    bool ResolveSpellEffect()
    {
        string id = spells.cast;
        int rank = spells.rank;
        Pawn target = spells.target;
        Thing boltTarget=spells.objectTarget??(Thing)target;
        if(!OrderedAimValid(id)){CancelCast();return false;}
        if(spells.aimedAtObject && spells.objectTarget==null){CancelCast();return false;}
        if(spells.automatic && AutoArea(id) && (!Auto(id,1,CastSlots(id,rank)==0) ||
            !SafeAutoArea(id,spells.destination))){CancelCast();return false;}
        if(spells.adventurerCast && !AdventurerCastValid(id,target)){CancelCast();return false;}
        if(id=="hand")return ReleaseHand();
        if(GroundSpell(id) || AreaPrayer(id) && target==null && spells.destination.IsValid)return ReleaseGround(id,rank);
        if(DivineIndex(id)>=0)return ReleaseDivine(id,rank,target);
        var aim=spells.destination;
        bool aimedProjectile=id is "ray" or "bolt" && target==null && spells.objectTarget==null &&
            spells.destination.IsValid && ValidAttackCell(id,spells.destination);
        bool validTarget=id switch{
            "haste" or "armor"=>ValidBuffRecipient(id,target,spells.automatic),
            "ray" or "bolt"=>spells.objectTarget!=null ? ValidSpellObject(spells.objectTarget) :
                aimedProjectile || target!=null && ValidSpellTarget(target) && target.HostileTo(Caster)==spells.hostile,
            _=>true
        };
        bool valid = CastProblem(id,rank,true)==null && validTarget &&
            (!spells.automatic || Auto(CastId(id,rank),1,rank>0 && CastSlots(id,rank)==0)
                && (id is not ("ray" or "bolt") || target==null || SafeShot(target,id=="ray")));
        CancelCast(valid);
        if (!valid) return false;
        StartSpellCooldown(id,PayCast(id,rank));
        switch (id)
        {
            case "armor":
                if(target?.GetComp<OriginComp>() is OriginComp armored){
                    armored.ApplyMageArmor();
                    armored.RaiseProtection(GuardLayer.Plate);
                    armored.MartialLabel("Mage Armor");
                }
                SpellBursts.PrayerAt(target).Play(id);
                Invalidate();
                break;
            case "haste":
                EndConcentration();
                int hasteEnd=PowerTick+HasteTicks;
                spells.hasteUntil=hasteEnd;
                if(target?.GetComp<OriginComp>() is OriginComp beneficiary){
                    beneficiary.spells??=new SpellState();
                    beneficiary.spells.grantedHasteUntil=hasteEnd;
                    beneficiary.spells.hasteSource=Caster;
                    beneficiary.Invalidate();
                    beneficiary.MartialLabel("Haste");
                }
                SpellBursts.PrayerAt(target).Play(id);
                Invalidate();
                break;
            default:
                if(target==null || !StolenBy(target,rank))LaunchSpell(boltTarget,rank,aimedProjectile?aim:(IntVec3?)null);
                break;
        }
        return true;
    }

    void LaunchSpell(Thing target,int rank,IntVec3? ground=null)
    {
        bool ray = rank >= 2;
        var def = DefDatabase<ThingDef>.GetNamed("RimDND_FireBolt");
        int damage = SpellDamage(ray), count = ray ? rank+1 : 1;
        var origin = Caster.DrawPos;
        var destination=target!=null?new LocalTargetInfo(target):new LocalTargetInfo(ground??Caster.Position);
        var end=target!=null?target.DrawPos:destination.Cell.ToVector3Shifted();
        var direction = (end-origin).normalized;
        var spread = new UnityEngine.Vector3(-direction.z,0f,direction.x)*0.27f;
        for (int i=0;i<count;i++)
        {
            var bolt = (ArcaneBolt)GenSpawn.Spawn(def,Caster.Position,Caster.Map);
            bolt.SpellId = ray ? "ray" : "bolt";
            bolt.CastDamage = damage;
            bolt.Secondary = i!=0;
            bolt.HideTrail = i>=3;
            bolt.Launch(Caster, origin+spread*(i%3-1)*(ray?1:0),destination,destination,ProjectileHitFlags.All,false,null,null);
        }
        Cue(ray?BattleCue.Ray:BattleCue.Cast);
        if (target is Pawn victim && victim.HostileTo(Caster)) MarkCombat(victim);
        MartialLabel(ray?"Scorching Ray":"Fire Bolt");
    }
}
