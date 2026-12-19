using System;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Entry runs GameComponentUpdate even before the first map exists. Keep the controls
// alongside the vanilla page and leave the game's generation and selection code intact.
public sealed class SetupControls : GameComponent
{
    public SetupControls(Game game){}
    public override void GameComponentUpdate(){
        if(Current.Game?.InitData==null || LongEventHandler.AnyEventNowOrWaiting)return;
        var stack=Find.WindowStack;
        var page=stack?.WindowOfType<Page_ConfigureStartingPawns>();
        if(page!=null && stack.WindowOfType<CreationStrip>()==null)stack.Add(new CreationStrip(page));
    }
}

internal sealed class CreationStrip : Window
{
    readonly Page_ConfigureStartingPawns page;
    static readonly FieldInfo Index=typeof(Page_ConfigureStartingPawns).GetField("curPawnIndex",
        BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
    protected override float Margin=>0;
    public override Vector2 InitialSize=>new(340,35);
    internal CreationStrip(Page_ConfigureStartingPawns owner){
        page=owner;
        layer=WindowLayer.SubSuper;
        drawShadow=doWindowBackground=focusWhenOpened=closeOnCancel=closeOnAccept=false;
        soundAppear=soundClose=null;
    }
    internal Pawn Candidate{
        get{
            var pawns=Find.GameInitData?.startingAndOptionalPawns;
            return Index?.GetValue(page) is int i && i>=0 && i<(pawns?.Count??0)?pawns[i]:null;
        }
    }
    public override void WindowUpdate(){
        base.WindowUpdate();
        if(!page.IsOpen || Current.Game?.InitData==null){Close(false);return;}
        var r=page.windowRect;
        windowRect=new Rect(Mathf.Round(r.x+r.width*.5f-152),r.y+12,340,35);
    }
    public override void DoWindowContents(Rect rect){
        if(!page.IsOpen || Find.WindowStack.Windows.Any(w=>w!=this && w!=page && w.layer>=WindowLayer.Dialog &&
            w.absorbInputAroundWindow && w.IsOpen && Find.WindowStack.Windows.IndexOf(w)>Find.WindowStack.Windows.IndexOf(page)))return;
        var p=Candidate;
        var comp=p?.GetComp<OriginComp>();
        var button=new Rect(0,0,208,34);
        bool allowed=comp?.CanViewScores(true)==true;
        string label=p==null?"Choose scores":"Scores · "+p.LabelShortCap;
        string tip=RimDndMod.Settings.mode==WorldMode.Neutral?"Neutral mode keeps all abilities at 10.":
            !allowed?"Scores are unavailable for this pawn.":
            !comp.MayEditScores(true)?"Inspect this pawn’s scores. Editing is locked.":
            "Roll, rearrange or buy the selected pawn’s ability scores.";
        TooltipHandler.TipRegion(button,tip);
        if(Widgets.ButtonText(button,label.Truncate(188),true,true,allowed))comp.OpenScores(true);
        if(Widgets.ButtonText(new Rect(215,0,125,34),"RimRealms"))Find.WindowStack.Add(new RulesWindow());
    }
}

internal sealed class RulesWindow : Window
{
    readonly Options draft=RimDndMod.Settings.Copy();
    readonly RulesPanel panel=new();
    public override Vector2 InitialSize=>new(Math.Min(UI.screenWidth-32,790),Math.Min(UI.screenHeight-28,730));
    public RulesWindow(){absorbInputAroundWindow=true;doCloseX=true;closeOnAccept=false;layer=WindowLayer.Super;}
    public override void DoWindowContents(Rect rect){
        panel.Draw(new Rect(0,0,rect.width,rect.height-56),draft);
        if(Widgets.ButtonText(new Rect(0,rect.height-40,124,38),"Cancel"))Close();
        if(Widgets.ButtonText(new Rect(rect.width-208,rect.height-40,208,38),"Apply global rules")){
            bool changed=RimDndMod.Settings.heroicRolls!=draft.heroicRolls;
            RimDndMod.Settings.Use(draft);
            RimDndMod.Instance.WriteSettings();
            if(changed && Find.GameInitData?.startingAndOptionalPawns is { } list)
                foreach(var p in list)p.GetComp<OriginComp>()?.RefreshCandidate();
            Close();
        }
    }
}

internal sealed class RulesPanel
{
    Vector2 scroll;
    float height=1180;
    static readonly Color Gold=new(1f,.82f,.51f);
    public void Draw(Rect rect,Options o){
        var oldFont=Text.Font;var color=GUI.color;var anchor=Text.Anchor;bool wrap=Text.WordWrap;
        float w=rect.width-21,y=2;
        Widgets.BeginScrollView(rect,ref scroll,new Rect(0,0,w,Math.Max(rect.height,height)));
        try{
            Text.WordWrap=true;Text.Anchor=TextAnchor.MiddleLeft;Text.Font=GameFont.Small;
            void Section(string title){
                GUI.color=Gold;Text.Font=GameFont.Medium;
                Widgets.Label(new Rect(4,y,w-12,36),title);
                GUI.color=Color.white;Text.Font=GameFont.Small;
                ClassWindow.OverviewRule(0,y+36,w);y+=43;
            }
            void Note(string text){
                GUI.color=new Color(.76f,.82f,.85f);
                float lines=Text.CalcHeight(text,w-22);
                Widgets.Label(new Rect(8,y,w-22,lines+3),text);
                y+=lines+10;GUI.color=Color.white;
            }
            void Toggle(string text,ref bool flag){
                Widgets.CheckboxLabeled(new Rect(8,y,w-22,32),text,ref flag);
                y+=36;
            }
            int Select(string label,int active,params string[] labels){
                Widgets.Label(new Rect(8,y,w-16,26),label);y+=28;
                float width=(w-16)/labels.Length;
                for(int i=0;i<labels.Length;i++){
                    Rect r=new(8+width*i,y,width-4,34);
                    if(i==active){
                        ClassWindow.OverviewWash(r,SheetStyle.For(o.theme).Selected);
                        ClassWindow.OverviewRule(r.x,r.yMax-2,r.width);
                    }
                    GUI.color=i==active?Gold:Color.white;
                    if(Widgets.ButtonText(r,labels[i],i!=active))active=i;
                }
                GUI.color=Color.white;y+=41;
                return active;
            }
            Section("RimRealms   ·   World rules");
            Note("These settings apply to every colony. New rolls affect unedited starting candidates and newly generated scores. Previously saved scores stay intact.");
            o.mode=(WorldMode)Select("Attribute effects",(int)o.mode,"Living world","Neutral","Classes only");
            Note(o.mode switch{
                WorldMode.Neutral=>"Display six 10s and suspend score editing and attribute effects. Stored rolls are preserved.",
                WorldMode.ClassesOnly=>"Only classed pawns use attribute effects. You can still prepare a recruit’s scores before choosing a class.",
                _=>"All eligible pawns use six attributes. Humanlike pawns also gain backstory bonuses."});
            o.heroicRolls=Select("Base scores before backstories",o.heroicRolls?1:0,"Average   ·   8–12","4d6   ·   keep best 3")==1;
            Note(o.heroicRolls?"Roll four six-sided dice for each ability and drop the lowest. Scores range from 3 to 18.":"Each ability has an equal chance of being 8, 9, 10, 11 or 12.");
            Section("Character creation");
            o.setupAccess=(ScoreAccess)Select("Starting pawn selection",(int)o.setupAccess,"Once","Unlimited","Locked");
            o.joinAccess=(ScoreAccess)Select("After joining the colony",(int)o.joinAccess,"Once","Unlimited","Locked");
            Note("Once grants one new roll and one confirmation per pawn. Reopening shows the same offer. You can rearrange scores before confirming. Starting colonists also get the joining allowance after landing.");
            Toggle("Allow point buy as an alternative to rolling",ref o.pointBuy);
            if(o.pointBuy){
                Widgets.Label(new Rect(8,y,w*.47f,34),"Point budget   ·   "+o.buyBudget);
                if(Widgets.ButtonText(new Rect(w-222,y,43,32),"−"))o.buyBudget=Math.Max(15,o.buyBudget-1);
                if(Widgets.ButtonText(new Rect(w-174,y,43,32),"+"))o.buyBudget=Math.Min(42,o.buyBudget+1);
                if(Widgets.ButtonText(new Rect(w-126,y,112,32),"Reset to 27"))o.buyBudget=27;
                y+=39;
                Note("Start at 8 in each ability. Each increase costs one point through 13, then two points for 14 and 15.");
            }
            Section("Creatures and compatibility");
            Toggle("Apply the world roll method to animal variation",ref o.rollSpecies);
            Note(o.rollSpecies?"Roll deviations around the species template. Average rolls use 10 as the midpoint and 4d6 uses 12.":"Animals keep their species template with up to one point of variation per score.");
            Toggle("Normalize animal effects on the human curve",ref o.normalizeAnimals);
            Note("Off compares variation with the species baseline. On uses the human curve relative to a typical member of that species. Both preserve typical vanilla stats.");
            Toggle("Infer missing species templates and backstory bonuses",ref o.autoTemplates);
            Note("Excluded race names, separated by commas. Use internal ThingDef names such as Human or Bear_Grizzly.");
            o.excluded=Widgets.TextField(new Rect(8,y,w-22,32),o.excluded??"");y+=42;
            Section("Character sheets and combat feedback");
            o.theme=(SheetTheme)Select("Default theme",(int)o.theme,"Moonrise","Ember","Classic");
            Toggle("Show saving throw results above pawns",ref o.showSaveText);
            Toggle("Keep and display saving throw history",ref o.showSaveHistory);
            Note("Stores the last 200 rolls per colony. Disabling history pauses recording and hides saved rolls without changing outcomes.");
            height=y+12;
        }finally{
            Widgets.EndScrollView();
            Text.Font=oldFont;Text.Anchor=anchor;Text.WordWrap=wrap;GUI.color=color;
        }
    }
}
