using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class FrontierChecks
{
    void CheckCommunity(Faction f,string people,Func<XenotypeDef,bool> resident){
        bool foe=people=="IronTusk";
        Check(f.HostileTo(Faction.OfPlayer)==foe && !f.def.permanentEnemy && f.def.canStageAttacks,
            people+" diplomacy "+f.PlayerGoodwill);
        Check(f.def.pawnGroupMakers.Any(g=>g.kindDef==PawnGroupKindDefOf.Trader) &&
            f.def.pawnGroupMakers.Any(g=>g.kindDef==PawnGroupKindDefOf.Combat && g.commonality==440),
            "Trading and themed combat "+f.def.techLevel);
        if(SetupControls.NativeLineages){
            var options=f.def.pawnGroupMakers.First(g=>g.kindDef==PawnGroupKindDefOf.Combat && g.commonality==440).options;
            var colony=Current.Game.GetComponent<SetupControls>();
            foreach(int budget in new[]{150,450,1450,3000}){
                int before=0,after=0;
                for(int seed=0;seed<12;seed++){
                    var parms=new PawnGroupMakerParms{groupKind=PawnGroupKindDefOf.Combat,points=budget,
                        faction=f,tile=Find.CurrentMap.Tile,raidStrategy=RaidStrategyDefOf.ImmediateAttack,seed=seed};
                    int count;
                    try{
                        colony.nativeLineages=false;
                        count=PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints(budget,options,parms).Count();
                    }finally{colony.nativeLineages=true;}
                    var priced=PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints(budget,options,parms).ToList();
                    if(priced.Sum(e=>e.Cost)>budget+.01f || count>0 && priced.Count==0 ||
                        budget>=1450 && !priced.Any(e=>resident(e.Xenotype)))
                        throw new Exception($"Budget {people} {budget} seed {seed} count {count} to {priced.Count} spent {priced.Sum(e=>e.Cost)} "+
                            string.Join(" ",priced.Select(e=>e.Xenotype?.defName)));
                    before+=count;after+=priced.Count;
                }
                Check(budget<1450 || after<before,$"Budget {people} {budget} per 12 groups {before} to {after}");
            }
        }
        var group=PawnGroupMakerUtility.GeneratePawns(new PawnGroupMakerParms{
            groupKind=PawnGroupKindDefOf.Combat,tile=Find.CurrentMap.Tile,points=1450,faction=f,
            raidStrategy=RaidStrategyDefOf.ImmediateAttack
        }).ToArray();
        Check(group.Length>0 && group.Any(p=>p.equipment?.Primary!=null),people+" combat group "+group.Length);
        LogLine(string.Join(" ",group.Select(p=>p.kindDef.defName+"/"+p.genes?.Xenotype?.defName+"/"+p.equipment?.Primary?.def.defName)));
        if(SetupControls.NativeLineages){
            Check(group.Any(p=>resident(p.genes?.Xenotype)),"Community ancestry "+people);
            float spent=group.Sum(p=>p.kindDef.combatPower*(p.genes?.Xenotype?.combatPowerFactor??1f));
            Check(spent<=1450.01f,$"Spawned {people} {spent}/1450");
        }
        foreach(var p in group)p.Destroy();
        if(people=="VerdantCompact"){
            bool overhaul=ModsConfig.IsActive("dankpyon.medieval.overhaul");
            int goodwill=f.PlayerGoodwill;
            f.TryAffectGoodwillWith(Faction.OfPlayer,-200,false,false);
            Check(f.HostileTo(Faction.OfPlayer),"Guard fixture is hostile");
            int weapons=0,armor=0;
            for(int i=0;i<(overhaul?20:1);i++){
                var guard=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("RR_ThornGuard"),
                    f,tile:Find.CurrentMap.Tile,forceGenerateNewPawn:true,mustBeCapableOfViolence:true));
                var c=guard.GetComp<OriginComp>();
                var primary=guard.equipment.Primary;
                Check(c.MakeAdventurer(PathClass.Fighter,12),"Guard fighter");
                c.FitNewAdventurer();
                var weapon=guard.equipment.Primary;
                Check(guard.apparel.WornApparel.Any(a=>a.def.defName=="Apparel_PlateArmor") && weapon.def.IsMeleeWeapon,"Armed medieval guard");
                if(ExtendedCombat.Enabled)Check(weapon==primary,"CE primary retained");
                if(weapon?.def.defName.StartsWith("DankPyon_")==true && weapon.def.IsMeleeWeapon &&
                    guard.meleeVerbs.GetUpdatedAvailableVerbsList(false).Any(v=>v.verb.EquipmentSource==weapon))weapons++;
                if(guard.apparel.WornApparel.Any(t=>t.def.defName.StartsWith("DankPyon_")))armor++;
                LogLine("Guard "+Kit(guard));
                guard.Destroy();
            }
            f.TryAffectGoodwillWith(Faction.OfPlayer,goodwill-f.PlayerGoodwill,false,false);
            if(overhaul)Check(weapons>0 && armor>0,$"Overhaul weapons {weapons}/20 apparel {armor}/20");
        }

    }

    void CheckClassAge(Map map){
        var shirt=ThingDef.Named("Apparel_KidShirt").apparel;
        foreach(int years in new[]{1,3,12,13,18}){
            var stage=years<3?DevelopmentalStage.Baby:years<13?DevelopmentalStage.Child:DevelopmentalStage.Adult;
            bool allowed=years>=13;
            Pawn Generate(Faction faction)=>PawnGenerator.GeneratePawn(new PawnGenerationRequest(
                PawnKindDefOf.Colonist,faction,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                allowDowned:stage==DevelopmentalStage.Baby,fixedBiologicalAge:years,developmentalStages:stage,forcedXenotype:XenotypeDefOf.Baseliner));
            var p=Generate(Faction.OfPlayer);
            GenSpawn.Spawn(p,map.Center,map);
            var c=p.GetComp<OriginComp>();
            Check(p.ageTracker.AgeBiologicalYears==years && p.DevelopmentalStage==stage &&
                shirt.developmentalStageFilter.Has(p.DevelopmentalStage)==(stage==DevelopmentalStage.Child) &&
                c.CanAdvance==allowed,$"Age {years} {p.DevelopmentalStage} class={c.CanAdvance}");
            bool badges=AdventureRules.Now.badges;
            try{
                AdventureRules.Now.badges=false;
                Check(c.Advance(PathClass.Fighter,"Athletics","Dueling")==allowed && c.HasClassLevels==allowed &&
                    (allowed || !c.PlanAvailable),"First class age "+years);
            }finally{AdventureRules.Now.badges=badges;}
            if(years==12){
                c.FeatFixture(3);
                string record=c.ClassRecord;
                c.RestoreClassRecord(record);
                Check(!c.Active && c.HasClassLevels && c.ClassRecord==record,"Preserve underage save");
            }
            p.Destroy();
            var enemy=Generate(Faction.OfPirates);
            Check(enemy.GetComp<OriginComp>().MakeAdventurer(PathClass.Fighter,3)==allowed,"NPC age "+years);
            enemy.Destroy();
        }
    }

    Dialog_ViewGenes geneDialog;
    void GeneViews(int tick){
        if(tick==6 || tick==16){
            geneDialog?.Close();
            var map=Find.CurrentMap;
            string id=tick==6?"RR_Elf":"RR_Kobold";
            var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,forcedXenotype:DefDatabase<XenotypeDef>.GetNamed(id),forceGenerateNewPawn:true,
                fixedBiologicalAge:25,canGeneratePawnRelations:false));
            GenSpawn.Spawn(pawn,map.Center,map);
            Check(!pawn.genes.GenesListForReading.Any(g=>g.def.defName=="Delicate"),"No forced delicate");
            if(tick==16){
                var req=StatRequest.For(pawn);
                foreach(var stat in new[]{StatDefOf.MiningSpeed,StatDefOf.ConstructionSpeed}){
                    var part=stat.parts.OfType<BurrowerPart>().Single();
                    var old=map.roofGrid.RoofAt(pawn.Position);
                    try{
                        float value=1;
                        map.roofGrid.SetRoof(pawn.Position,null);
                        part.TransformValue(req,ref value);
                        Check(value==1,"No surface bonus");
                        map.roofGrid.SetRoof(pawn.Position,RoofDefOf.RoofRockThick);
                        part.TransformValue(req,ref value);
                        Check(value==1.2f,stat.defName+" under rock "+part.ExplanationPart(req));
                    }finally{map.roofGrid.SetRoof(pawn.Position,old);}
                }
            }
            Find.WindowStack.Add(geneDialog=new Dialog_ViewGenes(pawn));
        }
        if(tick==12 || tick==22)ScreenCapture.CaptureScreenshot(Path.Combine(Dir,tick==12?"Elf.png":"Kobold.png"));
        if(tick==27){
            foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error))throw new Exception(msg.text);
            LogLine("PASS");Application.Quit();
        }
    }
    RulesWindow folkWindow;
    RaidSettings raidWindow;
    void FolkChecks(int tick){
        if(GenCommandLine.CommandLineArgPassed("rrgeneviews")){GeneViews(tick);return;}
        var map=Find.CurrentMap;
        var settings=RimDndMod.Settings;
        void Shot(string id)=>ScreenCapture.CaptureScreenshot(Path.Combine(Dir,id+".png"));
        if(tick==6 && !ModsConfig.BiotechActive){
            bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
            Check("RR_AncestryShare".Translate().ToString()==(chinese?"D&D 族裔概率":"D&D ancestry chance"),"Language");
            Check(!Heritage.NativeEnabled && !SetupControls.NativeLineages &&
                FactionGenerator.ConfigurableFactions.Count(f=>f.GetModExtension<FolkCommunity>()!=null)==4,
                "Organizations without genetics");
        }
        if(tick==6 && ModsConfig.BiotechActive){
            Current.Game.GetComponent<SetupControls>().nativeLineages=true;
            bool zh=GenCommandLine.CommandLineArgPassed("rrchinese");
            Check("RR_AncestryShare".Translate().ToString()==(zh?"D&D 族裔概率":"D&D ancestry chance"),"Language");
            CheckClassAge(map);
            var faction=Faction.OfPirates;
            var human=XenotypeDefOf.Baseliner;
            var req=new PawnGenerationRequest(PawnKindDefOf.Pirate,faction,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,developmentalStages:DevelopmentalStage.Adult);
            if(GenCommandLine.CommandLineArgPassed("rrhar")){
                var race=ThingDef.Named("Alien_Cinder");
                var kind=DefDatabase<PawnKindDef>.AllDefs.First(k=>k.race==race);
                var request=new PawnGenerationRequest(kind,faction,tile:map.Tile,forceGenerateNewPawn:true);
                settings.adventurerAncestries=true;
                settings.ancestryPercent=100;
                var candidate=PawnGenerator.GeneratePawn(request);
                var resident=candidate.GetComp<OriginComp>();
                var before=candidate.genes?.Xenotype;
                Check(AncestryGeneration.Choose(request,human,0)==human && resident.MakeAdventurer(PathClass.Fighter,3) &&
                    candidate.def==race && candidate.genes?.Xenotype==before,"HAR "+race.defName);
                var leaderKind=DefDatabase<PawnKindDef>.AllDefs.First(k=>k.race==race && k.factionLeader);
                var leaderRequest=new PawnGenerationRequest(leaderKind,faction,tile:map.Tile,forceGenerateNewPawn:true);
                var leader=PawnGenerator.GeneratePawn(leaderRequest);
                var escort=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Pirate,faction,tile:map.Tile,
                    forcedXenotype:human,forceGenerateNewPawn:true,developmentalStages:DevelopmentalStage.Adult));
                // Use the same faction for the HAR leader, restricted escort and
                // an actual human hire. Existing non-baseliners remain legal draws.
                Pawn hire=null;
                for(int attempt=0;attempt<20;attempt++){
                    var p=PawnGenerator.GeneratePawn(req);
                    if(Ancestry.Native(p.genes?.Xenotype)){hire=p;break;}
                    p.Destroy();
                }
                Check(hire!=null,"Generated an unrestricted human hire");
                var roster=new[]{leader,candidate,escort,hire};
                var anchor=map.mapPawns.FreeColonistsSpawned.First().Position;
                foreach(var p in roster)GenSpawn.Spawn(p,CellFinder.RandomClosewalkCellNear(anchor,map,8),map);
                var lord=Verse.AI.Group.LordMaker.MakeNewLord(faction,
                    new LordJob_AssaultColony(faction,canKidnap:false,canSteal:false),map,roster);
                var mercenary=hire.genes.Xenotype;
                Check(leader.def==race && leader.kindDef.factionLeader &&
                    AncestryGeneration.Choose(leaderRequest,human,0)==human && escort.genes.Xenotype==human &&
                    Ancestry.Native(mercenary) && roster.All(p=>p.Faction==faction && lord.ownedPawns.Contains(p)),
                    $"Mixed roster {leader.kindDef} locked {escort.genes.Xenotype} unrestricted {mercenary}");
                foreach(var p in roster)p.Destroy();
                settings.adventurerAncestries=false;settings.ancestryPercent=20;
            }
            var original=settings.Copy();
            Check(original.ancestryPercent==20 && !original.adventurerAncestries,"Legacy defaults");
            foreach(int percent in new[]{0,20,63,100}){
                settings.ancestryPercent=percent;
                int n=Enumerable.Range(0,100).Count(i=>AncestryGeneration.Choose(req,human,i/100f)!=human);
                Check(n==percent,"Share "+percent+" actual "+n);
            }
            var forced=new PawnGenerationRequest(PawnKindDefOf.Pirate,faction,forcedXenotype:human);
            Check(AncestryGeneration.Choose(forced,human,0)==human,"Forced human");
            var alien=new PawnGenerationRequest(PawnKindDefOf.Muffalo,faction);
            Check(AncestryGeneration.Choose(alien,human,0)==human,"Non-human race");
            settings.adventurerAncestries=true;
            foreach(var x in DefDatabase<XenotypeDef>.AllDefsListForReading.Where(x=>x!=human)){
                if(AncestryGeneration.Choose(req,x,0)!=x)throw new Exception("Replaced "+x.defName);
            }
            var vanilla=DefDatabase<XenotypeDef>.AllDefsListForReading.Where(x=>x!=human && x.modContentPack.IsOfficialMod).ToArray();
            Check(vanilla.Length==(ModsConfig.OdysseyActive?11:10),"Official xenotypes "+vanilla.Length);
            foreach(var x in vanilla){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                    tile:map.Tile,forcedXenotype:x,forceGenerateNewPawn:true,canGeneratePawnRelations:false));
                var c=p.GetComp<OriginComp>();
                var gift=VanillaLineages.For(x.defName);
                Check(p.genes.Xenotype==x && c.HeritageName==x.defName && c.HeritageLocked &&
                    Math.Abs(c.FolkFactor(gift.statName)-1-gift.bonus/100d)<.0001 && Registry.Affected.Any(s=>s.defName==gift.statName),
                    x.defName+" "+gift?.Description);
                if(x.defName=="Dirtmole"){
                    c.FeatFixture(3);
                    GenSpawn.Spawn(p,map.Center,map);
                    CharacterSheet.Open(p,SheetPage.Creature);
                }else p.Destroy();
            }
            settings.ancestryPercent=0;
            Check(AncestryGeneration.Specialist(.95f)==null && AncestryGeneration.Specialist(.949f)!=null,"Human weight");
            int assigned=0,eligible=0;
            for(int i=0;i<16;i++){
                var p=PawnGenerator.GeneratePawn(req);
                var c=p.GetComp<OriginComp>();
                var prior=p.genes.Xenotype;
                if(c.MakeAdventurer(PathClass.Fighter,3)){
                    if(prior==human){eligible++;if(Ancestry.Native(p.genes.Xenotype))assigned++;}
                    else if(p.genes.Xenotype!=prior)throw new Exception("Changed existing xenotype");
                }
                p.Destroy();
            }
            Check(assigned>0,"Specialists "+assigned+"/"+eligible);
            foreach(var guard in OriginComp.TrialParty(map,map.mapPawns.FreeColonistsSpawned.First()))guard.GetComp<OriginComp>().SetTrialLevel(20);
            var beforeRaid=map.mapPawns.AllPawnsSpawned.ToHashSet();
            settings.raidShare=50;
            var incident=new IncidentParms{target=map,faction=faction,points=2400,forced=true,
                raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn};
            Rand.PushState(82);
            try{Check(IncidentDefOf.RaidEnemy.Worker.TryExecute(incident),"Enemy raid");}
            finally{Rand.PopState();}
            var arrivals=map.mapPawns.AllPawnsSpawned.Where(p=>!beforeRaid.Contains(p) && p.Faction==faction).ToList();
            var specialists=arrivals.Where(p=>p.GetComp<OriginComp>()?.Active==true).ToList();
            LogLine(string.Join(" ",specialists.Select(p=>p.genes?.Xenotype?.defName)));
            Check(specialists.Any(p=>Ancestry.Native(p.genes?.Xenotype)) &&
                !arrivals.Except(specialists).Any(p=>Ancestry.Native(p.genes?.Xenotype)),"Only raid specialists at 0%");
            foreach(var p in arrivals)p.Destroy();
            settings.ancestryPercent=63;
        }
        if(tick==10 && ModsConfig.BiotechActive)CharacterSheet.Open(map.mapPawns.FreeColonistsSpawned.First(p=>p.genes?.Xenotype?.defName=="Dirtmole"),SheetPage.Creature);
        if(tick==14 && ModsConfig.BiotechActive)Shot("Vanilla");
        if(tick==18){
            Find.Selector.ClearSelection();
            Find.WindowStack.Add(folkWindow=new RulesWindow());
        }
        if(tick==22 || tick==34){
            var panel=AccessTools.Field(typeof(RulesWindow),"panel").GetValue(folkWindow);
            AccessTools.Field(typeof(RulesPanel),"tab").SetValue(panel,tick==22?4:1);
            AccessTools.Field(typeof(RulesPanel),"scroll").SetValue(panel,new Vector2(0,tick==22?445:90));
        }
        if(tick==28)Shot("Quick");
        if(tick==40)Shot("World");
        if(tick==44)Find.WindowStack.Add(raidWindow=new RaidSettings(settings.Copy()));
        if(tick==49)Shot("Team");
        if(tick==51)AccessTools.Field(typeof(RaidSettings),"tab").SetValue(raidWindow,1);
        if(tick==56)Shot("Bans");
        if(tick==60){
            raidWindow.Close();
            folkWindow.Close();
            foreach(var msg in Log.Messages.Where(m=>m.type==LogMessageType.Error))throw new Exception(msg.text);
            LogLine("PASS");Application.Quit();
        }
    }
}
