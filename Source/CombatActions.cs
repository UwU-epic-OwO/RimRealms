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
    public string Id, Name, Description, Count, Disabled, Policy;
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
    internal bool AutoPaused
    {
        get=>pausedAutomation;
        set{
            pausedAutomation=value;
            if(value){CancelAutoSpell();CancelAutoMartial();}
        }
    }
    internal AutoMode Mode(string id)=>policies!=null && policies.TryGetValue(id,out var m)?m:AutoMode.Off;
    internal void SetMode(string id,AutoMode value)
    {
        if(value==AutoMode.Off){
            policies?.Remove(id);
            CancelAutoSpell(id);
            CancelAutoMartial(id);
        }else (policies??=new())[id]=value;
    }
    internal bool Reserve(string id)=>reserves!=null && reserves.TryGetValue(id,out bool r)?r:id is "shield" or "armor";
    internal void SetReserve(string id,bool value)=>(reserves??=new())[id]=value;
    // The player policy gate lives here. A future raider controller can supply its own orders.
    internal bool CanAutomate=>!LostTraining && CanCommandHero && !pausedAutomation && Caster.Drafted && (Ready || !Active && HeritageReady) && Caster.stances?.stunner?.Stunned!=true;
    internal bool Auto(string id,int minimum=1,bool last=false)=>
        CanAutomate && Mode(id)!=AutoMode.Off && (int)Mode(id)>=minimum && (!last || !Reserve(id));

    internal IEnumerable<CombatAction> Actions()
    {
        if(!CanCommandHero || LostTraining)yield break;
        if(HeritageName!=null && !HasForm){
            foreach(var a in FolkActions())yield return a;
            foreach(var a in JoeActions())yield return a;
            foreach(var a in GiantActions())yield return a;
        }
        if(!Active){
            if(LineageBook)foreach(var a in SpellActions())if(Prepared(a.Id))yield return a;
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
        foreach(var a in MartialActions())yield return a;
        foreach(var a in MartialMagicActions())yield return a;
        foreach(var a in SpellActions())if(Prepared(a.Id))yield return a;
        if(Build.Rank(PathClass.Monk)>=3)yield return DeflectAction();
    }
    internal int ChannelMax=>Build.Rank(PathClass.Cleric) switch {>=18=>4,>=6=>3,>=2=>2,_=>0};
    void ExposePolicies()
    {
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
        Scribe_Values.Look(ref reactionUntil,"rdReactionUntil");
        Scribe_Values.Look(ref rageLimit,"rdRageLimit");
        Scribe_Values.Look(ref deflectUntil,"rdDeflectUntil");
        ExposeMartial();
    }
    void TickCombat(int delta)
    {
        TickSoul();
        TickArcaneFinish();
        TickExpansionWizard();
        TickExpansionDivine();
        TickExpansionOccult();
        TickControlSpells();
        TickWays();
        TickZoneSpells();
        TickSanctuary();
        TickStrikeSpells();
        if(!Caster.Spawned)return;
        if(!Active){TickSpells(delta);return;}
        if((PowerTick+Caster.thingIDNumber)%24==0)StatusParticles();
        if(steedEnd>0 && PowerTick>=steedEnd){steedEnd=0;Invalidate();}
        TickOath();
        TickSpells(delta);
        TickMartial(delta);
        TickTechniques();
        TickFeatTriggers();
        TickBarbarian();
        TickFolk();
        TickJoe();
        TickRecoveryFeats();
        TickReview();
        TickDivineReview(delta);
        if(Raging && (!Ready || Caster.Downed))EndRage();
        if(PowerTick>=nextHeroCheck && Caster.Drafted){
            nextHeroCheck=PowerTick+30;
            BardFollowUp();
            if(policies?.Count>0 && CanAutomate && !AutoBulwark() && !AutoGiants() && !AutoRecoveryFeats() && !AutoDivineReview() && !AutoTalents() && !AutoPath() && !AutoReview() && !AutoTechnique())AutoHero();
        }
    }
}
