using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    // -rimdndclass -rrcontracts [-rrwarg] [-rrcaravan]
    // Reload Halfway or Owed with the same switches plus -rimdndreload.
    static void ContractFrame(int frame,bool reload,Action<bool,string> check,Action<string> report,Action<string> shot){
        if(frame<10)return;
        var g=GuildLedger.CurrentLedger;
        var home=Find.Maps.First(m=>m.IsPlayerHome);
        bool hunt=GenCommandLine.CommandLineArgPassed("rrwarg");
        bool portal=!GenCommandLine.CommandLineArgPassed("rrcaravan");
        var key=hunt?GuildJob.Warg:GuildJob.Sabotage;
        var board=g.Board();
        if(frame==10){
            Find.TickManager.Pause();
            report($"{key} portal={portal} language={LanguageDatabase.activeLanguage.folderName} stage={g.stage}");
            if(reload){
                check(g.job==key && g.portalMode==portal && g.stage is GuildStage.Assault or GuildStage.Claim,
                    "Saved contract and travel method restored");
            }else{
                Find.Storyteller.difficulty.allowViolentQuests=true;
                board=ThingMaker.MakeThing(ThingDef.Named("RR_NoticeBoard"));
                board.SetFaction(Faction.OfPlayer);
                var cell=CellFinder.RandomClosewalkCellNear(home.mapPawns.FreeColonistsSpawned.First().Position,home,6);
                GenSpawn.Spawn(board,cell,home);
                g.portalMode=portal;
                g.Open(home);
                check(g.CanTake(GuildJob.Warg) && !g.SelectOffer(home,GuildJob.Sabotage),"Fresh guild reputation gate");
                if(!hunt)g.reputation=10;
                check(g.SelectOffer(home,key) && g.level>=(hunt?3:7) && !g.BladeAvailable(key),"Selectable job and floor");
            }
            Find.WindowStack.Add(new GuildBoard(board));
        }
        if(frame==20)shot(key.ToString()+g.stage);
        if(frame==26){
            Find.WindowStack.WindowOfType<GuildBoard>().Close();
            if(!reload){
                check(g.Accept(board) && g.quest.State==QuestState.Ongoing && g.quest.description.ToString().Contains(g.Silver.ToString()) &&
                    !g.quest.description.ToString().Contains("{0}"),"Ongoing native quest and formatted pay");
                report(g.quest.description);
                var actor=home.mapPawns.FreeColonistsSpawned.First();
                var hero=actor.GetComp<OriginComp>();
                if(!hero.Active)hero.Build.Take(PathClass.Wizard,hero.Build.NeedsTraining(PathClass.Wizard)?
                    hero.Build.AvailableTrainings(PathClass.Wizard).First():"","","");
                check(hero.Active,"Adventurer for XP checks");
                GuildStair stair=g.missionGate;
                if(!portal){
                    var camp=GetOrGenerateMapUtility.GetOrGenerateMap(g.tile,new IntVec3(100,1,100),WorldObjectDefOf.Site);
                    var caravan=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{actor},Faction.OfPlayer,home.Tile,g.tile,g.tile,false);
                    caravan.Tile=g.tile;
                    caravan.Notify_Teleported();
                    CaravanEnterMapUtility.Enter(caravan,camp,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,true);
                    if(!hunt)stair=camp.listerThings.AllThings.OfType<GuildStair>().Single();
                }
                if(stair!=null){
                    var map=stair.GetOtherMap();
                    actor.DeSpawn();
                    GenSpawn.Spawn(actor,stair.GetDestinationLocation(),map);
                    stair.OnEntered(actor);
                }
                g.Refresh();
                check(g.party.Single()==actor && g.stage==GuildStage.Assault,"Expedition entered combat");
                GuildEncounterChecks.Verify(g,actor.Map,check);
                if(!hunt){
                    (portal?g.storeA:g.storeB).TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
                    g.Refresh();
                    check(g.stage==GuildStage.Assault && g.storesBroken==(portal?1:2),"First depot alone cannot win");
                }
                GameDataSaveLoader.SaveGame("Halfway");
                Find.WindowStack.Add(new GuildBoard(board));
            }else if(g.stage==GuildStage.Assault){
                var actor=g.party.Single();
                var stair=g.missionGate??g.site.Map.listerThings.AllThings.OfType<GuildStair>().SingleOrDefault();
                g.Refresh();
                check(g.stage==GuildStage.Assault && !g.Pay(board,g.Choices.First()),"No early claim on reload");
                if(hunt){
                    check(g.leader?.Map==actor.Map && g.leader.MentalStateDef==MentalStateDefOf.ManhunterPermanent,
                        "Same hostile pack leader after reload");
                    g.leader.Kill(null);
                }else{
                    check(g.storesBroken==(portal?1:2) && (portal?g.storeA:g.storeB)==null &&
                        (portal?g.storeB:g.storeA)?.Map==actor.Map,"Only the unbroken target remains");
                    var remaining=g.storeA??g.storeB;
                    if(GenCommandLine.CommandLineArgPassed("rrlostdepot")){
                        remaining.Destroy(DestroyMode.Vanish);
                        g.Refresh();
                        check(g.stage==GuildStage.Failed && !g.Pay(board,g.Choices.First()),"Missing depot cannot confer victory");
                        UnityEngine.Application.Quit();
                        return;
                    }
                    remaining.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
                }
                g.Refresh();
                check(g.stage==GuildStage.Return && !g.Bonus,"Only the objective was necessary");
                var hero=actor.GetComp<OriginComp>();
                int xp=hero.Build.XP;
                if(stair!=null){
                    actor.DeSpawn();
                    GenSpawn.Spawn(actor,stair.Position,stair.Map);
                    stair.exit.OnEntered(actor);
                }
                if(!portal){
                    var back=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{actor},Faction.OfPlayer,actor.Map.Tile,home.Tile,home.Tile,false);
                    TravelArrival.Move(back,home.Tile);
                }
                g.Refresh();
                g.Refresh();
                check(g.stage==GuildStage.Claim && hero.Build.XP==xp+g.XP,"Returning home pays XP once");
                GameDataSaveLoader.SaveGame("Owed");
                Find.WindowStack.Add(new GuildBoard(board));
            }else{
                var hero=g.party.Single().GetComp<OriginComp>();
                int xp=hero.Build.XP;
                int Money()=>home.listerThings.ThingsOfDef(ThingDefOf.Silver).Sum(t=>t.stackCount);
                int total=Money()+g.Silver,rep=g.reputation+10;
                var reward=g.Choices.First();
                g.Refresh();
                check(g.Choices.Distinct().Count()==3 && g.Pay(board,reward) && !g.Pay(board,reward) &&
                    g.Closed(key) && g.reputation==rep && Money()==total && hero.Build.XP==xp &&
                    home.listerThings.ThingsOfDef(ThingDef.Named(reward)).Count==1,"Reloaded claim pays once without duplicating XP");
                check(g.storeA==null && g.storeB==null && g.storesBroken==0,"Cleared objective state");
            }
        }
        if(frame==39 && g.stage!=GuildStage.Paid)shot(key.ToString()+g.stage);
        if(frame==47){report("Contract complete");UnityEngine.Application.Quit();}
    }
}
