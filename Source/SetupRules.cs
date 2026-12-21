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
    public override Vector2 InitialSize=>new(660,38);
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
        float width=Mathf.Clamp(r.width-300,340,660);
        windowRect=new Rect(Mathf.Round(r.xMax-width-Mathf.Clamp(r.width-width-240,22,77)),r.y+14,width,38);
    }
    public override void DoWindowContents(Rect rect){
        if(!page.IsOpen || Find.WindowStack.Windows.Any(w=>w!=this && w!=page && w.layer>=WindowLayer.Dialog &&
            w.absorbInputAroundWindow && w.IsOpen && Find.WindowStack.Windows.IndexOf(w)>Find.WindowStack.Windows.IndexOf(page)))return;
        var p=Candidate;
        var comp=p?.GetComp<OriginComp>();
        float x=rect.width-340;
        var button=new Rect(x,0,172,36);
        bool allowed=comp?.CanViewScores(true)==true;
        if(allowed && x>=252){
            var block=comp.GeneratedScores();
            float step=(x-8)/6;
            var old=Text.Anchor;
            Text.Anchor=TextAnchor.MiddleCenter;
            for(int i=0;i<6;i++){
                var item=new Rect(i*step,0,step,36);
                if(Mouse.IsOver(item))Widgets.DrawHighlight(item);
                AbilityMarks.Draw(i,item.x,6,24,Color.white);
                Widgets.Label(new Rect(item.x+22,0,step-22,36),block.Scores[i].ToString());
                TooltipHandler.TipRegion(item,$"{ScoreWindow.Names[i]}   {block.Scores[i]}\nBase   {block.Base[i]}     Backstory   +{block.Scores[i]-block.Base[i]}");
                if(Widgets.ButtonInvisible(item))comp.OpenScores(true);
            }
            Text.Anchor=old;
        }
        string label="Ability scores";
        string tip=RimDndMod.Settings.mode==WorldMode.Neutral?"Neutral mode keeps all abilities at 10.":
            !allowed?"Scores are unavailable for this pawn.":
            !comp.MayEditScores(true)?"Inspect this pawn’s scores. Editing is locked.":
            "Roll, rearrange or buy the selected pawn’s ability scores.";
        TooltipHandler.TipRegion(button,tip);
        if(Widgets.ButtonText(button,label,true,true,allowed))comp.OpenScores(true);
        if(Widgets.ButtonText(new Rect(x+179,0,161,36),"RimRealms rules"))Find.WindowStack.Add(new RulesWindow());
    }
}

