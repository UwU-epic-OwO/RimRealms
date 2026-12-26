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
            foreach(var key in new[]{GuildJob.Greymaw,GuildJob.Ash,GuildJob.Bounty}){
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
                check(g.leader.Spawned && g.leader.HostileTo(traveler) && (g.Hunt?g.leader.RaceProps.Animal:
                    g.leader.GetComp<OriginComp>().HostileAdventurer),"Hostile leader "+key);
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
            check(g.reputation==45,"Timed hunt, fortress and patrol pay correct reputation");
            return;
        }
        if(g.stage==GuildStage.Waiting){
            board=ThingMaker.MakeThing(boardDef);
            board.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(board,CellFinder.RandomClosewalkCellNear(home.mapPawns.FreeColonistsSpawned.First().Position,home,6),home);
            check(GuildAccess.Usable(board) && ThingDef.Named("CommsConsole").comps.Any(c=>c.compClass==typeof(GuildAccess)),"Shared guild access");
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
            check(g.stage==GuildStage.Offered,"Offer generated");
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
            if(!GenCommandLine.CommandLineArgPassed("retreat")){
                actor.Position=GenAdj.CellsAdjacent8Way(g.captive).First(c=>c.Standable(camp));
                actor.Notify_Teleported();
                g.Refresh();
                check(g.rescued && g.captive.Faction==Faction.OfPlayer,"Rescue unlocks relic");
                g.leader.Kill(null);
                g.Refresh();
                check(g.stage==GuildStage.Return,"Victory held until return");
            }
            var back=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{actor},Faction.OfPlayer,camp.Tile,home.Tile,home.Tile,false);
            TravelArrival.Move(back,home.Tile);
            g.Refresh();
            if(GenCommandLine.CommandLineArgPassed("retreat")){
                check(g.stage==GuildStage.Failed && g.reputation==0 && !g.Pay(board,"RR_Cinder"),"Retreat closes without payment");
                return;
            }
            check(g.stage==GuildStage.Claim && g.reputation==0,"Survivor returned");
            GameDataSaveLoader.SaveGame("Claim");
        }else if(g.stage==GuildStage.Claim){
            check(g.Pay(board,"RR_DawnOath") && !g.Pay(board,"RR_Ward"),"One exclusive reward");
            GameDataSaveLoader.SaveGame("Paid");
        }else check(g.stage==GuildStage.Paid && g.reputation==15 && !g.Pay(board,"RR_Cinder") &&
            home.listerThings.ThingsOfDef(ThingDef.Named("RR_DawnOath")).Count==1,"Payment survives reload exactly once");
    }
}
