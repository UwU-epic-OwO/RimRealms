using System;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeGuard(Action<bool,string> check){
        var state=(build,defenseReady,shiftReady,markedPrey,markUntil,hunterWindows);
        void Train(C path,int rank,string sub){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(path,i==1?Progression.Trainings(path)[0]:"",path==C.Fighter && i==1?"Dueling":"",i==3?sub:""))
                    throw new Exception("Guard training "+sub+i);
            Invalidate();
        }
        try{
            Train(C.Fighter,9,"Battle Master");
            check(DiePower==8,"Battle Master begins with d8");
            Train(C.Fighter,10,"Battle Master");
            check(DiePower==10 && ParryPower==30+2*GuardDex,"Improved Superiority raises Precision Attack and Parry");
            Train(C.Fighter,14,"Psi Warrior");
            check(FieldRange==10,"Protective Field base range");
            Train(C.Fighter,15,"Psi Warrior");
            check(FieldRange==20,"Bulwark of Force doubles field range");
            defenseReady=0;
            shiftReady=PowerTick+360;
            Train(C.Fighter,16,"Psi Warrior");
            check(TechniqueProtection()==.85f,"Tactical Shift base protection");
            Train(C.Fighter,17,"Psi Warrior");
            check(TechniqueProtection()==.65f,"Unbroken Guard during Tactical Shift");
            shiftReady=PowerTick+180;
            check(TechniqueProtection()==1,"Unbroken Guard ends during recovery");
            Train(C.Ranger,7,"Hunter");
            hunterWindows=null;
            markedPrey=Caster;
            markUntil=PowerTick+360;
            var other=new Pawn();
            check(HunterGuard(Caster)==1 && HunterGuard(other)==1 && HunterGuard(Caster)==.6f,
                "Multiattack Defense tracks each attacker independently");
            hunterWindows[Caster.thingIDNumber]=PowerTick;
            check(HunterGuard(Caster)==1,"Multiattack Defense expires at three seconds");
            Train(C.Ranger,15,"Hunter");
            check(HunterGuard(Caster)==.3f && HunterGuard(other)==.6f,"Superior defense halves only marked attacks");
            Build.RetrainPick(7,"Escape the Horde");
            Invalidate();
            check(HunterGuard(Caster)==.5f && HunterGuard(other)==1,"Escape the Horde excludes Multiattack Defense");
            markUntil=PowerTick;
            check(HunterGuard(Caster)==1,"Superior defense ends with the mark");
        }
        finally{
            (build,defenseReady,shiftReady,markedPrey,markUntil,hunterWindows)=state;
            Invalidate();
        }
    }
}
