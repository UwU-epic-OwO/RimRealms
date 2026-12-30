using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Missing keys in existing colonies retain the hazard rules of their era.
public sealed partial class SetupControls : GameComponent
{
    Options local;
    internal static Options CurrentOptions=>Current.Game?.GetComponent<SetupControls>()?.local;
    public SetupControls(Game game){
        local=RimDndMod.Defaults?.Copy();
        // Biome definitions outlive a colony. Restore the default before generating
        // the starting map, even if the last colony opted out of encounters.
        if(Scribe.mode==LoadSaveMode.Inactive && RimDndMod.Settings is {} settings)
            Bestiary.SyncWildlife(local.newColonyBestiary);
    }
    bool hazardEra,bodyHealth;
    internal bool nativeLineages,bestiaryEncounters;
    bool colonyRulesLoaded;
    static bool HadPack(string id)=>ScribeMetaHeaderUtility.loadedModIdsList?.Contains(id,StringComparer.OrdinalIgnoreCase)==true;
    internal static bool BestiaryEncounters=>Current.Game?.GetComponent<SetupControls>() is {colonyRulesLoaded:true} colony
        ? colony.bestiaryEncounters : RimDndMod.Settings?.newColonyBestiary!=false;
    internal static bool NativeLineages=>Heritage.NativeEnabled &&
        (Current.Game?.GetComponent<SetupControls>() is {colonyRulesLoaded:true} colony
            ? colony.nativeLineages : RimDndMod.Settings?.newColonyLineages!=false);
    internal static bool BodyHealth=>Current.Game?.GetComponent<SetupControls>()?.bodyHealth==true;
    internal void SyncBodies(){
        if(!bodyHealth)return;
        foreach(var p in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive.ToArray())
            p.GetComp<OriginComp>()?.SyncBody();
    }
    internal static bool HazardsEnabled=>RimDndMod.Settings?.legacySaves==true ||
        Current.Game?.GetComponent<SetupControls>()?.hazardEra==true;
    public override void LoadedGame(){
        RimDndMod.Refresh();
        // Colonies from before SetupControls have no component node to deserialize.
        if(!colonyRulesLoaded){
            local.balance.badges=false;
            nativeLineages=HadPack(Ancestry.LegacyPackage);
            bestiaryEncounters=HadPack(Bestiary.LegacyPackage);
        }
        colonyRulesLoaded=true;
        Bestiary.SyncWildlife();
        SyncBodies();
        OriginComp.ApplySlaveRule();
    }
    public override void StartedNewGame(){
        RimDndMod.Refresh();
        colonyRulesLoaded=true;
        nativeLineages=RimDndMod.Settings.newColonyLineages;
        bestiaryEncounters=RimDndMod.Settings.newColonyBestiary;
        Bestiary.SyncWildlife();
        hazardEra=true;
        bodyHealth=RimDndMod.Settings?.newColonyHealth==true;
        SyncBodies();
        StartBadges();
    }
    public override void ExposeData(){
        Scribe_Deep.Look(ref local,"rrColonyOptions");
        if(local==null){
            local=RimDndMod.Defaults.Copy();
            local.balance.badges=false;
        }
        BadgeData();
        // Always write both choices. After the first upgrade the old package IDs can disappear.
        if(Scribe.mode==LoadSaveMode.LoadingVars)colonyRulesLoaded=true;
        Scribe_Values.Look(ref nativeLineages,"rrNativeLineages",HadPack(Ancestry.LegacyPackage),forceSave:true);
        Scribe_Values.Look(ref bestiaryEncounters,"rrBestiaryEncounters",HadPack(Bestiary.LegacyPackage),forceSave:true);
        Scribe_Values.Look(ref hazardEra,"rrHazardEra",false);
        Scribe_Values.Look(ref bodyHealth,"rrBodyHealth",false);
    }
}

