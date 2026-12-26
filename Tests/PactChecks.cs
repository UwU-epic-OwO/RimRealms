using System;
using System.Linq;
using C = RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbePact(Action<bool,string> check)
    {
        var state=(build,spells,heroUntil,divineReady);
        var patronState=(usedCharges,temporary,freeStepEnd);
        void Advance(int level,string patron="Fiend")
        {
            while(build.Level<level){
                build.XP=build.Cost;
                if(!build.Take(C.Warlock,build.Level==0?build.AvailableTrainings(C.Warlock).First():"","",
                    build.Level==2?patron:""))throw new InvalidOperationException("Pact probe setup");
            }
        }
        try{
            build=new Progression();
            spells=new SpellState();
            heroUntil=null;
            divineReady=null;
            usedCharges=null;
            temporary=null;freeStepEnd=0;
            Advance(1);
            check(MaxSlots==1 && PactTier==1 && Capacity(1)==0 && PactAvailable("falseLife",1),"Separate first Pact slot");
            Advance(9);
            check(Enumerable.Range(3,7).Where(r=>OfferRank("fireball",r)).SequenceEqual(new[]{5}),
                "Fiend upcasting lists the one effective pact tier");
            check(PreviewSpellRank("fireball",3)==5 && PactUsed==0,"Pact cooldown preview uses release tier without payment");
            int released=CommitSpell("fireball",3);
            check(released==5 && PactUsed==1 && divineReady["fireball"]==PowerTick+360,
                "Pact upgrade of a third-rank spell has a six-second cooldown");
            PayCast("fireball",3);
            check(!PactAvailable("fireball",5) && OfferRank("fireball",5) && !OfferRank("fireball",3),
                "Spent pact tier remains visible without duplicate rows");
            spells=new SpellState();
            spells.cast="daggers";spells.rank=2;
            check(Slots==1 && CastSlots("blight",4)==1 && PactTier==5,"Pact cast reserves one slot across ranks");
            spells.cast=null;spells.rank=0;
            check(Slots==2 && PayCast("daggers",2)==5 && PactUsed==1 && spells.Used(2)==0,"Pact upcast and release");
            int now=PowerTick;
            ReturnSlots(now+14999,true);
            ReturnSlots(now+15000,false);
            check(PactUsed==1 && HasDueSlot(now+15000),"Pact slot waits for rest after six hours");
            ReturnSlots(now+15000,true);
            check(PactUsed==0 && PactEligible("unseen",1) && !PactEligible("unseen",0) && RayRanks.SequenceEqual(new[]{5}),"Pact slot recovery, rituals and Fiend ray");
            Advance(11);
            check(PactCapacity==3 && CunningLimit==2 && PactAvailable("gate",6) &&
                !PactAvailable("teleport",7) && !PactAvailable("daggers",6),"Native Arcana only");
            PayCast("gate",6);
            Advance(17);
            check(MaxSlots==8 && Slots==7 && !PactAvailable("gate",6) && PactAvailable("sun",8) &&
                PactAvailable("trueReturn",9),"Independent Arcanum ranks");
            PayCast("teleport",7);
            PayCast("door",4);
            ReturnSlots(now+15000,true);
            check(PactUsed==0 && Slots==6 && !PactAvailable("teleport",7),"Short recovery leaves Arcana spent");
            ReturnSlots(now+60000,true);
            check(Slots==8 && PactAvailable("gate",6),"Daily Arcanum recovery");
            Advance(20);
            check(CunningLimit==4,"Eldritch Master restores all Pact slots");
            build=new Progression();
            spells=new SpellState();
            Advance(3,"Archfey");
            int before=Charges("feySteps",Math.Max(1,SaveMod(Ability.CHA)));
            check(GiftCast("misty",2,false)!=null && GiftCast("misty",2,false)!=null &&
                Charges("feySteps",before)==before,"Fey previews never spend charges");
            PayCast("misty",2);
            check(PactUsed==0 && Charges("feySteps",before)==before-1 && TempHP==8,"Free Misty Step grants temporary HP");
            build=new Progression();
            Advance(10,"Great Old One");
            check(MentalCast("hold") && !MentalCast("blight") &&
                Protection().Factor(DamageFamily.Psychic)==.5f,"Great Old One mental casting and Thought Shield");
            build=new Progression();
            spells=new SpellState();
            Advance(3);
            build.XP=build.Cost;
            check(build.Take(C.Wizard,"","") && Capacity(1)==2,"Multiclass uses separate slot tables");
            PayCast("falseLife",1);
            PayCast("falseLife",1);
            check(PactUsed==2 && SlotsLeft(1)==2 && Recoverable==0,"Pact takes priority over shared slots");
            PayCast("falseLife",1);
            check(PactUsed==2 && SlotsLeft(1)==1,"Eligible spell falls back to shared slot");
        }finally{
            (usedCharges,temporary,freeStepEnd)=patronState;
            (build,spells,heroUntil,divineReady)=state;
        }
    }
}
