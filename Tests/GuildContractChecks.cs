using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class GameProbe
{
    static void FieldSuite(Action<bool,string> check,Action<string> report){
        var home=Find.Maps.First(m=>m.IsPlayerHome);
        var g=GuildLedger.CurrentLedger;
        Find.Storyteller.difficulty.allowViolentQuests=true;
        var actor=home.mapPawns.FreeColonistsSpawned.First();
        var board=ThingMaker.MakeThing(ThingDef.Named("RR_NoticeBoard"));
        board.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(board,CellFinder.RandomClosewalkCellNear(actor.Position,home,4),home);
        g.portalMode=true;
        g.reputation=20;
        foreach(var key in GuildLedger.Groups.SelectMany(row=>row).Where(k=>GuildLedger.NewJob(k) && !GuildLedger.Retired(k)).Append(GuildJob.Rescue)){
            Find.TickManager.DebugSetTicksGame(GuildLedger.Now+8*60000);
            g.Open(home);
            check(g.fieldOrders && g.SelectOffer(home,key) && g.Accept(board),"Field order "+key);
            var stair=g.missionGate;
            var map=stair.GetOtherMap();
            void Move(Map to,IntVec3 pos){
                actor.DeSpawn();
                GenSpawn.Spawn(actor,pos,to);
                if(to==home)stair.exit.OnEntered(actor);else stair.OnEntered(actor);
                g.Refresh();
            }
            Move(map,stair.GetDestinationLocation());
            Move(home,stair.Position);
            check(g.stage==GuildStage.Assault && !g.Pay(board,g.Choices.First()) && stair.GetOtherMap()==map,"Retreat keeps "+key);
            Move(map,stair.GetDestinationLocation());
            if(g.Demolition){
                g.storeA.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
                g.Refresh();
                if(key==GuildJob.Siege){
                    check(g.stage==GuildStage.Assault && g.storesBroken==1,"Both engines required");
                    g.storeB.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
                }
            }else{
                if(key==GuildJob.Rescue){g.captive.Kill(null);g.Refresh();}
                foreach(var p in g.targets.ToList()){
                    check(g.stage==GuildStage.Assault,"Remaining defenders");
                    p.Kill(null);g.Refresh();
                }
            }
            g.Refresh();
            check(g.stage==GuildStage.Return,"Single objective "+key);
            Move(home,stair.Position);
            var reward=g.Choices.First();
            check(g.stage==GuildStage.Claim && g.Pay(board,reward) && !g.Pay(board,reward),"Single payout "+key);
            stair.Retire();
        }
        foreach(var error in Log.Messages.Where(m=>m.type==LogMessageType.Error))report(error.text);
        check(!Log.Messages.Any(m=>m.type==LogMessageType.Error),"No engine errors");
        report("Fields PASS");
        UnityEngine.Application.Quit();
    }
    // -rimdndclass -rrcontracts [-rrwarg|-rrrescue|-rrsignal|-rrarchive] [-rrcaravan]
    // Reload Halfway or Owed with the same switches plus -rimdndreload.
    static void ContractFrame(int frame,bool reload,Action<bool,string> check,Action<string> report,Action<string> shot){
        if(frame<10)return;
        if(GenCommandLine.CommandLineArgPassed("rrfields")){
            if(frame==10)FieldSuite(check,report);
            return;
        }
        if(GenCommandLine.CommandLineArgPassed("rrloot")){GuildLootChecks.Frame(frame,reload,check,report,shot);return;}
        if(GenCommandLine.CommandLineArgPassed("rrrepeats")){GuildRepeatChecks.Frame(frame,reload,check,report,shot);return;}
        var g=GuildLedger.CurrentLedger;
        var home=Find.Maps.First(m=>m.IsPlayerHome);
        bool hunt=GenCommandLine.CommandLineArgPassed("rrwarg");
        bool portal=!GenCommandLine.CommandLineArgPassed("rrcaravan");
        var key=hunt?GuildJob.Warg:GenCommandLine.CommandLineArgPassed("rrrescue")?GuildJob.Rescue:
            GenCommandLine.CommandLineArgPassed("rrsignal")?GuildJob.Signal:
            GenCommandLine.CommandLineArgPassed("rrarchive")?GuildJob.Archive:GuildJob.Sabotage;
        foreach(var candidate in GuildLedger.Groups.SelectMany(group=>group))
            if(GenCommandLine.CommandLineArgPassed("rr"+candidate.ToString().ToLowerInvariant()))key=candidate;
        bool repeat=GuildLedger.Group(key)>=0;
        bool extra=GuildLedger.NewJob(key);
        void Verify(Pawn p,bool resumed){
            if(GuildLedger.Relief(key))GuildReliefChecks.Verify(g,p,resumed,check);
            else GuildErrandChecks.Verify(g,p,resumed,check);
        }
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
                if(GenCommandLine.CommandLineArgPassed("rrlegacyterms"))g.fieldOrders=false;
                check(g.CanTake(GuildJob.Warg) && !g.SelectOffer(home,GuildJob.Sabotage),"Fresh guild reputation gate");
                int required=GuildLedger.Required(key);
                if(required>0){
                    g.reputation=required-1;
                    check(!g.SelectOffer(home,key),"Contract locked below threshold");
                }
                g.reputation=required;
                if(GuildLedger.Group(key)==2)check(g.PickCommission("RR_RuneFlameTongue"),"Pinned Flame Tongue");
                check(g.SelectOffer(home,key) && g.level>=GuildLedger.LevelFor(1,key) && !g.BladeAvailable(key),"Selectable job and floor");
            }
            Find.WindowStack.Add(new GuildBoard(board));
        }
        if(frame==20)shot(key.ToString()+g.stage);
        if(frame==26){
            Find.WindowStack.WindowOfType<GuildBoard>().Close();
            if(!reload){
                check(g.Accept(board) && g.quest.State==QuestState.Ongoing && (g.Silver>0?g.quest.description.ToString().Contains(g.Silver.ToString()):g.quest.description.ToString().Contains(g.PrizeNote(key))) &&
                    !g.quest.description.ToString().Contains("{0}"),"Ongoing native quest and formatted pay");
                report(g.quest.description);
                if(repeat)check(g.Silver>0 && g.quest.description.ToString().Contains(g.PrizeNote(key)),
                    "Repeatable quest lists silver and the promised goods");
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
                    if(!hunt && key!=GuildJob.Bounty)stair=camp.listerThings.AllThings.OfType<GuildStair>().Single();
                }
                if(stair!=null){
                    var map=stair.GetOtherMap();
                    actor.DeSpawn();
                    GenSpawn.Spawn(actor,stair.GetDestinationLocation(),map);
                    stair.OnEntered(actor);
                }
                g.Refresh();
                check(g.party.Single()==actor && g.stage==GuildStage.Assault,"Expedition entered combat");
                if(!portal && g.Field(key) && stair!=null){
                    var inside=actor.Map;
                    var surface=stair.Map;
                    actor.DeSpawn();
                    GenSpawn.Spawn(actor,stair.Position,surface);
                    stair.exit.OnEntered(actor);
                    var group=CaravanExitMapUtility.ExitMapAndCreateCaravan(new[]{actor},Faction.OfPlayer,g.tile,g.tile,home.Tile,false);
                    g.Refresh();
                    check(g.stage==GuildStage.Assault && !g.site.ShouldRemoveMapNow(out var remove) && !remove,"Empty caravan site retained");
                    group.Tile=g.tile;
                    group.Notify_Teleported();
                    CaravanEnterMapUtility.Enter(group,surface,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,true);
                    actor.DeSpawn();
                    GenSpawn.Spawn(actor,stair.GetDestinationLocation(),stair.GetOtherMap());
                    stair.OnEntered(actor);
                    g.Refresh();
                    check(actor.Map==inside && g.stage==GuildStage.Assault,"Caravan returns to original battle");
                }
                if(g.Field(key)){
                    if(key==GuildJob.Siege)g.storeA.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
                    else if(g.targets.Count>1)g.targets[0].Kill(null);
                    g.Refresh();
                    check(g.errand==null && g.relief==null,"No second objective");
                }else if(extra)Verify(actor,false);
                else if(key==GuildJob.Signal)GuildSignalChecks.Verify(g,actor,false,check);
                else if(key==GuildJob.Archive)GuildArchiveChecks.Verify(g,actor,false,check);
                else if(key==GuildJob.Rescue){
                    GuildCryptChecks.Routes(actor.Map,check);
                    check(g.captive.IsPrisoner && g.captive.Position==actor.Map.Center+new IntVec3(17,0,17) &&
                        g.captive.mindState.WillJoinColonyIfRescued,"Captive in the northeast chamber");
                    actor.Position=GenAdj.CellsAdjacent8Way(g.captive).First(c=>c.Standable(actor.Map));
                    actor.Notify_Teleported();
                    g.Refresh();
                    check(!g.rescued && g.stage==GuildStage.Assault,"Reaching the prisoner alone gives no credit");
                }else if(key==GuildJob.Bounty)check(g.leader?.Spawned==true && g.captive==null,"Patrol leader present");
                else GuildEncounterChecks.Verify(g,actor.Map,check);
                if(key==GuildJob.Sabotage){
                    (portal?g.storeA:g.storeB).TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
                    g.Refresh();
                    check(g.stage==GuildStage.Assault && g.storesBroken==(portal?1:2),"First depot alone cannot win");
                }
                check(g.stage==GuildStage.Assault,"Still waiting for completion");
                GameDataSaveLoader.SaveGame("Halfway");
                Find.WindowStack.Add(new GuildBoard(board));
            }else if(g.stage==GuildStage.Assault){
                var actor=g.party.Single();
                var stair=g.missionGate??g.site.Map.listerThings.AllThings.OfType<GuildStair>().SingleOrDefault();
                g.Refresh();
                check(g.stage==GuildStage.Assault && !g.Pay(board,g.Choices.First()),"No early claim on reload");
                if(g.Field(key)){
                    if(key==GuildJob.Siege)check(g.storeA==null && g.storesBroken==1,"First engine stays destroyed");
                    if(g.Demolition)(g.storeA??g.storeB).TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
                    else foreach(var p in g.targets.ToList())p.Kill(null);
                }else if(extra)Verify(actor,true);
                else if(key==GuildJob.Bounty)g.leader.Kill(null);
                else if(key==GuildJob.Signal)GuildSignalChecks.Verify(g,actor,true,check);
                else if(key==GuildJob.Archive)GuildArchiveChecks.Verify(g,actor,true,check);
                else if(key==GuildJob.Rescue){
                    check(g.captive.IsPrisoner && !g.party.Contains(g.captive),"Captive persists outside the XP party");
                    if(GenCommandLine.CommandLineArgPassed("rrlostrescue")){
                        g.captive.Kill(null);
                        g.Refresh();
                        check(g.stage==GuildStage.Failed && !g.Pay(board,g.Choices.First()),"A dead captive fails the rescue");
                    }else{
                        var scout=g.captive;
                        if(scout.Position.Fogged(actor.Map))FloodFillerFog.FloodUnfog(scout.Position,actor.Map);
                        CameraJumper.TryJumpAndSelect(actor);
                        actor.drafter.Drafted=false;
                        var options=FloatMenuMakerMap.GetOptions(new(){actor},scout.DrawPos,out _);
                        var order=options.FirstOrDefault(o=>!o.Disabled && o.Label.Contains("FreePrisoner".Translate().ToString()));
                        check(order!=null,"Native rescue command among "+string.Join(", ",options.Select(o=>o.Label)));
                        order.action();
                        for(int i=0;i<600 && scout.Faction!=Faction.OfPlayer && g.stage==GuildStage.Assault;i++)
                            Find.TickManager.DoSingleTick();
                        g.Refresh();
                        check(g.rescued && scout.Faction==Faction.OfPlayer,"Freed captive joins without a leader kill");
                    }
                }else if(hunt){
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
                if(extra)g.Refresh();
                if(g.stage==GuildStage.Failed){
                    check(extra && GenCommandLine.CommandLineArgPassed("rrloss") || GenCommandLine.CommandLineArgPassed("rrlostsignal") || GenCommandLine.CommandLineArgPassed("rrlostarchive") ||
                        GenCommandLine.CommandLineArgPassed("rrlostrescue"),"Expected objective failure");
                    UnityEngine.Application.Quit();
                    return;
                }
                g.Refresh();
                check(g.stage==GuildStage.Return && !g.Bonus,"Only the objective was necessary");
                var hero=actor.GetComp<OriginComp>();
                int xp=hero.Build.XP;
                void Climb(Pawn p){
                    p.DeSpawn();
                    GenSpawn.Spawn(p,stair.Position,stair.Map);
                    stair.exit.OnEntered(p);
                }
                if(stair!=null)Climb(actor);
                if(key==GuildJob.Rescue && !g.fieldOrders){
                    g.Refresh();
                    check(g.stage==GuildStage.Return && hero.Build.XP==xp,"Survivor alone cannot claim a rescue");
                    Climb(g.captive);
                }
                if(!portal){
                    var travelers=key==GuildJob.Rescue && !g.fieldOrders?new[]{actor,g.captive}:new[]{actor};
                    var back=CaravanExitMapUtility.ExitMapAndCreateCaravan(travelers,Faction.OfPlayer,actor.Map.Tile,home.Tile,home.Tile,false);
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
                int total=Money()+g.Silver,rep=g.reputation+(repeat?5:10);
                var reward=g.Choices.First();
                g.Refresh();
                int Count()=>home.listerThings.ThingsOfDef(ThingDef.Named(reward)).Sum(t=>t.stackCount);
                int before=Count();
                if(GuildLedger.Group(key)==2)check(reward=="RR_RuneFlameTongue" && !g.Pay(board,"RR_Holding"),"Promised commission is immutable");
                check(g.Choices.Distinct().Count()==(repeat || key==GuildJob.Warg && g.MaterialCount(key)>0?1:3) &&
                    g.Pay(board,reward) && !g.Pay(board,reward) && g.Closed(key)!=repeat && g.reputation==rep &&
                    Money()==total && hero.Build.XP==xp && Count()==before+(reward==GuildLedger.Part?g.MaterialCount(key):1),
                    "Reloaded claim pays once without duplicating XP");
                if(repeat)check(g.Wait(GuildLedger.Group(key))==GuildLedger.WaitDays[GuildLedger.Group(key)]*60000,"Payment starts group wait");
                check(g.storeA==null && g.storeB==null && g.storesBroken==0,"Cleared objective state");
            }
        }
        if(frame==39 && g.stage!=GuildStage.Paid)shot(key.ToString()+g.stage);
        if(frame==47){report("Contract complete");UnityEngine.Application.Quit();}
    }
}
