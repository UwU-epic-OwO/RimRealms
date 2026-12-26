using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using static RimDND.ClassWindow;

namespace RimDND;

internal enum SheetPage { Scores, Features, Training, Book, Effects, Origins, Saves, Companion, Creature }

// A separate entry point for crowded or replaced inspect panes. Reuse the same
// sheet and point draft so switching views never spends or duplicates points.
internal sealed class SheetWindow : Window
{
    readonly Pawn pawn;
    readonly AttributeTab tab=new();
    internal SheetWindow(Pawn p){
        pawn=p;forcePause=true;doCloseX=true;closeOnClickedOutside=true;
        CharacterSheet.ReturnToScores(p);
    }
    public override Vector2 InitialSize=>new(Math.Min(1050,UI.screenWidth-20),Math.Min(740,UI.screenHeight-20));
    public override void DoWindowContents(Rect rect){
        if(!pawn.Spawned || !RimDndMod.Enabled(pawn)){Close();return;}
        tab.DrawPawn(pawn,rect.size);
    }
}

// One inspect tab owns the page state, including an uncommitted point allocation.
// A different pawn or a new level gets a fresh view of its build.
internal sealed partial class CharacterSheet
{
    static CharacterSheet current;
    readonly Pawn pawn;
    readonly OriginComp comp;
    readonly int level;
    readonly Progression source;
    readonly AttributeTab attributes=new();
    ClassOverview overview;
    Spellbook spells;
    SpendPoints draft;
    SheetPage page;
    SheetStyle Style=>comp.PawnStyle;
    static Color Gold=>SheetStyle.Accent(new Color(1f,.84f,.54f));
    static readonly Color Paper=new(.97f,.94f,.86f),Shade=new(.018f,.024f,.042f,.86f);
    const TextAnchor Mid=TextAnchor.MiddleCenter;
    CharacterSheet(Pawn p){pawn=p;comp=p.GetComp<OriginComp>();source=comp.Build;level=source.Level;}
    static CharacterSheet For(Pawn p){
        if(current?.pawn!=p || current.source!=current.comp.Build || current.level!=current.source.Level)current=new CharacterSheet(p);
        return current;
    }
    internal static void Open(Pawn p,SheetPage page){
        if(!Find.Selector.IsSelected(p) || Find.Selector.SingleSelectedThing!=p){
            Find.Selector.ClearSelection();Find.Selector.Select(p);
        }
        For(p).page=page;
        if(((MainTabWindow_Inspect)MainButtonDefOf.Inspect.TabWindow).OpenTabType!=typeof(AttributeTab))
            InspectPaneUtility.OpenTab(typeof(AttributeTab));
    }
    internal static void RefreshLineage(Pawn p){if(current?.pawn==p)current.spells=null;}
    internal static void ReturnToScores(Pawn p){if(current?.pawn==p)current.page=SheetPage.Scores;}
    internal static void DrawTab(Pawn p,Vector2 size)=>For(p).Draw(size);
    static Spellbook BookFor(Pawn p){var sheet=For(p);return sheet.spells??=new Spellbook(sheet.comp);}
    internal static void ShowReturns(Pawn p)=>BookFor(p).ShowSchool("Necromancy","revivify");
    internal static void ShowConjuration(Pawn p)=>BookFor(p).ShowSchool("Conjuration","daggers");
    internal static SpendPoints Draft(Pawn p)=>For(p).Allocation;
    SpendPoints Allocation=>draft??=new SpendPoints(comp);
    void Label(Rect r,string text,Color color,bool big=false,TextAnchor anchor=TextAnchor.MiddleLeft,bool raw=false){
        Text.Font=big?GameFont.Medium:GameFont.Small;Text.Anchor=anchor;GUI.color=color;
        var shown=(raw?text:DisplayText.Get(text)).Truncate(r.width);
        Widgets.Label(r,shown);
        if((raw?text:DisplayText.Get(text))!=shown)TooltipHandler.TipRegion(r,raw?text:DisplayText.Get(text));
        GUI.color=Color.white;Text.Font=GameFont.Small;Text.Anchor=TextAnchor.UpperLeft;
    }
    bool Tab(Rect r,string name,bool active=false,bool accent=false){
        if(SheetStyle.Vanilla){
            var button=new Rect(r.x+1,r.y,r.width-2,r.height);
            bool clicked=Widgets.ButtonText(button,DisplayText.Get(name));
            if(active)Widgets.DrawBoxSolid(new Rect(button.x+1,button.yMax-3,button.width-2,3),new Color(.6f,.84f,1f));
            return clicked;
        }
        bool hot=Mouse.IsOver(r);
        if(active || hot || accent)OverviewWash(r,active||hot?Style.Selected:Style.Row);
        Label(r,name,active||accent||hot?Gold:Paper,false,Mid);
        if(active || accent)OverviewRule(r.x+5,r.yMax-1,r.width-10);
        return Widgets.ButtonInvisible(r);
    }
    void Header(float w){
        OverviewWash(new Rect(-100,-14,w+200,159),Shade);
        OverviewWash(new Rect(-100,44,w+200,110),Shade);
        var b=comp.Build;
        GUI.DrawTexture(new Rect(26,13,84,84),PortraitsCache.Get(pawn,new Vector2(128,128),Rot4.South,cameraZoom:1.45f));
        Label(new(116,8,w-611,32),pawn.LabelShortCap,Gold,true,raw:true);
        Label(new(116,39,w-610,24),comp.FormTitle??comp.ClassLabel,Paper);
        var vitality=new Rect(116,63,w-610,26);
        Label(vitality,comp.VitalityLabel,Gold);
        TooltipHandler.TipRegion(vitality,()=>comp.VitalityTip,pawn.thingIDNumber);
        float crest=w-480;
        if(SheetStyle.Vanilla)Label(new(crest,15,70,22),"Level",Style.Muted,false,Mid);
        else FeatureArt.Draw(FeatureArt.Level,crest,19,70);
        Label(new(crest,35,70,39),level.ToString(),Paper,true,Mid);
        var plan=new Rect(crest+76,20,209,39);
        if(comp.ClassSuspended){
            Label(plan,"Progression paused",Gold,false,Mid);
            Label(new(plan.x,61,plan.width,24),"Check mod versions",Style.Muted,false,Mid);
            TooltipHandler.TipRegion(new Rect(crest,16,291,76),DisplayText.Get("This version cannot read a saved choice. The original class record is preserved. Restore the missing mod or matching version, then reload."));
        }else{
        if(Tab(plan,comp.Earned?"Level up   ›":"Class planner   ›",false,true))comp.OpenPlanner();
        Label(new(plan.x,61,plan.width,24),comp.Capped?"Maximum level":$"{b.XP:N0} / {b.Cost:N0} XP",Style.Muted,false,Mid);
        TooltipHandler.TipRegion(new Rect(crest,16,291,76),DisplayText.Get(comp.XpSummary));
        }
        comp.ThemeButton(new Rect(w-178,20,142,32));
        if(Tab(new(w-178,54,142,32),"Origins",page==SheetPage.Origins))page=SheetPage.Origins;
        OverviewRule(32,93,w-64);
        bool points=CanSpend;
        float left=32,step=(w-64)/(6+(comp.HasBook?1:0)+(comp.BeastMaster?1:0));
        void Page(SheetPage id,string label,bool accent=false){
            if(Tab(new(left,97,step,35),label,page==id,accent))page=id;
            left+=step;
        }
        Page(SheetPage.Scores,points?$"Abilities   +{b.Points}":"Abilities",points);
        Page(SheetPage.Features,"Class features",comp.HasRecruitRebuild);
        if(comp.BeastMaster)Page(SheetPage.Companion,"Companion",comp.Companion==null);
        Page(SheetPage.Training,"Proficiencies");
        Page(SheetPage.Saves,"Saving throws");
        if(comp.HasBook)Page(SheetPage.Book,comp.BookLabel,comp.NewPages>0);
        Page(SheetPage.Creature,comp.Families.Any()?"Ancestry":"Creature");
        Page(SheetPage.Effects,"All effects");
    }
    bool CanSpend=>!comp.HasForm && comp.Build.Points>0 && comp.CanAdvance && RimDndMod.Settings.mode!=WorldMode.Neutral;
    Vector2 compactScroll;
    void Draw(Vector2 size){
        var font=Text.Font;var anchor=Text.Anchor;var color=GUI.color;bool wrap=Text.WordWrap;
        try{
            GUI.color=Color.white;Text.Font=GameFont.Small;Text.WordWrap=false;
            using var palette=Style.Enter();
            Style.Paint(size);
            Header(size.x);
            var area=new Rect(32,143,size.x-64,size.y-184);
            bool small=area.height<335;
            if(small){
                Widgets.BeginScrollView(area,ref compactScroll,new Rect(0,0,area.width-18,355));
                area=new Rect(0,0,area.width-18,355);
            }
            try{
                switch(page){
                    case SheetPage.Creature: attributes.DrawEmbedded(pawn,area,3);break;
                    case SheetPage.Companion: DrawCompanion(area);break;
                    case SheetPage.Saves: DrawSaves(area);break;
                    case SheetPage.Book: (spells??=new Spellbook(comp)).Draw(area);break;
                    case SheetPage.Features:case SheetPage.Training:
                        if(overview!=null && overview.source!=comp.Build){overview=null;draft=null;}
                        (overview??=new ClassOverview(comp)).Draw(area,page==SheetPage.Training);break;
                    case SheetPage.Scores when CanSpend:
                        var body=new Rect(area.x,area.y,area.width,area.height-48);
                        attributes.DrawEmbedded(pawn,body,0,Allocation);
                        if(Allocation.Footer(new Rect(area.x,body.yMax+8,area.width,40))){
                            draft=null;overview=null;
                        }
                        break;
                    default: attributes.DrawEmbedded(pawn,area,page==SheetPage.Origins?1:page==SheetPage.Effects?2:0);break;
                }
            }finally{if(small)Widgets.EndScrollView();}
        }finally{Text.WordWrap=wrap;Text.Anchor=anchor;Text.Font=font;GUI.color=color;}
    }
}
