using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    sealed class AssignPlanCommand:Command_Action
    {
        public override bool GroupsWith(Gizmo other)=>other is AssignPlanCommand;
    }

    internal bool AcceptsPlan(BuildPlan plan)=>plan!=null && CanAdvance && !HasRecruitRebuild &&
        plan.route.Level>Build.Level && plan.Compatible(Build) && plan.Next(this,Build,true)!=null;

    internal bool AssignPlan(BuildPlan plan){
        if(!AcceptsPlan(plan))return false;
        StorePlan(plan,replace:true);
        return true;
    }
    void ChoosePreset(){
        // One action for the whole selection, even when the game invokes each
        // grouped command. Capture the selection before the menu opens.
        if(Find.WindowStack.WindowOfType<ChoiceMenu>()!=null)return;
        var group=Find.Selector.SelectedObjects.OfType<Pawn>().Select(p=>p.GetComp<OriginComp>())
            .Where(c=>c?.CanAdvance==true).ToArray();
        if(group.Length==0)return;
        var options=new List<FloatMenuOption>();
        foreach(var entry in BuildPresets.Colony.entries.OrderBy(x=>x.Key,StringComparer.CurrentCultureIgnoreCase)){
            var plan=BuildPlan.Read(entry.Value);
            int count=group.Count(c=>c.AcceptsPlan(plan));
            string label=entry.Key+"   ·   "+(count==0?"RR_NoFit".Translate().ToString():
                "RR_GroupFit".Translate(count,group.Length,plan.route.Level).ToString());
            options.Add(new FloatMenuOption(label,count==0?null:()=>{
                int assigned=group.Count(c=>c.AssignPlan(plan));
                Messages.Message("RR_Assigned".Translate(entry.Key,assigned,group.Length-assigned),MessageTypeDefOf.TaskCompletion,false);
            }));
        }
        Find.WindowStack.Add(ChoiceMenu.Create(options,"RR_AssignBuild".Translate()));
    }
}
