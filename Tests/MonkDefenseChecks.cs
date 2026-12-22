using System;
using RimWorld;
using Verse;
using C=RimDND.PathClass;
using D=RimDND.DamageFamily;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeMonkDefense(Action<bool,string> check)
    {
        var state=(build,usedCharges,defenseReady,deflectReady,deflectUntil,reactionUntil,
            shadowReady,shadowAttack,elementIndex,attunedHits,heroUntil);
        void Train(int ranks,string path="Warrior of the Elements"){
            build=new Progression{XP=355000};
            for(int i=1;i<=ranks;i++)
                if(!build.Take(C.Monk,i==1?Progression.Trainings(C.Monk)[0]:"","",i==3?path:""))
                    throw new Exception("Monk defense "+path+i);
            Invalidate();
        }
        try{
            usedCharges=null;
            heroUntil=null;
            defenseReady=deflectReady=reactionUntil=0;
            Train(12);
            deflectUntil=PowerTick+180;
            var force=new DamageInfo(DamageDefOf.Blunt,14,instigator:Caster);
            bool absorbed=false;
            using(TypedResistance.Spell(Caster,Caster,force.Def,"psiStrike")){
                var family=TypedDamage(ref force,ref absorbed);
                check(family==D.Force && !Deflect(ref force,family),"Blunt force damage needs Deflect Energy");
                Train(13);
                var burn=new DamageInfo(DamageDefOf.Burn,14);
                check(!Deflect(ref burn,D.Fire),"Ambient burns preserve Deflect Energy");
                check(Deflect(ref force,family) && force.Amount==0 && reactionUntil==PowerTick+360,
                    "Deflect Energy uses the shared reaction");
            }
            Train(17);
            attunedHits=true;
            for(elementIndex=0;elementIndex<3;elementIndex++){
                D family=TypedResistance.Family(ElementWound);
                check(Protection().Factor(family)==.5f && ResistanceSummary.Contains("Elemental Epitome"),
                    "Elemental Epitome follows "+family);
            }
            elementIndex=0;
            attunedHits=false;
            check(!ResistanceSummary.Contains("Elemental Epitome"),"Attunement off removes Elemental Epitome");
            Train(18);
            attunedHits=true;
            int focus=Charges("focus",TechniqueCapacity(Defense));
            check(StartTechnique(Defense) && Charges("focus",TechniqueCapacity(Defense))==focus-1,
                "Superior Defense spends one Focus");
            check(Protection().Factor(D.Fire)*TechniqueProtection(D.Fire)==.5f &&
                Protection().Factor(D.Piercing)*TechniqueProtection(D.Piercing)==.5f &&
                TechniqueProtection(D.Force)==.65f,"Superior Defense avoids double resistance and excludes force");
            defenseReady=PowerTick+180;
            check(!SuperiorDefense && TechniqueProtection(D.Piercing)==1,"Superior Defense expires before recovery");
            Train(17,"Warrior of Shadow");
            shadowReady=PowerTick+180;
            shadowAttack=Caster.LastAttackTargetTick;
            check(ShadowHidden==DimCell,"Cloak of Shadows checks darkness during Shadow Step recovery");
            shadowAttack=int.MinValue;
            check(!ShadowHidden,"A later attack breaks Cloak of Shadows");
            shadowAttack=Caster.LastAttackTargetTick;
            shadowReady=PowerTick;
            check(!ShadowHidden,"Cloak of Shadows expires with Shadow Step recovery");
        }finally{
            (build,usedCharges,defenseReady,deflectReady,deflectUntil,reactionUntil,
                shadowReady,shadowAttack,elementIndex,attunedHits,heroUntil)=state;
            Invalidate();
        }
    }
}
