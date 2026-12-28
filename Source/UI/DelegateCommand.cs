using System.Collections.Generic;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    static string DelegateLabel(int level)=>("RR_Delegate"+level).Translate();
    static OriginComp[] DelegateActors()=>TraySelection().Where(c=>c.Active && !c.LostTraining && c.Caster.Drafted).ToArray();
    TrayCommand DelegateButton(){
        bool mixed=Find.Selector.SelectedPawns.Any(p=>p.Drafted && p.GetComp<OriginComp>() is OriginComp c &&
            c.CanCommandHero && c.Active && !c.LostTraining && c.delegateLevel!=delegateLevel);
        return new TrayCommand {
            key=-2,defaultLabel="RR_Delegate".Translate(mixed?"RR_DelegateMixed".Translate().ToString():DelegateLabel(delegateLevel)),
            defaultDesc="RR_DelegateTip".Translate(),
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Attack),
            alsoClickIfOtherInGroupClicked=false,action=()=>{
                var actors=DelegateActors();
                var menu=new List<FloatMenuOption>();
                for(int i=0;i<=3;i++){
                    int level=i;
                    menu.Add(new FloatMenuOption(("RR_DelegateChoice"+level).Translate(),()=>{
                        foreach(var actor in actors)actor.SetDelegate(level);
                    }));
                }
                Find.WindowStack.Add(ChoiceMenu.Create(menu,"RR_Guide_Delegate".Translate()));
            }
        };
    }
}
