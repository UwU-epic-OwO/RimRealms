using RimWorld;
using Verse;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace RimDND;

public enum WorldMode { Living, Neutral, ClassesOnly }

public enum ScoreAccess { Once, Unlimited, Locked }

public sealed partial class Options : ModSettings
{
    public WorldMode mode;
    public bool heroicRolls,rollSpecies;
    public CombatScope criticals=CombatScope.All,evasion=CombatScope.All;
    public bool newColonyHealth,mappedFormsOnly;
    public bool foodSaves=true,woundSaves=true,outbreakSaves=true;
    public bool blastSaves=true,trapSaves=true,lanceSaves=true,forceSaves=true,legacySaves;
    public bool newColonyLineages=true,newColonyBestiary=true;
    public bool overlapDragons=false,wildDragons=true,ancestryFactions=true;
    public int ancestryPercent=20;
    public bool adventurerAncestries;
    public bool monsterSites=true,caravanMonsters=true,monsterVisitors=true,monsterWildlife=true;
    public Dictionary<string,int> monsterChoices=new();
    public Dictionary<string,int> ancestryChoices=new();
    public bool pointBuy=true;
    public bool slaveClasses=true;
    public bool onlyRimRealmsRaids;
    public int raidShare=100,classCostPercent=100,fixedRaidLevel;
    // Signed slider position, not a multiplier on the final headcount.
    internal int RaidSize {
        get=>100-classCostPercent;
        set=>classCostPercent=100-Math.Clamp(value,-100,100);
    }
    public bool outlawCamps=true;
    public Dictionary<string,int> raidWeights=new();
    public HashSet<string> bannedSpells=new(),excludedFactions=new();
    internal int Weight(PathClass path)=>raidWeights.TryGetValue(path.ToString(),out int w)?Math.Clamp(w,0,5):1;
    public bool adventurerGear=true,limitGearTech=true,nativeGearOnly,frontierJobs=true;
    public bool showVisitorBuilds;
    public int enemyLevelPercent=100,enemyAbilityActivity=1,enemySpellCap=9;
    public int buyBudget=27;
    public ScoreAccess setupAccess=ScoreAccess.Unlimited,joinAccess=ScoreAccess.Once;
    void NormalizeEnemyOptions(){
        enemyLevelPercent=enemyLevelPercent is 75 or 125 or 150?enemyLevelPercent:100;
        enemyAbilityActivity=Math.Clamp(enemyAbilityActivity,0,2);
        enemySpellCap=Math.Clamp(enemySpellCap,0,9);
        raidShare=Math.Clamp(raidShare,0,100);
        classCostPercent=Math.Clamp(classCostPercent,0,200);
        fixedRaidLevel=Math.Clamp(fixedRaidLevel,0,20);
    }
    internal Options Copy(){
        var copy=(Options)MemberwiseClone();
        copy.balance=balance.Copy();
        copy.monsterChoices=new(monsterChoices);
        copy.raidWeights=new(raidWeights);
        copy.bannedSpells=new(bannedSpells);
        copy.excludedFactions=new(excludedFactions);
        copy.ancestryChoices=new(ancestryChoices);
        return copy;
    }
    internal void Use(Options source){
        balance=source.balance.Copy();
        newColonyHealth=source.newColonyHealth;
        mappedFormsOnly=source.mappedFormsOnly;
        criticals=source.criticals;evasion=source.evasion;
        foodSaves=source.foodSaves;woundSaves=source.woundSaves;outbreakSaves=source.outbreakSaves;
        blastSaves=source.blastSaves;trapSaves=source.trapSaves;
        forceSaves=source.forceSaves;lanceSaves=source.lanceSaves;legacySaves=source.legacySaves;
        slaveClasses=source.slaveClasses;
        onlyRimRealmsRaids=source.onlyRimRealmsRaids;
        raidShare=source.raidShare;
        classCostPercent=source.classCostPercent;
        fixedRaidLevel=source.fixedRaidLevel;
        outlawCamps=source.outlawCamps;
        raidWeights=new(source.raidWeights);
        bannedSpells=new(source.bannedSpells);
        excludedFactions=new(source.excludedFactions);
        frontierJobs=source.frontierJobs;
        adventurerGear=source.adventurerGear;limitGearTech=source.limitGearTech;nativeGearOnly=source.nativeGearOnly;
        showVisitorBuilds=source.showVisitorBuilds;
        enemyLevelPercent=source.enemyLevelPercent;enemyAbilityActivity=source.enemyAbilityActivity;
        enemySpellCap=source.enemySpellCap;
        NormalizeEnemyOptions();
        monsterSites=source.monsterSites;
        caravanMonsters=source.caravanMonsters;
        monsterVisitors=source.monsterVisitors;
        monsterWildlife=source.monsterWildlife;
        monsterChoices=new(source.monsterChoices);
        ancestryChoices=new(source.ancestryChoices);
        wildDragons=source.wildDragons;
        overlapDragons=source.overlapDragons;
        newColonyBestiary=source.newColonyBestiary;
        newColonyLineages=source.newColonyLineages;
        ancestryFactions=source.ancestryFactions;
        ancestryPercent=source.ancestryPercent;
        adventurerAncestries=source.adventurerAncestries;
        heroicRolls=source.heroicRolls;rollSpecies=source.rollSpecies;
        setupAccess=source.setupAccess;joinAccess=source.joinAccess;
        pointBuy=source.pointBuy;buyBudget=source.buyBudget;
        theme=source.theme;guildStyle=source.guildStyle;mode=source.mode;
        autoTemplates=source.autoTemplates;normalizeAnimals=source.normalizeAnimals;
        showLevels=source.showLevels;showSaveHistory=source.showSaveHistory;showSaveText=source.showSaveText;excluded=source.excluded;
    }
    public SheetTheme theme;
    public GuildStyle guildStyle=GuildStyle.Guild;
    public bool autoTemplates=true,normalizeAnimals;
    public bool showLevels=true,showSaveHistory=true,showSaveText=true;
    public string excluded = "";
    public override void ExposeData()
    {
        Scribe_Deep.Look(ref balance,"rrBalance");
        balance??=new();
        Scribe_Values.Look(ref criticals,"rrCriticals",CombatScope.All);
        Scribe_Values.Look(ref evasion,"rrEvasion",CombatScope.All);
        Scribe_Values.Look(ref foodSaves,"rrFoodSaves",true);
        Scribe_Values.Look(ref woundSaves,"rrWoundSaves",true);
        Scribe_Values.Look(ref outbreakSaves,"rrOutbreakSaves",true);
        Scribe_Values.Look(ref blastSaves,"rrBlastSaves",true);
        Scribe_Values.Look(ref trapSaves,"rrTrapSaves",true);
        Scribe_Values.Look(ref forceSaves,"rrForceSaves",true);
        Scribe_Values.Look(ref lanceSaves,"rrLanceSaves",true);
        Scribe_Values.Look(ref legacySaves,"rrLegacySaves");
        Scribe_Values.Look(ref newColonyHealth,"rrNewColonyHealth",false);
        Scribe_Values.Look(ref mappedFormsOnly,"rrMappedFormsOnly",false);
        Scribe_Values.Look(ref slaveClasses,"rrSlaveClasses",true);
        Scribe_Values.Look(ref onlyRimRealmsRaids,"rrOnlyRimRealmsRaids");
        Scribe_Values.Look(ref raidShare,"rrRaidShare",100);
        Scribe_Values.Look(ref classCostPercent,"rrClassCost",100);
        Scribe_Values.Look(ref fixedRaidLevel,"rrFixedRaidLevel");
        Scribe_Values.Look(ref outlawCamps,"rrOutlawCamps",true);
        Scribe_Collections.Look(ref raidWeights,"rrRaidWeights",LookMode.Value,LookMode.Value);
        Scribe_Collections.Look(ref bannedSpells,"rrBannedSpells",LookMode.Value);
        Scribe_Collections.Look(ref excludedFactions,"rrExcludedFactions",LookMode.Value);
        raidWeights??=new();
        bannedSpells??=new();
        excludedFactions??=new();
        Scribe_Values.Look(ref frontierJobs,"rrFrontierJobs",true);
        Scribe_Values.Look(ref adventurerGear,"rrAdventurerGear",true);
        Scribe_Values.Look(ref limitGearTech,"rrLimitGearTech",true);
        Scribe_Values.Look(ref nativeGearOnly,"rrNativeGearOnly");
        Scribe_Values.Look(ref showVisitorBuilds,"rrShowVisitorBuilds");
        Scribe_Values.Look(ref enemyLevelPercent,"rrEnemyLevelPercent",100);
        Scribe_Values.Look(ref enemyAbilityActivity,"rrEnemyAbilityActivity",1);
        Scribe_Values.Look(ref enemySpellCap,"rrEnemySpellCap",9);
        NormalizeEnemyOptions();
        Scribe_Values.Look(ref newColonyBestiary,"rrNewColonyBestiary",true);
        Scribe_Values.Look(ref newColonyLineages,"rrNewColonyLineages",true);
        Scribe_Values.Look(ref ancestryFactions,"rrAncestryFactions",true);
        Scribe_Values.Look(ref ancestryPercent,"rrAncestryPercent",20);
        ancestryPercent=Math.Clamp(ancestryPercent,0,100);
        Scribe_Values.Look(ref adventurerAncestries,"rrAdventurerAncestries",false);
        Scribe_Collections.Look(ref ancestryChoices,"rrAncestryChoices",LookMode.Value,LookMode.Value);
        ancestryChoices??=new();
        Scribe_Values.Look(ref overlapDragons,"rrOverlapDragons",false);
        Scribe_Values.Look(ref monsterSites,"rrMonsterSites",true);
        Scribe_Values.Look(ref caravanMonsters,"rrCaravanMonsters",true);
        Scribe_Values.Look(ref monsterVisitors,"rrMonsterVisitors",true);
        Scribe_Values.Look(ref monsterWildlife,"rrMonsterWildlife",true);
        Scribe_Collections.Look(ref monsterChoices,"rrMonsterChoices",LookMode.Value,LookMode.Value);
        monsterChoices??=new();
        Scribe_Values.Look(ref wildDragons,"rrWildDragons",true);
        Scribe_Values.Look(ref heroicRolls,"rrHeroicRolls");
        Scribe_Values.Look(ref rollSpecies,"rrSpeciesRolls");
        Scribe_Values.Look(ref pointBuy,"rrPointBuy",true);
        Scribe_Values.Look(ref buyBudget,"rrBuyBudget",27);
        buyBudget=Math.Clamp(buyBudget,15,42);
        Scribe_Values.Look(ref setupAccess,"rrSetupScores",ScoreAccess.Unlimited);
        Scribe_Values.Look(ref joinAccess,"rrJoinScores",ScoreAccess.Once);
        Scribe_Values.Look(ref showLevels,"rrShowLevels",true);
        Scribe_Values.Look(ref showSaveHistory,"rrSaveHistory",true);
        Scribe_Values.Look(ref showSaveText,"rrSaveText",true);
        Scribe_Values.Look(ref mode, "mode", WorldMode.Living);
        Scribe_Values.Look(ref guildStyle,"guildStyle",GuildStyle.Guild);
        Scribe_Values.Look(ref theme, "sheetTheme", SheetTheme.Moonrise);
        Scribe_Values.Look(ref autoTemplates,"autoTemplates",true);
        Scribe_Values.Look(ref normalizeAnimals,"normalizeAnimals");
        Scribe_Values.Look(ref excluded, "excluded", "");
    }
}

