using System;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbePaths(Action<bool,string> check){
        var old=(build,heroUntil,usedCharges,pausedAutomation,temporary,rageLimit,focusSpent,zealReady,godsReady,travelReady);
        var stats=(inspiration,inspiredUntil);
        var pos=Caster.Position;
        void Train(string sub){
            build=new Progression{XP=355000};
            for(int n=1;n<=14;n++)if(!build.Take(C.Barbarian,n==1?Progression.Trainings(C.Barbarian)[0]:"","",n==3?sub:""))
                throw new Exception("Path training "+sub+n);
            heroUntil=new(){[C.Barbarian]=PowerTick+1800};
            rageLimit=PowerTick+3600;
            StartPathRage();
            Invalidate();
        }
        try{
            pausedAutomation=false;
            usedCharges=null;
            zealReady=godsReady=travelReady=0;
            Caster.stances.SetStance(new Stance_Mobile());
            Train("World Tree");
            check(PathActions().Count()==4 && TempHP==40,"World Tree kit and Rage ward");
            var hit=new DamageInfo(DamageDefOf.Bullet,48);
            bool absorbed=false;
            SpendTemp(ref hit,ref absorbed);
            check(hit.Amount==8 && TempHP==0,"Vitality spends only remaining ward");
            var cell=Arrivals(pos,3,false).First(c=>GroundTarget("misty",c));
            check(TravelTree(cell) && Caster.Position==cell && !TravelTree(pos),"Travel Along the Tree and cooldown");
            Transport(Caster,pos);
            Train("Zealot");
            check(PathActions().Count()==5 && GodsCapacity==6,"Zealot kit and pool");
            check(!RollSave(Caster.thingIDNumber,"Test",Ability.STR,1000,"Fanatical Focus") && focusSpent && !TryFanaticalFocus(),"One failed save reroll per Rage");
            var strike=new DamageInfo(DamageDefOf.Blunt,35);
            bool blocked=false;
            ReactToHit(ref strike,ref blocked);
            check(!blocked && zealReady==0,"Rage of the Gods waits for a fatal wound");
            var wound=(Hediff_Injury)HediffMaker.MakeHediff(HediffDef.Named("Cut"),Caster,Caster.RaceProps.body.corePart);
            wound.Severity=4;
            Caster.health.AddHediff(wound);
            try{
                check(GodsHeal() && !GodsHeal() && Charges("godsHeal",GodsCapacity)==5 && usedCharges.Any(x=>x.pool=="godsHeal" && x.due==PowerTick+SlotDay),"Warrior of the Gods healing and rolling recovery");
            }finally{if(Caster.health.hediffSet.hediffs.Contains(wound))Caster.health.RemoveHediff(wound);}
            inspiredUntil=0;
            var allies=ZealAllies().Select(a=>(a,a.inspiration,a.inspiredUntil)).ToArray();
            try{
                check(ZealPresence() && inspiration==30 && inspiredUntil==PowerTick+720 && !ZealPresence(),"Zealous Presence uses one daily charge");
            }finally{foreach(var (ally,power,end) in allies){ally.inspiration=power;ally.inspiredUntil=end;ally.Invalidate();}}
        }finally{
            if(Caster.Position!=pos)Transport(Caster,pos);
            (build,heroUntil,usedCharges,pausedAutomation,temporary,rageLimit,focusSpent,zealReady,godsReady,travelReady)=old;
            (inspiration,inspiredUntil)=stats;
            Invalidate();
        }
    }
}
