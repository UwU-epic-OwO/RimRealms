using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

// Project only the training component. Use RimWorld's request overload to
// bypass the pawn stat cache and let normal curves, caps and rounding run.
// No draft is ever installed on the pawn, even during a nested stat query.
internal static class TrainingPreview
{
    [ThreadStatic] static (Pawn pawn,StatDef stat,double factor) query;
    internal static bool TryFactor(Pawn pawn,StatDef stat,out double factor){
        factor=query.factor;
        return query.pawn==pawn && query.stat==stat;
    }
    internal static float Value(Pawn pawn,StatDef stat,double trainingFactor){
        var prior=query;
        try{
            query=(pawn,stat,trainingFactor);
            return stat.Worker.GetValue(StatRequest.For(pawn));
        }finally{query=prior;}
    }

    static string Format(StatDef stat,float value,bool precise){
        string text=stat.ValueToString(value);
        if(!precise)return text;
        return text.Contains('%')?(value*100).ToString("0.###")+"%":value.ToString("0.####");
    }
    internal readonly struct Line
    {
        internal readonly string label,values;
        internal readonly int direction;
        internal Line(string label,string values,int direction=0){
            this.label=label;this.values=values;this.direction=direction;
        }
        public override string ToString()=>label+"   "+values;
    }
    static Line Change(Pawn pawn,string key,double before,double after){
        var stat=DefDatabase<StatDef>.GetNamedSilentFail(key);
        if(stat==null)return new(key,"RR_TrainUnavailable".Translate());
        string label=stat.LabelCap;
        if(stat.Worker.IsDisabledFor(pawn))return new(label,"RR_TrainDisabled".Translate());
        float from=Value(pawn,stat,before),to=Value(pawn,stat,after);
        bool same=from==to;
        bool precise=!same && stat.ValueToString(from)==stat.ValueToString(to);
        string start=Format(stat,from,precise);
        if(same)return new(label,start+(Math.Abs(before-after)<1e-8?"":" · "+"RR_TrainUnchanged".Translate()));
        return new(label,start+" → "+Format(stat,to,precise),(to>from)!=(key=="PawnTrapSpringChance")?1:-1);
    }

    static double Factor(Dictionary<string,int> skills,int tier,string stat){
        double result=1;
        foreach(var skill in skills)
            foreach(var entry in Progression.TrainingStats(skill.Key))
                if(entry.Key==stat)result=Progression.CombineTraining(stat,result,entry.Value*skill.Value*tier);
        return result;
    }

    // Both sides use the same tier. A new Rogue can specialize in the
    // proficiency selected one screen ago, before either pick is committed.
    internal static Line[] Compare(Pawn pawn,Progression draft,int tier,string pending,string choice,bool expertise,string previous){
        var before=draft.KnownSkills.ToDictionary(s=>s,s=>draft.IsExpert(s)?2:1);
        if(!string.IsNullOrEmpty(pending))before.TryAdd(pending,1);
        var after=new Dictionary<string,int>(before);
        bool replace=!string.IsNullOrEmpty(previous) && choice!=previous;
        int multiplier=expertise || draft.IsExpert(previous)?2:1;
        if(replace){
            if(expertise || draft.HasFeat("Boon of Skill"))after[previous]=1;
            else after.Remove(previous);
        }
        after[choice]=multiplier;
        var keys=Progression.TrainingStats(choice).Select(pair=>pair.Key);
        if(replace)keys=keys.Union(Progression.TrainingStats(previous).Select(pair=>pair.Key));
        return keys.Select(key=>Change(pawn,key,Factor(before,tier,key),Factor(after,tier,key))).ToArray();
    }
}

public sealed partial class ClassWindow
{
    // The planner pauses the world. Reuse the same evaluated values for
    // measurement and repaint, and invalidate on every new grant or draft.
    readonly Dictionary<(string name,bool expert,string pending,string old,int tier),TrainingPreview.Line[]> trainingRows=new();
    Progression previewSource;
    bool TrainingItem(ref Rect rect,Progression draft,string name,bool expert,bool selected,string previous=null){
        if(previewSource!=draft){trainingRows.Clear();previewSource=draft;}
        bool levelPick=previous==null;
        int tier=levelPick?draft.NextTrainingTier(path):draft.TrainingTier(draft.Level);
        string pending=levelPick && expert?training:"";
        var key=(name,expert,pending,previous,tier);
        if(!trainingRows.TryGetValue(key,out var lines))
            trainingRows[key]=lines=TrainingPreview.Compare(pawn,draft,tier,pending,name,expert,previous);

        bool draw=rect.height>0;
        bool hover=draw && Mouse.IsOver(rect);
        bool wide=rect.width>=408;
        float x=wide?62:13, right=rect.width-9, y=rect.y+4;
        if(draw){
            if(selected || hover)Wash(rect,selected?Theme.Selected:Theme.Row);
            if(wide)FeatureArt.Draw(expert?29:FeatureArt.Training,9,y+4,43);
            else TextAt(1,y,25,23,selected?"◆":"◇",selected?Green:Theme.Muted,Mid);
            TextAt(wide?x:29,y,right-(wide?x:29),23,name,selected?Green:Gold);
        }
        y+=25;
        Text.Font=GameFont.Small;
        Text.WordWrap=false;
        foreach(var line in lines){
            float valueWidth=Text.CalcSize(line.values).x+4;
            bool split=Text.CalcSize(line.label).x+valueWidth+9>right-x;
            if(draw){
                TextAt(x,y,split?right-x:right-x-valueWidth-6,21,line.label,Light);
                var color=line.direction>0?Green:line.direction<0?new Color(1,.65f,.48f):Theme.Muted;
                TextAt(x,y+(split?21:0),right-x,21,line.values,color,Right);
            }
            y+=split?42:21;
        }
        if(!draw){rect.height=y-rect.y+7;return false;}
        int scale=tier*(expert || draft.IsExpert(previous)?2:1);
        TooltipHandler.TipRegion(rect,DisplayText.Get(name)+"\n"+TrainingHelp(name,scale)+
            "\n\n"+string.Join("\n",lines.Select(line=>line.ToString())));
        return Widgets.ButtonInvisible(rect);
    }
    internal static string TrainingRole(string name)=>("RR_TrainRole_"+name.Replace(" ","")).Translate();
    string TrainingHelp(string name,int scale)=>TrainingRole(name)+"\n"+DisplayText.Get(Describe(name,scale))+
        "\n"+"RR_TrainBasis".Translate().ToString()+(name is "Investigation" or "Scouting"?"\n"+"RR_TrainRisk".Translate().ToString():"");
}
