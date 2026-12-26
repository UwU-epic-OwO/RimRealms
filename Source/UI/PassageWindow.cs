using System;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimDND;

internal sealed class PassageWindow : Window
{
    readonly PlanetTile tile;
    readonly bool circle;
    readonly string confirm,detail;
    readonly Action accept;
    readonly SheetStyle style;
    internal string Accuracy=>WorldDestinations.Accuracy(tile,circle)+"% on target";
    internal PassageWindow(PlanetTile tile,bool circle,Action accept,string confirm,string detail,SheetStyle style=null){
        this.tile=tile;this.circle=circle;this.accept=accept;
        this.confirm=confirm;this.detail=detail;
        this.style=style??SheetStyle.For(RimDndMod.Settings.theme);
        forcePause=true;
        absorbInputAroundWindow=true;
        doCloseX=true;
    }
    protected override float Margin=>0;
    public override Vector2 InitialSize=>new(528,259);
    public override void DoWindowContents(Rect r){
        var font=Text.Font;var anchor=Text.Anchor;var color=GUI.color;
        try{
            using var palette=style.Enter();
            style.Paint(r.size);
            ClassWindow.OverviewWash(new(-20,3,r.width+40,235),new Color(.01f,.02f,.045f,.82f));
            DivineArt.Draw(circle?56:55,31,24,61,1);
            Text.Anchor=TextAnchor.MiddleLeft;
            Text.Font=GameFont.Small;
            GUI.color=style.Muted;
            Widgets.Label(new Rect(108,22,381,23),DisplayText.Get(circle?"TELEPORTATION CIRCLE":"TELEPORT"));
            Text.Font=GameFont.Medium;
            GUI.color=new Color(1,.85f,.56f);
            string name=WorldDestinations.Label(tile);
            Widgets.Label(new Rect(108,43,381,36),name.Truncate(377));
            TooltipHandler.TipRegion(new Rect(108,43,381,36),DisplayText.Get(name));
            GUI.color=Color.white;
            ClassWindow.OverviewRule(29,91,r.width-58);
            int odds=WorldDestinations.Accuracy(tile,circle);
            string familiarity=circle?"Settlement link":odds==100?"Familiar ground":odds==95?"Known destination":"Unfamiliar ground";
            Text.Font=GameFont.Small;
            Widgets.Label(new Rect(34,103,233,23),DisplayText.Get(familiarity));
            Text.Anchor=TextAnchor.MiddleRight;
            GUI.color=odds==100?new Color(.58f,1,.77f):new Color(1,.84f,.53f);
            Widgets.Label(new Rect(273,103,221,23),DisplayText.Get(Accuracy));
            Widgets.DrawBoxSolid(new Rect(34,130,460,3),new Color(.42f,.18f,.15f));
            Widgets.DrawBoxSolid(new Rect(34,130,4.6f*odds,3),GUI.color);
            GUI.color=Color.white;
            Text.Anchor=TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(34,139,460,47),DisplayText.Get(detail));
            Text.Anchor=TextAnchor.MiddleCenter;
            bool Button(float x,string label,bool main){
                var rect=new Rect(x,193,218,33);
                ClassWindow.OverviewWash(rect,Mouse.IsOver(rect)||main?style.Selected:style.Row);
                Widgets.Label(rect,DisplayText.Get(label));
                return Widgets.ButtonInvisible(rect);
            }
            if(Button(34,"Cancel",false))Close();
            if(Button(276,confirm,true)){Close();accept();}
        }finally{Text.Font=font;Text.Anchor=anchor;GUI.color=color;}
    }
}
