using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    // Compatibility hook for the old smoke test. New actions never issue a legacy surge.
    internal bool TrySurge()
    {
        if (!Ready || Fighter < 2 || surgeReady > PowerTick) return false;
        surgeUntil = PowerTick + 600;
        surgeReady = PowerTick + 15000;
        Invalidate();
        MoteMaker.ThrowText(Caster.DrawPos, Caster.Map, "Action Surge");
        return true;
    }

    internal void ProbeTray(Action<bool,string> check)
    {
        var state=(build,policies,reserves,usedCharges,pausedAutomation,spells,heroReady,heroUntil,
            reactionUntil,armorUntil,rageLimit);
        bool draft=Caster.Drafted;
        var stance=Caster.stances.curStance;
        try{
            Caster.drafter.Drafted=true;
            spells=new SpellState();
            policies=null;reserves=null;usedCharges=null;
            heroReady=heroUntil=null;
            reactionUntil=armorUntil=0;
            SetMode("shield",AutoMode.Balanced);
            void Impact(float amount,float expected){
                var hit=new DamageInfo(DamageDefOf.Bullet,amount);
                PostPreApplyDamage(ref hit,out bool blocked);
                check(Math.Abs((blocked?0:hit.Amount)-expected)<.01,"Impact "+amount+" leaves "+expected);
            }
            AutoPaused=true;
            Impact(20,20);
            check(Mode("shield")==AutoMode.Balanced && SlotsLeft(1)==4,"Auto pause preserves policy");
            AutoPaused=false;
            Impact(5,5);Impact(16,0);Impact(16,0);Impact(16,0);Impact(2,2);
            check(SlotsLeft(1)==3,"Shield pays once and absorbs follow-up");
            spells=new SpellState();reactionUntil=0;
            while(spells.Used(1)<3)PaySlot(1);
            Impact(20,20);
            Actions().Single(a=>a.Id=="shield").Use();
            check(SlotsLeft(1)==0 && Shielded,"Auto holds last slot, manual Shield uses it");
            spells=new SpellState();reactionUntil=0;
            SetMode("armor",AutoMode.Eager);
            check(BeginSpell("armor",1,null,true),"Begin automatic ward");
            AutoPaused=true;
            check(!CastingSpell && SlotsLeft(1)==4 && TryArmor() && ReleaseSpell(),"Pause refunds warmup, manual cast works");
            build=new Progression{XP=355000};
            build.Take(PathClass.Barbarian,"Athletics","");
            check(TryHero(PathClass.Barbarian) && Raging && Charges("rage",2)==1,"Rage spends charge");
            EndRage();
            check(!Raging&&!TryHero(PathClass.Barbarian),"Early end keeps cooldown");
            int now=PowerTick;
            ScheduleCharge("rage",now+15500);
            SpendCharge("inspire",1);
            check(SpendCharge("focus",5,4) && !SpendCharge("focus",5,2) && Charges("focus",5)==1,
                "Multi-point costs are atomic");
            heroReady[PathClass.Rogue]=now+15000;
            ReturnCharges(now+14999,true);
            ReturnCharges(now+15000,false);
            check(Charges("rage",2)==0 && !SpendCharge("rage",2) && heroReady.ContainsKey(PathClass.Rogue),
                "Due charges wait for eligibility");
            ReturnCharges(now+15000,true);
            check(Charges("focus",5)==5 && !heroReady.ContainsKey(PathClass.Rogue),"Same-time charges and standalone powers recover");
            check(Charges("rage",2)==1 && Charges("inspire",1)==0,"Only the first short charge returns");
            ScheduleCharge("rage",now+16000);
            RestoreCharge("rage",1);
            ReturnCharges(now+15500,true);
            check(Charges("rage",2)==2,"Partial refunds preserve the earliest return");
            ReturnCharges(now+SlotDay,true);
            check(Charges("inspire",1)==1,"Long charge returns after 24 hours");
        }finally{
            (build,policies,reserves,usedCharges,pausedAutomation,spells,heroReady,heroUntil,
                reactionUntil,armorUntil,rageLimit)=state;
            Caster.drafter.Drafted=draft;
            Caster.stances.curStance=stance;
            Invalidate();
        }
    }
    internal void TrayBuild(Action<bool,string> check)
    {
        build=new Progression{XP=355000};
        foreach(var path in new[]{PathClass.Fighter,PathClass.Cleric,PathClass.Wizard,PathClass.Barbarian}){
            int count=path==PathClass.Wizard?5:path==PathClass.Barbarian?1:3;
            for(int n=1;n<=count;n++){
                string sub=path==PathClass.Fighter?"Battle Master":path==PathClass.Cleric?"War":"Evocation";
                check(build.Take(path,build.NeedsTraining(path)?build.AvailableTrainings(path)[0]:"",
                    n==1&&path==PathClass.Fighter?"Dueling":"",n==3?sub:"",
                    path==PathClass.Fighter&&n==3?"Parry":null),"Tray preview "+path+" "+n);
            }
        }
        AutoPaused=false;
        heroReady=heroUntil=null;usedCharges=null;spells=new SpellState();
        surgeUntil=surgeReady=armorUntil=0;
        SetReserve("shield",true);SetMode("lunge",AutoMode.Balanced);
        foreach(string id in new[]{"lunge","precision"})Actions().First(a=>a.Id=="learn."+id).Use();
        check(Actions().Any(a=>a.Id=="lunge") && ManeuversToLearn==0,"Learn maneuvers");
        Invalidate();
    }
}
