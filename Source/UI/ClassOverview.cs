using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class ClassWindow
{
    internal static void OverviewRule(float x,float y,float w)=>Rule(x,y,w);
    internal static void OverviewWash(Rect r,Color color)=>Wash(r,color);
}

internal sealed class ClassOverview
{
    readonly OriginComp comp;
    internal readonly Progression source;
    readonly PathClass[] classes;
    readonly ClassWindow.PathRow[] rows;
    readonly ClassWindow.PathRow proficiencies;
    bool showProficiencies;
    int selected;
    Vector2 classScroll, featureScroll;
    static Color Gold=>SheetStyle.Accent(new Color(1f,.82f,.51f));
    static readonly Color  Light=new(.94f,.94f,.89f);
    Progression Build=>comp.Build;
    SheetStyle Theme=>comp.PawnStyle;
    internal ClassOverview(OriginComp comp)
    {
        this.comp=comp;source=Build;
        classes=Build.Classes.ToArray();
        var planner=new ClassWindow(comp);
        rows=classes.Select(planner.CreateRow).ToArray();
        proficiencies=new ClassWindow.PathRow("Proficiencies",1);
        var known=Build.KnownSkills.ToArray();
        int tier=Build.TrainingTier(Build.Level),baseTier=Progression.Tier(Build.Level);
        foreach(string name in known)
        {
            string state=DisplayText.Get($"Tier {tier}")+(Build.IsExpert(name)?"   ·   Expertise ×2":"   ·   Trained");
            string detail=ClassWindow.TrainingRole(name)+"\n"+planner.Describe(name,tier*(Build.IsExpert(name)?2:1));
            if(baseTier<5)detail+="\n"+DisplayText.Get($"At character level {baseTier*4+1}")+"   ·   "+planner.Describe(name,(tier+1)*(Build.IsExpert(name)?2:1));
            proficiencies.Add(1,FeatureArt.Training,name,detail,state,Gold);
        }
        var all=Enum.GetValues(typeof(PathClass)).Cast<PathClass>().ToArray();
        foreach(string name in all.SelectMany(Progression.Trainings).Distinct().Except(known))
        {
            string teachers=string.Join(", ",all.Where(c=>Progression.Trainings(c).Contains(name)));
            proficiencies.Add(1,FeatureArt.Training,name,ClassWindow.TrainingRole(name)+"\n"+planner.Describe(name,tier)+"\nOffered by "+teachers,$"Untrained   ·   Tier {tier} preview",Theme.Muted);
        }
    }

    static void Line(Rect rect,string value,Color color,bool big=false,TextAnchor anchor=TextAnchor.MiddleLeft)
    {
        GUI.color=color;
        Text.Font=big?GameFont.Medium:GameFont.Small;
        Text.Anchor=anchor;
        Text.WordWrap=false;
        string shown=DisplayText.Get(value).Truncate(rect.width);
        Widgets.Label(rect,shown);
        if(shown!=DisplayText.Get(value)) TooltipHandler.TipRegion(rect,DisplayText.Get(value));
        Text.WordWrap=true;
        Text.Anchor=TextAnchor.UpperLeft;
        Text.Font=GameFont.Small;
        GUI.color=Color.white;
    }

