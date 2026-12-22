using System;
using System.Linq;
using C=RimDND.PathClass;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeNatureDefense(Action<bool,string> check){
        var shelter=(natureReady,sanctuaryMap,sanctuaryCenter,sanctuaryDraw);
        var old=(build,usedCharges,lastRageContact,constellation,circleEnd,temporary,tempFlash);
        void Train(C c,string path,int rank){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(c,build.NeedsTraining(c)?build.AvailableTrainings(c).First():"","",i==3?path:""))
                    throw new Exception("Nature defense training "+c+i);
            Invalidate();
        }
        try{
            usedCharges=null;
            Train(C.Druid,"Land",20);
            int max=HeroCapacity(C.Druid);
            SpendCharge("shape",max,max);
            lastRageContact=PowerTick;
            RecoverArchdruid();
            check(ShapeLeft==0,"Archdruid cannot recharge during combat");
            lastRageContact=-1;
            RecoverArchdruid();
            RecoverArchdruid();
            check(ShapeLeft==1,"Archdruid restores only one empty use");
            temporary=null;
            natureReady=null;
            check(!PlaceSanctuary(Caster.Position+new Verse.IntVec3(13,0,0)) && ShapeLeft==1,
                "Sanctuary rejects out-of-range ground without spending Wild Shape");
            check(PlaceSanctuary(Caster.Position) && ShapeLeft==0 && SanctuaryUntil()==PowerTick+1800 &&
                Protection().Factor(D.Piercing)==.5f && TempHP==0,"Sanctuary spends Wild Shape for area protection");
            RestoreCharge("shape",1);
            check(!PlaceSanctuary(Caster.Position) && ShapeLeft==1,"Sanctuary cannot refresh during cooldown");
            sanctuaryCenter=Caster.Position+new Verse.IntVec3(5,0,0);
            check(SanctuaryUntil()==0,"Sanctuary excludes occupants beyond four cells");
            sanctuaryCenter=Caster.Position;
            if(natureReady!=null)natureReady["natureSanctuary"]=PowerTick;
            check(SanctuaryUntil()==0,"Sanctuary expires after thirty seconds");
            Train(C.Druid,"Sea",10);
            constellation="seaWrath";
            circleEnd=PowerTick+1800;
            var shield=Protection();
            check(shield.Factor(D.Cold)==.5f && shield.Factor(D.Spell|D.Thunder)==.5f &&
                shield.Factor(D.Lightning)==.5f,"Stormborn protects against three storm types");
            circleEnd=PowerTick;
            var lines=new System.Collections.Generic.List<string>();
            Protection(lines);
            check(!lines.Any(s=>s.StartsWith("Stormborn")),"Stormborn expires with Wrath");
            Train(C.Cleric,"Light",17);
            check(CoronaSpell("sacred") && CoronaSpell("fireball") && !CoronaSpell("iceStorm"),
                "Corona of Light filters by spell damage type");
        }finally{
            (natureReady,sanctuaryMap,sanctuaryCenter,sanctuaryDraw)=shelter;
            (build,usedCharges,lastRageContact,constellation,circleEnd,temporary,tempFlash)=old;
            Invalidate();
        }
    }
}
