using System;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed class SpendPoints
{
    readonly OriginComp comp;
    readonly int[] pending=new int[6];
    internal int[] Preview(Block b)=>pending.Any(n=>n>0)?b.Scores.Select((score,i)=>score+pending[i]).ToArray():null;
    static Color Gold=>SheetStyle.Accent(new Color(.99f,.82f,.51f));
    const TextAnchor Mid=TextAnchor.MiddleCenter;
    internal int Remaining=>comp.Build.Points-pending.Sum();
    internal SpendPoints(OriginComp c)
    {
        comp=c;
    }
    bool Available=>comp.CanAdvance && RimDndMod.Settings.mode!=WorldMode.Neutral;

    internal void Adjust(int i,int delta)
    {
        if(i<0 || i>=6 || !Available) return;
        if(delta==-1 && pending[i]>0) pending[i]--;
        if(delta==1 && Remaining>0 && comp.Read() is Block b && b.Scores[i]+pending[i]<comp.Build.AllocationCap(i)) pending[i]++;
    }

    internal bool Apply()
    {
        if(!Available || pending.Sum()==0 || !comp.TrySpend((int[])pending.Clone())) return false;
        Array.Clear(pending,0,6);
        return true;
    }

    static void Label(Rect rect,string value,Color color,TextAnchor anchor=TextAnchor.MiddleLeft,bool big=false)
    {
        Text.Font=big?GameFont.Medium:GameFont.Small;
        Text.Anchor=anchor;
        GUI.color=color;
        Widgets.Label(rect,DisplayText.Get(value).Truncate(rect.width));
        GUI.color=Color.white;
        Text.Font=GameFont.Small;
        Text.Anchor=TextAnchor.UpperLeft;
    }

    static bool Button(Rect r,string title,bool enabled)
    {
        if(enabled){
            if(Mouse.IsOver(r))ClassWindow.OverviewWash(r,new Color(.35f,.3f,.12f,.8f));
            Label(r,title,Gold,Mid,title.Length==1);
            return Widgets.ButtonInvisible(r);
        }
        Label(r,title,Color.gray,Mid);
        return false;
    }

    internal bool Controls(Rect row,int i,int score)
    {
        var minus=new Rect(row.x,row.center.y-16,34,32);
        var plus=new Rect(row.x+38,minus.y,34,32);
        bool capped=score+pending[i]>=comp.Build.AllocationCap(i);
        if(pending[i]>0)ClassWindow.OverviewWash(minus,comp.PawnStyle.Row);
        if(!capped && Remaining>0)ClassWindow.OverviewWash(plus,comp.PawnStyle.Selected);
        TooltipHandler.TipRegion(plus,DisplayText.Get(capped?"Maximum score reached":$"Raise {AttributeTab.Names[i]} by 1"));
        if(Button(minus,"−",pending[i]>0))Adjust(i,-1);
        else if(Button(plus,"+",Remaining>0 && !capped))Adjust(i,1);
        else return false;
        return true;
    }

    internal bool Footer(Rect r)
    {
        var theme=comp.PawnStyle;
        ClassWindow.OverviewWash(r,theme.Row);
        ClassWindow.OverviewRule(r.x,r.y,r.width);
        int left=Remaining, used=pending.Sum();
        Label(new(r.x+12,r.y,170,r.height),left==1?"1 ability point left":$"{left} ability points left",Gold);
        Label(new(r.x+182,r.y,r.width-452,r.height),comp.Build.ChampionAbility(0)?"STR and CON up to 24   ·   Others 20":comp.Build.ChampionAbility(1)?"DEX and WIS up to 24   ·   Others 20":"Maximum 20   ·   Unused points carry over",theme.Muted);
        if(Button(new(r.xMax-262,r.y,94,r.height),"Reset",used>0))Array.Clear(pending,0,6);
        var apply=new Rect(r.xMax-162,r.y+3,158,r.height-6);
        if(used>0)ClassWindow.OverviewWash(apply,theme.Selected);
        return Button(apply,used==0?"Apply":used==1?"Apply 1 point":$"Apply {used} points",used>0) && Apply();
    }
}
