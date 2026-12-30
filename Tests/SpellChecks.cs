using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Effect scenarios equip their own spell list using the regular player controls.
    internal void ProbeLoadout(params string[] ids){
        bool drafted=Caster.Drafted;
        try{
            Caster.drafter.Drafted=false;
            foreach(var id in ids){
                int i=SpellLists.Index(id);
                if(!AvailablePage(i))throw new Exception("Unavailable fixture spell "+id);
                if(Prepared(id) || ChangePage(i))continue;
                if(!Enumerable.Range(0,Pages.Length).Any(j=>!ids.Contains(Pages[j].id) && SwapPrepared(i,j)))
                    throw new Exception("No preparation for "+id);
            }
        }
        finally{Caster.drafter.Drafted=drafted;}
    }

    internal void ProbeDivine(Action<bool,string> check)
    {
        build=new Progression{XP=355000};
        spells=new SpellState();
        Caster.stances.SetStance(new Stance_Mobile());
        toLearn=unprepared=null;
        for(int n=1;n<=17;n++){
            var path=PathClass.Cleric;
            check(Advance(path,build.NeedsTraining(path)?build.AvailableTrainings(path)[0]:"","",n==3?"Life":"",null),"Life cleric "+n);
        }
        int unlocked=Enumerable.Range(0,Pages.Length).Count(i=>AvailablePage(i) && Pages[i].rank>1);
        ProbeLoadout("spare","guidance","sacred");
        int initial=Actions().Count(a=>a.Kind==TrayKind.Spells);
        check(NewPages==0 && unlocked>=25 && DivineRank==9 && initial>=8 &&
            !TryArmor() && !AvailablePage(0) && Preparation.Total==19,"Cleric access and preparation");
        check(Caster.Drafted && !ChangePage(2) && !ChangePage(DivineIndex("massWord")) &&
            Learned(DivineIndex("massWord")),"Drafted Cleric knows their list but cannot prepare");
        ProbeLoadout("word","cure","bless","restore","massWord","massCure","heal","regenerate","massHeal",
            "holyAura","deathWard","food","repose","antidote","greater","revivify","raise","resurrect","trueReturn");
        check(!ChangePage(DivineIndex("cure")) && Prepared("cure"),"Drafted Cleric cannot store a spell");
        check(Preparation.Used==19 && Prepared("lifePrayer") && Prepared("guidance") && Cantrips.Used==3,"Domain magic is free and cantrips have their own pool");
        var wound=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Cut"),Caster,Caster.RaceProps.body.corePart);
        wound.Severity=4;
        Caster.health.AddHediff(wound);
        var stab=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Stab"),Caster,Caster.RaceProps.body.corePart);
        stab.Severity=3;
        Caster.health.AddHediff(stab);
        check(CanStabilize(wound) && CanStabilize(stab),"Two distinct bleeding wounds before Spare the Dying");
        check(BeginSpell("spare",0,Caster) && ReleaseSpell() && wound.Severity==4 && !CanMend("spare",Caster),"Stabilize without erasing cut");
        check(stab.Severity==3 && wound.TryGetComp<HediffComp_TendDuration>()?.IsTended==true &&
            stab.TryGetComp<HediffComp_TendDuration>()?.IsTended==true,"One cast tends both wounds and preserves severity");
        Caster.health.RemoveHediff(stab);
        check(BeginSpell("word",1,Caster) && SlotsLeft(1)==3,"Reserve healing slot");
        CancelCast();
        check(SlotsLeft(1)==4 && BeginSpell("word",1,Caster),"Interrupted heal refund");
        Caster.health.RemoveHediff(wound);
        check(!ReleaseSpell() && SlotsLeft(1)==4,"Refund after simultaneous healing");
        var bruise=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Bruise"),Caster,Caster.RaceProps.body.corePart);
        bruise.Severity=4;
        Caster.health.AddHediff(bruise);
        SetMode("word",AutoMode.Eager);
        check(PersonalPaused && !AutoDivine(),"Pause prevents healing");
        PersonalPaused=false;nextTriage=0;
        check(AutoDivine() && spells.cast=="word" && ReleaseSpell() && SlotsLeft(1)==3 && WorstWound(Caster)==null,"Automatic healing spends one slot");
        SetMode("word",AutoMode.Off);
        foreach(string id in new[]{"cure","massWord","massCure","heal","regenerate","massHeal"}){
            var cut=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("Bruise"),Caster,Caster.RaceProps.body.corePart);
            cut.Severity=3;
            Caster.health.AddHediff(cut);
            int rank=Pages[DivineIndex(id)].rank;
            int left=SlotsLeft(rank);
            check(BeginSpell(id,rank,Caster) && ReleaseSpell() && WorstWound(Caster)==null &&
                SlotsLeft(rank)==left-1,"Release "+id);
        }
        check(regenerationTicks==1800,"Regeneration applied");
        TickMending(1800);
        check(regenerationTicks==0,"Regeneration expires");
        var food=HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("FoodPoisoning"),Caster);
        Caster.health.AddHediff(food);
        check(BeginSpell("restore",2,Caster) && ReleaseSpell() && !Caster.health.hediffSet.hediffs.Contains(food),"Remove food poisoning");
        check(BeginSpell("holyAura",8,Caster) && ReleaseSpell(),"Cast holy aura");
        var bullet=new DamageInfo(DamageDefOf.Bullet,12);
        bool protectedHit=false;
        DivineGuard(ref bullet,ref protectedHit);
        check(!protectedHit && bullet.Amount==6,"Holy Aura halves damage");
        holyEnd=0;
        check(BeginSpell("deathWard",4,Caster) && ReleaseSpell(),"Cast death ward");
        var hit=new DamageInfo(DamageDefOf.Bullet,25);
        bool stopped=false;
        DivineGuard(ref hit,ref stopped);
        check(!stopped && deathEnd>PowerTick,"Keep Death Ward until injury resolution");
        deathEnd=0;
        check(BeginSpell("bless",1,Caster) && ReleaseSpell() && BlessBonus==3 && !Eligible("bless",Caster),"Bless does not stack");
        blessEnd=0;divineReady=null;
        float work=Caster.GetStatValue(StatDefOf.WorkSpeedGlobal);
        check(BeginSpell("guidance",0,Caster) && ReleaseSpell() &&
            Math.Abs(Caster.GetStatValue(StatDefOf.WorkSpeedGlobal)-work*1.25f)<.01f,"Guidance changes vanilla work speed");
        guidanceUntil=0;
        int Meals()=>Caster.Map.listerThings.ThingsOfDef(ThingDefOf.MealSimple).Sum(t=>t.stackCount);
        int meals=Meals();
        check(BeginSpell("food",3,Caster) && ReleaseSpell() && Meals()==meals+3,"Create three simple meals");
        Invalidate();
    }

    // Fast-forward a completed warmup only in the isolated probe.
    internal bool ProbeArmor() => TryArmor() && ReleaseSpell();

    internal void CheckLoadedSlot(Action<bool,string> check){
        check(spells.Used(1)==1 && spells.returns[1][0]>PowerTick && spells.returns[1][0]<=PowerTick+SlotDay,
            "Loaded slot retains its deadline");
    }
    void ProbeSlotTimers(Action<bool,string> check){
        check(RecoveryRequirement(true,.5f,null)==null && RecoveryRequirement(true,1,RestCategory.Rested)==null,
            "Sleepless and rested casters both qualify");
        check(RecoveryRequirement(true,.49f,null)!=null && RecoveryRequirement(false,1,RestCategory.Rested)!=null &&
            RecoveryRequirement(true,1,RestCategory.Tired)!=null,"Consciousness, sleep and fatigue hold due slots");
        int now=PowerTick;
        spells=new SpellState();
        PaySlot(1);
        spells.Spend(1,now+SlotDay+7500);
        PaySlot(2);
        check(!HasDueSlot(now+SlotDay-1) && HasDueSlot(now+SlotDay) && SlotForecast.Contains("24h"),"Separate 24-hour timers");
        ReturnSlots(now+SlotDay,false);
        check(spells.Used(1)==2 && spells.Used(2)==1,"Tired caster keeps debt");
        ReturnSlots(now+SlotDay+250,true);
        check(spells.Used(1)==1 && spells.Used(2)==0 && !HasDueSlot(now+SlotDay+7499),"Only mature slots return");
        ReturnSlots(now+SlotDay+7500,true);
        check(spells.Used(1)==0,"Later slot returns on its own schedule");
        spells.Spend(1,now+500);
        PaySlot(1);
        Recover();
        check(spells.Used(1)==1 && spells.returns[1][0]==now+500 && spells.arcaneDue==now+SlotDay,"Arcane Recovery cancels the longest wait");
        ReturnSlots(now+500,true);
        check(spells.Used(1)==0 && recovered,"Arcane Recovery independent of natural returns");
        ReturnSlots(now+SlotDay,true);
        check(!recovered,"Arcane Recovery resets after one day");
        spells=new SpellState();
    }

    internal void ProbeSpells(Action<bool,string> check)
    {
        var old = (build,spells,origin,armorUntil,spellReady,spent,reactionUntil);
        var automation = (policies,reserves,pausedAutomation);
        var stance = Caster.stances.curStance;
        bool drafted = Caster.Drafted;
        try
        {
            build = new Progression { XP=355000 };
            spells = new SpellState();
            policies = null;
            reserves = null;
            Caster.drafter.Drafted = true;
            Caster.stances.SetStance(new Stance_Mobile());
            pausedAutomation = false;
            armorUntil = reactionUntil = 0;
            for (int i=1;i<=3;i++)
                if (!build.Take(PathClass.Wizard,i==1?"Scholarship":"","",i==3?"Evocation":""))
                    throw new Exception("Spell probe wizard allocation");
            check(SpellDamage(true)==20 && SpellDamage(false)>=13,"Evocation ray damage and Fire Bolt scaling");
            check(MaxSlots==6 && SlotsLeft(1)==4 && SlotsLeft(2)==2,"Wizard shared ranks 1 and 2");
            ProbeSlotTimers(check);
            spent=5;
            spellReady=PowerTick+60;
            MigrateCharges();
            MigrateCharges();
            check(SlotsLeft(1)==0 && SlotsLeft(2)==1 && spells.rayReady==PowerTick+60,"Legacy debt and cooldown applied once");
            spells=new SpellState();
            build.Take(PathClass.Cleric,"","");
            build.Take(PathClass.Cleric,"","");
            check(SlotsLeft(3)==2 && !SpellActions().Any(a=>a.Id=="haste") &&
                SpellActions().Any(a=>a.Id=="ray3"),"Shared capacity permits upcasts but not premature Haste");
            build.Take(PathClass.Wizard,"","");
            build.Take(PathClass.Wizard,"","");
            check(BeginSpell("haste",3) && SlotsLeft(3)==2 && !TryArmor(),"One pending spell reservation");
            CancelCast();
            check(!CastingSpell && SlotsLeft(3)==3 && BeginSpell("haste",3) && ReleaseSpell() &&
                Hasted && PowerFactor("MoveSpeed")==2 && PowerFactor("MeleeCooldownFactor")==.5f,"Haste release and speed");
            EndConcentration();
            check(!Hasted && SlotsLeft(3)==2 && !BeginSpell("haste",3),"Concentration end retains cost and cooldown");
            check(ShieldMinimum(24)==1 && ShieldMinimum(16)==2 && ShieldMinimum(12)==3 &&
                ShieldMinimum(11)==4 && Reserve("shield") && Mode("shield")==AutoMode.Off,"Shield sensitivity and defaults");
            SetMode("shield",AutoMode.Balanced);
            armorUntil=PowerTick+100;
            var incoming=new DamageInfo(DamageDefOf.Bullet,15);
            Absorb(ref incoming,out bool stopped);
            ShieldHit(ref incoming,ref stopped,true);
            check(!stopped && incoming.Amount==15 && SlotsLeft(1)==4,"Mage Armor leaves incoming damage for the armor pass");
            incoming = new DamageInfo(DamageDefOf.Bullet,16);
            ShieldHit(ref incoming,ref stopped,true);
            check(stopped && spells.shield==32 && SlotsLeft(1)==3,"Auto Shield absorbs triggering hit");
            spells.shield=0;
            spells.shieldReady=reactionUntil=0;
            while(spells.Used(1)<3)PaySlot(1);
            incoming = new DamageInfo(DamageDefOf.Bullet,30);
            stopped=false;
            ShieldHit(ref incoming,ref stopped,true);
            check(!stopped && incoming.Amount==30 && SlotsLeft(1)==1,"Reserve last prevents automatic Shield");
            check(RaiseShield() && SlotsLeft(1)==0 && reactionUntil==PowerTick+360 &&
                spells.shieldReady==PowerTick+720 && !RaiseShield(),"Manual Shield spends final slot once");
            var shot = new DamageInfo(DamageDefOf.Bullet,54);
            Absorb(ref shot,out bool blocked);
            check(!blocked && shot.Amount==6 && !Shielded,"Shield exhausts exactly 48 damage");
            Recover();
            Recover();
            check(recovered && spells.Used(3)==0 && SlotsLeft(1)==0,"Arcane Recovery restores highest eligible rank once");
        }
        finally
        {
            (build,spells,origin,armorUntil,spellReady,spent,reactionUntil)=old;
            (policies,reserves,pausedAutomation)=automation;
            Caster.drafter.Drafted=drafted;
            if(Caster.stances.curStance!=stance)Caster.stances.SetStance(stance);
            Invalidate();
        }
    }
}