public sealed class RimDndMod : Mod
{
    internal static Options Defaults;
    internal static Options Settings=>SetupControls.CurrentOptions??Defaults;
    internal static RimDndMod Instance;
    static readonly HashSet<string> Exclusions = new(StringComparer.OrdinalIgnoreCase);
    internal static bool ExcludedRace(string name)=>Exclusions.Contains(name);
    internal static bool Included(Pawn p) => p is not SummonedPawn && (!Exclusions.Contains(p.def.defName) || GuildCompany.Member(p.Faction));
    internal static bool Enabled(Pawn p) => Included(p) && (Settings?.mode != WorldMode.ClassesOnly ||
        p.GetComp<OriginComp>()?.HasClassLevels == true);
    public RimDndMod(ModContentPack content) : base(content)
    {
        // Legacy content packs still supply their own defs, textures and translations.
        // The notice-only replacements share the IDs, so check for the original XML.
        void SkipDuplicate(string id,string file,string folder){
            var legacy=ModLister.GetActiveModWithIdentifier(id);
            if(legacy==null || !System.IO.File.Exists(System.IO.Path.Combine(legacy.RootDir.FullName,"Defs",file)))return;
            content.foldersToLoadDescendingOrder.RemoveAll(path=>("/"+path.Replace('\\','/').TrimEnd('/')).EndsWith("/"+folder,StringComparison.OrdinalIgnoreCase));
        }
        if(ModsConfig.BiotechActive)SkipDuplicate(Ancestry.LegacyPackage,"RimRealms_Ancestors.xml","Biotech/Ancestries");
        SkipDuplicate(Bestiary.LegacyPackage,"RimRealms_Creatures.xml","Bestiary");
        Instance=this;
        Defaults = GetSettings<Options>();
        Refresh();
    }
    internal static void Refresh()
    {
        Exclusions.Clear();
        foreach (string id in (Settings.excluded ?? "").Split(',')) Exclusions.Add(id.Trim());
    }
    public override string SettingsCategory() => "RimRealms";
    public override void WriteSettings()
    {
        base.WriteSettings();
        if(Current.ProgramState==ProgramState.Playing)OriginComp.ApplySlaveRule();
        Bestiary.SyncWildlife();
        if(Heritage.NativeEnabled)AncestryGeneration.Refresh();
        Refresh();
        if(SetupControls.BodyHealth)Current.Game.GetComponent<SetupControls>().SyncBodies();
        foreach (var stat in Registry.Affected) stat.Worker.TryClearCache();
        StatDefOf.MarketValue.Worker.TryClearCache();
    }
    readonly RulesPanel rules=new();
    public override void DoSettingsWindowContents(Rect rect)=>rules.Draw(rect,Settings);
}