[StaticConstructorOnStartup]
internal static class CreationStrip
{
    static readonly FieldInfo Index=AccessTools.Field(typeof(Page_ConfigureStartingPawns),"curPawnIndex");
    static CreationStrip(){
        var patch=new Harmony("rimrealms.character");
        patch.Patch(AccessTools.DeclaredMethod(typeof(Page_SelectStoryteller),"DoWindowContents"),
            postfix:new HarmonyMethod(typeof(CreationStrip),nameof(StoryRules)));
        patch.Patch(AccessTools.Method(typeof(Pawn_GuestTracker),nameof(Pawn_GuestTracker.SetGuestStatus)),
            postfix:new HarmonyMethod(typeof(CreationStrip),nameof(AfterGuestStatus)));
        patch.Patch(AccessTools.Method(typeof(Page_ConfigureStartingPawns),"DoWindowContents"),
            postfix:new HarmonyMethod(typeof(CreationStrip),nameof(AfterPage)));
        patch.Patch(AccessTools.Method(typeof(BackstoryDef),nameof(BackstoryDef.FullDescriptionFor)),
            postfix:new HarmonyMethod(typeof(CreationStrip),nameof(AfterStory)));
    }

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Game,object> prompted=new();
    static void StoryRules(Page_SelectStoryteller __instance,Rect __0){
        if(Current.Game?.InitData==null || !__instance.IsOpen || Current.ProgramState==ProgramState.Playing)return;
        bool open=Widgets.ButtonText(new Rect(__0.width-222,112,194,34),DisplayText.Get("RimRealms rules"));
        if(!prompted.TryGetValue(Current.Game,out _)){
            prompted.Add(Current.Game,new object());
            open=true;
        }
        if(open && !Find.WindowStack.IsOpen<RulesWindow>())Find.WindowStack.Add(new RulesWindow());
    }

    static void AfterGuestStatus(Pawn ___pawn){
        if(RimDndMod.Settings?.slaveClasses==false && ___pawn.Faction==Faction.OfPlayer && ___pawn.IsSlave)
            ___pawn.GetComp<OriginComp>()?.CheckSlaveClass();
    }

    internal static Pawn Candidate(Page_ConfigureStartingPawns page){
        var pawns=Find.GameInitData?.startingAndOptionalPawns;
        return page!=null && Index?.GetValue(page) is int i && i>=0 && i<(pawns?.Count??0)?pawns[i]:null;
    }

    // Use the same description in the starting roster, bio card and editors
    // that consult BackstoryDef. Never replace vanilla skills or work restrictions.
    static void AfterStory(BackstoryDef __instance,Pawn __0,ref TaggedString __result){
        if(RimDndMod.Settings==null || RimDndMod.Settings.mode==WorldMode.Neutral ||
           (__0!=null && (!RimDndMod.Included(__0) || __0.RaceProps?.Humanlike!=true)))return;
        var bonus=OriginTemplates.Bonus(__instance);
        var lines=new System.Collections.Generic.List<string>();
        for(int i=0;i<6;i++)if(bonus[i]>0)lines.Add(DisplayText.Get(ScoreWindow.Names[i])+" +"+bonus[i]);
        if(lines.Count==0)return;
        string heading="RimRealms_StoryBonus".Translate();
        string note=heading.Colorize(ColoredText.TipSectionTitleColor)+"\n"+string.Join("   ·   ",lines);
        if(RimDndMod.Settings.mode==WorldMode.ClassesOnly)note+="\n"+"RimRealms_StoryClass".Translate();
        __result=__result.ToString().TrimEnd()+"\n\n"+note;
    }

    // Draw inside the vanilla page. No extra input layer competes for hover,
    // keyboard focus or tooltip ownership while the player inspects the roster.
    static void AfterPage(Page_ConfigureStartingPawns __instance,Rect __0){
        if(Current.Game?.InitData==null || !__instance.IsOpen)return;
        float width=Mathf.Clamp(__0.width-264,340,660);
        var bounds=new Rect(Mathf.Max(0,__0.width-width-55),0,width,38);
        var anchor=Text.Anchor;var font=Text.Font;var wrap=Text.WordWrap;var ink=GUI.color;
        Widgets.BeginGroup(bounds);
        try{
            Text.Font=GameFont.Small;
            Text.Anchor=TextAnchor.UpperLeft;
            GUI.color=Color.white;
            Draw(bounds.AtZero(),Candidate(__instance));
        }
        finally{
            Widgets.EndGroup();
            Text.Anchor=anchor;Text.Font=font;Text.WordWrap=wrap;GUI.color=ink;
        }
    }

