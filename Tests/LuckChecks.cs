using System;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeLuck(Action<bool,string> check){
        var state=(build,usedCharges,pausedAutomation,reactionUntil,omenEnabled,strokeEnabled);
        void Train(PathClass c,string sub,int rank){
            build=new Progression{XP=355000};
            for(int i=1;i<=rank;i++)
                if(!build.Take(c,build.NeedsTraining(c)?build.AvailableTrainings(c).First():"","",i==3?sub:""))
                    throw new Exception("Luck probe "+sub+" "+i);
            Invalidate();
        }
        Rand.PushState(713);
        try{
            usedCharges=null;
            reactionUntil=0;
            pausedAutomation=false;
            omenEnabled=strokeEnabled=true;
            Train(PathClass.Druid,"Stars",6);
            var toggle=LuckActions().Single();
            var save=new SaveRoll{die=10,dc=11,effect="Test"};
            toggle.Use();
            check(!TrySaveAid(save,false,11),"Disabled Omen");
            toggle.Use();
            check(!TrySaveAid(new SaveRoll{die=4,dc=11},false,11) && Charges("cosmicOmen",Proficiency)==Proficiency,"Omen skips impossible gaps");
            check(TrySaveAid(save,false,11) && save.Passed && save.modifier is >=1 and <=6 &&
                save.effect.Contains("Cosmic Omen +") && save.effect.Contains(Caster.LabelShort) &&
                Charges("cosmicOmen",Proficiency)==Proficiency-1 && reactionUntil==PowerTick+360,"Omen bonus, attribution and reaction");
            check(!TrySaveAid(new SaveRoll{die=10,dc=11},true,11),"Omen shares the reaction lock");
            Train(PathClass.Rogue,"Thief",20);
            toggle=LuckActions().Single();
            save=new SaveRoll{die=3,dc=23,modifier=2,effect="Test"};
            StrokeOfLuck(save);
            check(save.die==3 && Charges("strokeOfLuck",1)==1,"Luck skips unreachable DC");
            save.dc=22;
            toggle.Use();
            StrokeOfLuck(save);
            check(save.die==3,"Disabled Luck");
            toggle.Use();
            StrokeOfLuck(save);
            check(save.Passed && save.die==20 && save.effect.Contains("Stroke of Luck") && Charges("strokeOfLuck",1)==0,"Luck rescues exact DC");
            save.die=3;
            StrokeOfLuck(save);
            check(!save.Passed,"Luck cannot fire twice");
        }finally{
            Rand.PopState();
            (build,usedCharges,pausedAutomation,reactionUntil,omenEnabled,strokeEnabled)=state;
            Invalidate();
        }
    }
}