    internal void Draw(Rect area,bool training)
    {
        if(showProficiencies!=training){showProficiencies=training;featureScroll=Vector2.zero;}
        Text.WordWrap=true;
        if(training){Features(area);return;}
        float left=Math.Min(320,area.width*.36f);
        Line(new(area.x+4,area.y,left,30),SetupControls.BodyHealth?"RR_BodyFactor".Translate((comp.InternalVitality/50f).ToString("0.##")).ToString():$"Base resistance   {1-comp.UnifiedIncomingDamageFactor:0.##%}",Gold);
        TooltipHandler.TipRegion(new Rect(area.x,area.y,left,30),comp.VitalityTip);
        ClassWindow.OverviewRule(area.x,area.y+33,left);
        var browse=new Rect(area.x,area.y+39,left,34);
        ClassWindow.OverviewWash(browse,Mouse.IsOver(browse)?Theme.Selected:Theme.Row);
        Line(browse,ClassWindow.PreviewLabel+"   ›",Gold,false,TextAnchor.MiddleCenter);
        if(Widgets.ButtonInvisible(browse))ClassWindow.Browse(comp,classes[selected],Build.Subclass(classes[selected]));
        ClassList(new Rect(area.x,area.y+78,left,area.height-78));
        var details=new Rect(area.x+left+20,area.y,area.width-left-20,area.height);
        if(comp.CanAdvance){
            var button=new Rect(details.x,details.y,details.width,38);
            bool pending=Build.HasPending || Build.UnclaimedBoon>0;
            string title=pending?"Complete feat choices   ›":"Feats, styles & retraining   ›";
            ClassWindow.OverviewWash(button,Theme.Selected);
            Line(button,title,Gold,true,TextAnchor.MiddleCenter);
            TooltipHandler.TipRegion(button,DisplayText.Get("Review your choices. Retrain for free while undrafted and out of combat for 60 seconds."));
            if(Widgets.ButtonInvisible(button))ClassWindow.EditChoices(comp,null);
            details.yMin+=44;
            if(comp.HasRecruitRebuild){
                bool enabled=comp.CanRebuildAdventurer;
                var rebuild=new Rect(details.x,details.y,details.width,38);
                ClassWindow.OverviewWash(rebuild,Theme.Selected);
                Line(rebuild,enabled?"Rebuild recruit   ·   Once   ›":"Rebuild recruit   ·   Locked",enabled?Gold:Theme.Muted,true,TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(rebuild,DisplayText.Get("Choose new classes and features from level 1. Keep this recruit’s level and earned XP. This option expires at the next level."+
                    (enabled?"":"\n\nUndraft this recruit and allow 60 seconds out of combat. They must be in their normal form, able to stand and finished casting.")));
                if(enabled && Widgets.ButtonInvisible(rebuild))ClassWindow.Rebuild(comp);
                details.yMin+=44;
            }
        }
        Features(details);
    }

    void ClassList(Rect view)
    {
        float w=view.width-18;
        const float stride=80;
        string summary=comp.PowerSummary+"\n"+comp.ResistanceSummary;
        float y=classes.Length*stride;
        float h=string.IsNullOrEmpty(summary)?0:Text.CalcHeight(DisplayText.Get(summary),w-10)+8;
        Widgets.BeginScrollView(view,ref classScroll,new Rect(0,0,w,y+(h>0?h+40:0)));
        try
        {
            for(int i=0;i<classes.Length;i++)
            {
                var c=classes[i];
                var row=new Rect(0,i*stride,w,stride-4);
                bool active=!showProficiencies && selected==i;
                if(active || Mouse.IsOver(row))ClassWindow.OverviewWash(row,active?Theme.Selected:Theme.Row);
                float icon=Math.Min(65,w*.22f), start=icon+15;
                ClassArt.Draw((int)c,7,row.center.y-icon/2,icon,1f);
                Line(new(start,row.y+4,w-start,32),c+"   "+Build.Rank(c),active?Gold:Light,true);
                string subclass=Build.Subclass(c);
                Line(new(start,row.y+38,w-start,24),string.IsNullOrEmpty(subclass)?"No subclass":DisplayText.Specialization(c,subclass),Light);
                if(Widgets.ButtonInvisible(row)){selected=i;featureScroll=Vector2.zero;showProficiencies=false;}
            }
            if(h>0)
            {
                Line(new(5,y,w-10,32),"Powers",Gold);
                GUI.color=Light;
                Widgets.Label(new Rect(5,y+36,w-10,h),DisplayText.Get(summary));
                GUI.color=Color.white;
            }
        }
        finally {Widgets.EndScrollView();}
    }

    void Features(Rect view)
    {
        var row=showProficiencies?proficiencies:rows[selected];
        int ranks=showProficiencies?1:Build.Rank(classes[selected]);
        float w=view.width-18, textWidth=w-70;
        float Layout(bool draw)
        {
            float y=0;
            for(int rank=1;rank<=ranks;rank++)
            {
                if(row.cells[rank].Count==0) continue;
                if(draw)
                {
                    if(showProficiencies)Line(new(4,y,w-8,28),"Bonuses increase at character levels 5, 9, 13 and 17.",Theme.Muted);
                    else
                    {
                        Line(new(4,y,90,28),"Level "+rank,Gold);
                        ClassWindow.OverviewRule(85,y+14,w-88);
                    }
                }
                y+=31;
                foreach(var item in row.cells[rank])
                {
                    string description=item.description??"";
                    if(description.StartsWith(item.title+"\n",StringComparison.Ordinal))
                        description=description.Substring(item.title.Length+1);
                    if(!showProficiencies && description.IndexOf("\n×2 at character level",StringComparison.Ordinal) is int end && end>0)
                        description=description.Substring(0,end);
                    float h=ClassWindow.FeatureParagraphs(description,textWidth)+6;
                    if(draw && y+h+62>=featureScroll.y && y<=featureScroll.y+view.height)
                    {
                        FeatureArt.Draw(item.icon,2,y+4,54);
                        Line(new(65,y,textWidth,27),item.title,Light);
                        Line(new(65,y+26,textWidth,24),item.state,item.color);
                        ClassWindow.FeatureParagraphs(description,textWidth,true,65,y+52,item.reserved);
                    }
                    y+=h+65;
                }
            }
            return y;
        }
        Widgets.BeginScrollView(view,ref featureScroll,new Rect(0,0,w,Layout(false)));
        try {Layout(true);}
        finally {Widgets.EndScrollView();}
    }
}