    static void Draw(Rect rect,Pawn p){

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
                Widgets.Label(new Rect(item.x+22,0,step-22,36),DisplayText.Get(block.Scores[i].ToString()));
                TooltipHandler.TipRegion(item,DisplayText.Get($"{ScoreWindow.Names[i]}   {block.Scores[i]}\nBase   {block.Base[i]}     Backstory   +{block.Scores[i]-block.Base[i]}")+"\n\n"+ScoreWindow.AbilityHelp(i));
                if(Widgets.ButtonInvisible(item))comp.OpenScores(true);
            }
            Text.Anchor=old;
        }
        string label="Ability scores";
        string tip=RimDndMod.Settings.mode==WorldMode.Neutral?"Neutral mode keeps all abilities at 10.":
            !allowed?"Scores are unavailable for this pawn.":
            !comp.MayEditScores(true)?"Inspect this pawn’s scores. Editing is locked.":
            "Roll, rearrange or buy the selected pawn’s ability scores.";
        TooltipHandler.TipRegion(button,DisplayText.Get(tip));
        if(Widgets.ButtonText(button,DisplayText.Get(label),true,true,allowed))comp.OpenScores(true);
        var rulesButton=new Rect(x+179,0,161,36);
        TooltipHandler.TipRegion(rulesButton,"RRHelp_open".Translate());
        if(Widgets.ButtonText(rulesButton,DisplayText.Get("RimRealms rules")))Find.WindowStack.Add(new RulesWindow());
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
        using var palette=style.Enter();
        style.Paint(rect.size);
        ClassWindow.OverviewWash(new Rect(-70,-40,rect.width+140,250),new Color(.01f,.025f,.035f,.9f));
        panel.Draw(new Rect(46,29,rect.width-92,rect.height-117),draft);
        ClassWindow.OverviewRule(45,rect.height-86,rect.width-90);
        TooltipHandler.TipRegion(new Rect(54,rect.height-77,134,38),"RRHelp_cancel".Translate());
        TooltipHandler.TipRegion(new Rect(rect.width-255,rect.height-77,198,38),"RRHelp_apply".Translate());
        if(RulesPanel.Choice(new Rect(54,rect.height-77,134,38),"Cancel",style,false))Close();
        if(RulesPanel.Choice(new Rect(rect.width-255,rect.height-77,198,38),"RR_ConfirmColony".Translate(),style,true)){
            bool changed=RimDndMod.Settings.heroicRolls!=draft.heroicRolls;
            RimDndMod.Settings.Use(draft);
            RimDndMod.Instance.WriteSettings();
            if(changed && Find.GameInitData?.startingAndOptionalPawns is { } list)
                foreach(var p in list)p.GetComp<OriginComp>()?.RefreshCandidate();
            Close();
        }
    }
}

