using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    Progression build;
    // An unreadable record must survive another save. Never treat it as a free level-one pick.
    string suspendedClass;
    internal bool ClassSuspended=>suspendedClass!=null;
    internal string ClassRecord => suspendedClass ?? (build?.Level>0 ? build.Pack() : null);
    internal void RestoreClassRecord(string saved){
        suspendedClass=null;
        build=null;
        if(string.IsNullOrEmpty(saved))return;
        try{
            var restored=Progression.Unpack(saved);
            if(restored.Level>0){build=restored;return;}
        }catch(Exception e) when(e is ArgumentException or InvalidOperationException or IndexOutOfRangeException or OverflowException){
            // A missing definition may also make an older decision table incomplete.
        }
        suspendedClass=saved;
        Log.WarningOnce("[RimRealms] Unrecognized class choices for "+parent.ThingID+
            ". Class progression is suspended. The record will be saved unchanged. Check mod versions and restore missing content.",parent.thingIDNumber ^ 0x518A21);
    }
    public Progression Build => build ??= new Progression();
    public int Fighter => build?.Fighter ?? 0;
    public int Wizard => build?.Wizard ?? 0;
    internal bool HasClassLevels => build?.Level > 0;
    // Match the apparel stage, including races whose childhood ends at a different age.
    internal bool ClassAge => Caster.DevelopmentalStage==DevelopmentalStage.Adult;
    public bool Active => HasClassLevels && ClassAge && RimDndMod.Included(Caster);
    internal static void ApplySlaveRule(){
        if(RimDndMod.Settings?.slaveClasses!=false)return;
        foreach(var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive.ToArray())
            if(p.Faction==Faction.OfPlayer && p.IsSlave)p.GetComp<OriginComp>()?.CheckSlaveClass();
    }

    internal void CheckSlaveClass(){
        if(RimDndMod.Settings?.slaveClasses!=false || Caster.Faction!=Faction.OfPlayer || !Caster.IsSlave ||
           (!HasClassLevels && !ClassSuspended && adventurerLevel==0))return;
        CancelCast();
        EndConcentration();
        HandlerLost();
        RestoreClassRecord(null);
        SetPlan(null);
        adventurerLevel=0;
        extraTechniques=null;
        favoriteTechnique=-1;
        toLearn=unprepared=null;
        ResetPreparation();
        if(origin!=null)ApplySpent(origin);
        Invalidate();
    }

    // RimWorld includes secure colony slaves here and excludes prisoners, guests and rebels.
    public bool CanAdvance => CanCommandHero && ClassAge && (!Caster.IsSlave || RimDndMod.Settings.slaveClasses);
    internal bool CanCommandHero => suspendedClass==null && Caster.Spawned && Caster.IsFreeColonist &&
        Caster.RaceProps.Humanlike && !Caster.Dead && RimDndMod.Included(Caster);
    internal bool Capped => build?.Level>=20;
    internal bool Earned => !Capped && Build.XP>=Build.Cost;
    internal string ClassLabel => ClassSuspended?"Class data preserved":!Active?"Unclassed":string.Join(" / ",Build.Classes.Select(c=>$"{c} {Build.Rank(c)}"));
    internal void OpenOverview()=>CharacterSheet.Open(Caster,SheetPage.Features);
    internal bool TrySpend(int[] increments)
    {
        if(HasForm || !CanAdvance || !Active || RimDndMod.Settings.mode==WorldMode.Neutral || Read() is not Block b ||
           !Build.Spend(b.Scores,increments))return false;
        ApplySpent(b);
        Invalidate();
        return true;
    }
    void ApplySpent(Block data)
    {
        data.Combine();
        if(build!=null)for(int i=0;i<6;i++){
            data.Scores[i]+=build.Spent(i);
            if(build.ChampionAbility(i))data.Scores[i]+=Math.Clamp(25-data.Scores[i],0,4);
        }
    }
    int workFraction,combatFraction;
    int xpDay=-1, xpToday, recentCombat=-1000, elapsed;
    internal int Today => GenTicks.TicksGame/60000==xpDay ? xpToday : 0;
    void ExposeClass()
    {
        ExposePlan();
        Scribe_Values.Look(ref adventurerLevel,"rrAdventurerLevel");
        if(adventurerLevel>0)ExposeRaidTactics();
        Scribe_Values.Look(ref raidStunSafeUntil,"rrRaidStunSafe");
        ExposeSoul();
        ExposeDefeat();
        ExposeBoons();
        Scribe_Collections.Look(ref utilityEffects,"rrUtilityEffects",LookMode.Value,LookMode.Value);
        ExposeAnimals();
        ExposeEcho();
        ExposeCraft();
        ExposeHighMagic();
        ExposeWays();
        ExposeZoneSpells();
        ExposeStrikeSpells();
        ExposeBlows();
        // A blessing can target an ally with no class data.
        if(Scribe.mode!=LoadSaveMode.Saving || trickEnd>PowerTick){
            Scribe_Values.Look(ref trickEnd,"rrTrickEnd");
            Scribe_References.Look(ref trickAuthor,"rrTrickAuthor");
        }
        if(Scribe.mode!=LoadSaveMode.Saving || sustainedSpells?.Count>0)
            Scribe_Collections.Look(ref sustainedSpells,"rrSustainedSpells",LookMode.Value);
        ExposeDivine();
        ExposeGrave();
        ExposeServant();
        ExposeFamiliar();
        ExposeFey();
        ExposeEarth();
        if(Scribe.mode!=LoadSaveMode.Saving || spiritsBound?.Count>0)
            Scribe_Collections.Look(ref spiritsBound,"rrSpirits",LookMode.Reference);
        string saved = Scribe.mode==LoadSaveMode.Saving ? ClassRecord : null;
        Scribe_Values.Look(ref saved,"rimDndClass");
        if(Scribe.mode==LoadSaveMode.LoadingVars) RestoreClassRecord(saved);
        if(build?.Level>0 || suspendedClass!=null)
        {
            Scribe_Values.Look(ref workFraction,"rrWorkFraction");
            Scribe_Values.Look(ref combatFraction,"rrCombatFraction");
            Scribe_Values.Look(ref xpDay,"rimDndDay",-1);
            Scribe_Values.Look(ref xpToday,"rimDndToday");
            Scribe_Values.Look(ref combatToday,"rimDndCombatToday");
            if(Scribe.mode==LoadSaveMode.LoadingVars && suspendedClass==null && saved!=null && (saved.StartsWith("1|") || saved.StartsWith("2|")))xpToday=Experience.LegacyWorkToday(xpToday);
            Scribe_Values.Look(ref recentCombat,"rimDndCombat",-1000);
            Scribe_Values.Look(ref creditTick,"rrCreditTick",-1000);
            ExposeBook();
            ExposePatron();
            ExposeMartialMagic();
            ExposePowers();
            ExposeHeroes();
            ExposeCombat();
            if(Scribe.mode==LoadSaveMode.LoadingVars && suspendedClass==null && origin!=null)ApplySpent(origin);
        }
        else if(Heritage.HumanPowers && Caster.def==ThingDefOf.Human || AlliedFolk.Family(Caster.def)!=null){
            ExposeBook();
            Scribe_Deep.Look(ref spells,"rimDndSpells");
            ExposePolicies();
        }
        ExposeHeritage();
        ExposeProtection();
    }
    internal void Invalidate()
    {
        if(parent?.Map is Map map)map.GetComponent<ReactionSources>()?.Dirty();
        if(SetupControls.BodyHealth)SyncBody();
        foreach(var stat in Registry.Affected) stat.Worker.ClearCacheForThing(parent);
        StatDefOf.MarketValue.Worker.ClearCacheForThing(parent);
        StatDefOf.MeleeDPS.Worker.ClearCacheForThing(parent);
    }
    internal bool Advance(PathClass path,string training,string style,string subclass="",string choice="",string feat="")
    {
        var prior=SpellSources;
        if(!CanAdvance || !GuildBadge.Check(this,out var badge))return false;
        if(!Build.Take(path,training,style,subclass,choice,feat))return false;
        GuildBadge.Spend(badge);
        if((BarbarianRank==20 || build.Rank(PathClass.Monk)==20) && origin!=null)ApplySpent(origin);
        EnsurePsylink();
        UnlockPages(prior);
        Companion?.GetComp<OriginComp>()?.Invalidate();
        Invalidate();
        return true;
    }
    void RecoverArchdruid(){
        if(GroveRank>=20 && !LostTraining && (lastRageContact<0 || PowerTick-lastRageContact>=3600) && ShapeLeft==0)
            RestoreCharge("shape",1);
    }
    internal void MarkCombat(Pawn foe=null)
    {
        if(foe==null || CreditTarget(foe))creditTick=PowerTick;
        if((lastRageContact<0 || PowerTick-lastRageContact>=3600) && !LostTraining && build?.Selected("Fiendish Vigor")==true)
            GrantTemp(12,"Fiendish Vigor",PowerTick+1800);
        if((lastRageContact<0 || PowerTick-lastRageContact>=3600) && !LostTraining)OpeningInstincts();
        ArcaneContact();
        RecoverArchdruid();
        if(BarbarianRank>=15 && (lastRageContact<0 || PowerTick-lastRageContact>=3600) && Charges("rage",HeroCapacity(PathClass.Barbarian))==0 &&
            SpendCharge("persistentRage",1))RestoreCharge("rage");
        if(build?.Rank(PathClass.Monk)>=15 && !LostTraining && (lastRageContact<0 || PowerTick-lastRageContact>=3600)){
            int missing=4-Charges("focus",HeroCapacity(PathClass.Monk));
            if(missing>0)RestoreCharge("focus",missing);
        }
        lastRageContact=recentCombat=PowerTick;
        if(Raging && rageLimit>PowerTick)
            heroUntil[PathClass.Barbarian]=Math.Min(rageLimit,Math.Max(heroUntil[PathClass.Barbarian],PowerTick+360));
    }
    public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        absorbed=false;
        if(ControlPhased){absorbed=true;return;}
        if(TinyHut.Blocks(Caster,dinfo) &&
           (TypedResistance.Classify(Caster,dinfo,consume:false)&DamageFamily.Psychic)==0){absorbed=true;return;}
        if(dinfo.Instigator is Pawn attacker && !dinfo.Def.isRanged && !dinfo.Def.isExplosive &&
            dinfo.Def.armorCategory!=null && attacker.GetComp<OriginComp>()?.IsMist==true){absorbed=true;return;}
        Contact(dinfo.Instigator as Pawn);
        bool forceHit=!HazardSaves.Apply(this,Caster,ref dinfo) && ApplyOpeningStrike(ref dinfo);
        if(dinfo.Amount<=0){absorbed=true;return;}
        if(DragonRiding.Available && Caster.RaceProps.Animal && dinfo.Def.ExternalViolenceFor(Caster) &&
           DragonRiding.Rider(Caster)?.GetComp<OriginComp>() is {Active:true,LostTraining:false} rider &&
           rider.Build.HasFeat("Mounted Combatant"))dinfo.SetAmount(dinfo.Amount*.75f);
        FeatDefense(ref dinfo);
        if(dinfo.Amount<=0){absorbed=true;return;}
        ReviewDefense(ref dinfo);
        var family=TypedDamage(ref dinfo,ref absorbed,forceHit);
        if(absorbed)return;
        BoonImpact(ref dinfo,ref absorbed);
        if(absorbed)return;
        DivineIntervene(ref dinfo,ref absorbed);
        if(absorbed)return;
        StyleGuard(ref dinfo);
        ProtectWithPsi(ref dinfo);
        if(dinfo.Amount<=0){absorbed=true;return;}
        SummonedPawn.Interpose(Caster,ref dinfo);
        if(dinfo.Amount<=0){absorbed=true;return;}
        PatronHit(ref dinfo,ref absorbed);
        if(absorbed)return;
        ArcaneGuard(ref dinfo,ref absorbed);
        if(absorbed)return;
        GiantIncoming(ref dinfo,ref absorbed);
        if(absorbed)return;
        WardImpact(ref dinfo,ref absorbed);
        if(absorbed)return;
        GraveDamage(ref dinfo,ref absorbed);
        if(absorbed)return;
        PrayerDamage(ref dinfo,ref absorbed);
        if(absorbed)return;
        HeroDamage(ref dinfo,ref absorbed,family);
        if(!absorbed)DivineGuard(ref dinfo,ref absorbed);
        if(absorbed)return;
        if(Active && !LostTraining)Absorb(ref dinfo,out absorbed);
        else if(Shielded && DirectImpact(dinfo))BlockImpact(ref dinfo,ref absorbed,ref spells.shield,"Shield");
        SpendTemp(ref dinfo,ref absorbed);
        if(Active && !LostTraining){
            if(absorbed || dinfo.Amount<=0)return;
            bool parried=Deflect(ref dinfo,family) || TryParry(ref dinfo);
            if(dinfo.Amount<=0){absorbed=true;return;}
            ShieldHit(ref dinfo,ref absorbed,!parried);
        }
        FormHit(ref dinfo,ref absorbed);
        if(!absorbed)TypedResistance.RouteImpact(Caster,family,ref dinfo);
        if(!absorbed && reserveGear!=0)LastReserve(ref dinfo,ref absorbed);
    }
    public override void CompTickInterval(int delta)
    {
        if(HasClassLevels && !RimDndMod.Settings.slaveClasses)CheckSlaveClass();
        if(doubleEnd!=0 && !Active){ForgetDouble(Caster.Map);doubleEnd=0;Invalidate();}
        if((warrenEnd|howlEnd|folkEnd)!=0)ExpireAllied();
        if(lampEnabled || haloEnabled || HaloLit || folkEnd!=0 && LanternActive)UpdateHalo();
        TickGuildArmor(delta);
        TickConditions();
        // Even wild animals can carry magic. Test each effect's own state in
        // dispatch order so an earlier callback can still activate a later one.
        if(feverEnd!=0)TickContagion();
        if(boons!=null || boonFocus!=null || sharedHarm>0 || boonFoe!=null || boonLight!=0 || boonFlame!=0)
            TickBoons();
        if(animalRecipient!=null)TickAnimalMessenger();
        if(lockedDoor!=null || hostedBed!=null)TickCraft();
        if(utilityEffects!=null)TickUtility();
        if(HasForm){
            TickForm();
            if(HasForm)TickAlphaForm(delta);
        }
        TickDivine(delta);
        if(companion!=null)TickCompanion();
        if(adventurerLevel>0)TickHostileAdventurer(delta);
        if(HasClassLevels)TickCombat(delta);
        else if(HeritageBody){
            TickUnclassedGift();
            TickFolkPowers();
            if(Caster.Spawned){
                TickCombat(delta,lineageOnly:true);
                if(Caster.Drafted && PowerTick>=nextHeroCheck){
                    nextHeroCheck=PowerTick+30;
                    if((Delegated || policies?.Count>0) && CanAutomate)AutoGiants();
                }
            }
            if(usedCharges?.Count>0 && HasDueCharge(PowerTick))CheckRest();
        }
        if(rescuePending)ResolveRescue();
        if(!HasClassLevels && !FollowPlan)return;
        elapsed+=delta;
        if(elapsed<250) return;
        int sampled=elapsed-elapsed%250;
        elapsed%=250;
        if(!Active){
            if(FollowPlan && !HasClassLevels && PlanAvailable && Earned)AutoPlan();
            return;
        }

        if(spells?.bonds?.Count>0)EndBond(null);
        EnsurePsylink();
        CheckRest();
        TickHeroes();
        if(!CanAdvance || Capped || Caster.Downed || Caster.InMentalState || !Caster.Awake()) return;
        if(FollowPlan && Earned)AutoPlan();
        int tick=GenTicks.TicksGame;
        bool fighting=tick-creditTick<=250 || (Caster.LastAttackTargetTick>0 &&
            tick-Caster.LastAttackTargetTick<250 && Caster.LastAttackedTarget.Thing is Pawn enemy &&
            CreditTarget(enemy) && enemy.HostileTo(Caster));
        var job=Caster.CurJob;
        bool working=job?.workGiverDef?.workType!=null || job?.def==JobDefOf.Rescue ||
            job?.def==JobDefOf.TendPatient || job?.def==JobDefOf.HaulToCell || job?.def==JobDefOf.HaulToContainer;
        if(fighting)Award(tick,Experience.Combat,true);
        else if(working)AwardWork(tick);
        if(fighting) creditTick=recentCombat=-1000;
    }
    // Aura sources may be other pawns. Always consult them, even for an
    // unclassed recipient with no personal effects or equipment.
    internal double PersonalStatFactor(string stat,double factor,StatNotes notes=null)
    {
        double Add(string name,double value){
            notes?.Multiply(name,value);
            return value;
        }
        factor*=PaladinFactor(stat,notes)*((tandemEnd|trickEnd)==0?1:Add(stat=="AimingDelayFactor"?"Tandem Footwork":"Blessing of the Trickster",CasterFinishFactor(stat)));
        if(handler!=null)factor*=Add("Primal Companion",CompanionFactor(stat));
        if(utilityEffects!=null){
            var value=UtilityFactor(stat);
            if(notes!=null && value!=1){
                var id=stat switch{
                    "TrainAnimalChance" or "TameAnimalChance"=>"animals","PlantWorkSpeed"=>"plants",
                    "NegotiationAbility" or "SocialImpact"=>"tongues","MentalBreakThreshold"=>"calm",_=>"languages"
                };
                int index=DivineIndex(id);
                notes.Multiply(index>=0?Pages[index].name:"Magic",value);
            }
            factor*=value;
        }
        if(stat is not ("AimingDelayFactor" or "RangedCooldownFactor") && (deafUntil|slowEnd|blindEnd)!=0)factor*=Add(stat switch{
            "MeleeDodgeChance"=>"Deafened","MeleeHitChance" or "ShootingAccuracyPawn"=>"Blindness",_=>"Slow"
        },ControlFactor(stat));
        if(boons!=null)factor*=BoonFactor(stat,notes);
        if(HasForm)factor*=Add(notes==null?null:FormTitle,FormFactor(stat));
        return factor;
    }
    internal void AwardWork(int tick)=>Award(tick,Experience.WorkRate(Build.Level));
    internal void Award(int tick,int amount,bool combat=false,bool guild=false)
    {
        if(xpDay!=tick/60000){xpDay=tick/60000;xpToday=combatToday=0;}
        if(!HasClassLevels || !ClassAge)return;
        var rules=AdventureRules.Now;
        int rate=guild?rules.jobs:combat?rules.fight:rules.work;
        if(rate<=0 || amount<=0 || Capped)return;
        ref int remainder=ref (combat?ref combatFraction:ref workFraction);
        long scaled=(long)amount*rate+(guild?0:remainder);
        if(!guild)remainder=(int)(scaled%100);
        amount=(int)Math.Min(int.MaxValue,scaled/100);
        int delta=combat?amount:Math.Min(amount,Experience.WorkCap(Build.Level)*rate/100-xpToday);
        if(delta<=0 || Capped) return;
        bool wasReady=Earned;
        if(combat)combatToday+=delta; else xpToday+=delta;
        Build.XP=(int)Math.Min(int.MaxValue,(long)Build.XP+delta);
        if(!wasReady && Earned && !FollowPlan)
            Messages.Message(DisplayText.Get(Caster.LabelShortCap+" can gain a class level."),Caster,MessageTypeDefOf.PositiveEvent,false);
    }
    internal void OpenPlanner() => Find.WindowStack.Add(new ClassWindow(this));
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if(Caster.IsColonistPlayerControlled && Caster.Spawned){
            if(Caster.apparel!=null && FieldRepairs.Repair(Caster) is Gizmo gearRepair)yield return gearRepair;
            if(!HasClassLevels && CanAdvance && Current.Game.GetComponent<SetupControls>().Delivery(Caster) is Gizmo offer)yield return offer;
            if(WearingRune("Lamplight"))yield return LampCommand();
            foreach(var release in SpellStorage.CurrentStore.Releases(Caster))yield return release;
            foreach(var g in Discoveries.Commands(Caster))yield return g;
            foreach(var g in MagicSupply.Carried(Caster))yield return g;
        }
        foreach(var trans in TransmutationCommands())yield return trans;
        foreach(var order in Orders())yield return order;
        foreach(var command in AnimalCommands())yield return command;
        if(DragonRiding.Mount(Caster) is SkywyrmComp mount){
            yield return mount.FlightCommand(Caster);
            foreach(var command in mount.BreathCommands(Caster))yield return command;
        }
        if(WarforgedRepairCommand() is Gizmo repair)yield return repair;
        if(DeveloperXP() is Gizmo dev)yield return dev;
        if(HasForm && Caster.Faction==Faction.OfPlayer && !Caster.IsPrisoner && CanDismissForm)
            yield return new Command_Action{
                defaultLabel=DisplayText.Get("Revert"),defaultDesc=DisplayText.Get(FormTitle+"\nReturn to your own body. Spent resources are not restored."),
                icon=DivineArt.Icon(60),groupable=false,action=DismissForm
            };
        if(BorrowedPowers && Caster.IsFreeColonist){
            if(HasShapeBreath)yield return ShapeBreathCommand();
            if(FormFlightRange>0)yield return BorrowedFlight();
            if(HazeFor(FormRace)!=null)yield return HazeCommand();
            if(AlphaFormCommand() is Gizmo alphaPower)yield return alphaPower;
            if(MenagerieCommand() is Gizmo menagerie)yield return menagerie;
        }
        if(ChangingShape && Caster.IsFreeColonist){
            var shift=new Command_Action{
                defaultLabel=DisplayText.Get("Change shape"),defaultDesc=DisplayText.Get("Assume a different body. Keep the remaining duration and at most your current vitality."),
                icon=DivineArt.Icon(59),groupable=false,action=()=>ChooseForm("shapechange",id=>ChangeShape(id))
            };
            if(PowerTick<changeReady)shift.Disable("Ready in "+Remaining(changeReady));
            else if(CastingSpell || Caster.stances?.stunner?.Stunned==true)shift.Disable("Busy or stunned.");
            yield return shift;
        }
        if(!CanCommandHero || LostTraining) yield break;
        if(!Active && RimDndMod.Settings.mode==WorldMode.ClassesOnly && MayEditScores(false)){
            var ability=new Command_Action{
                defaultLabel=DisplayText.Get("Edit scores"),defaultDesc=DisplayText.Get("Prepare base scores before choosing a class."),
                icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.ASI),groupable=false,action=()=>OpenScores()
            };
            if(!ScoreAccessNow(false))ability.Disable("Undraft and leave combat for 60 seconds.");
            yield return ability;
        }
        if(Find.Selector.SingleSelectedThing==Caster && RimDndMod.Enabled(Caster) &&
            (!Caster.Drafted || Active && Build.Points>0)){
            bool pending=Active && Build.Points>0;
            string reason=HasForm?"Return to your original form to spend points.":
                RimDndMod.Settings.mode==WorldMode.Neutral?"Neutral mode keeps all abilities at 10.":null;
            yield return new Command_Action{
                defaultLabel=pending && reason==null?DisplayText.Get($"Allocate points (+{Build.Points})"):"RimDND_Attributes".Translate().ToString(),
                defaultDesc=DisplayText.Get(pending && reason!=null?reason:"Open attributes and active effects in a separate window."),
                icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.ASI),groupable=false,
                action=()=>Find.WindowStack.Add(new SheetWindow(Caster))
            };
        }
        if(CanAdvance && !Capped && BuildPresets.Colony?.entries.Count>0)
            yield return new AssignPlanCommand{
                defaultLabel="RR_AssignBuild".Translate(),defaultDesc="RR_AssignHelp".Translate(),
                icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Training),action=ChoosePreset
            };
        if(CanAdvance && (!Active || Earned || Find.Selector.SingleSelectedThing==Caster))
            yield return new Command_Action {
                defaultLabel=DisplayText.Get(!Active ? "Choose class" : Earned ? "Level up" : "Classes"),
                defaultDesc=DisplayText.Get(Active ? "Open the class planner. Review features and plan your next level." :
                    AdventureRules.Now.badges?"RR_BadgeTip".Translate().ToString():"First level is free. Keep existing attributes, skills and passions."),
                icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(Earned?FeatureArt.ASI:FeatureArt.Champion),groupable=false,action=OpenPlanner
            };
        if(Active || HeritageName!=null){
            foreach(var gizmo in TrayGizmos())yield return gizmo;
        }
    }
}

