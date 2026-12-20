using System;
using System.Linq;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeMartialMagic(Action<bool,string> check)
    {
        var saved=(build,spells,toLearn,unprepared,spellBuild,spellLevel,sources);
        var oathState=(oathEnd,oathPulse);
        var timers=(steedEnd,smiteEnd,feyGiftDue,handDistractionEnd,markEnd,markedFoe);
        void Select(C c,string sub,int n)
        {
            build=new Progression{XP=355000};
            spells=new SpellState();
            toLearn=unprepared=null;
            for(int rank=1;rank<=n;rank++){
                string training=build.NeedsTraining(c)?build.AvailableTrainings(c)[0]:"";
                string style=c==C.Fighter && rank==1?Progression.Styles[0]:"";
                var prior=SpellSources;
                if(!build.Take(c,training,style,rank==3?sub:""))
                    throw new InvalidOperationException($"Rejected {c} {sub} {rank}");
                UnlockPages(prior);
            }
        }
        bool Has(string id)=>AvailablePage(SpellLists.Index(id));
        try{
            oathEnd=oathPulse=0;
            steedEnd=smiteEnd=feyGiftDue=handDistractionEnd=markEnd=markedFoe=0;
            Select(C.Fighter,"Eldritch Knight",7);
            check(Has("ray") && !Has("haste") && CanWeave("bolt") && !CanWeave("ray"),"War Magic respects fighter level");
            Select(C.Fighter,"Eldritch Knight",18);
            check(CanWeave("ray") && !Has("door"),"Improved War Magic before fourth-rank spells");
            markEnd=PowerTick+600;
            markedFoe=Caster.thingIDNumber;
            check(MartialSpellDC(Caster)==3 && MartialSpellDC(Caster)==0,"Eldritch Strike applies once");
            Select(C.Fighter,"Psi Warrior",18);
            check(HandLimit==25 && Has("hand") && !Has("bolt") && !Has("shield"),"Telekinetic Master grants only Mage Hand");
            Select(C.Rogue,"Arcane Trickster",13);
            check(HandLimit==10 && Has("hand") && Has("haste") && !Has("door"),"Legerdemain and third-caster limits");
            handDistractionEnd=PowerTick+600;
            check(MartialSpellDC(Caster)-MartialSpellDC(Caster)==2,"Versatile Trickster applies once");
            Select(C.Bard,"Lore",6);
            check(Has("shield") && Has("spirits") && !Has("bolt"),"Lore discoveries before Magical Secrets");
            Select(C.Bard,"Valor",10);
            check(Has("bolt") && Has("cure") && Has("web") && !Has("heal"),"Magical Secrets respects bard level");
            Select(C.Druid,"Stars",3);
            check(Has("guiding") && Has("word") && !Has("shield"),"Star Map");
            Select(C.Ranger,"Fey Wanderer",11);
            int slots=SlotsLeft(3);
            check(Has("misty") && Has("fey") && !CanCarryPassenger("misty") &&
                GiftCast("fey",3,false)!=null && GiftCast("fey",3,true)!=null &&
                GiftCast("fey",3,false)==null && SlotsLeft(3)==slots,"Free Fey Reinforcements once per day");
            Select(C.Ranger,"Fey Wanderer",15);
            check(CanCarryPassenger("misty") && Has("door"),"Misty Wanderer passenger");
            Select(C.Paladin,"Oath of Vengeance",9);
            check(Has("haste") && Has("hold") && !Has("door") && !Has("bolt"),"Oath list and half-caster ranks");
            check(MartialMagicActions().Any(a=>a.Id=="paladinSmite") &&
                MartialMagicActions().Any(a=>a.Id=="faithfulSteed"),"Paladin martial controls");
            float speed=PowerFactor("MoveSpeed"),carry=PowerFactor("CarryingCapacity");
            steedEnd=PowerTick+SlotDay;
            check(Math.Abs(PowerFactor("MoveSpeed")-speed*(DragonRiding.Available?1f:1.35f))<.0001f &&
                Math.Abs(PowerFactor("CarryingCapacity")-carry*(DragonRiding.Available?1f:1.5f))<.0001f,"Spirit mount bonuses");
            steedEnd=0;
            foreach(var sub in ClassCatalog.Options(C.Paladin)){
                Select(C.Paladin,sub,20);
                var action=MartialMagicActions().Single(a=>a.Id=="oathPower");
                check(action.Name==OathPower(sub).title && action.Use!=null,"Oath action for "+sub);
                check(HasAura(10) && PaladinSaveBonus>=1 && PaladinFactor("PainShockThreshold")>=1.15,"Shared Paladin aura");
                check(HasAura(7,sub),"Subclass aura for "+sub);
                int bonus=PaladinSaveBonus;
                oathEnd=PowerTick+3600;
                check(sub switch{
                    GloryOath=>PaladinSaveBonus==bonus+5 && PaladinFactor("MoveSpeed")>=1.12,
                    AncientsOath=>AncientsWard && PaladinFactor("MeleeCooldownFactor")==.6,
                    VengeanceOath=>PaladinFactor("IncomingDamageFactor")==.65,
                    _=>PaladinFactor("StaggerDurationFactor")==.8
                },"Active oath modifiers for "+sub);
                oathEnd=0;
            }
        }
        finally{
            (oathEnd,oathPulse)=oathState;
            (build,spells,toLearn,unprepared,spellBuild,spellLevel,sources)=saved;
            (steedEnd,smiteEnd,feyGiftDue,handDistractionEnd,markEnd,markedFoe)=timers;
            Invalidate();
        }
    }
}
