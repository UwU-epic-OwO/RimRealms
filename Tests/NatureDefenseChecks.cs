using System;
using System.Linq;
using C=RimDND.PathClass;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeNatureDefense(Action<bool,string> check){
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
            GrantSanctuary(Caster);
            check(TempHP==14 && temporary.end==PowerTick+1800,"Land's Aid grants temporary HP");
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
            (build,usedCharges,lastRageContact,constellation,circleEnd,temporary,tempFlash)=old;
            Invalidate();
        }
    }
}
