using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Keep magical effects out of pawn.health. Reserve space before vanilla
// calculates its scroll viewport so injuries and the bleeding warning stay usable.
[StaticConstructorOnStartup]
internal static class HealthEffects
{
    static bool collapsed;
    static int lastPawn=-1;
    static Vector2 scroll;

    static HealthEffects(){
        var target=AccessTools.DeclaredMethod(typeof(HealthCardUtility),nameof(HealthCardUtility.DrawHediffListing));
        if(target!=null)new Harmony("rimrealms.health.effects").Patch(target,
            prefix:new HarmonyMethod(typeof(HealthEffects),nameof(Draw)));
    }

    static void Draw(ref Rect rect,Pawn pawn){
        if(pawn==null || pawn.Dead || rect.width<160 || rect.height<155 || pawn.GetComp<OriginComp>() is not { } c)return;
        var effects=c.PowerLines(true,true);
        if(effects.Count==0)return;
        if(lastPawn!=pawn.thingIDNumber){lastPawn=pawn.thingIDNumber;scroll=Vector2.zero;}
        const float header=28,row=25;
        int count=collapsed?0:Math.Min(effects.Count,Mathf.Clamp((int)((rect.height*.36f-header)/row),1,4));
        var box=new Rect(rect.x,rect.yMax-header-count*row,rect.width,header+count*row);
        rect.height-=box.height+4;
        var font=Text.Font;var anchor=Text.Anchor;var wrap=Text.WordWrap;var color=GUI.color;
        try{
            GUI.color=Color.white;Text.Font=GameFont.Small;Text.WordWrap=false;
            if(Widgets.ButtonText(new Rect(box.x,box.y,box.width,header),
                (collapsed?"+  ":"−  ")+"RR_HealthEffects".Translate(effects.Count)))collapsed=!collapsed;
            if(count==0)return;
            var list=new Rect(box.x,box.y+header,box.width,count*row);
            var view=new Rect(0,0,list.width-(effects.Count>count?17:0),effects.Count*row);
            scroll.y=Mathf.Clamp(scroll.y,0,view.height-list.height);
            Widgets.BeginScrollView(list,ref scroll,view);
            try{
                Text.Anchor=TextAnchor.MiddleLeft;
                for(int i=0;i<effects.Count;i++){
                    var r=new Rect(0,i*row,view.width,row);
                    if(!r.Overlaps(new Rect(0,scroll.y,view.width,list.height)))continue;
                    if(i%2==0)Widgets.DrawLightHighlight(r);
                    Widgets.DrawHighlightIfMouseover(r);
                    string line=DisplayText.Get(effects[i]);
                    Widgets.Label(new Rect(7,r.y,r.width-14,row),line.Truncate(r.width-14));
                    if(!Mouse.IsOver(r))continue;
                    if(effects[i].StartsWith("Mage Armor",StringComparison.Ordinal) || effects[i]=="Eldritch Armor")
                        line+="\n"+MageArmor.Ratings+"\n"+DisplayText.Get("On covered body parts, stronger apparel takes precedence.");
                    TooltipHandler.TipRegion(r,line);
                }
            }finally{Widgets.EndScrollView();}
        }finally{Text.Font=font;Text.Anchor=anchor;Text.WordWrap=wrap;GUI.color=color;}
    }
}
