using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void TestRod(ImmovableRod rod,Action<bool,string> check){
        build=new Progression{XP=355000};
        spells=new SpellState();
        Caster.stances.SetStance(new Stance_Mobile());
        toLearn=unprepared=null;
        var prior=SpellSources;
        check(build.Take(PathClass.Wizard,build.NeedsTraining(PathClass.Wizard)?build.AvailableTrainings(PathClass.Wizard).First():"","",""),"Wizard for rod release");
        UnlockPages(prior);
        ProbeLoadout("hand");
        check(HandControl(rod),"Rod in range and visible");
        check(BeginHand(rod),"Mage Hand starts on rod");
        check(ReleaseSpell() && !rod.Spawned,"Ordinary Mage Hand releases anchor");
    }
    internal void GuildItemChecks(Action<bool,string> check){
        foreach(var id in new[]{"RR_Cinder","RR_DawnOath","RR_Ward","RR_Seal"}){
            var def=ThingDef.Named(id);
            check(!Wishable(def,false) && !Wishable(def,true) && def.recipeMaker==null && def.BaseMarketValue>0 &&
                def.generateCommonality==0 && !def.smeltable,"Exclusive "+id);
        }
        var seal=(GuildSeal)ThingMaker.MakeThing(ThingDef.Named("RR_Seal"));
        Caster.apparel.Wear(seal,true);
        check(!BreakSeal(seal) && !seal.Destroyed,"Wrong class keeps seal");
        build=AdventurerDraft(PathClass.Rogue,12,false,null,"Thief");
        check(!GuildAttuned(PathClass.Paladin),"Thief below 13");
        build=AdventurerDraft(PathClass.Rogue,13,false,null,"Thief");
        check(GuildAttuned(PathClass.Paladin) && BreakSeal(seal) && seal.Destroyed && !BreakSeal(seal) && TempHP==30,"Thief bypass and single use");
        build=AdventurerDraft(PathClass.Paladin,3,false,null);
        check(GuildAttuned(PathClass.Paladin) && !GuildAttuned(PathClass.Cleric),"Partial Paladin benefits");
        float initial=Caster.GetStatValue(StatDefOf.ArmorRating_Sharp);
        Caster.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("RR_Ward")),true);
        check(Caster.GetStatValue(StatDefOf.ArmorRating_Sharp)>=initial+.119f,"Charm raises armor");
        if(Caster.equipment.Primary!=null)Caster.equipment.DestroyEquipment(Caster.equipment.Primary);
        var sword=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("RR_Cinder"));
        Caster.equipment.AddEquipment(sword);
        var beast=PawnGenerator.GeneratePawn(PawnKindDef.Named("Bear_Grizzly"));
        GenSpawn.Spawn(beast,GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(Caster.Map)),Caster.Map);
        beast.TakeDamage(new DamageInfo(DamageDefOf.Cut,5,2,-1,Caster,null,sword.def));
        check(beast.health.hediffSet.hediffs.Any(h=>h.def.defName=="Burn"),"Real wound triggers fire damage");
    }
}