[StaticConstructorOnStartup]
internal static class Registry
{
    internal static readonly Dictionary<string,StatDef> Stats = new();
    internal static readonly List<StatDef> Affected = new();
    static Registry()
    {
        ClassCatalog.BiotechAvailable=ModsConfig.BiotechActive;
        var caravan=WorldObjectDefOf.Caravan;
        caravan.comps=caravan.comps==null?new():new(caravan.comps);
        caravan.comps.Add(new WorldObjectCompProperties{compClass=typeof(CaravanMagic)});
        var tab = InspectTabManager.GetSharedInstance(typeof(AttributeTab));
        foreach (ThingDef race in DefDatabase<ThingDef>.AllDefsListForReading)
        {

            if(WorkTune.Supported(race)){
                race.comps=race.comps==null?new():new(race.comps);
                race.comps.Add(new CompProperties(typeof(WorkTune)));
            }
            if(GuildEnchantment.Eligible(race) || race.defName=="PassiveCooler"){
                race.comps=race.comps==null?new():new(race.comps);
                race.comps.Add(new CompProperties(typeof(GuildEnchantment)));
            }
            if(race.thingClass!=null && typeof(Corpse).IsAssignableFrom(race.thingClass) && race.comps!=null){
                int rot=race.comps.FindIndex(c=>c.compClass==typeof(CompRottable));
                if(rot>=0){
                    race.comps=new(race.comps);
                    race.comps.Insert(rot,new CompProperties(typeof(ReposeComp)));
                    race.comps.Insert(rot+2,new CompProperties(typeof(ReposeEndComp)));
                }
            }
            if (race.race == null || race.thingClass == null || !typeof(Pawn).IsAssignableFrom(race.thingClass)) continue;
            // Copy lists so inherited or shared race definitions cannot mutate each other.
            race.comps = race.comps == null ? new() : new(race.comps);
            race.comps.Add(new CompProperties(typeof(OriginComp)));
            if(MonsterProfile.For(race)!=null)race.comps.Add(new CompProperties(typeof(MonsterCombat)));
            // Some UI mods rebuild the resolved tabs from the definition after startup.
            race.inspectorTabs = race.inspectorTabs == null ? new() : new(race.inspectorTabs);
            if(!race.inspectorTabs.Contains(typeof(AttributeTab)))race.inspectorTabs.Add(typeof(AttributeTab));
            race.inspectorTabsResolved = race.inspectorTabsResolved == null ? new() : new(race.inspectorTabsResolved);
            if(!race.inspectorTabsResolved.Contains(tab))race.inspectorTabsResolved.Add(tab);
        }
        var toxic=StatDefOf.ToxicResistance;
        toxic.parts=toxic.parts==null?new():new(toxic.parts);
        toxic.parts.Add(new PoisonWardPart());
        DragonScales.Register();
        var market=StatDefOf.MarketValue;
        market.parts=market.parts==null?new():new(market.parts);
        market.parts.Add(new ClassWealthPart{parentStat=market});
        foreach (var pair in Effects.All)
        {
            var stat = DefDatabase<StatDef>.GetNamedSilentFail(pair.Key);
            if (stat == null) { Log.Warning("[RimRealms] Missing stat " + pair.Key); continue; }
            Stats.Add(pair.Key, stat);
            Affected.Add(stat);
            stat.parts = stat.parts == null ? new() : new(stat.parts);
            stat.parts.Add(new AttributePart { parentStat = stat, effect = pair.Value });
        }
        // Class-only stats do not have an attribute rule or an AttributePart.
        var trainingStats=Progression.Skills.SelectMany(Progression.TrainingStats).Select(pair=>pair.Key);
        foreach(string id in trainingStats.Concat(new[]{"WorkSpeedGlobal","MeleeDamageFactor","AimingDelayFactor","MeleeCooldownFactor","RangedCooldownFactor"}).Except(Stats.Keys))
        {
            var stat=DefDatabase<StatDef>.GetNamed(id);
            stat.parts=stat.parts==null ? new() : new(stat.parts);
            Affected.Add(stat);
        }
        foreach (var stat in Affected)
            stat.parts.Add(new ClassPart { parentStat=stat });
    }
}

