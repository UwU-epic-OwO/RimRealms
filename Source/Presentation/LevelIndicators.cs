using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Follow the same visibility rules as combat motion, including magical concealment.
    internal bool ShowLevel=>HasClassLevels && RimDndMod.Settings.showLevels && Active &&
        (Caster.Faction!=Faction.OfPlayer || Caster.Drafted) && ShowMotion &&
        !HasBoon("disguiseSelf") && !Caster.ShouldShowQuestionMark() &&
        !(Caster.IsMutant && Caster.mutant.Def.hideLabel) && !WorldComponent_GravshipController.CutsceneInProgress;

    public override void DrawGUIOverlay(){
        if(Event.current.type!=EventType.Repaint)return;
        if(ShowLevel)LevelIndicators.Draw(Caster,build.Level);
        else if(RimDndMod.Settings.showLevels && Caster.GetComp<MonsterCombat>() is {rank:not MonsterRank.Ordinary} monster &&
            ShowMotion && !Caster.ShouldShowQuestionMark() && !WorldComponent_GravshipController.CutsceneInProgress)
            LevelIndicators.Draw(Caster,0,monster.rank);
    }
}

internal static class LevelIndicators
{
    static readonly Color ink=new Color32(20,15,22,245),gold=new Color32(255,206,91,255);
    static readonly Color[] colors={Color.white,new Color32(96,243,119,255),new Color32(90,183,255,255),
        new Color32(205,132,255,255),new Color32(255,166,61,255),new Color32(238,34,71,255)};
    static readonly string[] labels=new string[21];
    static LoadedLanguage language;
    static GUIStyle style;

    internal static int Tier(int level)=>level switch{<=4=>0,<=8=>1,<=12=>2,<=16=>3,<=19=>4,_=>5};
    internal static string Label(int level){
        if(language!=LanguageDatabase.activeLanguage){
            language=LanguageDatabase.activeLanguage;
            System.Array.Clear(labels,0,labels.Length);
        }
        return labels[level]??="RR_MapLevel".Translate(level).ToString();
    }
    internal static void Draw(Pawn pawn,int level,MonsterRank rank=MonsterRank.Ordinary){
        bool marked=rank!=MonsterRank.Ordinary;
        if(marked)level=rank==MonsterRank.Boss?20:18;
        if(level<1 || level>20)return;
        float cell=UI.CurUICellSize();
        int size=Mathf.Clamp(Mathf.RoundToInt(10+cell*.12f),11,17);
        style??=new GUIStyle(Text.fontStyles[(int)GameFont.Small]){
            alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,wordWrap=false,richText=false};
        style.fontSize=size;
        var point=GenMapUI.LabelDrawPosFor(pawn,marked?1.45f*MonsterProfile.Scale(rank):.72f);
        var rect=new Rect(Mathf.Round(point.x)-40,Mathf.Round(point.y)-size-7,80,size+8);
        var text=marked?MonsterProfile.Name(rank):Label(level);
        var old=GUI.color;
        void Print(float x,float y){
            var r=rect;
            r.x+=x;r.y+=y;
            GUI.Label(r,text,style);
        }
        void Outline(float radius){
            Print(-radius,0);Print(radius,0);Print(0,-radius);Print(0,radius);
        }
        try{
            GUI.color=ink;
            if(level==20){Outline(2);GUI.color=gold;}
            Outline(1);
            GUI.color=colors[Tier(level)];
            Print(0,0);
        }finally{GUI.color=old;}
    }
}
