using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using C=RimDND.PathClass;

namespace RimDND;

public sealed partial class FrontierChecks : GameComponent
{
    public FrontierChecks(Game game){}
    int frame;
    string Dir=>GenFilePaths.SaveDataFolderPath;
    void LogLine(string s)=>File.AppendAllText(Path.Combine(Dir,"frontier.txt"),s+"\n");
    void Check(bool ok,string s){if(!ok)throw new Exception(s);LogLine("OK "+s);}
    public override void GameComponentUpdate(){
        if(!GenCommandLine.CommandLineArgPassed("rrfrontier") || Current.ProgramState!=ProgramState.Playing)return;
        if(film==null)Find.TickManager.Pause();
        try{
            bool portraitsMode=GenCommandLine.CommandLineArgPassed("rrportraits");
            bool strikes=GenCommandLine.CommandLineArgPassed("rrstrikes");
            if(GenCommandLine.CommandLineArgPassed("rrquiet") && !GenCommandLine.CommandLineArgPassed("rrexpedition")){
                if(frame==6)Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>()
                    .CheckSilenceArea(GenCommandLine.CommandLineArgPassed("rrquietload"),Check);
                if(frame==14)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"sphere.png"));
            }else if(GenCommandLine.CommandLineArgPassed("rrfilm")){
                if(RecordFight())return;
                frame=21;
            }else if(GenCommandLine.CommandLineArgPassed("rrbeastshow")){
                BeastShow(frame);
            }else if(GenCommandLine.CommandLineArgPassed("rrregrowtest")){
                if(frame==10)Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().RegrowthChecks(Check,LogLine);
            }else if(GenCommandLine.CommandLineArgPassed("rrforces")){
                if(frame==10)Find.CurrentMap.mapPawns.FreeColonistsSpawned.First().GetComp<OriginComp>().ForceChecks(LogLine);
            }else if(strikes)StrikeTest();
            else if(portraitsMode)PortraitCheck();
            else if(GenCommandLine.CommandLineArgPassed("rrpicker"))FactionPicker(frame);
            else if(GenCommandLine.CommandLineArgPassed("rrplayraid")){
                if(frame==11)PlayRaid();
            }else if(GenCommandLine.CommandLineArgPassed("rrpyramid")){
                if(frame==11){
                    if(GenCommandLine.CommandLineArgPassed("rrscope"))RaidScope();
                    else if(GenCommandLine.CommandLineArgPassed("rrcurve"))PyramidCurve();
                    else Pyramid();
                }
            }else if(GenCommandLine.CommandLineArgPassed("rrbrains")){
                if(frame==11)OriginComp.CheckCombatBrains(Check,LogLine);
            }else if(GenCommandLine.CommandLineArgPassed("rrfolk")){FolkChecks(++frame);return;}
            else if(GenCommandLine.CommandLineArgPassed("rrlevels")){PreviewLevels(++frame);return;}
            else if(GenCommandLine.CommandLineArgPassed("rrexpedition"))Expedition(frame+1);
            else if(frame==11)Gear();
            frame++;
            if(frame==(GenCommandLine.CommandLineArgPassed("rrdeploy")?45:strikes?120:portraitsMode && ModsConfig.BiotechActive?103:22)){
                var errors=Log.Messages.Where(m=>m.type==LogMessageType.Error).ToList();
                foreach(var msg in errors)LogLine("Engine error "+msg.text);
                Check(errors.Count==0,"No engine errors");
                LogLine("PASS");Application.Quit();
            }
        }catch(Exception e){LogLine("FAIL "+e);Application.Quit();}
    }
    readonly Pawn[] sample=new Pawn[6];
    void PreviewLevels(int tick){
        var map=Find.CurrentMap;
        if(tick==8){
            var home=map.mapPawns.FreeColonistsSpawned.First();
            var center=GenRadial.RadialCellsAround(home.Position,50,true).Where(c=>c.DistanceTo(home.Position)>12 &&
                CellRect.CenteredOn(c,16,8).All(x=>x.InBounds(map) && !x.Fogged(map) && !x.Roofed(map) && x.Standable(map) &&
                    x.GetFirstPawn(map)==null && x.GetEdifice(map)==null)).OrderBy(c=>CellRect.CenteredOn(c,16,6).Count(x=>x.GetPlant(map)?.def.plant.IsTree==true)).First();
            Find.Selector.ClearSelection();
            map.weatherManager.TransitionTo(WeatherDefOf.Clear);
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame+(int)((1.48f-GenLocalDate.DayPercent(map))*60000)%60000);
            for(int level=1;level<=20;level++)
                Check(LevelIndicators.Tier(level)==(level==20?5:(level-1)/4),"Tier "+level);
            var levels=new[]{3,7,11,15,18,20};
            var paths=new[]{C.Ranger,C.Fighter,C.Wizard,C.Paladin,C.Rogue,C.Barbarian};
            for(int i=0;i<6;i++){
                var pos=center+new IntVec3(i*3-8,0,i%2);
                var pawn=sample[i]=GuildCompany.Spawn(map,pos,i<4?GuildCompany.Register():Faction.OfPirates,paths[i],levels[i],false);
                if(i<2){pawn.SetFaction(Faction.OfPlayer);pawn.drafter.Drafted=true;}
                pawn.Rotation=Rot4.South;
                Check(LevelIndicators.Tier(levels[i])==i && pawn.GetComp<OriginComp>().ShowLevel,"Visible "+LevelIndicators.Label(levels[i]));
            }
            Check(!home.GetComp<OriginComp>().ShowLevel,"Unclassed hidden");
            var o=RimDndMod.Settings;
            o.showLevels=false;
            Check(sample.All(p=>!p.GetComp<OriginComp>().ShowLevel),"Toggle hides all");
            o.showLevels=true;
            Find.CameraDriver.SetRootPosAndSize(center.ToVector3Shifted()+new Vector3(4.5f,0,-2),7.5f);
            Check(LevelIndicators.Label(20)==(GenCommandLine.CommandLineArgPassed("rrchinese")?"20级":"Lv. 20"),"Language");
        }
        if(tick==35)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Levels.png"));
        if(tick==40){
            sample[0].drafter.Drafted=false;
            Check(!sample[0].GetComp<OriginComp>().ShowLevel && sample[1].GetComp<OriginComp>().ShowLevel,"Undraft hides only one");
        }
        if(tick==48)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Undrafted.png"));
        if(tick==52)Find.CameraDriver.SetRootSize(16f);
        if(tick==72)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"Zoom.png"));
        if(tick==78){
            var hidden=sample[2].GetComp<OriginComp>();
            hidden.GalleryEffect("disguiseSelf");
            Check(!hidden.ShowLevel,"Disguised hidden");
            hidden.GalleryEffect("greaterInvis");
            Check(!hidden.ShowLevel,"Invisible hidden");
            sample[5].Kill(null);
            Check(!sample[5].GetComp<OriginComp>().ShowLevel,"Dead hidden");
            foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error))LogLine("Error "+msg.text);
            LogLine("PASS");Application.Quit();
        }
    }
    static string Kit(Pawn p)=>string.Join(",",p.apparel.WornApparel.Cast<Thing>().Append(p.equipment.Primary).Where(t=>t!=null)
        .Select(t=>t.ThingID+"/"+t.Stuff?.defName+"/"+(t.TryGetQuality(out var q)?q.ToString():"")).OrderBy(s=>s));
    static float Wealth(Pawn p)=>p.apparel.WornApparel.Sum(a=>a.MarketValue)+(p.equipment.Primary?.MarketValue??0);
    void Communities(){
        bool reload=GenCommandLine.CommandLineArgPassed("rimdndreload");
        bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
        if(GenCommandLine.CommandLineArgPassed("rrenablelineages"))Current.Game.GetComponent<SetupControls>().nativeLineages=true;
        var rules=RimDndMod.Settings;
        if(reload)Check(rules.ancestryPercent==63 && rules.adventurerAncestries,"Colony ancestry options restored");
        else{rules.ancestryPercent=63;rules.adventurerAncestries=true;}
        var lines=new System.Collections.Generic.List<string>();
        // Count the ancestry once even when several external xenotypes represent it.
        var external=DefDatabase<XenotypeDef>.AllDefsListForReading.Where(Ancestry.IsExternal)
            .Where(d=>Ancestry.Mapped(d)!=null).ToLookup(Ancestry.Mapped);
        bool Matches(XenotypeDef d,string family)=>family=="Human"?d==XenotypeDefOf.Baseliner:
            external.Contains(family)?external[family].Contains(d):d.defName=="RR_"+family;
        foreach(var family in AncestryGeneration.Families.Where(f=>external.Contains(Ancestry.Mapped(f.native))))
            Check(family.Choices(rules).Length==0,"Auto leaves ordinary rolls to provider "+family.native.defName);
        var groups=new[]{("SilverChorus","会"),("VerdantCompact","盟"),("IronTusk","战团"),("BlackLedger","商行")};
        foreach(var (people,suffix) in groups){
            var def=DefDatabase<FactionDef>.GetNamed("RR_"+people);
            var population=def.GetModExtension<FolkCommunity>().population;
            Check(population.Sum(p=>p.weight)==100,"Population "+people);
            if(ModsConfig.BiotechActive)
                Check(!DefDatabase<XenotypeDef>.AllDefsListForReading.Any(x=>x!=XenotypeDefOf.Baseliner &&
                    def.xenotypeSet?.Contains(x)==true),"No inherited population roll "+people);
            var manager=Find.FactionManager;
            Faction[] Instances()=>manager.AllFactionsListForReading.Where(f=>f.def==def).OrderBy(f=>f.loadID).ToArray();
            Check(def.requiredCountAtGameStart==0 && def.startingCountAtWorldCreation==1 &&
                def.maxConfigurableAtWorldCreation>1 && FactionGenerator.ConfigurableFactions.Contains(def) &&
                Instances().Length==(reload?2:0),"Optional community "+people);
            if(!reload)for(int n=1;n<=2;n++){
                manager.Add(FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(def)));
                Check(Instances().Length==n,"Added "+n);
                if(ModsConfig.IdeologyActive){
                    var belief=Instances().Last().ideos.PrimaryIdeo;
                    Check(def.allowedCultures.Contains(belief.culture) && def.requiredMemes.Count==1 &&
                        def.requiredMemes.All(m=>belief.memes.Contains(m)),"Culture "+people+" "+belief.culture+" "+string.Join(",",belief.memes));
                }
            }
            if(!reload)CheckCommunity(Instances()[0],people,
                d=>d!=null && population.Any(p=>p.family!="Human" && Matches(d,p.family)));
            Check(Instances().Select(f=>f.Name).Distinct().Count()==2,"Independent names");
            foreach(var f in Instances()){
                string text=f.loadID+" "+f.Name;
                lines.Add(text);
                Check(!string.IsNullOrEmpty(f.Name) && !f.Name.Contains("ERR") && f.Name.EndsWith(suffix)==zh,text);
                var req=new PawnGenerationRequest(PawnKindDef.Named("Tribal_Warrior"),f,forceGenerateNewPawn:true,
                    canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult);
                if(ModsConfig.BiotechActive){
                    var x=AncestryGeneration.Choose(req,XenotypeDefOf.Baseliner,.99f);
                    Check(SetupControls.NativeLineages?Matches(x,population.Last().family):x==XenotypeDefOf.Baseliner,"Selected provider "+x.defName);
                    if(SetupControls.NativeLineages)foreach(int percent in new[]{0,100}){
                        rules.ancestryPercent=percent;
                        var draws=Enumerable.Range(0,100).Select(i=>AncestryGeneration.Choose(req,XenotypeDefOf.Baseliner,(i+.5f)/100f)).ToList();
                        Check(population.All(p=>draws.Count(d=>Matches(d,p.family))==p.weight),"Exact distribution "+percent);
                    }
                    rules.ancestryPercent=63;
                }
            }
        }
        string file=Path.Combine(Dir,"kit.txt");
        if(reload)Check(File.ReadAllLines(file).SequenceEqual(lines),"No duplicated or renamed communities");
        else{File.WriteAllLines(file,lines);GameDataSaveLoader.SaveGame("Community");}
    }
    void ReleaseSave(){
        bool packs=ModsConfig.BiotechActive;
        var rules=RimDndMod.Settings;
        Check(SetupControls.NativeLineages==packs && SetupControls.BestiaryEncounters==packs,"Released pack flags");
        Check(!rules.balance.badges && !SetupControls.BodyHealth && !SetupControls.HazardsEnabled,"Released colony rules");
        Check(!Find.FactionManager.AllFactionsListForReading.Any(f=>AncestryGeneration.Community(f)!=null),"No factions injected");
        if(GenCommandLine.CommandLineArgPassed("rimdndreload")){
            Check(rules.onlyRimRealmsRaids && rules.raidShare==97 && rules.classCostPercent==0 && rules.fixedRaidLevel==20 &&
                rules.bannedSpells.SetEquals(new[]{"meteorSwarm"}) && rules.enemySpellCap==5 &&
                rules.excludedFactions.Contains("Pirate") && rules.Weight(C.Cleric)==0,"Colony policy round trip");
            return;
        }
        rules.onlyRimRealmsRaids=true;rules.raidShare=97;rules.classCostPercent=0;rules.fixedRaidLevel=20;
        rules.bannedSpells.Add("meteorSwarm");rules.enemySpellCap=5;
        rules.raidWeights["Cleric"]=0;rules.excludedFactions.Add("Pirate");
        GameDataSaveLoader.SaveGame("Updated");
    }
    void LauncherDrop(){
        var map=Find.CurrentMap;
        var p=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer);
        GenSpawn.Spawn(p,map.mapPawns.FreeColonistsSpawned.First().Position,map);
        p.equipment.DestroyAllEquipment();
        try{
            foreach(int fired in new[]{0,1,2}){
                var weapon=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_TripleRocket"));
                p.equipment.AddEquipment(weapon);
                var verb=p.equipment.PrimaryEq.PrimaryVerb;
                Check(verb is Verb_ShootOneUse && verb.BurstShotCount==3,"Vanilla triple launcher");
                HarmonyLib.AccessTools.Field(typeof(Verb),"state").SetValue(verb,VerbState.Bursting);
                HarmonyLib.AccessTools.Field(typeof(Verb),"burstShotsLeft").SetValue(verb,3-fired);
                p.equipment.DropAllEquipment(p.Position);
                Check(p.equipment.Primary==null && (fired==0?weapon.Spawned && weapon.stackCount==1:weapon.Destroyed && !weapon.Spawned),
                    "Launcher drop after "+fired+" shots");
                if(weapon.Spawned)weapon.Destroy();
            }
        }finally{p.Destroy();}
    }
    void RaidComposition(){
        var map=Find.CurrentMap;
        var rules=RimDndMod.Settings;
        rules.enemySpellCap=9;
        rules.bannedSpells.Clear();
        rules.adventurerGear=true;
        for(int cap=1;cap<=20;cap++){
            var profile=new RaidLevels(new[]{cap,1,1});
            var ranks=Enumerable.Range(0,profile.Tickets).Select(profile.RankAt).ToArray();
            Check(ranks.All(n=>n>=1 && n<=cap) && Enumerable.Range(1,cap).All(n=>
                ranks.Count(x=>x==n)==(n<=4?75:n<=10?35:n<=16?13:3)),"Truncated rank weights through "+cap);
        }
        Check(AdventurerKit.Charge(0,0)==0 && AdventurerKit.Charge(.05f,0)==.5f &&
            AdventurerKit.Charge(0,.04f)==.5f && AdventurerKit.Charge(.2f,0)==1 &&
            AdventurerKit.Charge(.06f,.05f)==1 && AdventurerKit.Charge(0,.15f)==1,"Equipment bands");
        var pair=new RaidPremium();
        pair.Add(100,10,C.Wizard);
        float one=RaidLevels.Cost(100,10,C.Wizard);
        Check(pair.Total(1)==one,"Single caster unchanged");
        pair.Add(100,10,C.Sorcerer);
        Check(Math.Abs(pair.Total(1)-2*one-(one-RaidLevels.GearCost(10))*.15f)<.001f &&
            pair.Total(0)==0 && pair.Total(.5f)==pair.Total(1)/2,"Only extra training scales");
        Check(!OriginComp.RaidFireball(C.Wizard,4) && OriginComp.RaidFireball(C.Wizard,5) &&
            !OriginComp.RaidFireball(C.Warlock,10),"Raid kit and minimum rank");
        rules.enemySpellCap=2;
        Check(!OriginComp.RaidFireball(C.Wizard,20),"Low cap removes burst premium");
        rules.enemySpellCap=9;
        rules.bannedSpells.Add("fireball");
        Check(!OriginComp.RaidFireball(C.Sorcerer,10),"Ban removes burst premium");
        rules.bannedSpells.Clear();
        Check(RaidPremium.Fits(1520,1450,1500,true) && !RaidPremium.Fits(1520,1450,1500,false) &&
            !RaidPremium.Fits(1660,1450,1500,true) && !RaidPremium.Fits(1520,1510,1500,true),"Near miss bounds");
        var preset=rules.Copy();
        for(int i=0;i<3;i++){
            preset.RaidSize=100;
            AdventureRules.Preset(preset,i);
            Check(preset.RaidSize==0 && preset.classCostPercent==100 && AdventureRules.Match(preset)==i,"Centered raid size for preset "+i);
            preset.RaidSize=-100;
            Check(preset.classCostPercent==200 && AdventureRules.Match(preset)==3,"Smaller raids are custom");
            preset.RaidSize=100;
            Check(preset.classCostPercent==0 && AdventureRules.Match(preset)==3,"Larger raids are custom");
        }
        rules.onlyRimRealmsRaids=false;
        foreach(var guard in OriginComp.TrialParty(map,map.mapPawns.FreeColonistsSpawned.First()))guard.GetComp<OriginComp>().SetTrialLevel(20);
        rules.fixedRaidLevel=20;
        rules.adventurerAncestries=false;
        rules.bannedSpells.Add("meteorSwarm");
        foreach(var path in AdventurerParty.Paths)rules.raidWeights[path.ToString()]=path==C.Wizard?1:0;
        foreach(var (seed,points) in new[]{(75,1250),(82,1250),(75,750),(50500,175),(79,6000)}){
            int baseline=0;
            foreach(int price in new[]{-1,0,50,100,200}){
                rules.raidShare=price<0?0:100;rules.RaidSize=100-Math.Max(0,price);
                var faction=Faction.OfPirates;
                var incident=new IncidentParms{target=map,faction=faction,points=points,forced=true,
                    raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn};
                var existing=Find.WorldPawns.AllPawnsAlive.ToHashSet();
                Rand.PushState(seed);
                bool success;
                try{success=IncidentDefOf.RaidEnemy.Worker.TryExecute(incident);}
                finally{Rand.PopState();}
                var arrivals=map.mapPawns.SpawnedPawnsInFaction(faction).ToArray();
                var team=arrivals.Select(p=>p.GetComp<OriginComp>()).Where(c=>c?.Active==true).ToArray();
                foreach(var p in arrivals.Where(p=>p.GetComp<OriginComp>()?.Active!=true && price==0))
                    LogLine($"Unclassed {p.kindDef} returning={existing.Contains(p)} stage={p.DevelopmentalStage} leader={p.kindDef.factionLeader} speech={p.health.capacities.GetLevel(PawnCapacityDefOf.Talking)}");
                Check(!arrivals.Where(existing.Contains).Any(p=>p.GetComp<OriginComp>()?.Active==true),"No returning pawn changed");
                var eligible=arrivals.Where(p=>!existing.Contains(p) && p.DevelopmentalStage==DevelopmentalStage.Adult && !p.kindDef.factionLeader && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent)).ToArray();
                LogLine($"Seed {seed} points {points} price {price} total {arrivals.Length} eligible {eligible.Length} classed {team.Length} levels {string.Join(",",team.Select(c=>c.Build.Level))}");
                if(price==-1)baseline=arrivals.Length;
                if(baseline>0)Check(success && arrivals.Length>0,"Preserved incident");
                if(price==-1)Check(team.Length==0,"No classes");
                if(price==0)Check(arrivals.Length==baseline && team.Length==eligible.Length &&
                    team.All(c=>c.Build.Level==20),"Free training keeps bodies");
                Check(team.All(c=>c.Build.ClassAt(1)==C.Wizard && !c.EnemySpellAllowed("meteorSwarm")),"Wizard pool and spell ban");
                if(points==6000 && price>0)Check(team.Length>0 && team.Length<baseline && team.All(c=>c.Build.Level==20),"Paid elites");
                foreach(var p in arrivals)p.Destroy();
            }
        }
    }
    void Gear(){
        var map=Find.CurrentMap;
        if(GenCommandLine.CommandLineArgPassed("rrlauncher")){LauncherDrop();return;}
        if(GenCommandLine.CommandLineArgPassed("rrphasec")){
            map.mapPawns.FreeColonistsSpawned.First(p=>p.Awake()).GetComp<OriginComp>().RaidTrial(map,LogLine);
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrbaseline")){ReleaseSave();return;}
        if(GenCommandLine.CommandLineArgPassed("rrcomposition")){RaidComposition();return;}
        if(GenCommandLine.CommandLineArgPassed("rrcommunities")){Communities();return;}
        if(GenCommandLine.CommandLineArgPassed("rimdndreload")){
            var saved=File.ReadAllLines(Path.Combine(Dir,"kit.txt"));
            var p=map.mapPawns.FreeColonistsSpawned.Single(q=>q.ThingID==saved[0]);
            Check(p.GetComp<OriginComp>().Build.Rank(C.Wizard)==20,"Recruit retained wizard levels");
            p.GetComp<OriginComp>().FitNewAdventurer();
            Check(Kit(p)==saved[1],"Recruit retained every item");
            return;
        }
        var fac=Faction.OfPirates;
        var kind=PawnKindDefOf.Pirate;
        var post=map.mapPawns.FreeColonistsSpawned.First().Position;
        Pawn Make()=>PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,fac,tile:map.Tile,forceGenerateNewPawn:true,
             fixedBiologicalAge:30,mustBeCapableOfViolence:true,canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult));
        var basic=Make();var native=Kit(basic);
        GenSpawn.Spawn(basic,CellFinder.RandomClosewalkCellNear(post,map,8),map);
        Check(native==Kit(basic),"Unclassed gear intact");basic.Destroy();
        foreach(int seed in new[]{3102,3103,3104}){
            foreach(var path in Enum.GetValues<C>()){
                foreach(int level in new[]{1,20}){
                    Rand.PushState(seed+(int)path);
                    Pawn p;
                    try{p=Make();}finally{Rand.PopState();}
                    var c=p.GetComp<OriginComp>();
                    var gun=p.equipment.Primary;
                    float before=Wealth(p);
                    Check(c.MakeAdventurer(path,level),"Assign "+path+" "+level);
                    c.FitNewAdventurer();
                    LogLine($"seed={seed} {path} rank={level} native={before:F0} loot={Wealth(p):F0} threat={RaidLevels.Cost(p.kindDef.combatPower,level,path)} {Kit(p)}");
                    if(ExtendedCombat.Enabled)Check(gun==p.equipment.Primary,"CE weapon retained");
                    var gear=Kit(p);c.FitNewAdventurer();
                    Check(gear==Kit(p) && p.apparel.WornApparel.All(a=>p.apparel.WornApparel.All(b=>a==b ||
                        ApparelUtility.CanWearTogether(a.def,b.def,p.RaceProps.body))),"Once and compatible");
                    p.Destroy();
                }
            }
        }
        // Fit before spawn and on spawn, then retry explicitly. Item IDs and
        // the original charge must both survive without rerolling the kit.
        var config=RimDndMod.Settings;
        bool enabled=config.adventurerGear;
        Rand.PushState(3105);
        try{
            foreach(var (on,early) in new[]{(true,true),(true,false),(false,false)}){
                config.adventurerGear=on;
                var p=Make();
                var c=p.GetComp<OriginComp>();
                Check(c.MakeAdventurer(C.Fighter,20),"Fresh arrival");
                string original=Kit(p);
                if(early)c.FitNewAdventurer(destination:map);
                string staged=Kit(p);
                GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(post,map,8),map);
                string fitted=Kit(p);
                float charge=c.IssuedGearPoints;
                Check(!early || fitted==staged,"Pre-spawn gear retained");
                Check(on || fitted==original && charge==0,"Disabled gear is free");
                config.adventurerGear=true;
                c.FitNewAdventurer(destination:map);
                Check(Kit(p)==fitted && charge==c.IssuedGearPoints,"No second fit or charge");
                p.Destroy();
            }
        }finally{config.adventurerGear=enabled;Rand.PopState();}
        var injured=Make();
        var arm=injured.health.hediffSet.GetNotMissingParts().First(p=>p.def.defName=="Arm");
        injured.health.AddHediff(HediffDefOf.MissingBodyPart,arm);
        var survivor=injured.GetComp<OriginComp>();
        Check(survivor.MakeAdventurer(C.Rogue,20),"Missing arm fixture");
        survivor.FitNewAdventurer();
        Check(injured.apparel.WornApparel.All(a=>ApparelUtility.HasPartsToWear(injured,a.def)),"Partial body keeps compatible clothing");
        injured.Destroy();
        var protectedPawn=Make();
        // Some supplier rolls have no clothing. Exercise a real locked
        // item in that case too, and retain every generated item otherwise.
        if(protectedPawn.apparel.WornApparel.Count==0)
            protectedPawn.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Pants"),ThingDefOf.Cloth));
        var existing=protectedPawn.apparel.WornApparel.ToArray();
        LogLine("Before locking "+Kit(protectedPawn));
        protectedPawn.apparel.LockAll();
        var ward=protectedPawn.GetComp<OriginComp>();
        Check(ward.MakeAdventurer(C.Fighter,20),"Locked gear fixture");
        ward.FitNewAdventurer();
        LogLine("After locking "+Kit(protectedPawn));
        Check(existing.Length>0 && existing.All(a=>a.Wearer==protectedPawn && protectedPawn.apparel.IsLocked(a)),"Locked gear never removed");
        protectedPawn.Destroy();
        var test=Make();
        test.apparel.DestroyAll();
        var prev=fac.def.techLevel;
        var tags=kind.apparelTags;
        var filter=fac.def.apparelStuffFilter;
        try{
            fac.def.techLevel=TechLevel.Spacer;kind.apparelTags=null;fac.def.apparelStuffFilter=null;
            var missing=Make();
            var ignore=kind.ignoreFactionApparelStuffRequirements;
            try{
                missing.apparel.DestroyAll();
                kind.ignoreFactionApparelStuffRequirements=false;
                fac.def.apparelStuffFilter=new ThingFilter();
                fac.def.apparelStuffFilter.SetDisallowAll();
                var novice=missing.GetComp<OriginComp>();
                Check(novice.MakeAdventurer(C.Wizard,20),"Empty material fixture");
                novice.FitNewAdventurer();
                Check(!missing.apparel.WornApparel.Any(a=>a.def.MadeFromStuff),"No forbidden material fallback");
            }finally{
                kind.ignoreFactionApparelStuffRequirements=ignore;
                fac.def.apparelStuffFilter=null;
                missing.Destroy();
            }
            var c=test.GetComp<OriginComp>();
            Check(c.MakeAdventurer(C.Wizard,20),"Wizard fixture");
            c.FitNewAdventurer();
            LogLine("Wizard "+Kit(test));
            Check(test.apparel.WornApparel.Count>=3 && test.apparel.WornApparel.Any(a=>a.def.defName=="Apparel_Pants") && test.apparel.WornApparel.All(a=>a.TryGetQuality(out var q) &&
                q==QualityCategory.Masterwork && (!a.def.MadeFromStuff || !GenStuff.AllowedStuffsFor(a.def).Any(s=>s.defName=="Hyperweave") || a.Stuff.defName=="Hyperweave")),"Masterwork hyperweave");
        }finally{fac.def.techLevel=prev;kind.apparelTags=tags;fac.def.apparelStuffFilter=filter;}
        Pawn wizard;
        Rand.PushState(3106);
        try{wizard=GuildCompany.Spawn(map,CellFinder.RandomClosewalkCellNear(post,map,8),fac,C.Wizard,20,false);}
        finally{Rand.PopState();}
        LogLine("Medieval "+Kit(wizard));
        Check(wizard.apparel.WornApparel.Any(a=>a.def.defName is "Apparel_Robe" or "Apparel_Parka" && a.TryGetQuality(out var quality) && quality==QualityCategory.Masterwork) &&
            wizard.apparel.WornApparel.All(a=>a.def.techLevel<=TechLevel.Medieval && !(a.Stuff?.techLevel>TechLevel.Medieval) && a.Stuff?.defName is not ("Hyperweave" or "Synthread" or "Plasteel")),"Medieval masterwork outerwear and legal textiles");
        wizard.Destroy();
        GenSpawn.Spawn(test,CellFinder.RandomClosewalkCellNear(post,map,8),map);
        var id=Kit(test);
        test.SetFaction(Faction.OfPlayer);
        Check(Kit(test)==id,"Recruit keeps gear");
        File.WriteAllLines(Path.Combine(Dir,"kit.txt"),new[]{test.ThingID,id});
        GameDataSaveLoader.SaveGame("Gear");
    }
}
