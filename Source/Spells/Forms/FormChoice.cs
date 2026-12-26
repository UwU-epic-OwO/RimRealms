using System;
using System.Linq;
using UnityEngine;
using Verse;
using static RimDND.ClassWindow;

namespace RimDND;

internal sealed class FormChoice : Window
{
    // A form list may include hundreds of races. Index names when the window opens
    // and defer graphics, score templates and vitality to the visible rows.
    sealed class Entry
    {
        internal readonly string id,name,provider,search,powers;
        internal readonly ThingDef def;
        internal readonly int rank;
        internal readonly bool current,locked;
        internal Entry(OriginComp owner,string source,string id){
            this.id=id;
            def=Forms.Race(id);
            name=Forms.Label(id);
            provider=def?.modContentPack?.Name??"RimWorld";
            powers=source is "shapechange" or "truePoly"?OriginComp.BorrowedLabels(def):"";
            search=name+" "+id+" "+provider+" "+def?.modContentPack?.PackageIdPlayerFacing+" "+powers;
            current=source=="shapechange" && owner.ChangingShape && owner.FormRace==def;
            rank=source=="wild"?owner.WildRank(id):0;
            locked=current || source=="wild" && !owner.KnowsWild(id);
        }
    }
    const float RowHeight=78;
    readonly OriginComp owner;
    readonly string source;
    readonly Action<string> chosen;
    readonly Entry[] options;
    Entry[] shown;
    string query="";
    Vector2 scroll;
    readonly Color gold=new(1,.84f,.54f),bronze=new(.91f,.65f,.42f);
    internal FormChoice(OriginComp owner,string source,Action<string> chosen){
        this.owner=owner;this.source=source;this.chosen=chosen;
        options=Forms.Bodies.Keys.Where(id=>Forms.Legal(source,id)).Select(id=>new Entry(owner,source,id))
            .OrderBy(e=>e.locked).ThenBy(e=>e.rank).ThenBy(e=>e.name,StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(e=>e.id,StringComparer.Ordinal).ToArray();
        shown=options;
        doCloseX=forcePause=absorbInputAroundWindow=true;
        closeOnAccept=false;
    }
    void Filter(string value){
        query=value;
        var terms=value.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        shown=terms.Length==0?options:options.Where(e=>terms.All(t=>e.search.Contains(t,StringComparison.OrdinalIgnoreCase))).ToArray();
        scroll=Vector2.zero;
    }
    protected override float Margin=>0;
    public override Vector2 InitialSize=>new(Math.Min(UI.screenWidth-24,730),Math.Min(UI.screenHeight-32,700));
    public override void DoWindowContents(Rect r){
        var font=Text.Font;var anchor=Text.Anchor;var color=GUI.color;bool wrap=Text.WordWrap;
        var style=owner.PawnStyle;
        bool wild=source=="wild",poly=source is "poly" or "truePoly";
        string selected=null;
        try{
            Text.WordWrap=false;
            using var palette=style.Enter();
            style.Paint(r.size);
            OverviewWash(new(-30,0,r.width+60,r.height),new Color(.01f,.02f,.04f,.85f));
            void Label(float x,float y,float w,string text,Color ink,bool large=false,bool translate=true){
                GUI.color=ink;Text.Font=large?GameFont.Medium:GameFont.Small;
                var area=new Rect(x,y,w,large?34:24);
                var translated=translate?DisplayText.Get(text):text;
                var clipped=translated.Truncate(w);
                Widgets.Label(area,clipped);
                if(clipped!=translated)TooltipHandler.TipRegion(area,translated);
                GUI.color=Color.white;
            }
            Text.Anchor=TextAnchor.MiddleLeft;
            OverviewWash(new(-30,0,r.width+60,88),new Color(.01f,.02f,.04f,.55f));
            DivineArt.Draw(59,22,17,60,1);
            Label(96,14,r.width-144,source switch{"wild"=>"Wild Shape","animalShapes"=>"Animal Shapes","poly"=>"Polymorph","truePoly"=>"True Polymorph",_=>"Shapechange"},gold,true);
            Label(96,49,r.width-118,poly?"Replace all six scores. Hostile creatures can resist with Wisdom.":"Keep Intelligence, Wisdom and Charisma. Take the body's physical scores.",Color.white);
            OverviewRule(26,88,r.width-52);
            var field=new Rect(26,99,r.width-190,30);
            var clear=new Rect(field.xMax+4,99,32,30);
            var next=Widgets.TextField(field,query,96);
            if(next.Length==0)Label(field.x+9,102,field.width-16,"RR_FormFind".Translate(),style.Muted,translate:false);
            TooltipHandler.TipRegion(field,"RR_FormSearchTip".Translate());
            if(Widgets.ButtonText(clear,"×",false))next="";
            TooltipHandler.TipRegion(clear,DisplayText.Get("Clear search"));
            if(query!=next)Filter(next);
            Text.Anchor=TextAnchor.MiddleRight;
            Label(clear.xMax+4,102,96,$"{shown.Length} / {options.Length}",gold,translate:false);
            Text.Anchor=TextAnchor.MiddleLeft;

            var view=new Rect(22,138,r.width-44,r.height-214);
            float width=view.width-18;
            if(shown.Length==0){
                Text.Anchor=TextAnchor.MiddleCenter;
                Label(view.x,view.center.y-12,view.width,(options.Length==0?"RR_FormEmpty":"RR_FormNoMatches").Translate(),gold,translate:false);
                Text.Anchor=TextAnchor.MiddleLeft;
            }else{
                bool inView=Mouse.IsOver(view);
                var auto=wild?owner.WildDefault:null;
                Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,width,shown.Length*RowHeight));
                try{
                    int first=Math.Max(0,Mathf.FloorToInt(scroll.y/RowHeight));
                    int end=Math.Min(shown.Length,Mathf.CeilToInt((scroll.y+view.height)/RowHeight));
                    for(int i=first;i<end;i++){
                        var e=shown[i];
                        float y=i*RowHeight;
                        var row=new Rect(0,y,width,RowHeight-2);
                        bool preferred=auto==e.id,over=inView && Mouse.IsOver(row);
                        if(over || preferred)OverviewWash(row,over?style.Selected:style.Row);
                        var ink=e.locked?style.Muted:Color.white;
                        if(e.id=="Human")DivineArt.Draw(57,11,y+13,50,1);
                        else if(e.def!=null && Forms.Kind(e.def)?.lifeStages?.LastOrDefault()?.bodyGraphicData?.Graphic?.MatSouth?.mainTexture is Texture tex){
                            GUI.color=ink;GUI.DrawTexture(new Rect(3,y+5,66,66),tex,ScaleMode.ScaleToFit);GUI.color=Color.white;
                        }
                        if(over)TooltipHandler.TipRegion(row,e.name+"   ·   "+e.provider+"\n"+e.id+
                            (e.powers.Length>0?"\n\n"+e.powers:""));
                        Label(76,y+2,width-325,e.name,e.locked?ink:gold,translate:false);
                        Label(76,y+25,width-213,e.powers.Length>0?e.powers:e.provider,e.powers.Length>0?bronze:style.Muted,translate:false);
                        var scores=Forms.Scores(e.def);
                        Label(76,y+48,width-213,$"STR {scores[0]}    DEX {scores[1]}    CON {scores[2]}"+(poly?$"    INT {scores[3]}    WIS {scores[4]}    CHA {scores[5]}":""),ink);
                        Text.Anchor=TextAnchor.MiddleRight;
                        Label(width-245,y+2,115,$"{Forms.Speed(e.def):0.#} cells/s",style.Muted);
                        Label(width-125,y+2,116,"RR_FormVitality".Translate(owner.DisplayLife(source,e.id)),ink,translate:false);
                        if(wild)Label(width-135,y+25,126,"RR_FormDruidRank".Translate(e.rank),e.locked?bronze:style.Muted,translate:false);
                        Label(width-135,y+48,126,e.current?"Current":e.locked?"Locked":preferred?"Auto   ›":"Choose   ›",e.locked?bronze:gold);
                        Text.Anchor=TextAnchor.MiddleLeft;
                        OverviewRule(10,y+76,width-20);
                        if(!e.locked && inView && Widgets.ButtonInvisible(row)){selected=e.id;break;}
                    }
                }finally{Widgets.EndScrollView();}
            }
            Label(30,r.height-66,r.width-60,"When vitality runs out, excess damage carries over to the original body.",gold);
            Label(30,r.height-41,r.width-60,wild?"Auto remembers your choice. Beast Spells unlocks at Druid 18.":"Beasts stow weapons. A human guise allows speech and gestures.",Color.white);
        }finally{GUI.color=color;Text.Anchor=anchor;Text.Font=font;Text.WordWrap=wrap;}
        if(selected!=null){Close(false);chosen(selected);}
    }
}
