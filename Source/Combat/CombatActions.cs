using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

internal enum TrayKind { Martial, Spells, Reactions }
internal enum AutoMode { Off, Cautious, Balanced, Eager }

// Build these on demand. Only stable string IDs and pawn balances go into saves.
internal sealed class CombatAction
{
    public string Id, Name, Count, Disabled, Policy;
    // A compact tray only needs the full spell text for a hovered row or a
    // concentration warning. Resolve once per action, never across GUI events.
    string description;
    internal Func<string> describe;
    public string Description {
        get=>description??=describe?.Invoke();
        set{description=value;describe=null;}
    }
    public bool Toggle,CanReserve, CanAuto=true;
    public TrayKind Kind;
    public int Icon, Rank=-1;
    public string Source;
    public Action Use,CycleSource,RitualCast,ChooseRank;
}

public sealed partial class OriginComp
{
    Dictionary<string,AutoMode> policies;
    Dictionary<string,bool> reserves;
    bool pausedAutomation;
    int reactionUntil;
    int nextHeroCheck;
    // The tray edits the saved profile even while Delegate owns decisions.
    internal bool AutoPaused=>pausedAutomation && !Delegated;
    internal bool PersonalPaused
    {
        get=>pausedAutomation;
        set{
            pausedAutomation=value;
            if(value && !Delegated){CancelAutoSpell();CancelAutoMartial();}
        }
    }
    internal AutoMode Mode(string id)=>Delegated?DelegatePolicy(id):StoredMode(id);
    internal AutoMode StoredMode(string id)=>policies!=null && policies.TryGetValue(id,out var m)?m:AutoMode.Off;
    internal void SetMode(string id,AutoMode value)
    {
        if(value==AutoMode.Off){
            policies?.Remove(id);
            if(Delegated)return;
            CancelAutoSpell(id);
            CancelAutoMartial(id);
        }else (policies??=new())[id]=value;
    }
    internal bool Reserve(string id)=>Delegated?delegateLevel<3:StoredReserve(id);
    internal bool StoredReserve(string id)=>reserves!=null && reserves.TryGetValue(id,out bool r)?r:id is "shield" or "armor";
    internal void SetReserve(string id,bool value)=>(reserves??=new())[id]=value;
    // Personal policies and Delegate share this check. Raiders decide in TickHostileAdventurer.
    internal bool CanAutomate=>!Drinking && AutomationReady && (!Delegated ||
        Caster.jobs.jobQueue.Count==0 && Caster.CurJob?.playerForced!=true);
    bool AutomationReady=>!LostTraining && CanCommandHero && !AutoPaused && Caster.Drafted && (Ready || !Active && HeritageReady) && Caster.stances?.stunner?.Stunned!=true;
    internal bool Auto(string id,int minimum=1,bool last=false){
        if(Delegated && DelegateReaction(id,minimum,last,delegateLevel))return CanAutomate;
        var mode=spellOrder!=null && CastingSpell && spells.automatic && spells.cast==id && spells.target==spellOrder?
            AttackMode(id):Mode(id);
        return mode!=AutoMode.Off && (int)mode>=minimum && (!last || !Reserve(id)) && CanAutomate;
    }