public sealed class AttributePart : StatPart
{
    internal Effect effect;
    bool Get(StatRequest request, out double change)
    {
        change = 0;
        if (request.Thing is not Pawn p || RimDndMod.Settings?.mode == WorldMode.Neutral) return false;
        var data = p.GetComp<OriginComp>()?.Read();
        if (data == null) return false;
        change = data.Value(effect);
        return Math.Abs(change - (effect.Offset ? 0 : 1)) > 0.000001;
    }
    public override void TransformValue(StatRequest req, ref float val)
    {
        // Constitution already contributes to vitality under both health models.
        // Show it in the attribute table without applying it again here.
        if(parentStat.defName=="IncomingDamageFactor")return;
        if (Get(req, out double change)) val = (float)(effect.Offset ? val + change : val * change);
    }
    public override string ExplanationPart(StatRequest req)
    {
        if (parentStat.defName=="IncomingDamageFactor" || !Get(req, out double value)) return null;
        var data=((Pawn)req.Thing).GetComp<OriginComp>().Read();
        string result="RimRealms · "+DisplayText.Get(effect.Format(value));
        for(int i=0;i<6;i++){
            var ability=(Ability)i;
            if(!effect.Uses(ability))continue;
            result+="\n  "+DisplayText.Get(ability.ToString())+" "+data.Scores[i]+"    "+DisplayText.Get(effect.Describe(ability));
        }
        return result;
    }
    public override bool ForceShow(StatRequest req) =>
        parentStat.showOnPawns && parentStat.hideAtValue == 1f && req.Thing is Pawn p &&
        (parentStat.showOnAnimals || !p.RaceProps.Animal) &&
        !parentStat.Worker.IsDisabledFor(p) && Get(req, out _);
}