public sealed partial class GameProbe
{
    // Exercise the actual two-stage context menu. A directly constructed job bypasses
    // gear availability, the supply search and player worker selection.
    static void RuneMenus(Map home,Pawn actor,Action<bool,string> check){
        var spot=GenRadial.RadialCellsAround(actor.Position,8,false).First(c=>c.InBounds(home) &&
            c.Standable(home) && !c.Fogged(home) && c.GetThingList(home).Count==0 &&
            home.reachability.CanReach(actor.Position,c,Verse.AI.PathEndMode.OnCell,TraverseParms.For(actor)));
        var mace=ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Mace"),ThingDefOf.Steel);
        GenSpawn.Spawn(mace,spot,home);
        var rune=ThingDef.Named("RR_RuneWarning");
        void Select(string match){
            var menu=Find.WindowStack.WindowOfType<FloatMenu>();
            var options=(System.Collections.Generic.List<FloatMenuOption>)HarmonyLib.AccessTools.Field(
                typeof(FloatMenu),"options").GetValue(menu);
            var option=options.First(o=>!o.Disabled && (match==null || o.Label.Contains(match)));
            menu.Close();
            option.action();
        }
        foreach(var extract in new[]{false,true}){
            var item=GenSpawn.Spawn(extract?ThingDef.Named("RR_Disenchant"):rune,actor.Position,home);
            string key=extract?"RR_Gear_Extract":"RR_Gear_Enchant";
            mace.GetGizmos().OfType<Command_Action>().Single(a=>!a.Disabled && a.defaultLabel==key.Translate()).action();
            Select(null);
            Select(actor.LabelShortCap);
            check(actor.CurJobDef?.defName==(extract?"RR_GuildExtract":"RR_GuildEngrave"),key+" ordered from equipment menu");
            int run=actor.CurJob.loadID;
            for(int i=0;i<2500 && actor.CurJob?.loadID==run;i++)Find.TickManager.DoSingleTick();
            check(item.Destroyed && mace.Spawned && mace.Stuff==ThingDefOf.Steel &&
                mace.TryGetComp<GuildEnchantment>().effect==(extract?null:"Warning") &&
                home.listerThings.ThingsOfDef(rune).Sum(t=>t.stackCount)==(extract?1:0),
                key+" consumed one supply and preserved the original weapon");
        }
    }
    internal static void AcceptGate(MapPortal portal,System.Collections.Generic.IEnumerable<Pawn> pawns,Action<bool,string> check){
        var dialog=new Dialog_EnterPortal(portal);
        Find.WindowStack.Add(dialog);
        var rows=(System.Collections.Generic.List<TransferableOneWay>)HarmonyLib.AccessTools.Field(
            typeof(Dialog_EnterPortal),"transferables").GetValue(dialog);
        foreach(var pawn in pawns)rows.Single(r=>r.things.Contains(pawn)).AdjustTo(1);
        check((bool)HarmonyLib.AccessTools.Method(typeof(Dialog_EnterPortal),"TryAccept").Invoke(dialog,null),
            "Accepted native gate transfer");
        dialog.Close();
    }
    static void GuildTransfer(MapPortal portal,Pawn pawn,Action<bool,string> check){
        var origin=pawn.Map;
        AcceptGate(portal,new[]{pawn},check);
        check(!pawn.Drafted,"Portal departure can proceed");
        for(int i=0;i<2500 && pawn.Map==origin;i++)Find.TickManager.DoSingleTick();
        check(pawn.Map!=null && pawn.Map!=origin && !portal.LoadInProgress,"Native gate lord and job transferred pawn");
    }
    void GuildChecks(Action<bool,string> check,Action<string> log){
        GuildCryptChecks.Prepare();
        var g=GuildLedger.CurrentLedger;
        var home=Find.Maps.First(m=>m.IsPlayerHome);
        if(GenCommandLine.CommandLineArgPassed("rrdragon") || GenCommandLine.CommandLineArgPassed("rrminigun") || GenCommandLine.CommandLineArgPassed("rrsingle") || GenCommandLine.CommandLineArgPassed("rrfight") || GenCommandLine.CommandLineArgPassed("rrrapid") ||
           GenCommandLine.CommandLineArgPassed("rrusas") || GenCommandLine.CommandLineArgPassed("rrplain")){
            GuildFirefight.Run(home,check,log);
            return;
        }
        void ReturnDrafted(GuildStair gate,Pawn pawn){
            // Use the vanilla accepted transfer and tick the real lord, path and job.
            pawn.drafter.Drafted=true;
            var selected=new TransferableOneWay();
            selected.things.Add(pawn);
            selected.AdjustTo(1);
            gate.exit.AddToTheToLoadList(selected,1);
            EnterPortalUtility.MakeLordsAsAppropriate(new(){pawn},gate.exit);
            check(!pawn.Drafted,"Confirmed return releases drafted colonists");
            for(int i=0;i<1200 && pawn.Map!=home;i++)Find.TickManager.DoSingleTick();
            check(pawn.Map==home && !gate.exit.LoadInProgress,"Native loading lord and exit job return the party");
        }
        var boardDef=ThingDef.Named("RR_NoticeBoard");
        var board=home.listerThings.ThingsOfDef(boardDef).FirstOrDefault();
        log($"Guild {g.stage} at {g.tile} • {g.reputation}");
        if(GenCommandLine.CommandLineArgPassed("rrench") || GenCommandLine.CommandLineArgPassed("rrenchload")){
            GuildEnchantChecks.Run(home,check);
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrbench")){
            var artist=home.mapPawns.FreeColonistsSpawned.First(p=>!p.skills.GetSkill(SkillDefOf.Artistic).TotallyDisabled);
            var def=ThingDef.Named("FabricationBench");
            var center=GenRadial.RadialCellsAround(artist.Position,50,false).First(c=>c.InBounds(home) &&
                GenRadial.RadialCellsAround(c,4,true).All(x=>x.InBounds(home) && x.Standable(home) &&
                x.GetEdifice(home)==null && !x.Fogged(home) && !x.GetThingList(home).Any(t=>t is Pawn or Blueprint)));
            foreach(var c in GenRadial.RadialCellsAround(center,4,true)){
                c.GetPlant(home)?.Destroy();
                home.terrainGrid.SetTerrain(c,TerrainDefOf.Soil);
            }
            var bp=GenConstruct.PlaceBlueprintForBuild(def,center,home,Rot4.North,Faction.OfPlayer,null);
            check(!GuildOrders.Eligible(bp),"No early fabrication tech bypass");
            foreach(var project in def.researchPrerequisites)Find.ResearchManager.FinishProject(project,false,null,false);
            check(GuildOrders.Eligible(bp),"Researched fabrication bench can be painted");
            foreach(bool success in new[]{false,true}){
                artist.skills.GetSkill(SkillDefOf.Artistic).Level=success?20:0;
                float chance=GuildOrders.Chance(bp,artist.skills.GetSkill(SkillDefOf.Artistic).Level);
                log("Bench odds "+chance);
                int seed=0;
                while(true){
                    Rand.PushState(++seed);
                    bool won=Rand.Chance(chance);
                    Rand.PopState();
                    if(won==success)break;
                    if(seed>100)throw new Exception("No matching seed");
                }
                var tin=GenSpawn.Spawn(ThingDef.Named("RR_Pigments"),artist.Position,home);
                home.designationManager.AddDesignation(new Designation(bp,GuildOrders.Paint));
                Rand.PushState(seed);
                try{check(GuildOrders.Apply(artist,bp,tin) && tin.Destroyed,"One tin consumed");}
                finally{Rand.PopState();}
                if(!success)check(bp.Spawned && home.designationManager.DesignationOn(bp,GuildOrders.Paint)==null,"Failed paint leaves order for builders");
                else check(center.GetEdifice(home)?.def==def,"Functional fabrication bench with no materials");
            }
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrjobs")){
            var p=home.mapPawns.FreeColonistsSpawned.First(p=>!p.skills.GetSkill(SkillDefOf.Artistic).TotallyDisabled && !p.WorkTagIsDisabled(WorkTags.ManualDumb));
            var spot=GenRadial.RadialCellsAround(p.Position,40,false).First(c=>c.InBounds(home) &&
                GenRadial.RadialCellsAround(c,4,true).All(x=>x.InBounds(home) && !x.Roofed(home) && x.Standable(home) && x.GetEdifice(home)==null && !x.Fogged(home)));
            p.Position=spot;
            p.Notify_Teleported();
            void Execute(string name,Thing t){
                var worker=(WorkGiver_Scanner)DefDatabase<WorkGiverDef>.GetNamed(name).Worker;
                var job=worker.JobOnThing(p,t,true);
                check(job!=null,"Generated job "+name);
                job.playerForced=true;
                p.jobs.StartJob(job,Verse.AI.JobCondition.InterruptForced);
                int start=GuildLedger.Now;
                var runId=job.loadID;
                while(p.CurJob?.loadID==runId && GuildLedger.Now-start<3500){
                    Find.TickManager.DoSingleTick();
                }
                log(name+" ticks "+(GuildLedger.Now-start));
            }
            var weapon=ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Mace"),ThingDefOf.Steel);
            GenSpawn.Spawn(weapon,spot+IntVec3.East,home);
            var oil=GenSpawn.Spawn(ThingDef.Named("RR_Oil"),spot+IntVec3.North,home);
            weapon.TryGetComp<CompQuality>().SetQuality(QualityCategory.Good,null);
            var icon=weapon.GetGizmos().OfType<Command_Action>().First(g=>g.defaultLabel=="RR_ImproveOrder".Translate());
            icon.action();
            Execute("RR_Polish",weapon);
            check(oil.Destroyed && weapon.TryGetComp<CompQuality>().Quality==QualityCategory.Excellent,"Pawn fetched and applied oil");
            var paints=GenSpawn.Spawn(ThingDef.Named("RR_Pigments"),spot+IntVec3.North,home);
            var loc=spot+IntVec3.West*2;
            home.terrainGrid.SetTerrain(loc,TerrainDefOf.Soil);
            var bp=GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall,loc,home,Rot4.North,Faction.OfPlayer,ThingDefOf.Steel);
            p.skills.GetSkill(SkillDefOf.Artistic).Level=20;
            bp.GetGizmos().OfType<Command_Action>().First(g=>g.defaultLabel=="RR_PaintOrder".Translate()).action();
            Execute("RR_Paint",bp);
            bool painted=paints.Destroyed && loc.GetEdifice(home)?.def==ThingDefOf.Wall;
            var wash=(Building_WorkTable)ThingMaker.MakeThing(ThingDef.Named("RR_Cleansing"));
            wash.SetFactionDirect(Faction.OfPlayer);
            GenSpawn.Spawn(wash,spot+IntVec3.East*3,home);
            var garment=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Pants"),ThingDefOf.Cloth);
            garment.WornByCorpse=true;
            GenSpawn.Spawn(garment,spot+IntVec3.South,home);
            var bill=new Bill_Production(DefDatabase<RecipeDef>.GetNamed("RR_Cleanse")){repeatCount=1};
            wash.BillStack.AddBill(bill);
            Execute("RR_Wash",wash);
            check(!garment.WornByCorpse && garment.Spawned && bill.repeatCount==0,"Crafter completed cleansing bill");
            check(painted,"Artist fetched pigments and built wall");
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrgate")){
            Find.Storyteller.difficulty.allowViolentQuests=true;
            if(g.exploreGate?.PocketMapExists==true){
                var gate=g.exploreGate;
                var visitor=gate.PocketMap.mapPawns.FreeColonistsSpawned.Single();
                check(gate.exit.GetOtherMap()==home && !gate.Empty && gate.PocketMap.IsPocketMap,"Gate link and traveler persist");
                ReturnDrafted(gate,visitor);
                check(gate.Empty,"Empty gate after return");
                gate.Retire();
                check(!gate.Spawned,"Retired empty gate");
                return;
            }
            g.portalMode=true;
            check(g.Locate(home,board) && !g.Locate(home,board) && g.delve==null,"Independent gate without caravan");
            var stair=g.exploreGate;
            var map=stair.GetOtherMap();
            GuildCryptChecks.Verify(map,check);
            var pawn=home.mapPawns.FreeColonistsSpawned.First();
            pawn.DeSpawn();
            GenSpawn.Spawn(pawn,stair.GetDestinationLocation(),map);
            stair.OnEntered(pawn);
            stair.Retire();
            check(stair.Spawned && !stair.Empty && map.listerThings.AllThings.OfType<GuildChest>().Count()>=2,"Occupied gate stays open");
            GameDataSaveLoader.SaveGame("Waygate");
            return;
        }
        bool dispatch=GenCommandLine.CommandLineArgPassed("rrdispatch");
        if(dispatch || GenCommandLine.CommandLineArgPassed("rrmission") || GenCommandLine.CommandLineArgPassed("rrsoul")){
            check(g.portalMode,"Portal selected by default");
            bool soul=GenCommandLine.CommandLineArgPassed("rrsoul");
            var pawn=home.mapPawns.FreeColonistsSpawned.First();
            if(dispatch){
                log("Combat Extended active="+ModsConfig.IsActive("CETeam.CombatExtended")+
                    " language="+LanguageDatabase.activeLanguage.folderName);
                Find.Storyteller.difficulty.allowViolentQuests=true;
                board=ThingMaker.MakeThing(boardDef);
                board.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(board,CellFinder.RandomClosewalkCellNear(pawn.Position,home,6),home);
                board.GetGizmos().OfType<Command_Action>().Single(a=>!a.Disabled && a.defaultLabel=="RR_Guild".Translate()).action();
                var window=Find.WindowStack.WindowOfType<GuildBoard>();
                check(window!=null && g.stage==GuildStage.Offered,"Notice board offers a contract");
                window.Close();
                RuneMenus(home,pawn,check);
            }
            if(soul)g.reputation=20;
            check(g.SelectOffer(home,soul?GuildJob.Lich:GuildJob.Fallen) && g.Accept(board) &&
                g.site==null && g.missionGate.Spawned && g.quest.State==QuestState.Ongoing,"Native contract with home portal");
            var gate=g.missionGate;
            if(dispatch)GuildTransfer(gate,pawn,check);
            var map=gate.GetOtherMap();
            if(!dispatch){
                pawn.DeSpawn();
                GenSpawn.Spawn(pawn,gate.GetDestinationLocation(),map);
                gate.OnEntered(pawn);
            }else check(pawn.Map==map && !gate.Empty,"Traveler occupies generated mission map");
            if(dispatch && GenCommandLine.CommandLineArgPassed("rrmimic")){
                // The normal chest roll is random. Exercise the resolved Bestiary
                // provider on a spare tile without replacing the rune reward.
                var kind=Bestiary.Entries.Single(e=>e.concept=="Mimic").Resolve(RimDndMod.Settings);
                var site=GenRadial.RadialCellsAround(pawn.Position,8,false).First(c=>
                    c.InBounds(map) && c.Standable(map) && c.GetEdifice(map)==null && c.GetFirstPawn(map)==null);
                check(kind!=null && BestiaryTrickComp.TryPlaceDisguise(kind,site,map),"Hide a Bestiary mimic on the Guild map");
                var chest=site.GetEdifice(map);
                var trap=chest.GetComp<BestiaryTrickComp>();
                chest.TakeDamage(new DamageInfo(DamageDefOf.Bullet,2,.5f,-1,pawn));
                var mimic=site.GetFirstPawn(map);
                check(chest.Destroyed && mimic?.kindDef==kind && mimic.HostileTo(pawn) && trap.Reveal()==null,
                    "One attacked chest reveals one hostile mimic");
                mimic.Destroy();
            }
            g.Refresh();
            check(g.stage==GuildStage.Assault && g.leader.Map==map && (soul?g.vessel.Map==map:g.captive.IsPrisoner),"Portal opponents and objective");
            if(soul){
                check(GenAdj.AdjacentCells.All(d=>(g.vessel.Position+d).GetEdifice(map) is { } wall &&
                    wall.def==ThingDefOf.Wall && wall.Stuff==ThingDefOf.Plasteel),"Sealed plasteel vault");
                var lich=g.leader;
                check(GuildUndead.IsUndead(lich) && Creatures.Of(lich).Is(CreatureType.Undead) &&
                    lich.Drawer.renderer.CurRotDrawMode==RotDrawMode.Dessicated &&
                    lich.needs.food==null && lich.needs.rest==null && lich.needs.comfort==null,
                    "The lich is skeletal and undead without food, rest or comfort");
                var sentinels=map.mapPawns.AllPawnsSpawned.Where(p=>p!=lich && GuildUndead.IsUndead(p)).ToList();
                check(sentinels.Count>=4 && sentinels.All(p=>p.HostileTo(Faction.OfPlayer) && p.equipment.Primary!=null)
                    && sentinels.Any(p=>p.equipment.Primary.def.IsRangedWeapon),"Four armed skeletal guards, including archers");
                check(lich.apparel.WornApparel.Any(a=>a.def.defName=="Apparel_Robe") &&
                    sentinels.Any(p=>p.apparel.WornApparel.Any(a=>a.def.apparel.CoversBodyPartGroup(BodyPartGroupDefOf.Torso)
                        && !a.def.apparel.layers.Contains(ApparelLayerDefOf.OnSkin) &&
                        a.def.defName!="Apparel_Duster" && a.GetStatValue(StatDefOf.ArmorRating_Sharp)>0)),
                    "Robed lich and armored skeletal infantry");
                var watch=map.mapPawns.AllPawnsSpawned.First(p=>p.HostileTo(Faction.OfPlayer) && p.needs?.food!=null && p.needs.rest!=null);
                watch.needs.food.CurLevelPercentage=watch.needs.rest.CurLevelPercentage=.12f;
                map.GetComponent<GuildProvisions>().Resupply();
                check(watch.needs.food.CurLevelPercentage>=.79f && watch.needs.rest.CurLevelPercentage>=.79f,
                    "Living sentries have supplies while guarding the crypt");
                g.vessel.Destroy();
                g.Refresh();
                check(lich.Dead,"Breaking the phylactery kills the living lich");
            }else g.leader.Kill(null);
            g.Refresh();
            check(g.stage==GuildStage.Return,"Portal victory");
            check(g.PayFor(GuildJob.Fallen,3)==300 && g.PayFor(GuildJob.Fallen,20)==1575 &&
                g.Choices.Count()==3,"Scaled pay and three base choices");
            var hero=pawn.GetComp<OriginComp>();
            if(!hero.Active)hero.Build.Take(PathClass.Wizard,hero.Build.NeedsTraining(PathClass.Wizard)?
                hero.Build.AvailableTrainings(PathClass.Wizard).First():"","","");
            var oldXP=hero.Build.XP;
            if(dispatch){
                pawn.drafter.Drafted=true;
                GuildTransfer(gate.exit,pawn,check);
                check(pawn.Map==home && gate.Empty,"Drafted adventurer returned home");
            }else ReturnDrafted(gate,pawn);
            g.Refresh();
            check(hero.Active && hero.Build.XP==oldXP+g.XP && gate.GetGizmos().OfType<Command_Action>().Any(
                a=>a.defaultLabel=="RR_GuildClaimNow".Translate()),"XP once and payment command at the home gate");
            int Money()=>home.listerThings.ThingsOfDef(ThingDefOf.Silver).Sum(t=>t.stackCount);
            int total=Money()+g.Silver;
            if(dispatch){
                gate.GetGizmos().OfType<Command_Action>().Single(a=>!a.Disabled && a.defaultLabel=="RR_GuildClaimNow".Translate()).action();
                var claim=Find.WindowStack.WindowOfType<GuildBoard>();
                check(claim!=null && g.Choices.Contains("RR_Jug"),"Gate claim command opens board with advertised reward");
                claim.Close();
            }
            check(g.stage==GuildStage.Claim && g.Pay(board,"RR_Jug") && !g.Pay(board,"RR_Jug") &&
                home.listerThings.AllThings.OfType<MinifiedThing>().Any(m=>m.InnerThing is AlchemyJug),"Home return and one packed reward");
            check(Money()==total,"Exactly the displayed silver, including multi-stack payments");
            if(dispatch){
                g.Refresh();
                check(g.stage==GuildStage.Paid && hero.Build.XP==oldXP+g.XP && Money()==total &&
                    home.listerThings.AllThings.OfType<MinifiedThing>().Count(m=>m.InnerThing is AlchemyJug)==1 &&
                    !gate.GetGizmos().OfType<Command_Action>().Any(a=>a.defaultLabel=="RR_GuildClaimNow".Translate()),
                    "Settled contract removes claim command and never repeats XP or payment");
                // Verify the actual raid hook independently of the direct Assist test.
                var guild=GuildCompany.Register();
                guild.TryAffectGoodwillWith(Faction.OfPlayer,100);
                RimDndMod.Settings.raidShare=0;
                check(guild.PlayerRelationKind==FactionRelationKind.Ally && Faction.OfPirates.HostileTo(guild),
                    "Guild alliance and hostile pirate faction");
                for(int i=0;i<2;i++){
                    var raid=new IncidentParms{target=home,faction=Faction.OfPirates,points=1100f,forced=true,
                        raidStrategy=RaidStrategyDefOf.ImmediateAttack,raidArrivalMode=PawnsArrivalModeDefOf.EdgeWalkIn};
                    check(IncidentDefOf.RaidEnemy.Worker.TryExecute(raid),"Live pirate raid "+(i+1));
                    check(home.mapPawns.SpawnedPawnsInFaction(guild).Count(p=>p.GetComp<OriginComp>().Active)==3,
                        i==0?"Successful raid summoned allied Guild party":"Aid cooldown prevents duplicate backup");
                }
                foreach(var error in Log.Messages.Where(m=>m.type==LogMessageType.Error))log("Engine error "+error.text);
            }
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrtools")){
            var pawn=home.mapPawns.FreeColonistsSpawned.First(p=>!p.skills.GetSkill(SkillDefOf.Artistic).TotallyDisabled);
            var spot=GenRadial.RadialCellsAround(pawn.Position,40,false).First(c=>c.InBounds(home) && !c.Fogged(home) &&
                GenRadial.RadialCellsAround(c,5,true).All(x=>x.InBounds(home) && !x.Roofed(home) && x.Standable(home) && x.GetEdifice(home)==null && !x.Fogged(home)));
            Thing Place(string id,int x,int z){
                var t=ThingMaker.MakeThing(ThingDef.Named(id));
                if(t is Building)t.SetFactionDirect(Faction.OfPlayer);
                return GenSpawn.Spawn(t,spot+new IntVec3(x,0,z),home);
            }
            foreach(string id in GuildGoods.Tools){
                var thing=GuildGoods.Create(id);
                check(thing!=null && (thing is not MinifiedThing mini || mini.InnerThing.def.installBlueprintDef!=null),"Reward and installation "+id);
            }
            var jug=(AlchemyJug)Place("RR_Jug",2,1);
            var fuel=new Bill_Production(DefDatabase<RecipeDef>.GetNamed("RR_PourFuel")){repeatMode=BillRepeatModeDefOf.TargetCount,targetCount=0};
            var tea=new Bill_Production(DefDatabase<RecipeDef>.GetNamed("RR_PourTea")){repeatCount=1};
            jug.BillStack.AddBill(fuel);
            jug.BillStack.AddBill(tea);
            int before=home.listerThings.ThingsOfDef(ThingDef.Named("PsychiteTea")).Sum(t=>t.stackCount);
            check(jug.Produce() && !jug.Produce() && tea.repeatCount==0 &&
                home.listerThings.ThingsOfDef(ThingDef.Named("PsychiteTea")).Sum(t=>t.stackCount)==before+4,"Jug priority, counts and shared daily limit");
            var cloth=ThingDefOf.Cloth;
            var garment=(Apparel)ThingMaker.MakeThing(ThingDef.Named("Apparel_Pants"),cloth);
            GenSpawn.Spawn(garment,spot,home);
            garment.WornByCorpse=true;
            garment.HitPoints=10;
            var wash=(Building_WorkTable)Place("RR_Cleansing",1,-2);
            var clean=new Bill_Production(DefDatabase<RecipeDef>.GetNamed("RR_Cleanse"));
            wash.BillStack.AddBill(clean);
            check(clean.IsFixedOrAllowedIngredient(garment),"Cleansing bill accepts tainted apparel");
            clean.recipe.Worker.ConsumeIngredient(garment,clean.recipe,home);
            check(!garment.WornByCorpse && garment.Spawned && !clean.IsFixedOrAllowedIngredient(garment) && garment.HitPoints==10,"Cleansing retains garment and excludes clean apparel");
            var stone=(MendingStone)Place("RR_Mending",1,0);
            var zone=new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile,home.zoneManager);
            home.zoneManager.RegisterZone(zone);
            zone.AddCell(spot);
            check(stone.Mend()==garment && garment.HitPoints==13,"Mending stored equipment");
            var oil=Place("RR_Oil",-2,-1);
            var q=garment.TryGetComp<CompQuality>();
            q.SetQuality(QualityCategory.Masterwork,null);
            home.designationManager.AddDesignation(new Designation(garment,GuildOrders.Polish));
            check(GuildOrders.Apply(pawn,garment,oil) && oil.Destroyed && q.Quality==QualityCategory.Legendary &&
                !GuildOrders.Eligible(garment) && garment.Stuff==cloth && garment.HitPoints==13,"Oil improves original item once");
            var rod=(ImmovableRod)Place("RR_Rod",-3,0);
            home.roofGrid.SetRoof(rod.Position,RoofDefOf.RoofRockThick);
            check(rod.Risk().Contains(rod.Position) && RoofCollapseUtility.WithinRangeOfRoofHolder(rod.Position,home),"Rod supports mountain and previews collapse");
            var at=rod.Position;
            pawn.Position=spot+IntVec3.West;
            pawn.Notify_Teleported();
            pawn.GetComp<OriginComp>().TestRod(rod,check);
            check(home.roofCollapseBuffer.IsMarkedToCollapse(at),"Rod release marks collapse");
            new RoofCollapseBufferResolver(home).CollapseRoofsMarkedToCollapse();
            check(home.listerThings.AllThings.OfType<MinifiedThing>().Any(m=>m.InnerThing==rod && m.Position!=at),
                "Real mountain collapse leaves a safe, intact packed rod");
            var paints=Place("RR_Pigments",1,3);
            var bp=GenConstruct.PlaceBlueprintForBuild(ThingDefOf.Wall,spot+new IntVec3(0,0,3),home,Rot4.North,Faction.OfPlayer,ThingDefOf.Steel);
            home.designationManager.AddDesignation(new Designation(bp,GuildOrders.Paint));
            var loc=bp.Position;
            pawn.skills.GetSkill(SkillDefOf.Artistic).Level=20;
            check(GuildOrders.Eligible(bp) && GuildOrders.Chance(bp,20)>GuildOrders.Chance(bp,0),"Paint probability uses art");
            check(GuildOrders.Apply(pawn,bp,paints) && paints.Destroyed && loc.GetEdifice(home)?.def==ThingDefOf.Wall,"Paint completes native blueprint");
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("board") || GenCommandLine.CommandLineArgPassed("rrchinese")){
            bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
            if(GenCommandLine.CommandLineArgPassed("rrtravel")){
                bool reload=GenCommandLine.CommandLineArgPassed("rimdndreload");
                check(g.portalMode!=reload,reload?"Explicit caravan persisted":"Default portal");
                if(!reload){
                    g.portalMode=false;
                    GameDataSaveLoader.SaveGame("CaravanChoice");
                    g.portalMode=true;
                }
                board=ThingMaker.MakeThing(boardDef);
                board.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(board,CellFinder.RandomClosewalkCellNear(home.mapPawns.FreeColonistsSpawned.First().Position,home,6),home);
                g.Open(home);
            }
            check("RR_Guild".Translate().ToString()==(chinese?"冒险者公会":"Adventurers’ Guild"),"Board language "+LanguageDatabase.activeLanguage.folderName);
            foreach(var w in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog).ToArray())w.Close(false);
            RimDndMod.Settings.guildStyle=GuildStyle.Guild;
            Find.WindowStack.Add(new GuildBoard(board));
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("expiry")){
            var oldSite=g.site;
            g.deadline=GuildLedger.Now;
            g.Refresh();
            check(g.stage==GuildStage.Failed && !oldSite.Spawned && g.Closed(g.job),"Unvisited site expires");
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("loss")){
            g.leader.Kill(null);
            g.Refresh();
            check(g.stage==GuildStage.Return,"Victory before loss");
            g.party.Single().Kill(null);
            g.Refresh();
            check(g.stage==GuildStage.Failed && g.reputation==0 && !g.Pay(board,"RR_Ward"),"No surviving participant");
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrcrypt") || GenCommandLine.CommandLineArgPassed("rrlich")){
            bool lich=GenCommandLine.CommandLineArgPassed("rrlich");
            if(g.stage==GuildStage.Assault && lich){
                var deep=g.Depths;
                check(deep!=null && g.leader.Dead && g.vessel.Spawned && g.rebirth>0,"Phylactery and timer survive");
                g.rebirth=GuildLedger.Now;
                g.Refresh();
                check(!g.leader.Dead && g.leader.Map==deep,"Same lich rises");
                g.leader.Kill(null);
                g.Refresh();
                g.leader.Corpse.Destroy();
                g.rebirth=GuildLedger.Now;
                g.Refresh();
                check(g.leader?.Map==deep && !g.leader.Dead,"Vessel restores a destroyed body");
                var risen=g.leader;
                check(GuildUndead.IsUndead(risen),"A replacement lich remains undead");
                g.vessel.Destroy();
                g.Refresh();
                check(risen.Dead && g.stage==GuildStage.Return,"Vessel destroyed and lich dead");
                return;
            }
            if(g.delve?.HasMap==true && !lich){
                var entrance=g.delve.Map.listerThings.AllThings.OfType<GuildStair>().Single();
                var depth=entrance.PocketMap;
                check(depth!=null && entrance.exit.GetOtherMap()==g.delve.Map && depth.mapPawns.FreeColonistsSpawned.Count==1 &&
                    depth.listerThings.AllThings.OfType<GuildChest>().Count() is 1 or 2,"Reload retains dungeon, linked exit and looted chest");
                var visitor=depth.mapPawns.FreeColonistsSpawned.First();
                visitor.DeSpawn();
                GenSpawn.Spawn(visitor,entrance.Position,g.delve.Map);
                entrance.exit.OnEntered(visitor);
                check(visitor.Map==g.delve.Map,"Return to surface");
                return;
            }
            var actor=home.mapPawns.FreeColonistsSpawned.First();
            Find.Storyteller.difficulty.allowViolentQuests=true;
            g.Open(home);
            if(lich){
                g.reputation=25;
                g.job=GuildJob.Lich;
                g.level=10;
                check(g.Accept() && g.quest.InvolvedFactions.Contains(GuildCompany.Existing) &&
                    g.quest.GetFirstPartOfType<QuestPart_Choice>()!=null,"Native quest giver and rewards");
                log(g.quest.description);
            }else check(g.Locate(home) && !g.Locate(home) && g.stage==GuildStage.Offered,"Independent dungeon location");
            var tile=(lich?g.site:g.delve).Tile;
            var camp=GetOrGenerateMapUtility.GetOrGenerateMap(tile,new IntVec3(100,1,100),WorldObjectDefOf.Site);
            var caravan=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{actor},Faction.OfPlayer,home.Tile,tile,tile,false);
            caravan.Tile=tile;
            caravan.Notify_Teleported();
            CaravanEnterMapUtility.Enter(caravan,camp,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,true);
            var stair=camp.listerThings.AllThings.OfType<GuildStair>().Single();
            var map=stair.GetOtherMap();
            check(map.IsPocketMap && stair.exit?.Map==map && stair.exit.entrance==stair,"Real pocket map and return stairs");
            GuildCryptChecks.Routes(map,check);
            actor.DeSpawn();
            GenSpawn.Spawn(actor,stair.GetDestinationLocation(),map);
            stair.OnEntered(actor);
            var chests=map.listerThings.AllThings.OfType<GuildChest>().ToList();
            check(chests.Count>=2 && chests.All(c=>actor.CanReach(c,Verse.AI.PathEndMode.Touch,Danger.Deadly)) &&
                map.mapPawns.AllPawnsSpawned.Count(p=>p.GetComp<OriginComp>()?.HostileAdventurer==true)>=2,"Reachable treasure and classed guards");
            if(lich){
                g.Refresh();
                g.leader.Kill(null);
                g.Refresh();
                check(g.stage==GuildStage.Assault && g.rebirth>0,"Lich death starts timer");
                GameDataSaveLoader.SaveGame("SoulVault");
            }else{
                var chest=chests[0];
                actor.Position=chest.Position;
                actor.Notify_Teleported();
                check(chest.Open(actor) && !chest.Open(actor),"One payout from chest");
                GameDataSaveLoader.SaveGame("Buried");
            }
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrbound")){
            var weapon=home.mapPawns.FreeColonistsSpawned.Select(p=>p.equipment?.Primary)
                .Single(w=>w?.TryGetComp<GuildEnchantment>()?.ember==true);
            check(weapon.Stuff==ThingDefOf.Steel && weapon.def.defName=="MeleeWeapon_Mace","Rune and material survive save");
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrgear") || GenCommandLine.CommandLineArgPassed("rrmedieval")){
            var actor=home.mapPawns.FreeColonistsSpawned.First(p=>p.equipment!=null && !p.WorkTagIsDisabled(WorkTags.Violent));
            bool ce=ModsConfig.IsActive("CETeam.CombatExtended");
            float weight=ce?actor.GetStatValue(StatDef.Named("CarryWeight")):0;
            float bulk=ce?actor.GetStatValue(StatDef.Named("CarryBulk")):0;
            float before=MassUtility.Capacity(actor);
            actor.apparel.Wear((Apparel)ThingMaker.MakeThing(ThingDef.Named("RR_Holding")),true);
            check(MassUtility.Capacity(actor)>=before+34.99f,"Bag increases caravan capacity");
            if(ce){
                // CE scales carry weight by Moving. A colonist at 94% gains 32.9 kg.
                float moving=actor.health.capacities.GetLevel(PawnCapacityDefOf.Moving);
                float addedWeight=actor.GetStatValue(StatDef.Named("CarryWeight"))-weight;
                float addedBulk=actor.GetStatValue(StatDef.Named("CarryBulk"))-bulk;
                log($"CE Moving {moving}, bag adds {addedWeight} kg and {addedBulk} bulk");
                check(moving>0 && addedWeight>=35*Math.Min(moving,1f)-0.01f &&
                    addedBulk>=24.99f,"CE wearer mass and bulk");
                var bag=ThingDef.Named("RR_Holding").equippedStatOffsets;
                check(bag.Any(m=>m.stat.defName=="CarryWeight" && m.value==35) &&
                    bag.Any(m=>m.stat.defName=="CarryBulk" && m.value==25),"CE mass and bulk offsets");
            }
            if(actor.equipment.Primary!=null)actor.equipment.DestroyEquipment(actor.equipment.Primary);
            if(GenCommandLine.CommandLineArgPassed("rrmedieval")){
                var def=DefDatabase<ThingDef>.AllDefsListForReading.First(d=>d.IsMeleeWeapon && GuildEnchantment.Eligible(d) &&
                    string.Equals(d.modContentPack?.PackageIdPlayerFacing,"DankPyon.Medieval.Overhaul",StringComparison.OrdinalIgnoreCase));
                var weapon=(ThingWithComps)ThingMaker.MakeThing(def,def.MadeFromStuff?GenStuff.DefaultStuffFor(def):null);
                var material=weapon.Stuff;
                actor.equipment.AddEquipment(weapon);
                var stone=GenSpawn.Spawn(ThingDef.Named("RR_EmberRune"),actor.Position,home);
                check(GuildEnchantment.Bind(actor,stone,weapon) && weapon.Stuff==material && actor.equipment.Primary==weapon,
                    "Bound Medieval Overhaul weapon "+def.defName);
                return;
            }
            var mace=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("MeleeWeapon_Mace"),ThingDefOf.Steel);
            actor.equipment.AddEquipment(mace);
            var rune=GenSpawn.Spawn(ThingDef.Named("RR_EmberRune"),actor.Position,home);
            check(GuildEnchantment.Bind(actor,rune,mace) && rune.Destroyed && mace.TryGetComp<GuildEnchantment>().ember &&
                !GuildEnchantment.Bind(actor,rune,mace) && mace.Stuff==ThingDefOf.Steel,"Per-item enchantment consumes one rune");
            GameDataSaveLoader.SaveGame("Runed");
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrdiplomacy")){
            var guild=GuildCompany.Register();
            check(guild.Hidden && guild.HasGoodwill && guild.PlayerGoodwill==0 &&
                Find.WorldObjects.Settlements.All(s=>s.Faction!=guild),"Hidden guild has goodwill and no bases");
            RimDndMod.Settings.raidShare=0;
            check(g.Denounce() && guild.HostileTo(Faction.OfPlayer),"Guild hostility");
            check(GuildCompany.Dispatch(home,guild,true),"Retaliation party");
            var attackers=home.mapPawns.SpawnedPawnsInFaction(guild).ToList();
            check(attackers.Count==3 && attackers.All(p=>p.GetComp<OriginComp>().HostileAdventurer &&
                p.equipment.Primary.def.HasModExtension<GuildReward>() && p.apparel.WornApparel.Any(a=>a.def.defName=="RR_Ward")),"Fully classed and armed despite disabled raiders");
            check(attackers.All(p=>p.GetInspectString().Contains("RR_Guild".Translate().ToString())),
                "Inspect pane identifies the hidden guild");
            foreach(var p in attackers)p.Destroy();
            guild.TryAffectGoodwillWith(Faction.OfPlayer,200);
            check(guild.PlayerRelationKind==FactionRelationKind.Ally,"Alliance");
            g.Assist(home,Faction.OfAncientsHostile);
            check(home.mapPawns.SpawnedPawnsInFaction(guild).Count(p=>p.GetComp<OriginComp>().Active)==3,"Guild backup");
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("items")){
            var test=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:home.Tile,forceGenerateNewPawn:true,mustBeCapableOfViolence:true,fixedBiologicalAge:27));
            GenSpawn.Spawn(test,CellFinder.RandomClosewalkCellNear(home.Center,home,12),home);
            test.GetComp<OriginComp>().GuildItemChecks(check);
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("catalogue")){
            var lang=LanguageDatabase.activeLanguage;
            foreach(var error in lang.loadErrors.Concat(lang.defInjections.SelectMany(d=>d.loadErrors)))log("Translation: "+error);
            check(g.Veteran && g.Closed(GuildJob.Fallen),"Veteran rank and closed fortress");
            foreach(var key in new[]{GuildJob.Greymaw,GuildJob.Ash}){
                g.deadline=0;
                g.Open(home);
                check(g.job==key && g.Accept(),"Accepted "+key);
                log(g.Terms);
                var traveler=home.mapPawns.FreeColonistsSpawned.First();
                var camp=GetOrGenerateMapUtility.GetOrGenerateMap(g.tile,new IntVec3(100,1,100),WorldObjectDefOf.Site);
                var caravan=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{traveler},Faction.OfPlayer,home.Tile,g.tile,g.tile,false);
                caravan.Tile=g.tile;
                caravan.Notify_Teleported();
                CaravanEnterMapUtility.Enter(caravan,camp,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,true);
                g.Refresh();
                check(g.leader.Spawned && g.leader.HostileTo(traveler) && g.leader.GetComp<OriginComp>().HostileAdventurer,"Hostile leader "+key);
                g.mark=traveler.Position;
                g.strike=GuildLedger.Now+180;
                g.leader.stances.stunner.StunFor(100,traveler);
                g.Refresh();
                check(!g.mark.IsValid,"Stun cancels strike");
                g.leader.Kill(null);
                g.Refresh();
                var back=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{traveler},Faction.OfPlayer,camp.Tile,home.Tile,home.Tile,false);
                TravelArrival.Move(back,home.Tile);
                g.Refresh();
                check(g.stage==GuildStage.Claim && !g.Choices.Contains("RR_DawnOath") &&
                    g.Pay(board,key==GuildJob.Bounty?"Silver":key==GuildJob.Ash?"RR_Ward":"RR_Cinder"),"Unique settlement "+key);
            }
            check(g.reputation==40,"Timed ambush and fortress pay correct reputation");
            return;
        }
        if(g.stage==GuildStage.Waiting){
            g.portalMode=false; // This branch exercises caravan travel.
            board=ThingMaker.MakeThing(boardDef);
            board.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(board,CellFinder.RandomClosewalkCellNear(home.mapPawns.FreeColonistsSpawned.First().Position,home,6),home);
            check(GuildAccess.Usable(board) && !ThingDef.Named("CommsConsole").comps.Any(c=>c.compClass==typeof(GuildAccess)),"Notice board only");
            Find.Storyteller.difficulty.allowViolentQuests=true;
            RimDndMod.Settings.raidShare=20;
            Rand.PushState(801);
            int expected=Rand.Int;
            Rand.PopState();
            Rand.PushState(801);
            try{
                g.Open(home);
                check(Rand.Int==expected,"Offer generation preserves random sequence");
            }finally{Rand.PopState();}
            check(g.stage==GuildStage.Offered && g.SelectOffer(home,GuildJob.Bounty) && g.SelectOffer(home,GuildJob.Greymaw) &&
                !g.SelectOffer(home,GuildJob.Lich) && g.SelectOffer(home,GuildJob.Fallen),"Selectable offers and reputation gate");
            check(GuildLedger.Jobs.All(k=>g.Destination(home,k) is var where && where.Valid &&
                Find.WorldGrid.TraversalDistanceBetween(home.Tile,where) is >=1 and <=5),"Nearby contract destinations");
            log(g.Terms);
            GameDataSaveLoader.SaveGame("Offer");
            g.Decline();
            g.Open(home);
            check(g.stage==GuildStage.Waiting && g.reputation==0,"Decline cooldown");
            g.deadline=0;
            g.Open(home);
            check(g.job==GuildJob.Greymaw,"Decline rotates to hunt");
            g.deadline=GuildLedger.Now;
            g.Refresh();
            check(g.stage==GuildStage.Waiting && !g.Closed(GuildJob.Greymaw),"Unaccepted offer expires without failure");
            g.deadline=0;
            g.Open(home);
            check(g.job==GuildJob.Warg && !g.CanTake(GuildJob.Sabotage),"Rotation skips locked jobs and reaches the pack hunt");
            g.reputation=10;
            g.Decline();
            g.deadline=0;
            g.Open(home);
            check(g.job==GuildJob.Sabotage && g.level>=7 && !g.CanTake(GuildJob.Lich),"Rank II includes the foundry");
        }else if(g.stage==GuildStage.Offered){
            var tile=g.tile;
            check(g.Accept() && !g.Accept() && g.quest.State==QuestState.Ongoing && g.site.Spawned && g.site.Tile==tile,"Unique live quest and destination");
            check(g.quest.GetFirstPartOfType<QuestPart_Delay>().TicksLeft==GuildLedger.Duration,"Native quest countdown");
            log(g.quest.name+" "+g.quest.description);
            GameDataSaveLoader.SaveGame("Travel");
        }else if(g.stage==GuildStage.Travel){
            var actor=home.mapPawns.FreeColonistsSpawned.First();
            var camp=GetOrGenerateMapUtility.GetOrGenerateMap(g.site.Tile,new IntVec3(100,1,100),WorldObjectDefOf.Site);
            var caravan=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{actor},Faction.OfPlayer,home.Tile,g.tile,g.tile,false);
            caravan.Tile=g.tile;
            caravan.Notify_Teleported();
            CaravanEnterMapUtility.Enter(caravan,camp,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,true);
            g.Refresh();
            check(g.party.Contains(actor) && g.leader.Spawned && g.captive.Spawned &&
                camp.mapPawns.AllPawnsSpawned.Count(p=>p.GetComp<OriginComp>()?.HostileAdventurer==true)==3,"Caravan faces three adventurers and one captive");
            GameDataSaveLoader.SaveGame("Battle");
        }else if(g.stage==GuildStage.Assault){
            var actor=g.party.Single();
            var camp=actor.Map;
            if(GenCommandLine.CommandLineArgPassed("rrlate")){
                g.deadline=GuildLedger.Now;
                g.Refresh();
                check(g.stage==GuildStage.Failed && g.reputation==0,"Expiry in combat");
                return;
            }
            if(!GenCommandLine.CommandLineArgPassed("retreat")){
                actor.Position=GenAdj.CellsAdjacent8Way(g.captive).First(c=>c.Standable(camp));
                actor.Notify_Teleported();
                g.Refresh();
                check(!g.rescued && g.captive.IsPrisoner && g.captive.mindState.WillJoinColonyIfRescued,"Adjacency does not rescue prisoner");
                int due=g.deadline;
                g.leader.Kill(null);
                g.Refresh();
                check(g.stage==GuildStage.Return && g.deadline==due,"Victory keeps original deadline");
                g.captive.mindState.JoinColonyBecauseRescuedBy(actor);
                g.Refresh();
                check(g.rescued && g.captive.Faction==Faction.OfPlayer,"Free prisoner after victory unlocks relic");
            }
            var back=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{actor},Faction.OfPlayer,camp.Tile,home.Tile,home.Tile,false);
            TravelArrival.Move(back,home.Tile);
            g.Refresh();
            if(GenCommandLine.CommandLineArgPassed("retreat")){
                check(g.stage==GuildStage.Failed && g.reputation==0 && !g.Pay(board,"RR_Cinder"),"Retreat closes without payment");
                return;
            }
            check(g.stage==GuildStage.Claim && g.reputation==0 && g.quest.Historical,"Return ends quest before payment");
            GameDataSaveLoader.SaveGame("Claim");
        }else if(g.stage==GuildStage.Claim){
            check(g.Pay(board,"RR_DawnOath") && !g.Pay(board,"RR_Ward"),"One exclusive reward");
            GameDataSaveLoader.SaveGame("Paid");
        }else check(g.stage==GuildStage.Paid && g.reputation==15 && !g.Pay(board,"RR_Cinder") &&
            home.listerThings.ThingsOfDef(ThingDef.Named("RR_DawnOath")).Count==1,"Payment survives reload exactly once");
    }
}