    internal IEnumerable<CombatAction> Actions(TrayKind? tray=null)
    {
        if(!CanCommandHero || LostTraining)yield break;
        if(HeritageName!=null && !HasForm){
            foreach(var a in FolkActions())yield return a;
            foreach(var a in JoeActions())yield return a;
            foreach(var a in GiantActions())yield return a;
        }
        if(!Active){
            if(LineageBook)foreach(var a in SpellActions(true,tray))if(Prepared(a.Id))yield return a;
            yield break;
        }
        foreach(var a in CompanionActions())yield return a;
        foreach(var a in PsionicActions())yield return a;
        foreach(var a in PassiveActions())yield return a;
        foreach(var a in RecoveryFeatActions())yield return a;
        foreach(var a in ReviewActions())yield return a;
        foreach(var a in DivineReviewActions())yield return a;
        foreach(var a in ArcaneReviewActions())yield return a;
        foreach(var a in LuckActions())yield return a;
        foreach(var a in StyleActions())yield return a;
        foreach(var a in FeatActions())yield return a;
        foreach(var a in PathActions())yield return a;
        foreach(var a in BarbarianActions())yield return a;
        foreach(var a in PatronActions())yield return a;
        foreach(var a in NatureActions())yield return a;
        foreach(var a in TalentActions())yield return a;
        foreach(var a in HeroActions())yield return a;
        foreach(var a in TechniqueActions())yield return a;
        foreach(var a in FinishMartialActions())yield return a;
        foreach(var a in ArtificerActions())yield return a;
        foreach(var a in MartialActions())yield return a;
        foreach(var a in MartialMagicActions())yield return a;
        foreach(var a in SpellActions(true,tray))if(Prepared(a.Id))yield return a;
        if(Build.Rank(PathClass.Monk)>=3)yield return DeflectAction();
    }
    internal int ChannelMax=>Build.Rank(PathClass.Cleric) switch {>=18=>4,>=6=>3,>=2=>2,_=>0};
    void ExposePolicies()
    {
        Scribe_Values.Look(ref delegateLevel,"rrCombatDelegate");
        ExposeDelegateTactics();
        Scribe_References.Look(ref spellOrder,"rrSpellOrder");
        Scribe_Collections.Look(ref policies,"rdAutoModes",LookMode.Value,LookMode.Value);
        Scribe_Collections.Look(ref reserves,"rdReserves",LookMode.Value,LookMode.Value);
        ExposeCharges();
        Scribe_Values.Look(ref pausedAutomation,"rdAutoPaused");
    }
    void ExposeCombat(){
        ExposePolicies();
        ExposeTalents();
        ExposeMetamagic();
        ExposePassives();
        ExposeReview();
        ExposeDivineReview();
        ExposeArcaneReview();
        ExposeLuck();
        ExposeRecoveryFeats();
        ExposeStyles();
        ExposeFeatTriggers();
        ExposeBarbarian();
        ExposeArtificer();
        Scribe_Values.Look(ref reactionUntil,"rdReactionUntil");
        Scribe_Values.Look(ref rageLimit,"rdRageLimit");
        Scribe_Values.Look(ref deflectUntil,"rdDeflectUntil");
        ExposeMartial();
    }
    // Unclassed ancestry powers and classed combat both use these timers.
    // An active scan still runs undrafted, even when no personal buff is up.
    void TickFolkPowers()
    {
        if(orcPending || (rushUntil|stoneUntil)!=0 || Delegated || policies?.Count>0)TickFolk();
        if((agilityEnd|shiftEnd|scentEnd)!=0 || Delegated || policies?.Count>0)TickJoe();
    }
    bool SpellTickPending=>Delegated || CastingSpell || spells?.hasteUntil>0 || spellOrder!=null || policies?.Count>0 && Caster.Drafted;
    void TickCombat(int delta,bool lineageOnly=false)
    {
        // These effects can outlive a class, or end while the caster is off-map.
        // Skip ancestry resolution when an unclassed pawn has no combat work.
        bool upkeep=ControlFocused || ZoneFocused || StrikeFocused || sanctuaryMap>=0 ||
            (songUntil|taleReady|sentinelReady|ropeEnd|astralEnd)!=0 ||
            chosenMemory!=null || xoPulses>0 || feyRebuke>0 || wildFlame;
        if(lineageOnly && !CastingSpell && (!(upkeep || SpellTickPending) || !LineageBook))return;
        if(upkeep){
            // Recheck each group in order. Damage callbacks can set later flags.
            if(ControlFocused)TickSoul();
            if(feyRebuke>0 || wildFlame)TickArcaneFinish();
            if(songUntil!=0)TickExpansionWizard();
            if((taleReady|sentinelReady)!=0)TickExpansionDivine();
            if(xoPulses>0)TickExpansionOccult();
            if(chosenMemory!=null || ControlFocused)TickControlSpells();
            if((ropeEnd|astralEnd)!=0)TickWays();
            if(ZoneFocused)TickZoneSpells();
            if(sanctuaryMap>=0)TickSanctuary();
            if(StrikeFocused)TickStrikeSpells();
        }
        if(!Caster.Spawned)return;
        if(!Active){if(SpellTickPending)TickSpells(delta);return;}
        if(Delegated || delegateStep!=0)TickDelegate();
        if((PowerTick+Caster.thingIDNumber)%24==0)StatusParticles();
        if(steedEnd>0 && PowerTick>=steedEnd){steedEnd=0;Invalidate();}
        if(oathEnd!=0)TickOath();
        if(SpellTickPending)TickSpells(delta);
        if((guidedUntil|preciseUntil|parryUntil|approachJob|pursueUntil)!=0 ||
            preciseVolley!=null || (Delegated || policies?.Count>0) && Caster.Drafted)TickMartial(delta);
        if(hunterWindows!=null || (markUntil|stepReady|shiftReady|defenseReady)!=0)TickTechniques();
        TickFeatTriggers();
        if((feralOpening|pounceUntil|brutalReady|relentlessReset)!=0 || relentlessPending)TickBarbarian();
        TickFolkPowers();
        if(standPending)TickRecoveryFeats();
        TickReview();
        if((flareReadyEnd|doubleEnd|pledgeEnd|pursuitEnd|counterWindow|cloakEnd|circleEnd)!=0)
            TickDivineReview(delta);
        if(Raging && (!Ready || Caster.Downed))EndRage();
        if(PowerTick>=nextHeroCheck && Caster.Drafted){
            nextHeroCheck=PowerTick+30;
            BardFollowUp();
            if((Delegated || policies?.Count>0) && CanAutomate && !AutoBulwark() && !AutoGiants() && !AutoRecoveryFeats() && !AutoDivineReview() && !AutoTalents() && !AutoPath() && !AutoReview() && !AutoTechnique())AutoHero();
        }
    }
}
