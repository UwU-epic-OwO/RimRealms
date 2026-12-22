using System;
using System.Linq;
using UnityEngine;
using Verse;
using static RimDND.ClassWindow;

namespace RimDND;

internal sealed class FormChoice : Window
{
    readonly OriginComp owner;
    readonly string source;
    readonly Action<string> chosen;
    readonly string[] options;
    Vector2 scroll;
    readonly Color gold=new(1,.84f,.54f);
    internal FormChoice(OriginComp owner,string source,Action<string> chosen){
        this.owner=owner;this.source=source;this.chosen=chosen;
        options=Forms.Bodies.Keys.Where(id=>Forms.Legal(source,id)).ToArray();
        doCloseX=forcePause=absorbInputAroundWindow=true;
    }
    protected override float Margin=>0;
    public override Vector2 InitialSize=>new(Math.Min(UI.screenWidth-24,672),Math.Min(UI.screenHeight-32,642));
    public override void DoWindowContents(Rect r){
        var font=Text.Font;var anchor=Text.Anchor;var color=GUI.color;
        var style=owner.PawnStyle;
        bool wild=source=="wild",poly=source is "poly" or "truePoly";
        try{
            style.Paint(r.size);
            OverviewWash(new(-30,0,r.width+60,r.height),new Color(.01f,.02f,.04f,.85f));
            void Label(float x,float y,float w,string text,Color ink,bool large=false){
                GUI.color=ink;Text.Font=large?GameFont.Medium:GameFont.Small;
                var area=new Rect(x,y,w,large?34:24);
                var translated=DisplayText.Get(text);
                var shown=translated.Truncate(w);
                Widgets.Label(area,shown);
                if(shown!=translated)TooltipHandler.TipRegion(area,translated);
                GUI.color=Color.white;
            }
            Text.Anchor=TextAnchor.MiddleLeft;
            OverviewWash(new(-30,0,r.width+60,88),new Color(.01f,.02f,.04f,.55f));
            DivineArt.Draw(59,22,17,60,1);
            Label(96,14,r.width-144,source switch{"wild"=>"Wild Shape","animalShapes"=>"Animal Shapes","poly"=>"Polymorph","truePoly"=>"True Polymorph",_=>"Shapechange"},gold,true);
            Label(96,49,r.width-118,poly?"Replace all six scores. Hostile creatures can resist with Wisdom.":"Keep Intelligence, Wisdom and Charisma. Take the body's physical scores.",Color.white);
            OverviewRule(26,88,r.width-52);
            float width=r.width-60;
            var view=new Rect(22,96,r.width-44,r.height-170);
            Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,width,options.Length*68));
            try{
                float y=0;
                foreach(string id in options){
                    var def=Forms.Race(id);
                    var row=new Rect(0,y,width,66);
                    bool current=source=="shapechange" && owner.ChangingShape && owner.FormRace==def;
                    bool locked=current || wild && !owner.KnowsWild(id);
                    bool preferred=wild && owner.WildDefault==id;
                    if(Mouse.IsOver(row)||preferred)OverviewWash(row,preferred?style.Row:style.Selected);
                    var ink=locked?style.Muted:Color.white;
                    var stages=def.race.AnyPawnKind?.lifeStages;
                    if(id=="Human")DivineArt.Draw(57,10,y+9,48,1);
                    else if(stages?.LastOrDefault()?.bodyGraphicData?.Graphic?.MatSouth?.mainTexture is Texture tex){
                        GUI.color=ink;GUI.DrawTexture(new Rect(3,y+2,62,62),tex,ScaleMode.ScaleToFit);GUI.color=Color.white;
                    }
                    Label(76,y+7,220,Forms.Label(id),locked?ink:gold);
                    var scores=Forms.Scores(def);
                    Label(76,y+32,width-210,$"STR {scores[0]}    DEX {scores[1]}    CON {scores[2]}"+(poly?$"    INT {scores[3]}    WIS {scores[4]}    CHA {scores[5]}":""),ink);
                    Label(width-315,y+7,156,$"{Forms.Speed(def):0.#} cells/s",style.Muted);
                    Label(width-128,y+7,123,owner.DisplayLife(source,id)+" vitality",ink);
                    Label(width-128,y+32,124,current?"Current":locked?"Druid "+owner.WildRank(id):preferred?"Auto   ›":"Choose   ›",locked?ink:gold);
                    OverviewRule(10,y+66,width-20);
                    if(!locked && Widgets.ButtonInvisible(row)){Close();chosen(id);return;}
                    y+=68;
                }
            }finally{Widgets.EndScrollView();}
            Label(30,r.height-66,r.width-60,"When vitality runs out, excess damage carries over to the original body.",gold);
            Label(30,r.height-41,r.width-60,wild?"Auto remembers your choice. Beast Spells unlocks at Druid 18.":"Beasts stow weapons. A human guise allows speech and gestures.",Color.white);
        }finally{GUI.color=color;Text.Anchor=anchor;Text.Font=font;}
    }
}
