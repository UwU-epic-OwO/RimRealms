using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
    // A chain of choices reuses the normal level editor in this window. Only
    // the complete chain is published. Esc or Cancel leaves the old plan intact.
    ClassWindow waypoint,inlineOwner;
    BuildPlan queued,pendingRoute;
    PathClass[] itinerary;
    int destination;
    int QueuedThrough=>queued?.route.Level??0;
    bool CanQueue=>!Planning && !Rebuilding && !AtCap && !comp.HasRecruitRebuild && !revising;
    void DrawQueuedSteps(float w,float h){
        TextAt(8,8,w-12,38,"RR_QueuedThrough".Translate(QueuedThrough),Gold,Mid,true);
        Paragraph(new UnityEngine.Rect(16,53,w-26,87),"RR_QueuedHelp".Translate(),Light);
        Widgets.BeginScrollView(new UnityEngine.Rect(0,146,w,h-151),ref listScroll,new UnityEngine.Rect(0,0,w-18,42*(QueuedThrough-entered)));
        try{
            for(int i=Next;i<=QueuedThrough;i++){
                var r=new UnityEngine.Rect(8,42*(i-Next),w-34,40);
                if(Pick(r,i+"   ·   "+DisplayText.Get(order[i].ToString())+" "+rank[i],inspection==i)){
                    jump=inspection=i;selectedGift=0;
                }
            }
        }finally{Widgets.EndScrollView();}
    }
    void ReadRoute(){
        queued=comp.CurrentPlan;
        if(queued==null || !queued.Compatible(Build) || queued.route.Level<=entered){queued=null;return;}
        for(int i=Next+1;i<=queued.route.Level;i++)choices[i]=queued.route.ClassAt(i);
    }
    void DiscardRoute(){
        waypoint=null;pendingRoute=null;itinerary=null;
    }
    void PlanConflict(){
        DiscardRoute();
        Messages.Message("RR_PlanConflict".Translate(),MessageTypeDefOf.RejectInput,false);
    }
    internal void QueueTo(int level){
        if(!CanQueue || level<Next || level>20 || comp.Build!=original)return;
        if(comp.HasPlan && (comp.CurrentPlan is not {} saved || !saved.Compatible(Build))){PlanConflict();return;}
        if(level<=QueuedThrough){
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("RR_ReplaceFrom".Translate(level),
                ()=>BeginRoute(level,level-1)));
        }else BeginRoute(level,Math.Max(entered,QueuedThrough));
    }
    void BeginRoute(int level,int keep){
        var draft=Progression.Unpack(Build.Pack());
        var saved=comp.CurrentPlan;
        while(draft.Level<keep){
            draft=saved?.Next(comp,draft,true);
            if(draft==null){PlanConflict();return;}
        }
        pendingRoute=new BuildPlan(draft);
        if(saved!=null){
            var spent=draft.AssignedPoints.ToList();
            pendingRoute.order=string.Concat(saved.order.Where(c=>spent.Remove(c)));
            pendingRoute.spells.AddRange(saved.spells);
        }
        itinerary=(PathClass[])order.Clone();
        destination=level;
        ContinueRoute(draft);
    }
    void ContinueRoute(Progression d){
        if(d.Level==destination){
            var route=new BuildPlan(d){order=pendingRoute.order};
            route.spells.AddRange(pendingRoute.spells);
            if(comp.Build!=original || !route.Compatible(Build) || BuildPlan.Read(route.Pack())==null){PlanConflict();return;}
            comp.StorePlan(route);
            DiscardRoute();
            Array.Clear(choices,0,choices.Length);
            ReadRoute();
            Select(route.route.ClassAt(Next));
            jump=destination;
            inspection=destination;
            return;
        }
        d.XP=d.Cost;
        int n=d.Level+1;
        var c=itinerary[n];
        if(!d.CanTake(c)){PlanConflict();return;}
        var editor=new ClassWindow(comp,d,ContinueRoute){inlineOwner=this};
        waypoint=editor;
        for(int i=n+1;i<=destination;i++)editor.choices[i]=itinerary[i];
        // Retain choices already made in the live preview at the next rank.
        if(n==Next && c==path && hasClass){
            selections.CopyTo(editor.selections,0);
            subclasses.CopyTo(editor.subclasses,0);
            featPicks.CopyTo(editor.featPicks,0);
            featurePicks.CopyTo(editor.featurePicks,0);
        }
        editor.Select(c);
        editor.jump=n;
        if(editor.Missing==0 && editor.Ready){
            editor.ReviewChoices();
            if(editor==waypoint && editor.choiceDraft==null)PlanConflict();
        }
    }
}
