using System;
using System.Linq;
using System.Reflection;
using Verse;
using RimWorld;
using C=RimDND.PathClass;
namespace RimDND;

public sealed partial class OriginComp
{
    void BondClass(C type,int levels,bool tough=false){
        build=new Progression{XP=355000};
        spells=new SpellState();
        toLearn=unprepared=null;sustainedSpells=null;
        divineReady=null;
        for(int n=1;n<=levels;n++){
            if(!build.Take(type,n==1?Progression.Trainings(type)[0]:"","",
                n==3?(type switch {C.Wizard=>"Evocation",C.Druid=>"Moon",C.Cleric=>"Life",_=>"Fiend"}):"",null,tough && n==4?"Tough":""))
                throw new Exception("Casting class "+type+n);
        }
        Invalidate();
    }
    internal void SaveBonds(Action<bool,string> check){
        BondClass(C.Wizard,7);
        build.XP=0;
        ToggleBond("fey");
        check(BeginSpell("fey",3,Caster) && ReleaseSpell() && fey.Sustained,"Long-term Fey");
        GameDataSaveLoader.SaveGame("BondCheck");
    }
    internal void ReloadBonds(Action<bool,string> check){
        check(Sustain("fey") && HasFey && fey.Sustained && HeldSlots(3)==1 &&
            SlotsLeft(3)==Capacity(3)-1 && spells.Used(3)==0,"Saved summon, preference and held slot");
        fey.Dissolve();
        check(HeldSlots(3)==0 && spells.returns[3].Single()==PowerTick+SlotDay,"Dismiss after reload starts 24h recovery");
    }
    internal void ProbeBonds(Action<bool,string> check){
        var state=(build,spells,toLearn,unprepared,divineReady,sustainedSpells);
        try{
            Caster.stances.SetStance(new Stance_Mobile());
            BondClass(C.Wizard,1);
            check(ScaledVitality(null,10,1,1)==50 && ScaledVitality(build,10,1,1)==56 && ScaledVitality(build,1,1,1)>50,"First level adds to the body");
            BondClass(C.Wizard,20);
            check(ScaledVitality(build,10,1,1)==132 && ScaledVitality(build,12,1,1)==152 &&
                ScaledVitality(build,12,1,.5f)==76,"Wizard vitality includes CON and health");
            check(CastProblem("pwk",9,automatic:true)=="Manual player casting only","No automatic killing word");
            BondClass(C.Wizard,20,true);
            check(ScaledVitality(build,12,1,1)==192 && ScaledVitality(build,12,1,.5f)==96,"Tough counted once");
            ToggleBond("fey");
            int left=SlotsLeft(3);
            check(BeginSpell("fey",3,Caster) && SlotsLeft(3)==left-1,"Long-term reserves one during warmup");
            ToggleBond("fey");
            CancelCast();
            check(Sustain("fey") && HeldSlots(3)==0 && SlotsLeft(3)==left,"Cancel releases reservation");
            check(BeginSpell("fey",3,Caster) && ReleaseSpell() && fey.Sustained,"Release into sustained summon");
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(SummonedPawn).GetField("expires",flags).SetValue(fey,PowerTick);
            typeof(SummonedPawn).GetMethod("TickInterval",flags).Invoke(fey,new object[]{1});
            ReturnSlots(PowerTick+SlotDay*2,true);
            check(HasFey && Recoverable==0 && SlotsLeft(3)==left-1 && HeldSlots(3)==1 &&
                SlotForecast.Contains("R3 held"),"No expiry, natural return or Arcane Recovery while held");
            PaySlot(3);
            Recover();
            check(SlotsLeft(3)==left-1 && HeldSlots(3)==1,"Recover only unbound slots");
            fey.Dissolve();
            check(HeldSlots(3)==0 && spells.returns[3].Single()==PowerTick+SlotDay,"Dismiss starts fresh shared timer");
            ToggleBond("earth");
            check(BeginSpell("earth",4,Caster) && ReleaseSpell() && earth.Sustained && HeldSlots(4)==1,"Elemental holds a shared slot");
            earth.Destroy();
            check(earth==null && HeldSlots(4)==0 && spells.returns[4].Single()==PowerTick+SlotDay,"Direct destruction starts one cooldown");
            ToggleBond("earth");
            BondClass(C.Warlock,9);
            ToggleBond("fey");
            check(BeginSpell("fey",3,Caster) && ReleaseSpell() && PactLeft(1)==1 && PactUsed==0 &&
                CunningProblem!=null && HeldSlots(3,true)==1,"Sustained Pact slot excludes Cunning");
            fey.Kill(null);
            check(HeldSlots(3,true)==0 && spells.pactDue.Single()==PowerTick+SlotDay/4,"Pact loss starts six hour timer");
            ReturnSlots(PowerTick+SlotDay/4,true);
            check(PactLeft(1)==2,"Pact slot recovers normally");
        }finally{
            fey?.Dissolve();
            if(HasEarth)earth.Dissolve();
            (build,spells,toLearn,unprepared,divineReady,sustainedSpells)=state;
            Invalidate();
        }
    }
}
internal sealed partial class CharacterSheet{
    internal static void ShowFey(Pawn p)=>BookFor(p).ShowSchool("Conjuration","fey");
}
