using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using static RimDND.ClassWindow;

namespace RimDND;

internal sealed class InnateBook : Window
{
    readonly OriginComp owner;
    readonly Spellbook book;
    public InnateBook(OriginComp c){
        owner=c;book=new Spellbook(c);doCloseX=true;forcePause=true;closeOnClickedOutside=true;
    }
    public override Vector2 InitialSize=>new(Math.Min(UI.screenWidth-32,940),Math.Min(UI.screenHeight-32,600));
    public override void DoWindowContents(Rect rect){
        if(!owner.CanCommandHero || !owner.HasBook){Close();return;}
        using var palette=owner.PawnStyle.Enter();
        owner.PawnStyle.Paint(rect.size);
        Widgets.Label(new Rect(36,24,rect.width-75,32),DisplayText.Get(owner.HeritageName+"   ·   Innate spells"));
        book.Draw(new Rect(36,64,rect.width-72,rect.height-102));
    }
}

public sealed partial class AttributeTab
{
    int pathPawn;
    string previewFamily,previewPath;
    bool anatomy;
    Vector2 pathScroll,detailScroll;
    static int Mark(string family,string path)=>family switch{
        "Dragonborn"=>path switch{
            "Blue" or "Bronze"=>FeatureArt.Bolt,"White" or "Silver"=>FeatureArt.Ray,
            "Green"=>FeatureArt.Evocation,"Copper" or "Black"=>FeatureArt.Attack,_=>FeatureArt.Fireball},
        "Goliath"=>path switch{
            "Cloud"=>FeatureArt.Haste,"Fire"=>FeatureArt.Fireball,"Frost"=>FeatureArt.Ray,
            "Stone"=>FeatureArt.Armor,"Storm"=>FeatureArt.Bolt,_=>FeatureArt.Surge},
        "Aasimar"=>path=="Heavenly Wings"?FeatureArt.Haste:path=="Inner Radiance"?FeatureArt.Boon:FeatureArt.Evocation,
        _ when VanillaLineages.For(family) is {} gift=>gift.icon,
        _ when AlliedFolk.Profiles.TryGetValue(family,out var entry)=>entry.Art,
        "Tabaxi"=>FeatureArt.Haste,"Loxodon"=>48,"Shifter"=>FeatureArt.Surge,
        "Goblin" or "Kobold"=>FeatureArt.Book,
        "Dwarf"=>FeatureArt.Armor,"Orc"=>FeatureArt.Surge,"Halfling"=>48,
        "Human"=>path=="Scholar"?FeatureArt.Book:path=="Scout"?FeatureArt.Haste:FeatureArt.Training,
        "Elf"=>path=="Wood"?FeatureArt.Recovery:path=="Drow"?FeatureArt.Evocation:FeatureArt.Book,
        "Tiefling"=>path=="Infernal"?FeatureArt.Fireball:path=="Abyssal"?FeatureArt.Ray:FeatureArt.Evocation,
        _=>path=="Forest"?FeatureArt.Recovery:FeatureArt.Style
    };
    internal static string BranchName(string family,string path)=>
        family is "Goliath" or "Dragonborn" or "Elf" or "Gnome" or "Tiefling"
            ? ("RR_Branch"+path).Translate().ToString():DisplayText.Get(path);
    internal static string Milestones(string family,string path)=>family switch{
        "Goliath"=>"<b>Giant ancestry</b>   ·   "+(path switch{
            "Cloud"=>"Martial    /    Aim at a clear cell",
            "Stone" or "Storm"=>"Reactions    /    Enable while drafted",
            _=>"Martial    /    Enable on weapon hits"})+
            "\nUses equal your proficiency bonus. Each use returns after 24 colony hours.\n\n<b>Level 5   ·   Large Form</b>\nOnce a day, grow for 60 seconds. Gain 40% melee damage, 25% movement speed and 50% carrying capacity.",
        "Dragonborn"=>"<b>Level 5   ·   Draconic Flight</b>\nFly up to 15 cells outdoors. Both launch and landing must be clear of roofs.",
        "Aasimar"=>"<b>Healing Hands</b>   ·   Martial\nTouch an adjacent ally or yourself to heal fresh injuries. Each use returns after 24 colony hours.",
        "Tabaxi" or "Loxodon" or "Shifter"=>"<b>Martial tray</b>\nSelect the ability to use it. Right-click to configure automatic use.",
        "Dwarf"=>"<b>Stonecunning</b>   ·   Martial\nSense hidden enemies within 12 cells. Each use returns after 24 colony hours.",
        "Goblin" or "Kobold"=>"RR_FrontierWork".Translate().ToString(),
        "Orc"=>"<b>Adrenaline Rush</b>   ·   Martial\nGain temporary hit points equal to four times your proficiency bonus for 6 seconds. Uses return after 6 colony hours.",
        "Human" or "Halfling"=>"<b>Automatic rerolls</b>\nUse the ability tray to toggle the reroll. Saving throw results are recorded on the character sheet.",
        _=>"<b>Innate magic</b>   ·   Spells\nYour highest mental ability sets spell strength. Free casts are spent before class slots."
    };
    void AncestryPanel(Rect area,OriginComp c,Pawn p){
        var families=c.Families.ToArray();
        if(families.Length==0){CreaturePanel(area,c);return;}
        if(pathPawn!=p.thingIDNumber){
            pathPawn=p.thingIDNumber;anatomy=false;previewFamily=previewPath=null;
            pathScroll=detailScroll=Vector2.zero;
        }
        var toggle=new Rect(area.xMax-156,area.y,156,31);
        OverviewWash(toggle,Mouse.IsOver(toggle)?Selected:Panel);
        Label(toggle.x,toggle.y,toggle.width,31,anatomy?"‹   Lineage":"Creature details   ›",Gold,Center);
        if(Widgets.ButtonInvisible(toggle)){anatomy=!anatomy;scroll=Vector2.zero;}
        string titleText=VanillaLineages.For(c.HeritageName)?.Label??(AlliedFolk.Family(p.def)!=null?p.def.LabelCap.ToString():
            AlliedFolk.ForPawn(p) is string ally?ally:
            Ancestry.Of(p).Concept+"   ·   "+(p.genes?.XenotypeLabelCap.ToString()??""));
        Label(area.x+8,area.y,area.width-175,31,titleText,Gold);
        area.yMin+=37;
        if(anatomy){CreaturePanel(area,c);return;}
        if(!families.Contains(previewFamily) || !c.OptionsForFamily(previewFamily).Contains(previewPath)){
            previewFamily=c.HeritageName??families[0];
            previewPath=c.Lineage(previewFamily);
        }
        var picks=families.SelectMany(f=>c.OptionsForFamily(f).Select(t=>(family:f,path:t))).ToArray();
        float left=Math.Min(263,area.width*.35f);
        bool locked=c.HeritageLocked;
        float width=left-18;
        Widgets.BeginScrollView(new Rect(area.x,area.y,left,area.height),ref pathScroll,new Rect(0,0,width,picks.Length*43));
        try{
            for(int i=0;i<picks.Length;i++){
                var (family,path)=picks[i];
                var r=new Rect(0,43*i,width,40);
                bool selected=family==previewFamily && path==previewPath;
                bool current=family==c.HeritageName && path==c.Lineage(family);
                if(selected || Mouse.IsOver(r))OverviewWash(r,selected?Selected:Panel);
                if(current)Widgets.DrawBoxSolid(new Rect(0,r.y+4,3,32),Gold);
                string title=VanillaLineages.For(family)?.Label??(families.Length>1 && path!=family?DisplayText.Get(family)+" · "+BranchName(family,path):BranchName(family,path));
                FeatureArt.Draw(Mark(family,path),7,r.y+4,32);
                Label(44,r.y,width-47,40,title,selected?Gold:locked&&!current?Muted:Light);
                TooltipHandler.TipRegion(r,DisplayText.Get(title+(current?" · Active":"")));
                if(Widgets.ButtonInvisible(r)){previewFamily=family;previewPath=path;detailScroll=Vector2.zero;}
            }
        }finally{Widgets.EndScrollView();}
        float x=area.x+left+15,w=area.width-left-25,y=area.y;
        bool live=c.HeritageName==previewFamily && previewPath==c.Lineage(previewFamily);
        FeatureArt.Draw(Mark(previewFamily,previewPath),x,y+2,53);
        var vanilla=VanillaLineages.For(previewFamily);
        Label(x+63,y,w-63,34,vanilla?.Label??BranchName(previewFamily,previewPath),Gold,TextAnchor.MiddleLeft,Large);
        Label(x+64,y+33,w-64,22,live?locked?"Active lineage":"Current default":"Preview",live?Good:Muted);
        OverviewRule(x,y+61,w);
        string detail=OriginComp.HeritageText(previewFamily,previewPath);
        if(previewFamily=="Tiefling")detail+="\n\nEmber scales resist "+(previewPath=="Abyssal"?"poison":previewPath=="Chthonic"?"necrotic damage":"fire")+".";
        if(c.ExternalHeritage && previewFamily=="Dragonborn")detail="Your xenotype supplies its own breath and defenses.";
        else if(c.ExternalHeritage)detail+="\n\nYour xenotype supplies its own genes and biological defenses.";
        float longevity=Longevity.Factor(p);
        if(longevity>1)detail+="\n\n"+"RR_AdultLongevity".Translate(longevity.ToString("0.###"));
        if(previewFamily=="Aasimar" && c.HasHalo)detail+="\n\n"+"RR_HaloEffect".Translate();
        if(live && c.ScaleClimate(true)<0)detail+="\n\n"+"RR_ColdScales".Translate();
        if(live && c.ScaleClimate(false)>0)detail+="\n\n"+"RR_WarmScales".Translate(c.ScaleClimate(false));
        if(previewFamily=="Elf")detail+="\n\n"+"RR_ElfTrance".Translate();
        if(previewFamily=="Gnome")detail+="\n\n"+("RR_Gnome"+previewPath).Translate();
        if(vanilla!=null)detail+="\n"+"RR_VanillaGift".Translate()+"\n\n<b>"+vanilla.Power+"</b>\n"+vanilla.Effect+"\n"+"RR_AlliedUses".Translate();
        else if(AlliedFolk.Known(previewFamily))
            detail+="\n\n<b>"+AlliedFolk.Text(previewFamily,"Power")+"</b>\n"+AlliedFolk.Text(previewFamily,"Effect")+"\n"+"RR_AlliedUses".Translate();
        else detail+="\n\n"+Milestones(previewFamily,previewPath);
        if(families.Length>1)detail+="\n\nChoose one tradition. Inherited genes from both parents remain in effect.";
        var body=new Rect(x,y+70,w,Math.Max(46,area.height-121));
        Text.Font=GameFont.Small;Text.Anchor=TextAnchor.UpperLeft;Text.WordWrap=true;
        float h=Text.CalcHeight(DisplayText.Get(detail),w-19)+12;
        Widgets.BeginScrollView(body,ref detailScroll,new Rect(0,0,w-19,h));
        try{GUI.color=Light;Widgets.Label(new Rect(0,0,w-19,h),DisplayText.Get(detail));}
        finally{Widgets.EndScrollView();Text.WordWrap=false;GUI.color=Color.white;}
        float bottom=area.yMax-40;
        OverviewRule(x,bottom-6,w);
        if(!locked && c.CanCommandHero){
            bool ready=c.CanChoosePath;
            var apply=new Rect(x,bottom,w,38);
            OverviewWash(apply,ready && Mouse.IsOver(apply)?Selected:Panel);
            Label(x,bottom,w,38,ready?"RR_BranchCommit".Translate(BranchName(previewFamily,previewPath)).ToString():"Undraft and leave combat to choose",ready?Gold:Muted,Center);
            if(ready && Widgets.ButtonInvisible(apply))c.ChoosePath(previewFamily,previewPath);
        }else if(live && c.HasPalette){
            var colors=new Rect(x,bottom,w,38);
            OverviewWash(colors,Mouse.IsOver(colors)?Selected:Panel);
            Label(x,bottom,w,38,(c.naturalColors?"RR_RestorePalette":"RR_OriginalColors").Translate(),Gold,Center);
            if(Widgets.ButtonInvisible(colors)){c.naturalColors=!c.naturalColors;c.RefreshPalette();}
        }else Label(x,bottom,w,38,live?vanilla!=null?"RR_PassiveGift".Translate().ToString():"Active   ·   See ability trays for powers":"Preview only",Muted,Center);
    }
}
