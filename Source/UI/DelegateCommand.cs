using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    static string DelegateLabel(int level)=>("RR_Delegate"+level).Translate();
    static OriginComp[] DelegateActors()=>TraySelection().Where(c=>c.Active && !c.LostTraining && c.Caster.Drafted).ToArray();
    static string MovementName(int value)=>value switch{
        0=>"RR_HoldPost".Translate(),
        -1=>"RR_FreeEngagement".Translate(),
        _=>"RR_GuardRadius".Translate(value)
    };
    static string PriorityName(int value)=>("RR_TargetPriority"+value).Translate();
    static void DelegateOptions(OriginComp[] actors,bool movement){
        var options=new List<FloatMenuOption>();
        foreach(int value in movement?PatrolOptions:new[]{0,1,2,3}){
            bool current=actors.All(a=>(movement?a.delegateMovement:a.delegatePriority)==value);
            string label=movement?MovementName(value):PriorityName(value);
            options.Add(new FloatMenuOption((current?"✓ ":"")+label,()=>{
                foreach(var actor in actors){
                    if(!actor.CanCommandHero || !actor.Active || actor.LostTraining || !actor.Caster.Drafted)continue;
                    if(movement)actor.SetMovement(value);
                    else actor.SetPriority(value);
                }
            }));
        }
        Find.WindowStack.Add(ChoiceMenu.Create(options,(movement?"RR_MovementTitle":"RR_PriorityTitle").Translate()));
    }
    TrayCommand DelegateButton(){
        bool mixed=Find.Selector.SelectedPawns.Any(p=>p.Drafted && p.GetComp<OriginComp>() is OriginComp c &&
            c.CanCommandHero && c.Active && !c.LostTraining && c.delegateLevel!=delegateLevel);
        return new TrayCommand {
            key=-2,defaultLabel="RR_Delegate".Translate(mixed?"RR_DelegateMixed".Translate().ToString():DelegateLabel(delegateLevel)),
            defaultDesc="RR_DelegateTip".Translate(),
            icon=FeatureArt.Atlas,iconTexCoords=FeatureArt.UV(FeatureArt.Attack),
            alsoClickIfOtherInGroupClicked=false,action=()=>{
                var actors=DelegateActors();
                if(actors.Length==0)return;
                var menu=new List<FloatMenuOption>();
                string Current(Func<OriginComp,int> get,Func<int,string> label){
                    int value=get(actors[0]);
                    return actors.All(a=>get(a)==value)?label(value):"RR_DelegateMixed".Translate().ToString();
                }
                menu.Add(new FloatMenuOption("RR_MovementMenu".Translate(Current(a=>a.delegateMovement,MovementName)),()=>DelegateOptions(actors,true)));
                menu.Add(new FloatMenuOption("RR_PriorityMenu".Translate(Current(a=>a.delegatePriority,PriorityName)),()=>DelegateOptions(actors,false)));
                for(int i=0;i<=3;i++){
                    int level=i;
                    string mark=actors.All(a=>a.delegateLevel==level)?"✓ ":"";
                    menu.Add(new FloatMenuOption(mark+("RR_DelegateChoice"+level).Translate(),()=>{
                        foreach(var actor in actors)actor.SetDelegate(level);
                    }));
                }
                Find.WindowStack.Add(ChoiceMenu.Create(menu,"RR_Guide_Delegate".Translate()));
            }
        };
    }
}