// Separate stat part also works in Neutral mode and respects disabled races.
public sealed class ClassPart : StatPart
{
    double Factor(Pawn pawn,OriginComp c,StatNotes notes=null){
        double raw=Unscaled(pawn,c,notes);
        string stat=parentStat.defName;
        if(stat is not ("AimingDelayFactor" or "RangedCooldownFactor"))return raw;
        double penalty=c.ControlFactor(stat);
        notes?.Multiply("Slow",penalty);
        return penalty*WeaponBonuses.Delay(pawn,raw,notes);
    }
    double Unscaled(Pawn pawn,OriginComp c,StatNotes notes)
    {
        var stat=parentStat.defName;
        double guidance=stat=="WorkSpeedGlobal" && c.guidanceUntil>0 &&
            c.guidanceUntil>GenTicks.TicksGame && RimDndMod.Included(pawn)?1.25:1;
        notes?.Multiply("Guidance",guidance);
        guidance=c.PersonalStatFactor(stat,guidance,notes);
        if(Heritage.NativeEnabled && pawn.def==ThingDefOf.Human){
            double folk=c.FolkFactor(stat),giant=c.GiantFactor(stat),joe=c.JoeFactor(stat);
            guidance*=folk*giant*joe;
            notes?.Multiply("Ancestry",folk);
            notes?.Multiply("Giant Ancestry",giant);
            notes?.Multiply("Ancestry",joe);
        }
        double allied=c.AlliedFactor(stat);
        guidance*=allied;
        if(notes!=null && allied!=1)notes.Multiply(AlliedFolk.ForPawn(pawn)??"Ancestry",allied);
        if(stat=="IncomingDamageFactor"){
            double vitality=c.UnifiedIncomingDamageFactor;
            if(notes!=null && vitality!=1)notes.Vitality(c,vitality);
            return guidance*vitality;
        }
        if(!c.Active || c.LostTraining)return guidance;
        notes?.Progression(c.Build,stat);
        return guidance*c.Build.Factor(stat)*c.PowerFactor(stat,notes)*c.HeroFactor(stat,notes);
    }
    (int bonus,int penalty) Accuracy(Pawn p,OriginComp c,StatNotes notes=null)
    {
        if(parentStat.defName=="MeleeDodgeChance" && p.Spawned)return (c.AgilitySources(notes),0);
        if(parentStat.defName is not ("MeleeHitChance" or "ShootingAccuracyPawn") || !p.Spawned)return default;
        int bonus=p.Faction==Faction.OfPlayer && RimDndMod.Included(p) && !c.LostTraining?c.MartialOffset(parentStat.defName,notes):0;
        notes?.Offset("Combat condition",c.ControlPenalty);
        return (bonus,c.ControlPenalty);
    }
    public override void TransformValue(StatRequest req,ref float val)
    {
        if(req.Thing is not Pawn pawn || pawn.GetComp<OriginComp>() is not OriginComp c)return;
        double factor=Factor(pawn,c);
        if(TrainingPreview.TryFactor(pawn,parentStat,out double projected)){
            double live=c.Active && !c.LostTraining?c.Build.TrainingFactor(parentStat.defName):1;
            factor=factor/live*projected;
        }
        val*=(float)factor;
        var (bonus,penalty)=Accuracy(pawn,c);
        val=val+bonus+penalty;
    }
    public override string ExplanationPart(StatRequest req)
    {
        if(req.Thing is not Pawn pawn || pawn.GetComp<OriginComp>() is not OriginComp c)return null;
        var notes=new StatNotes();
        double factor=Factor(pawn,c,notes);
        var (bonus,penalty)=Accuracy(pawn,c,notes);
        return notes.Render(factor,bonus+penalty);
    }
}