internal sealed class RulesWindow : Window
{
    readonly Options draft=RimDndMod.Settings.Copy();
    readonly RulesPanel panel=new();
    protected override float Margin=>0;
    public override Vector2 InitialSize=>new(Math.Min(UI.screenWidth-32,842),Math.Min(UI.screenHeight-28,720));
    public RulesWindow(){absorbInputAroundWindow=true;doCloseX=true;closeOnAccept=false;layer=WindowLayer.Super;}
    public override void DoWindowContents(Rect rect){
        var style=SheetStyle.For(draft.theme);
        style.Paint(rect.size);
        ClassWindow.OverviewWash(new Rect(-70,-40,rect.width+140,250),new Color(.01f,.025f,.035f,.9f));
        panel.Draw(new Rect(46,29,rect.width-92,rect.height-117),draft);
        ClassWindow.OverviewRule(45,rect.height-86,rect.width-90);
        if(RulesPanel.Choice(new Rect(54,rect.height-77,134,38),"Cancel",style,false))Close();
        if(RulesPanel.Choice(new Rect(rect.width-255,rect.height-77,198,38),"Apply global rules",style,true)){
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
    int tab;
    float height;
    static readonly string[] Tabs={"Ability scores","World & creatures","Display"};
    static readonly Color Gold=new(1f,.82f,.51f);
    internal static bool Choice(Rect r,string title,SheetStyle style,bool chosen){
        var anchor=Text.Anchor;
        bool hover=Mouse.IsOver(r);
        ClassWindow.OverviewWash(r,chosen||hover?style.Selected:style.Row);
        if(chosen)ClassWindow.OverviewRule(r.x,r.yMax-2,r.width);
        GUI.color=chosen||hover?Gold:Color.white;
        Text.Anchor=TextAnchor.MiddleCenter;
        Widgets.Label(r,title);
        Text.Anchor=anchor;GUI.color=Color.white;
        return Widgets.ButtonInvisible(r);
    }
    public void Draw(Rect rect,Options o){
        var oldFont=Text.Font;var color=GUI.color;var anchor=Text.Anchor;bool wrap=Text.WordWrap;
        var style=SheetStyle.For(o.theme);
        Text.Anchor=TextAnchor.MiddleCenter;Text.Font=GameFont.Medium;
        GUI.color=Gold;
        Widgets.Label(new Rect(rect.x,rect.y,rect.width,36),"RimRealms   ·   World rules");
        GUI.color=style.Muted;Text.Font=GameFont.Small;
        Widgets.Label(new Rect(rect.x,rect.y+36,rect.width,27),"Applies to all colonies. Existing scores and confirmed choices are preserved.");
        GUI.color=Color.white;
        ClassWindow.OverviewRule(rect.x,rect.y+70,rect.width);
        float col=rect.width/3;
        for(int i=0;i<3;i++)
            if(Choice(new Rect(rect.x+i*col,rect.y+78,col-2,38),Tabs[i],style,tab==i)){
                tab=i;scroll=Vector2.zero;height=0;
            }
        rect.yMin+=128;
        float w=rect.width-20,y=2;
        Widgets.BeginScrollView(rect,ref scroll,new Rect(0,0,w,Math.Max(rect.height,height)));
        try{
            Text.WordWrap=true;Text.Anchor=TextAnchor.MiddleLeft;Text.Font=GameFont.Small;
            void Note(string text){
                GUI.color=style.Muted;
                float lines=Text.CalcHeight(text,w-22);
                Widgets.Label(new Rect(8,y,w-22,lines+3),text);
                y+=lines+10;GUI.color=Color.white;
            }
            void Toggle(string text,ref bool flag){
                Widgets.CheckboxLabeled(new Rect(8,y,w-22,32),text,ref flag);
                y+=36;
            }
            int Select(string label,int active,params string[] labels){
                GUI.color=Gold;
                Widgets.Label(new Rect(8,y,w-16,26),label);y+=28;
                GUI.color=Color.white;
                float width=(w-16)/labels.Length;
                for(int i=0;i<labels.Length;i++)
                    if(Choice(new Rect(8+width*i,y,width-3,34),labels[i],style,i==active))active=i;
                y+=42;
                return active;
            }
            if(tab==0){
                o.heroicRolls=Select("Base scores before backstories",o.heroicRolls?1:0,"Average   ·   8–12","4d6   ·   drop lowest")==1;
                Note(o.heroicRolls?"Roll four six-sided dice for each ability and drop the lowest. Scores range from 3 to 18.":"Each ability has an equal chance of being 8, 9, 10, 11 or 12.");
                o.setupAccess=(ScoreAccess)Select("Before landing",(int)o.setupAccess,"Once","Unlimited","Locked");
                o.joinAccess=(ScoreAccess)Select("After joining the colony",(int)o.joinAccess,"Once","Unlimited","Locked");
                Note("Once allows one roll and one change. Starting pawns get a fresh allowance when they land.");
                Toggle("Allow point buy as an alternative to rolling",ref o.pointBuy);
                if(o.pointBuy){
                    Widgets.Label(new Rect(8,y,w*.47f,34),"Point budget   ·   "+o.buyBudget);
                    if(Choice(new Rect(w-222,y,43,32),"−",style,false))o.buyBudget=Math.Max(15,o.buyBudget-1);
                    if(Choice(new Rect(w-174,y,43,32),"+",style,false))o.buyBudget=Math.Min(42,o.buyBudget+1);
                    if(Choice(new Rect(w-126,y,112,32),"Reset to 27",style,false))o.buyBudget=27;
                    y+=39;
                    Note("Start at 8 in each ability. Each increase costs one point through 13, then two points for 14 and 15.");
                }
            }else if(tab==1){
                o.mode=(WorldMode)Select("Attribute effects",(int)o.mode,"Living world","Neutral","Classes only");
                Note(o.mode switch{
                    WorldMode.Neutral=>"Display six 10s and suspend score editing and attribute effects. Stored rolls are preserved.",
                    WorldMode.ClassesOnly=>"Only classed pawns use attribute effects. You can still prepare a recruit’s scores before choosing a class.",
                    _=>"All eligible pawns use six attributes. Humanlike pawns also gain backstory bonuses."});
                if(ModsConfig.BiotechActive && ModsConfig.IsActive("rimrealms.ancestors")){
                    Toggle("Include ancestries in factions",ref o.ancestryFactions);
                    Note("One in five eligible new Baseliners from supported factions can have a RimRealms ancestry. Existing pawns and other mods’ xenotypes stay as they are.");
                }
                o.raiderFrequency=Select("Adventurers among eligible raiders",o.raiderFrequency,"Off","1 in 10","1 in 5","Half");
                Note("Small raids are exempt. Adventurers scale with the strongest classed adults on the map, within the raid budget.");
                if(ModsConfig.IsActive("rimrealms.bestiary")){
                    Toggle("Bestiary wildlife in local biomes",ref o.monsterWildlife);
                    Toggle("Passing monster groups",ref o.monsterVisitors);
                    Toggle("Monster encounters on caravan journeys",ref o.caravanMonsters);
                    Toggle("Quests at monster lairs and adventurer camps",ref o.monsterSites);
                    Note("Auto uses a compatible creature from another mod when available. Off stops new Bestiary encounters for that species. These options leave existing animals and other mods’ spawns alone.");
                    foreach(var entry in Bestiary.Entries){
                        int mode=Select(entry.LabelCap,entry.Mode(o),"Auto","RimRealms","Off");
                        if(mode==0)o.monsterChoices.Remove(entry.defName);
                        else o.monsterChoices[entry.defName]=mode;
                        Note(entry.Description(o));
                    }
                    Toggle("Allow rare visits from wild skywyrms",ref o.wildDragons);
                    Note("Visitors can be tamed and trained. Turning this off only stops future visits.");
                    if(o.wildDragons){
                        Toggle("Allow visits alongside other wild dragons",ref o.overlapDragons);
                        Note("When off, a wild dragon from a supported mod pauses new skywyrm visits on its map. Tamed dragons can always share the map.");
                    }
                }
                Toggle("Apply the world roll method to animal variation",ref o.rollSpecies);
                Note(o.rollSpecies?"Roll deviations around the species template. Average rolls use 10 as the midpoint and 4d6 uses 12.":"Animals keep their species template with up to one point of variation per score.");
                Toggle("Normalize animal effects on the human curve",ref o.normalizeAnimals);
                Note("Off compares variation with the species baseline. On uses the human curve relative to a typical member of that species. Both preserve typical vanilla stats.");
                Toggle("Infer missing species templates and backstory bonuses",ref o.autoTemplates);
                Note("Excluded race names, separated by commas. Use internal ThingDef names such as Human or Bear_Grizzly.");
                o.excluded=Widgets.TextField(new Rect(8,y,w-22,32),o.excluded??"");y+=42;
            }else{
                o.theme=(SheetTheme)Select("Default theme",(int)o.theme,"Moonrise","Ember","Classic");
                Toggle("Show saving throw results above pawns",ref o.showSaveText);
                Toggle("Keep and display saving throw history",ref o.showSaveHistory);
                Note("Stores the last 200 rolls per colony. Disabling history pauses recording and hides saved rolls without changing outcomes.");
            }
            height=y+12;
        }finally{
            Widgets.EndScrollView();
            Text.Font=oldFont;Text.Anchor=anchor;Text.WordWrap=wrap;GUI.color=color;
        }
    }
}
