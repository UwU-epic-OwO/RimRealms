using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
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
    void GuildChecks(Action<bool,string> check,Action<string> log){
        var g=GuildLedger.CurrentLedger;
        var home=Find.Maps.First(m=>m.IsPlayerHome);
        var boardDef=ThingDef.Named("RR_NoticeBoard");
        var board=home.listerThings.ThingsOfDef(boardDef).FirstOrDefault();
        log($"Guild {g.stage} at {g.tile} • {g.reputation}");
        if(GenCommandLine.CommandLineArgPassed("board") || GenCommandLine.CommandLineArgPassed("rrchinese")){
            bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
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
                g.vessel.Destroy();
                g.leader.Kill(null);
                g.Refresh();
                check(g.stage==GuildStage.Return,"Vessel destroyed and lich dead");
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
                check(actor.GetStatValue(StatDef.Named("CarryWeight"))>=weight+34.99f &&
                    actor.GetStatValue(StatDef.Named("CarryBulk"))>=bulk+24.99f,"CE wearer mass and bulk");
                var bag=ThingDef.Named("RR_Holding").equippedStatOffsets;
                check(bag.Any(m=>m.stat.defName=="CarryWeight" && m.value==35) &&
                    bag.Any(m=>m.stat.defName=="CarryBulk" && m.value==25),"CE mass and bulk offsets");
            }
            if(actor.equipment.Primary!=null)actor.equipment.DestroyEquipment(actor.equipment.Primary);
            if(GenCommandLine.CommandLineArgPassed("rrmedieval")){
                var def=DefDatabase<ThingDef>.AllDefsListForReading.First(d=>GuildEnchantment.Eligible(d) &&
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
            RimDndMod.Settings.raiderFrequency=0;
            check(g.Denounce() && guild.HostileTo(Faction.OfPlayer),"Guild hostility");
            check(GuildCompany.Dispatch(home,guild,true),"Retaliation party");
            var attackers=home.mapPawns.SpawnedPawnsInFaction(guild).ToList();
            check(attackers.Count==3 && attackers.All(p=>p.GetComp<OriginComp>().HostileAdventurer &&
                p.equipment.Primary.def.HasModExtension<GuildReward>() && p.apparel.WornApparel.Any(a=>a.def.defName=="RR_Ward")),"Fully classed and armed despite disabled raiders");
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
            board=ThingMaker.MakeThing(boardDef);
            board.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(board,CellFinder.RandomClosewalkCellNear(home.mapPawns.FreeColonistsSpawned.First().Position,home,6),home);
            check(GuildAccess.Usable(board) && !ThingDef.Named("CommsConsole").comps.Any(c=>c.compClass==typeof(GuildAccess)),"Notice board only");
            Find.Storyteller.difficulty.allowViolentQuests=true;
            RimDndMod.Settings.raiderFrequency=2;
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
