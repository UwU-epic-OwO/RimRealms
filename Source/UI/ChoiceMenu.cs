using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimDND;

// Only RimRealms-owned choice lists use this window. Map orders still use vanilla FloatMenu.
// Keep a fixed anchor while filtering or moving the cursor between a tray and its menu.
internal sealed partial class ChoiceMenu : Window
{
    readonly FloatMenuOption[] items;
    readonly string title;
    readonly Vector2 anchor;
    static readonly Color Gold=new(1f,.84f,.55f),Muted=new(.72f,.76f,.77f);
    const float Inset=10,Header=38;
    bool Searchable=>items.Length>=10;
    float Top=>Header+(Searchable?39:0);
    Vector2 scroll;
    string query="";
    int[] shown;
    float[] heights;
    float total;
    protected override float Margin=>0;

    internal static ChoiceMenu Create(List<FloatMenuOption> options,string title=null)=>new(options,title);

    ChoiceMenu(List<FloatMenuOption> options,string title){
        items=options.ToArray();
        this.title=DisplayText.Get(title??"Choose an option");
        anchor=UI.MousePositionOnUIInverted;
        layer=WindowLayer.Super;
        closeOnClickedOutside=true;
        absorbInputAroundWindow=true;
        closeOnAccept=false;
        closeOnCancel=true;
        forcePause=true;
        doWindowBackground=false;
        soundAppear=null;
        soundClose=null;
        onlyOneOfTypeAllowed=false;
    }

    // Always measure in the same font and wrapping mode used for drawing. The tray and
    // character sheet can both open this menu from a no-wrap label or a tiny text row.
    protected override void SetInitialSizeAndPosition(){
        var font=Text.Font;var wrap=Text.WordWrap;
        try{
            Text.Font=GameFont.Small;Text.WordWrap=true;
            float width=Math.Min(UI.screenWidth-16,Math.Clamp(items.Select(o=>Text.CalcSize(o.Label).x+68).DefaultIfEmpty(0).Max(),326,510));
            heights=items.Select(o=>Math.Max(39,Mathf.Ceil(Text.CalcHeight(o.Label,width-66))+16)).ToArray();
            Filter();
            float height=Math.Min(UI.screenHeight-16,Math.Min(568,Top+Math.Max(42,heights.Sum())+Inset));
            float x=Mathf.Clamp(anchor.x-36,8,UI.screenWidth-width-8);
            float y=Mathf.Clamp(anchor.y-Header/2,8,UI.screenHeight-height-8);
            windowRect=new Rect(Mathf.Round(x),Mathf.Round(y),Mathf.Ceil(width),Mathf.Ceil(height));
        }finally{Text.Font=font;Text.WordWrap=wrap;}
    }

    void Filter(){
        string term=query.Trim();
        shown=Enumerable.Range(0,items.Length).Where(i=>term.Length==0 ||
            items[i].Label.Contains(term,StringComparison.OrdinalIgnoreCase)).ToArray();
        total=shown.Sum(i=>heights[i]);
        scroll=Vector2.zero;
    }

    public override void DoWindowContents(Rect rect){
        var font=Text.Font;var wrap=Text.WordWrap;var align=Text.Anchor;var color=GUI.color;
        Action chosen=null;
        try{
            Text.Font=GameFont.Small;Text.WordWrap=true;Text.Anchor=TextAnchor.MiddleLeft;
            GUI.color=Color.white;
            Widgets.DrawBoxSolid(rect,new Color(.036f,.067f,.081f,.99f));
            ClassWindow.OverviewRule(6,1,rect.width-12);
            GUI.color=Gold;
            Widgets.Label(new Rect(16,2,rect.width-60,34),title.Truncate(rect.width-60));
            GUI.color=Color.white;
            if(Widgets.ButtonText(new Rect(rect.width-37,4,31,29),"×",false)){Close();return;}
            if(Searchable){
                var search=new Rect(Inset,Header,rect.width-2*Inset-41,31);
                var text=Widgets.TextField(search,query);
                if(query=="" && text==""){
                    GUI.color=Muted;
                    Widgets.Label(new Rect(search.x+10,search.y,search.width-20,31),DisplayText.Get("Find"));
                    GUI.color=Color.white;
                }
                if(Widgets.ButtonText(new Rect(search.xMax+4,Header,37,31),"×"))text="";
                if(text!=query){query=text;Filter();}
            }
            var view=new Rect(Inset,Top,rect.width-2*Inset,rect.height-Top-Inset);
            float width=view.width-18;
            if(shown.Length==0){
                Widgets.Label(view,DisplayText.Get(items.Length==0?"No actions available.":"No matching options"));
                return;
            }
            Widgets.BeginScrollView(view,ref scroll,new Rect(0,0,width,total));
            try{
                float y=0;
                foreach(int i in shown){
                    float h=heights[i];
                    var row=new Rect(0,y,width,h-1);
                    y+=h;
                    if(row.yMax<scroll.y || row.y>scroll.y+view.height)continue;
                    var item=items[i];
                    bool over=Mouse.IsOver(row),enabled=!item.Disabled && item.action!=null;
                    bool selected=item.Label.StartsWith("✓",StringComparison.Ordinal);
                    Widgets.DrawBoxSolid(row,over && enabled?new Color(.18f,.30f,.33f):new Color(.09f,.14f,.16f));
                    if(selected || over && enabled)Widgets.DrawBoxSolid(new Rect(0,row.y,3,row.height),Gold);
                    GUI.color=enabled?(selected?Gold:Color.white):Muted;
                    Text.Anchor=TextAnchor.MiddleLeft;
                    Widgets.Label(new Rect(11,row.y,width-28,row.height),item.Label);
                    GUI.color=Color.white;
                    if(item.tooltip is TipSignal tip)TooltipHandler.TipRegion(row,tip);
                    if(enabled && Event.current.button==0 && Widgets.ButtonInvisible(row)){
                        chosen=item.action;
                        break;
                    }
                }
            }finally{Widgets.EndScrollView();}
        }finally{Text.Font=font;Text.WordWrap=wrap;Text.Anchor=align;GUI.color=color;}
        // Remove the parent first. Its close must never dismiss the child menu or targeter.
        if(chosen!=null){Close(false);chosen();}
    }
}
