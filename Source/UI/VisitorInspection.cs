using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using static RimDND.ClassWindow;

namespace RimDND;

public sealed partial class OriginComp
{
    // A discovery belongs to this individual. Toggling the global override
    // must never convert the rest of the map into permanently scouted pawns.
    bool scoutedBuild;
    internal bool RevealBuild=>Active && (Caster.IsFreeColonist || scoutedBuild || RimDndMod.Settings.showVisitorBuilds);
    internal bool Visitor=>Active && Caster.RaceProps.Humanlike && !Caster.IsFreeColonist;
    void ScoutBuild(Pawn target){
        if(Caster.Faction!=Faction.OfPlayer || target?.GetComp<OriginComp>() is not {Visitor:true} c)return;
        c.scoutedBuild=true;
    }
    internal string VisitorClass=>string.Join(" / ",Build.Classes.Select(c=>DisplayText.Get(c.ToString())+" "+Build.Rank(c)));
    string InspectWithClass(string conditions){
        if(!Visitor || !ShowMotion)return conditions;
        string title=VisitorClass;
        if(RevealBuild){
            var path=Build.ClassAt(1);
            var branch=Build.Subclass(path);
            if(!string.IsNullOrEmpty(branch))title+="   ·   "+DisplayText.Specialization(path,branch);
        }
        return string.IsNullOrEmpty(conditions)?title:title+"\n"+conditions;
    }
    internal IEnumerable<int> ScoutedSpells(){
        if(!RevealBuild)yield break;
        for(int i=0;i<Pages.Length;i++)
            if(AvailablePage(i) && Prepared(Pages[i].id))yield return i;
    }
}

public sealed partial class AttributeTab
{
    const int VisitorSection=4;
    readonly List<int> spellRows=new();
    int visitorId,refreshed;
    void VisitorHeader(Rect action,OriginComp comp){
        bool read=page==VisitorSection;
        OverviewWash(action,read || Mouse.IsOver(action)?Selected:Panel);
        string levels=comp.VisitorClass;
        string title=levels+"    ›    "+"RR_VisitorDetails".Translate();
        Label(action.x,action.y,action.width,action.height,title,Gold,Center,raw:true);
        TooltipHandler.TipRegion(action,levels+"\n"+(comp.RevealBuild?"RR_VisitorKnown":"RR_VisitorHint").Translate());
        if(Widgets.ButtonInvisible(action))page=read?0:VisitorSection;
    }
    void VisitorPanel(Rect area,OriginComp comp,Pawn pawn){
        if(!comp.Visitor || !comp.RevealBuild){
            OverviewWash(new Rect(area.x,area.y,area.width,34),Panel);
            Label(area.x+12,area.y,area.width-24,34,comp.VisitorClass,Gold,raw:true);
            Text.WordWrap=true;
            Text.Anchor=TextAnchor.UpperLeft;
            Widgets.Label(new Rect(area.x+12,area.y+48,area.width-24,area.height-50),"RR_VisitorHint".Translate());
            return;
        }
        // Never build a spell list on ordinary selection. Only the open,
        // unlocked panel queries spell eligibility, at most once per second.
        int now=GenTicks.TicksGame;
        if(pawn.thingIDNumber!=visitorId || now<refreshed || now-refreshed>=60){
            visitorId=pawn.thingIDNumber;
            refreshed=now;
            spellRows.Clear();
            spellRows.AddRange(comp.ScoutedSpells().OrderByDescending(i=>OriginComp.Pages[i].rank));
        }
        var b=comp.Build;
        var feats=b.GrantedFeats.ToArray();
        float w=area.width-20,side=w*.43f;
        int rows=Math.Max(b.Classes.Count()+Math.Max(1,feats.Length)+2,spellRows.Count+1);
        const float step=37;
        Widgets.BeginScrollView(area,ref scroll,new Rect(0,0,w,step*rows));
        try{
            void Heading(string key,float x,float width,int row){
                float y=row*step;
                OverviewWash(new Rect(x,y,width,step-4),Panel);
                Label(x+10,y,width-20,step-4,key.Translate(),Gold,raw:true);
            }
            int row=0;
            Heading("RR_VisitorClasses",0,side-8,row++);
            foreach(var path in b.Classes){
                string sub=b.Subclass(path);
                string title=DisplayText.Get(path.ToString())+" "+b.Rank(path);
                if(!string.IsNullOrEmpty(sub))title+="   ·   "+DisplayText.Specialization(path,sub);
                var r=new Rect(0,step*row++,side-8,step-2);
                FeatureArt.Draw(16+(int)path,r.x+6,r.y,32,1f);
                Label(r.x+46,r.y,r.width-50,r.height,title,Light,raw:true);
                TooltipHandler.TipRegion(r,title);
            }
            Heading("RR_VisitorFeats",0,side-8,row++);
            if(feats.Length==0)Label(10,row*step,side-20,step,"—",Muted);
            foreach(string feat in feats){
                var r=new Rect(0,step*row++,side-8,step-2);
                if(Mouse.IsOver(r))OverviewWash(r,Selected);
                Label(10,r.y,r.width-16,r.height,feat,Light);
                if(Mouse.IsOver(r))TooltipHandler.TipRegion(r,DisplayText.Get(feat)+"\n"+DisplayText.Get(Stats(ClassCatalog.Choice(feat))));
            }
            Heading("RR_VisitorSpells",side,w-side,0);
            if(spellRows.Count==0)Label(side+10,step,w-side-20,step,"—",Muted);
            for(int n=0;n<spellRows.Count;n++){
                var r=new Rect(side,step*(n+1),w-side,step-2);
                if(r.yMax<scroll.y || r.y>scroll.y+area.height)continue;
                int i=spellRows[n];
                var spell=OriginComp.Pages[i];
                if(Mouse.IsOver(r))OverviewWash(r,Selected);
                FeatureArt.Draw(spell.icon,side+6,r.y,32,1f);
                Label(side+46,r.y,r.width-139,r.height,spell.name,Light);
                Label(w-90,r.y,84,r.height,spell.rank==0?"Cantrip":"Rank "+spell.rank,Muted,Right);
                if(Mouse.IsOver(r))TooltipHandler.TipRegion(r,DisplayText.Get(spell.name)+"\n"+DisplayText.Get(comp.SpellProse(i)));
            }
        }finally{Widgets.EndScrollView();}
    }
}
