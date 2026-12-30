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
        Find.TickManager.Pause();
        try{
            if(GenCommandLine.CommandLineArgPassed("rrbrains")){
                if(frame==11)OriginComp.CheckCombatBrains(Check,LogLine);
            }else if(GenCommandLine.CommandLineArgPassed("rrfolk")){FolkChecks(++frame);return;}
            else if(GenCommandLine.CommandLineArgPassed("rrlevels")){PreviewLevels(++frame);return;}
            else if(GenCommandLine.CommandLineArgPassed("rrexpedition"))Expedition(frame+1);
            else if(frame==11)Gear();
            frame++;
            if(frame==22){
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
        var groups=new[]{("Goblin","社"),("Kobold","矿团"),("Orc","氏族"),("Elf","王庭"),("Dwarf","山堡"),
            ("Halfling","乡"),("Gnome","工联"),("Dragonborn","战团"),("Tiefling","商盟"),("Goliath","战帮"),("Aasimar","教团")};
        foreach(var (people,suffix) in groups.Take(ModsConfig.BiotechActive?11:3)){
            var def=DefDatabase<FactionDef>.GetNamed("RR_"+people+"Faction");
            var manager=Find.FactionManager;
            Faction[] Instances()=>manager.AllFactionsListForReading.Where(f=>f.def==def).OrderBy(f=>f.loadID).ToArray();
            int expected=ModsConfig.BiotechActive && people is ("Goblin" or "Orc" or "Elf" or "Dwarf")?1:0;
            Check(def.requiredCountAtGameStart==0 && def.startingCountAtWorldCreation==expected && (ModsConfig.BiotechActive?def.maxConfigurableAtWorldCreation>1:def.maxConfigurableAtWorldCreation==0) &&
                FactionGenerator.ConfigurableFactions.Contains(def)==ModsConfig.BiotechActive &&
                Instances().Length==(reload?2:0),"Optional community "+people);
            if(!reload)for(int n=1;n<=2;n++){
                manager.Add(FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(def)));
                Check(Instances().Length==n,"Added "+n);
            }
            if(!reload)CheckCommunity(Instances()[0],people);
            Check(Instances().Select(f=>f.Name).Distinct().Count()==2,"Independent names");
            foreach(var f in Instances()){
                string text=f.loadID+" "+f.Name;
                lines.Add(text);
                Check(!string.IsNullOrEmpty(f.Name) && !f.Name.Contains("ERR") && f.Name.EndsWith(suffix)==zh,text);
                var req=new PawnGenerationRequest(PawnKindDef.Named("Tribal_Warrior"),f,forceGenerateNewPawn:true,
                    canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult);
                if(ModsConfig.BiotechActive){
                    var x=AncestryGeneration.Choose(req,XenotypeDefOf.Baseliner,.99f);
                    Check(SetupControls.NativeLineages?x.defName=="RR_"+people:x==XenotypeDefOf.Baseliner,"Selected provider "+x.defName);
                }
            }
        }
        string file=Path.Combine(Dir,"kit.txt");
        if(reload)Check(File.ReadAllLines(file).SequenceEqual(lines),"No duplicated or renamed communities");
        else{File.WriteAllLines(file,lines);GameDataSaveLoader.SaveGame("Community");}
    }
    void Gear(){
        var map=Find.CurrentMap;
        if(GenCommandLine.CommandLineArgPassed("rrcommunities")){Communities();return;}
        if(GenCommandLine.CommandLineArgPassed("rimdndreload")){
            var p=map.mapPawns.FreeColonistsSpawned.Single(q=>q.GetComp<OriginComp>()?.Build.Rank(C.Wizard)==20);
            p.GetComp<OriginComp>().FitNewAdventurer();
            Check(Kit(p)==File.ReadAllText(Path.Combine(Dir,"kit.txt")),"Recruit retained every item");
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
        var injured=Make();
        var arm=injured.health.hediffSet.GetNotMissingParts().First(p=>p.def.defName=="Arm");
        injured.health.AddHediff(HediffDefOf.MissingBodyPart,arm);
        var survivor=injured.GetComp<OriginComp>();
        Check(survivor.MakeAdventurer(C.Rogue,20),"Missing arm fixture");
        survivor.FitNewAdventurer();
        Check(injured.apparel.WornApparel.All(a=>ApparelUtility.HasPartsToWear(injured,a.def)),"Partial body keeps compatible clothing");
        injured.Destroy();
        var protectedPawn=Make();
        var existing=protectedPawn.apparel.WornApparel.ToArray();
        protectedPawn.apparel.LockAll();
        var ward=protectedPawn.GetComp<OriginComp>();
        Check(ward.MakeAdventurer(C.Fighter,20),"Locked gear fixture");
        ward.FitNewAdventurer();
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
                q==QualityCategory.Masterwork && (!a.def.MadeFromStuff || a.Stuff.defName=="Hyperweave")),"Masterwork hyperweave");
        }finally{fac.def.techLevel=prev;kind.apparelTags=tags;fac.def.apparelStuffFilter=filter;}
        var wizard=GuildCompany.Spawn(map,CellFinder.RandomClosewalkCellNear(post,map,8),fac,C.Wizard,20,false);
        LogLine("Medieval "+Kit(wizard));
        Check(wizard.apparel.WornApparel.Any(a=>a.def.defName is "Apparel_Robe" or "Apparel_Parka" && a.TryGetQuality(out var quality) && quality==QualityCategory.Masterwork) &&
            wizard.apparel.WornApparel.All(a=>a.def.techLevel<=TechLevel.Medieval && !(a.Stuff?.techLevel>TechLevel.Medieval) && a.Stuff?.defName is not ("Hyperweave" or "Synthread" or "Plasteel")),"Medieval masterwork outerwear and legal textiles");
        wizard.Destroy();
        GenSpawn.Spawn(test,CellFinder.RandomClosewalkCellNear(post,map,8),map);
        var id=Kit(test);
        test.SetFaction(Faction.OfPlayer);
        Check(Kit(test)==id,"Recruit keeps gear");
        File.WriteAllText(Path.Combine(Dir,"kit.txt"),id);
        GameDataSaveLoader.SaveGame("Gear");
    }
}