internal sealed partial class RulesPanel
{
    Vector2 scroll;
    bool showAncestries,showMonsters;
    int tab=4;
    float height;
    static readonly string[] Tabs={"Ability scores","World & creatures","Combat","Display","RR_Quick","RR_FineBalance"};
    static Color Gold=>SheetStyle.Accent(new Color(1f,.82f,.51f));
    internal static bool Choice(Rect r,string title,SheetStyle style,bool chosen){
        var anchor=Text.Anchor;
        bool hover=Mouse.IsOver(r);
        ClassWindow.OverviewWash(r,chosen||hover?style.Selected:style.Row);
        if(chosen)ClassWindow.OverviewRule(r.x,r.yMax-2,r.width);
        GUI.color=chosen||hover?Gold:Color.white;
        Text.Anchor=TextAnchor.MiddleCenter;
        Widgets.Label(r,DisplayText.Get(title));
        Text.Anchor=anchor;GUI.color=Color.white;
        return Widgets.ButtonInvisible(r);
    }
    public void Draw(Rect rect,Options o){
        var oldFont=Text.Font;var color=GUI.color;var anchor=Text.Anchor;bool wrap=Text.WordWrap;
        var style=SheetStyle.For(o.theme);
        Text.Anchor=TextAnchor.MiddleCenter;Text.Font=GameFont.Medium;
        GUI.color=Gold;
        Widgets.Label(new Rect(rect.x,rect.y,rect.width,36),DisplayText.Get("RimRealms   ·   World rules"));
        GUI.color=style.Muted;Text.Font=GameFont.Small;
        Widgets.Label(new Rect(rect.x,rect.y+36,rect.width,27),
            (SetupControls.CurrentOptions==null?"RR_ScopeDefaults":"RR_ScopeLocal").Translate());
        GUI.color=Color.white;
        ClassWindow.OverviewRule(rect.x,rect.y+70,rect.width);
        float col=rect.width/Tabs.Length;
        for(int i=0;i<Tabs.Length;i++){
            int id=i==0?4:i==5?5:i-1;
            if(Choice(new Rect(rect.x+i*col,rect.y+78,col-2,38),id>=4?Tabs[id].Translate().ToString():Tabs[id],style,tab==id)){
                tab=id;scroll=Vector2.zero;height=0;
            }
        }
        rect.yMin+=128;
        float w=rect.width-20,y=2;
        // Guard the viewport before entering scroll coordinates so hidden rows cannot cover the tabs.
        bool inView=Mouse.IsOver(rect);
        Widgets.BeginScrollView(rect,ref scroll,new Rect(0,0,w,Math.Max(rect.height,height)));
        try{
            Text.WordWrap=true;Text.Anchor=TextAnchor.MiddleLeft;Text.Font=GameFont.Small;
            void Help(string key,float size){
                var row=new Rect(8,y,w-16,size);
                if(inView && Mouse.IsOver(row))TooltipHandler.TipRegion(row,key.Translate());
            }
            void Note(string text,string help=null){
                GUI.color=style.Muted;
                float lines=Text.CalcHeight(DisplayText.Get(text),w-22);
                if(help!=null)Help(help,lines+3);
                Widgets.Label(new Rect(8,y,w-22,lines+3),DisplayText.Get(text));
                y+=lines+10;GUI.color=Color.white;
            }
            void Toggle(string key,string text,ref bool flag){
                var label=DisplayText.Get(text);
                float size=Math.Max(32,Text.CalcHeight(label,w-56)+4);
                Help(key,size);
                Widgets.CheckboxLabeled(new Rect(8,y,w-22,size),label,ref flag);
                y+=size+4;
            }
            bool Sources(string help,string key,ref bool expanded){
                Help(help,34);
                if(Choice(new Rect(8,y,w-22,34),(expanded?"−   ":"+   ")+key.Translate(),style,expanded))
                    expanded=!expanded;
                y+=43;
                return expanded;
            }
            int Select(string key,string label,int active,params string[] labels){
                Help(key,62);
                GUI.color=Gold;
                Widgets.Label(new Rect(8,y,w-16,26),DisplayText.Get(label));y+=28;
                GUI.color=Color.white;
                float width=(w-16)/labels.Length;
                for(int i=0;i<labels.Length;i++)
                    if(Choice(new Rect(8+width*i,y,width-3,34),labels[i],style,i==active))active=i;
                y+=42;
                return active;
            }
            if(tab>=4){y=Quick(o,w,style,tab==5);}
            else if(tab==0){
                o.heroicRolls=Select("RRHelp_heroicRolls","Base scores before backstories",o.heroicRolls?1:0,"Average   ·   8–12","4d6   ·   drop lowest")==1;
                Note(o.heroicRolls?"Roll four six-sided dice for each ability and drop the lowest. Scores range from 3 to 18.":"Each ability has an equal chance of being 8, 9, 10, 11 or 12.");
                o.setupAccess=(ScoreAccess)Select("RRHelp_setupAccess","Before landing",(int)o.setupAccess,"Once","Unlimited","Locked");
                o.joinAccess=(ScoreAccess)Select("RRHelp_joinAccess","After joining the colony",(int)o.joinAccess,"Once","Unlimited","Locked");
                Note("Once allows one roll and one change. Starting pawns get a fresh allowance when they land.");
                Toggle("RRHelp_pointBuy","Allow point buy as an alternative to rolling",ref o.pointBuy);
                if(o.pointBuy){
                    Help("RRHelp_buyBudget",34);
                    Widgets.Label(new Rect(8,y,w*.47f,34),DisplayText.Get("Point budget   ·   "+o.buyBudget));
                    if(Choice(new Rect(w-222,y,43,32),"−",style,false))o.buyBudget=Math.Max(15,o.buyBudget-1);
                    if(Choice(new Rect(w-174,y,43,32),"+",style,false))o.buyBudget=Math.Min(42,o.buyBudget+1);
                    if(Choice(new Rect(w-126,y,112,32),"Reset to 27",style,false))o.buyBudget=27;
                    y+=39;
                    Note("Start at 8 in each ability. Each increase costs one point through 13, then two points for 14 and 15.");
                }
            }else if(tab==1){
                o.mode=(WorldMode)Select("RRHelp_mode","Attribute effects",(int)o.mode,"Living world","Neutral","Classes only");
                Note(o.mode switch{
                    WorldMode.Neutral=>"Display six 10s and suspend score editing and attribute effects. Stored rolls are preserved.",
                    WorldMode.ClassesOnly=>"Only classed pawns use attribute effects. You can still prepare a recruit’s scores before choosing a class.",
                    _=>"All eligible pawns use six attributes. Humanlike pawns also gain backstory bonuses."});
                if(Translator.TryTranslate("RR_BestiaryMigration",out var beastNotice))Note(beastNotice);
                var world=Current.ProgramState==ProgramState.Playing && o==RimDndMod.Settings
                    ? Current.Game.GetComponent<SetupControls>() : null;
                if(world!=null)
                    Toggle("RRHelp_bestiaryEncounters","RR_ColonyBestiary".Translate(),ref world.bestiaryEncounters);
                else Toggle("RRHelp_bestiaryEncounters","RR_NewBestiary".Translate(),ref o.newColonyBestiary);
                if(Translator.TryTranslate("RR_AncestriesMigration",out var migration))Note(migration);
                if(Heritage.NativeEnabled){
                    if(world!=null)
                        Toggle("RRHelp_nativeLineages","RR_ColonyLineages".Translate(),ref world.nativeLineages);
                    else Toggle("RRHelp_nativeLineages","RR_NewLineages".Translate(),ref o.newColonyLineages);
                    Toggle("RRHelp_ancestryFactions","Include ancestries in factions",ref o.ancestryFactions);
                    if(o.ancestryFactions)AncestryControls(o,w,ref y);
                    Note("RR_Module_AncestryHelp".Translate());
                    if(o.ancestryFactions && Sources("RRHelp_ancestrySources","RR_Module_AncestrySources",ref showAncestries)){
                        foreach(var family in AncestryGeneration.Families){
                            int mode=Select("RRHelp_ancestryChoice",family.native.LabelCap,(int)family.Mode(o),"Auto","RimRealms",
                                "RR_Module_External".Translate(),"RR_Module_Both".Translate(),"Off");
                            if(mode==0)o.ancestryChoices.Remove(family.native.defName);
                            else o.ancestryChoices[family.native.defName]=mode;
                            Note(family.Summary(o));
                        }
                    }
                }
                if(ModsConfig.IdeologyActive){
                    bool allow=o.slaveClasses;
                    Toggle("RRHelp_slaveClasses","RRSlaveClasses".Translate().ToString(),ref allow);
                    if(allow)o.slaveClasses=true;
                    else if(o.slaveClasses)Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        "RRSlaveClassRemoval".Translate(),()=>{
                            o.slaveClasses=false;
                            if(o==RimDndMod.Settings && Current.ProgramState==ProgramState.Playing)
                                OriginComp.ApplySlaveRule();
                        },true));
                }
                Toggle("RRHelp_showVisitorBuilds","RR_VisitorShow".Translate(),ref o.showVisitorBuilds);
                o.raiderFrequency=Select("RRHelp_raiderFrequency","Adventurers among eligible raiders",o.raiderFrequency,"Off","1 in 10","1 in 5","Half","RR_Third".Translate());
                Note("Small raids are exempt. Adventurers scale with the strongest classed adults on the map, within the raid budget.");
                Toggle("RRHelp_FrontierJobs","RR_FrontierJobs".Translate(),ref o.frontierJobs);
                Toggle("RRHelp_Gear","RR_Gear".Translate(),ref o.adventurerGear);
                if(o.adventurerGear){
                    Toggle("RRHelp_GearTech","RR_GearTech".Translate(),ref o.limitGearTech);
                    Toggle("RRHelp_GearNative","RR_GearNative".Translate(),ref o.nativeGearOnly);
                }
                int levels=o.enemyLevelPercent switch{75=>0,125=>2,150=>3,_=>1};
                levels=Select("RRHelp_enemyLevelPercent","Adventurer level relative to the party",levels,
                    "75% · Lower","100% · Matched","125% · Veteran","150% · Elite");
                o.enemyLevelPercent=new[]{75,100,125,150}[levels];
                Note("Scales the level target derived from your classed adults before raid-budget costs are paid. Levels stay within 1–20; no raw attributes or combat stats are changed.");
                o.enemyAbilityActivity=Select("RRHelp_enemyAbilityActivity","Hostile ability activity",o.enemyAbilityActivity,
                    "RR_EnemyActivityMeasured".Translate().ToString(),"RR_EnemyActivityStandard".Translate().ToString(),
                    "RR_EnemyActivityAggressive".Translate().ToString());
                Note("Controls how often hostile adventurers reconsider abilities and how long they pause between releases. Real warmups, cooldowns, slots and targeting still apply.");
                int cap=o.enemySpellCap switch{0=>0,3=>1,6=>2,_=>3};
                cap=Select("RRHelp_enemySpellCap","Highest spell rank hostile adventurers may use",cap,
                    "Cantrips only","Ranks 1–3","Ranks 1–6","All ranks");
                o.enemySpellCap=new[]{0,3,6,9}[cap];
                Note("Limits hostile prepared spells and validates casts again at release. Higher tiers enable control spells and Power Word Kill. This does not change player spells or raise hostile attributes.");
                Toggle("RRHelp_monsterWildlife","Bestiary wildlife in local biomes",ref o.monsterWildlife);
                Toggle("RRHelp_monsterVisitors","Passing monster groups",ref o.monsterVisitors);
                Toggle("RRHelp_caravanMonsters","Monster encounters on caravan journeys",ref o.caravanMonsters);
                Toggle("RRHelp_monsterSites","Quests at monster lairs and adventurer camps",ref o.monsterSites);
                Note("Auto uses a compatible creature from another mod when available. Off stops new Bestiary encounters for that species. These options leave existing animals and other mods’ spawns alone.");
                if(Sources("RRHelp_beastSources","RR_Module_BeastSources",ref showMonsters)){
                    foreach(var entry in Bestiary.Entries){
                        int mode=Select("RRHelp_monsterChoice",entry.LabelCap,entry.Mode(o),"Auto","RimRealms","Off");
                        if(mode==0)o.monsterChoices.Remove(entry.defName);
                        else o.monsterChoices[entry.defName]=mode;
                        Note(entry.Description(o));
                    }
                }
                Toggle("RRHelp_wildDragons","Allow rare visits from wild skywyrms",ref o.wildDragons);
                Note("Visitors can be tamed and trained. Turning this off only stops future visits.");
                if(o.wildDragons){
                    Toggle("RRHelp_overlapDragons","Allow visits alongside other wild dragons",ref o.overlapDragons);
                    Note("When off, a wild dragon from a supported mod pauses new skywyrm visits on its map. Tamed dragons can always share the map.");
                }
                Toggle("RRHelp_mappedFormsOnly","Limit modded forms to mapped creatures",ref o.mappedFormsOnly);
                Toggle("RRHelp_rollSpecies","Apply the world roll method to animal variation",ref o.rollSpecies);
                Note(o.rollSpecies?"Roll deviations around the species template. Average rolls use 10 as the midpoint and 4d6 uses 12.":"Animals keep their species template with up to one point of variation per score.");
                Toggle("RRHelp_normalizeAnimals","Normalize animal effects on the human curve",ref o.normalizeAnimals);
                Note("Off compares variation with the species baseline. On uses the human curve relative to a typical member of that species. Both preserve typical vanilla stats.");
                Toggle("RRHelp_autoTemplates","Infer missing species templates and backstory bonuses",ref o.autoTemplates);
                Note("Excluded race names, separated by commas. Use internal ThingDef names such as Human or Bear_Grizzly.","RRHelp_excluded");
                Help("RRHelp_excluded",32);
                o.excluded=Widgets.TextField(new Rect(8,y,w-22,32),o.excluded??"");y+=42;
            }else if(tab==2){
                o.criticals=(CombatScope)Select("RRHelp_criticals","Basic critical hits",(int)o.criticals,"Off","Classes only","All eligible");
                Note("Hostile physical attacks have a 5% chance to deal double damage. Champions use their own chance. Combat Extended handles its own melee criticals.");
                o.evasion=(CombatScope)Select("RRHelp_evasion","Ranged evasion",(int)o.evasion,"Off","Classes only","All eligible");
                Note("Each Dexterity modifier above the species baseline adds 5 percentage points. Evasion caps at 60%. Shooting above 10 counters up to 10 points. Critical hits bypass evasion.");
                y+=8;
                Toggle("RRHelp_blastSaves","Dexterity saves against explosions",ref o.blastSaves);
                Toggle("RRHelp_trapSaves","Dexterity saves against spike traps",ref o.trapSaves);
                Note("Success halves the blast or all hits from one trap. Evasion prevents damage on success and halves it on failure. Fragments remain separate.");
                Toggle("RRHelp_lanceSaves","Saving throws against psychic lances",ref o.lanceSaves);
                Note("Wisdom resists psychic shock. Charisma resists insanity. A resisted shot still uses a charge.");
                Toggle("RRHelp_forceSaves","Strength saves against Push, Forceful and Hill’s Tumble",ref o.forceSaves);
                Toggle("RRHelp_foodSaves","Constitution saves against food poisoning",ref o.foodSaves);
                Toggle("RRHelp_woundSaves","Constitution saves against wound infections",ref o.woundSaves);
                Toggle("RRHelp_outbreakSaves","Constitution saves against disease outbreaks",ref o.outbreakSaves);
                Note("After exposure, resist food poisoning at DC 12, wound infection at DC 14 or an outbreak at DC 16. Treatment and immunity still matter.");
                Toggle("RRHelp_legacySaves","Also apply these saves to older colonies",ref o.legacySaves);
                Note("Colonies started before this update keep their original rules unless this option is enabled.");
                if(Current.ProgramState!=ProgramState.Playing)Toggle("RRHelp_newColonyHealth","RR_BodySetting".Translate().ToString(),ref o.newColonyHealth);
                Note("RR_BodyWarning".Translate().ToString());
                if(Current.ProgramState==ProgramState.Playing)Note((SetupControls.BodyHealth?"RR_BodyOn":"RR_BodyOff").Translate().ToString());
                if(!SetupControls.BodyHealth)Note("Start with 50 vitality. Class levels add hit points and your Constitution modifier per level. Unclassed pawns count once. Base vitality reduces incoming damage after wards and armor. Injuries reduce current vitality for spell checks.");
            }else{
                o.theme=(SheetTheme)Select("RRHelp_theme","Default theme",(int)o.theme,System.Enum.GetNames<SheetTheme>());
                Toggle("RRHelp_ShowLevels","RR_ShowLevels".Translate(),ref o.showLevels);
                Toggle("RRHelp_showSaveText","Show saving throw results above pawns",ref o.showSaveText);
                Toggle("RRHelp_showSaveHistory","Keep and display saving throw history",ref o.showSaveHistory);
                Note("Stores the last 200 rolls per colony. Disabling history pauses recording and hides saved rolls without changing outcomes.");
            }
            height=y+12;
        }finally{
            Widgets.EndScrollView();
            Text.Font=oldFont;Text.Anchor=anchor;Text.WordWrap=wrap;GUI.color=color;
        }
    }
}
