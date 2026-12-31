using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

// -rrfrontier -rrexpedition, then reload Expedition or Owed with -rimdndreload.
public sealed partial class FrontierChecks
{
    // An isolated combat slice. Measure actual combat separately from scripted objective checks.
    void Battle(GuildLedger g,Map map,Pawn scout){
        var r=g.frontier;
        bool negotiate=GenCommandLine.CommandLineArgPassed("rrnegotiate");
        bool finish=negotiate || GenCommandLine.CommandLineArgPassed("rrfinish");
        bool village=finish || GenCommandLine.CommandLineArgPassed("rrvillage");
        bool loss=GenCommandLine.CommandLineArgPassed("rrportalloss");
        bool transfer=finish || loss || GenCommandLine.CommandLineArgPassed("rrtransfer");
        bool magic=GenCommandLine.CommandLineArgPassed("rrmagic");
        int seed=GenCommandLine.CommandLineArgPassed("rrsecond")?217:215;
        Rand.PushState(seed);
        try{
            var team=new System.Collections.Generic.List<Pawn>();
            foreach(var role in new[]{PathClass.Fighter,PathClass.Cleric,PathClass.Wizard,PathClass.Wizard}){
                var ally=GuildCompany.Spawn(map,village?r.At(map,team.Count%2==0?-1:1,-9-team.Count/2):r.At(map,team.Count-2,10),GuildCompany.Register(),role,r.level,false);
                ally.SetFaction(Faction.OfPlayer);
                ally.drafter.Drafted=true;
                team.Add(ally);
            }
            scout.drafter.Drafted=true;
            g.Refresh();
            bool Order(FrontierPost post,Pawn pawn){
                if(!pawn.Spawned || pawn.Downed || !r.Can(post,pawn))return false;
                var option=post.GetFloatMenuOptions(pawn).LastOrDefault(o=>!o.Disabled);
                if(option==null)return false;
                option.action();
                return pawn.CurJobDef?.defName=="RR_FrontierUse";
            }
            var bell=r.posts.FirstOrDefault(t=>t.def.defName=="RR_FrontierVillage");
            if(village && !GenCommandLine.CommandLineArgPassed("rrplay"))Check(Order(bell,team[0]),"Village interaction available");
            int Charges(Pawn p)=>Enumerable.Range(1,9).Sum(p.GetComp<OriginComp>().SlotsLeft);
            int Slots()=>team.Sum(Charges);
            foreach(var p in team)p.GetComp<OriginComp>().PrepareFrontierTrial(magic);
            LogLine("Wizard preparation "+team[2].GetComp<OriginComp>().TrialBook);
            if(GenCommandLine.CommandLineArgPassed("rrplay")){
                foreach(var p in team)PackSupplies(p);
                CameraJumper.TryJumpAndSelect(team[0]);
                GameDataSaveLoader.SaveGame("03-Council");
                return;
            }
            int before=Slots();
            if(magic){
                team[2].GetComp<OriginComp>().OpenFrontierTrial("flight",team[1],r.At(map,0,13),Check);
                team[3].GetComp<OriginComp>().OpenFrontierTrial("web",team[1],r.At(map,0,13),Check);
            }
            int Enemies()=>r.guards.Count(p=>p.Spawned && !p.Dead && !p.Downed);
            bool withdraw=GenCommandLine.CommandLineArgPassed("rrwithdraw");
            int elapsed=0,orders=0;
            var standard=r.posts.FirstOrDefault(t=>t.def.defName=="RR_FrontierStandard");
            var truce=r.posts.FirstOrDefault(t=>t.def.defName=="RR_FrontierTruce");
            if(negotiate)Check(truce!=null,"Truce available on this map");
            var chief=r.guards.First();
            bool requested=false;
            var party=team.Append(scout).ToList();
            var gate=g.missionGate.exit;
            var home=g.missionGate.Map;
            var exit=g.missionGate.exit.Position;
            var arrived=new System.Collections.Generic.HashSet<Pawn>();
            var timer=System.Diagnostics.Stopwatch.StartNew();
            int duration=finish?(GenCommandLine.CommandLineArgPassed("rrlong")?18000:9000):transfer||village?4200:1800;
            for(;elapsed<duration;elapsed++){
                if(g.stage==GuildStage.Failed)break;
                if(transfer){
                    if(!party.Any(p=>p.MapHeld==map && !p.Dead) && !gate.LoadInProgress)break;
                }else if(!team.Any(p=>!p.Dead && !p.Downed) || Enemies()==0)break;
                if(finish && g.stage==GuildStage.Assault && elapsed%60==0 &&
                    !party.Any(p=>p.CurJobDef?.defName=="RR_FrontierUse")){
                    if(!r.Finished(bell))team.Any(p=>Order(bell,p));
                    else if(negotiate && Order(truce,scout))LogLine($"Parley ordered at {elapsed}");
                    else if((elapsed>=3600 || negotiate && r.Finished(truce)) && elapsed%300==0 &&
                        team.Any(p=>Order(standard,p)))LogLine($"Flag ordered at {elapsed}");
                }
                if(transfer && !requested && (finish?g.stage==GuildStage.Return:elapsed==120)){
                    requested=true;
                    var leaving=party.Where(p=>p.MapHeld==map && !p.Dead).ToList();
                    if(GenCommandLine.CommandLineArgPassed("rrstretcher")){
                        team[1].health.AddHediff(HediffDefOf.Anesthetic);
                        Check(team[1].Downed,"Carry a downed party member");
                    }
                    LogLine($"Portal party includes {leaving.Count(p=>p.Downed)} downed");
                    GameProbe.AcceptGate(gate,leaving,Check);
                    Check(leaving.Count>0 && leaving.All(p=>!p.Drafted),"Transfer releases draft");
                    orders=leaving.Count;
                    if(loss)team[1].Kill(null);
                }
                if(elapsed%600==0)LogLine($"At {elapsed} {r.HoldStatus} defenders={Enemies()} party="+string.Join(" ",party.Select(p=>p.Dead?"dead":p.Downed?"down":p.Map==home?"home":p.Position+"/"+p.CurJobDef?.defName)));
                if(withdraw && elapsed==120){
                    var cells=GenRadial.RadialCellsAround(exit,4,false).Where(cell=>cell.InBounds(map) &&
                        cell.Standable(map) && cell.GetFirstPawn(map)==null).ToList();
                    foreach(var p in team.Where(p=>p.Spawned && !p.Dead && !p.Downed)){
                        int index=cells.FindIndex(cell=>p.CanReach(cell,PathEndMode.OnCell,Danger.Deadly));
                        if(index<0)continue;
                        var job=JobMaker.MakeJob(JobDefOf.Goto,cells[index]);
                        if(!p.jobs.TryTakeOrderedJob(job,requestQueueing:false))continue;
                        cells.RemoveAt(index);
                        orders++;
                    }
                }
                Find.TickManager.DoSingleTick();
                if(withdraw && elapsed>=120)foreach(var p in team)
                    if(p.Map==map && !p.Downed && p.Position.InHorDistOf(exit,5))arrived.Add(p);
            }
            timer.Stop();
            if(negotiate)LogLine($"Truce completed={r.Finished(truce)}");
            if(transfer){
                LogLine($"Transfer orders={orders} home={party.Count(p=>p.MapHeld==home)} loading={gate.LoadInProgress} stage={g.stage}");
                bool returned=party.All(p=>p.Map==home || p.Dead);
                if(village && !finish)Check(returned && party.Count(p=>p.Dead)==(loss?1:0),"All expected survivors withdrew from the bell");
                if(returned)Check(!gate.LoadInProgress && g.stage==(finish?GuildStage.Claim:GuildStage.Assault),"Return stage and loading cleared");
            }
            LogLine($"Chief standing={!chief.Dead && !chief.Downed} status={r.HoldStatus}");
            int near=team.Count(p=>p.Map==map && !p.Downed && p.Position.InHorDistOf(exit,5));
            LogLine($"Directed={withdraw} orders={orders} everNear={arrived.Count} endNear={near} msPerTick={timer.Elapsed.TotalMilliseconds/Math.Max(1,elapsed):F2}");
            if(withdraw)Check(orders>0,"Player movement accepted during delegation");
            int loot=(int)map.listerThings.AllThings.Where(t=>t.def.category==ThingCategory.Item).Sum(t=>t.MarketValue*t.stackCount);
            LogLine($"Battle seed={seed} magic={magic} ticks={elapsed} defenders={Enemies()} fallen={team.Count(p=>p.Dead)} down={team.Count(p=>p.Downed && !p.Dead)} spent={before-Slots()} looseLoot={loot}");
        }finally{Rand.PopState();}
    }
    void Expedition(int tick){
        var home=Find.Maps.First(m=>m.IsPlayerHome);
        var g=GuildLedger.CurrentLedger;
        var board=g.Board();
        bool reload=GenCommandLine.CommandLineArgPassed("rimdndreload");
        bool quiet=GenCommandLine.CommandLineArgPassed("rrquiet");
        var key=FrontierRun.Jobs.FirstOrDefault(k=>GenCommandLine.CommandLineArgPassed("rr"+k.ToString().ToLowerInvariant()));
        if(!FrontierRun.Is(key))key=GuildJob.Warrens;
        if(tick==4){
            LogLine($"{key} language={LanguageDatabase.activeLanguage.folderName} stage={g.stage}");
            if(!reload){
                Find.Storyteller.difficulty.allowViolentQuests=!quiet;
                if(GenCommandLine.CommandLineArgPassed("rrenablelineages")){
                    var settings=Current.Game.GetComponent<SetupControls>();
                    settings.nativeLineages=settings.bestiaryEncounters=true;
                }
                board=ThingMaker.MakeThing(ThingDef.Named("RR_NoticeBoard"));
                board.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(board,CellFinder.RandomClosewalkCellNear(home.mapPawns.FreeColonistsSpawned.First().Position,home,5),home);
                g.portalMode=false;
                g.Open(home);
                Check(!quiet || FrontierRun.Jobs.Count(FrontierRun.Offered)==2,"Peaceful contracts");
                Check(g.SelectOffer(home,key),"Board offer");
            }else Check(g.frontier!=null && g.job==key,"Contract restored");
            Find.WindowStack.Add(new GuildBoard(board));
        }
        if(tick==10)UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"board.png"));
        if(tick!=15)return;
        Find.WindowStack.WindowOfType<GuildBoard>().Close();
        bool allied=GenCommandLine.CommandLineArgPassed("rrally");
        bool friendly=allied || GenCommandLine.CommandLineArgPassed("rrneutral");
        int goodwill=allied?90:0;
        if(friendly){
            foreach(var faction in Find.FactionManager.AllFactionsListForReading.Where(f=>f.def.defName=="RR_IronTusk"))
                faction.TryAffectGoodwillWith(Faction.OfPlayer,goodwill-faction.PlayerGoodwill,false,false);
        }
        if(!reload)Check(g.Accept(board) && g.missionGate!=null && g.quest.description.ToString().Contains(g.Silver.ToString()),"Gate and reward");
        var r=g.frontier;
        if(friendly)Check(r.partner?.PlayerGoodwill==goodwill && !r.partner.HostileTo(Faction.OfPlayer) &&
            r.partner.RelationKindWith(Faction.OfPlayer)==(allied?FactionRelationKind.Ally:FactionRelationKind.Neutral),
            "Accepted without changing relations "+goodwill);
        if(!reload && !r.peaceful){
            string sides=r.HostilePartner is {} enemy?"RR_FrontierEnemy".Translate(enemy.Name).ToString():"RR_FrontierLocal".Translate().ToString();
            Check(g.quest.description.ToString().Contains(sides) && g.Terms.Contains(sides),"Guard affiliation "+sides);
        }
        var stair=g.missionGate;
        string State()=>$"{r.seed} {r.lineage} {r.beast} {r.count} {g.Silver} {g.XP} {r.level} {r.completed} {r.partner?.loadID}";
        var path=Path.Combine(Dir,"expedition.txt");
        if(reload)Check(File.ReadAllText(path)==State(),"Frozen manifest "+State());
        if(g.stage==GuildStage.Claim){
            int Money()=>home.listerThings.ThingsOfDef(ThingDefOf.Silver).Sum(t=>t.stackCount);
            int total=Money()+g.Silver;
            var cells=GenRadial.RadialCellsAround(board.Position,8,false).Where(c=>c.InBounds(home) && c.Standable(home) &&
                c.GetThingList(home).Count==0).ToArray();
            var blocks=cells.Select(c=>GenSpawn.Spawn(ThingDefOf.WoodLog,c,home)).ToArray();
            Check(!g.Pay(board,"Silver") && g.stage==GuildStage.Claim && Money()+g.Silver==total,"Blocked payout retained");
            foreach(var t in blocks)t.Destroy();
            Check(g.Pay(board,"Silver") && !g.Pay(board,"Silver") && Money()==total && !g.Closed(key),"Paid exactly once");
            return;
        }
        var map=stair.GetOtherMap();
        var actor=reload?g.party.Single():home.mapPawns.FreeColonistsSpawned.First();
        void Move(Pawn p,Map to,IntVec3 cell){
            p.DeSpawn();
            GenSpawn.Spawn(p,cell,to);
            if(to==home)stair.exit.OnEntered(p);else stair.OnEntered(p);
        }
        void Walk(IntVec3 cell){
            actor.Position=cell;
            actor.Notify_Teleported();
            if(cell.Fogged(map))FloodFillerFog.FloodUnfog(cell,map);
            CameraJumper.TryJumpAndSelect(actor);
        }
        void Use(string id){
            var t=r.posts.Single(q=>q.def.defName=="RR_Frontier"+id);
            Walk(t.Position);
            var order=t.GetFloatMenuOptions(actor).LastOrDefault(o=>!o.Disabled);
            Check(order!=null,"Right click "+id);
            order.action();
            for(int n=0;n<1500 && !r.Finished(t) && g.stage==GuildStage.Assault;n++)Find.TickManager.DoSingleTick();
            Check(r.Finished(t) && !r.Can(t,actor),"Single completion "+id);
        }
        if(!reload){
            var hero=actor.GetComp<OriginComp>();
            if(!hero.Active)hero.Build.Take(PathClass.Wizard,hero.Build.NeedsTraining(PathClass.Wizard)?
                hero.Build.AvailableTrainings(PathClass.Wizard).First():"","","");
            Move(actor,map,stair.GetDestinationLocation());
            g.Refresh();
            Check(g.stage==GuildStage.Assault && r.guards.Count==r.count,"Generated defenders "+State());
            if(friendly)Check(g.site==null && map.Parent.Faction!=r.partner &&
                r.guards.All(p=>p.Faction==Faction.OfAncientsHostile) && r.partner.PlayerGoodwill==goodwill,
                "Independent pocket map and local defenders");
            for(int i=0;i<30;i++){
                int seed=r.seed;r.seed=i;
                Check(FrontierLayout.Safe(map,r,FrontierLayout.Plan(map,r,false)) && FrontierLayout.Safe(map,r,FrontierLayout.Plan(map,r,true)),"Layout "+i);
                r.seed=seed;
            }
            var broken=FrontierLayout.Plan(map,r,false);
            broken.Remove(r.At(map,0,-17));
            Check(!FrontierLayout.Safe(map,r,broken),"Reject disconnected entrance");
            Check(r.posts.All(p=>actor.CanReach(p,PathEndMode.Touch,Danger.Deadly)),"Station paths");
            if(GenCommandLine.CommandLineArgPassed("rralarm")){
                int before=r.guards.Count;
                Check(r.gate?.Spawned==true,"Prison gate present");
                r.gate.TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
                g.Refresh();
                Check(r.alerted && !r.reinforced && r.alarmAt==GuildLedger.Now+600,"Warn before reinforcements");
                r.alarmAt=GuildLedger.Now;
                g.Refresh();g.Refresh();
                Check(r.reinforced && r.guards.Count==before+1,"One wave after breach");
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrplay") && !GenCommandLine.CommandLineArgPassed("rrbattle")){
                actor.drafter.Drafted=true;
                PackSupplies(actor);
                CameraJumper.TryJumpAndSelect(actor);
                GameDataSaveLoader.SaveGame("04-Warrens");
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrbattle")){
                Battle(g,map,actor);
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrloss")){
                Check(r.limit>0,"Timed variant");
                r.limit=GuildLedger.Now;
                g.Refresh();
                Check(g.stage==GuildStage.Failed && !g.Pay(board,"Silver"),"Expired without payout");
                return;
            }
            if(GenCommandLine.CommandLineArgPassed("rrcomplete")){
                LogLine("Guard loot "+r.guards.Where(p=>p.apparel!=null).Sum(p=>Wealth(p)));
                if(key==GuildJob.WarCouncil)Check(new[]{PathClass.Fighter,PathClass.Wizard,PathClass.Cleric}.All(c=>
                    r.guards.Any(p=>p.GetComp<OriginComp>()?.Build.Rank(c)>=17)),"Council roles");
                if(r.Mine){
                    if(!quiet){
                        Use("Switch");
                        Check(!map.listerThings.ThingsOfDef(ThingDef.Named("TrapSpike")).Any(),"Disarmed");
                    }
                    if(key==GuildJob.MineCollapse){
                        r.limit=GuildLedger.Now+3500;
                        g.Refresh();
                        r.limit=GuildLedger.Now+3000;
                        g.Refresh();
                        Check(!r.At(map,0,6).Standable(map) && r.posts.All(p=>actor.CanReach(p,PathEndMode.Touch,Danger.Deadly)),"Two escape routes");
                    }
                    foreach(var guard in r.guards)guard.Kill(null);
                    Use("Survey");Use("Refuge");
                }else if(r.Hold){
                    Use("Village");
                    foreach(var guard in r.guards.Skip(1))guard.Kill(null);
                    // An undrafted actor may wander outside the five-cell hold zone.
                    actor.drafter.Drafted=true;
                    actor.drafter.FireAtWill=false;
                    Walk(r.At(map,0,-9));
                    for(int i=0;i<601;i++)Find.TickManager.DoSingleTick();
                    LogLine($"Village {r.HoldStatus}, chief downed={r.guards.First().Downed}, actor={actor.Position}");
                    if(friendly)Check(r.HoldStatus=="RR_FrontierMediator".Translate(r.partner.Name).ToString(),"Envoy mediates");
                    if(r.partner!=null && !friendly){
                        var lord=r.guards.First().GetLord();
                        Use("Truce");
                        Check(!r.guards.First().Spawned && lord?.ownedPawns.Contains(r.guards.First())!=true,
                            "Truce releases the warlord from map defense");
                    }
                    else{
                        Use("Challenge");
                        r.guards.First().Kill(new DamageInfo(DamageDefOf.Blunt,999,2,-1,actor));
                        g.Refresh();
                    }
                    Use("Standard");
                }else{
                    foreach(var guard in r.guards)guard.Kill(null);
                    g.Refresh();
                    Check(r.limit==0,"Stopped rival");
                }
                if(!FrontierRun.Rescue(key)){
                    g.Refresh();
                    Check(g.stage==GuildStage.Return,"Objective complete");
                    Move(actor,home,stair.Position);
                    g.Refresh();
                    Check(g.stage==GuildStage.Claim && g.Pay(board,"Silver") && !g.Pay(board,"Silver"),"Paid once");
                    if(friendly)Check(r.partner.PlayerGoodwill==goodwill,"Goodwill after combat and payment "+r.partner.PlayerGoodwill);
                    return;
                }
            }
            if(!quiet)Use("Signal");
            Use("Cache");
            Move(actor,home,stair.Position);
            g.Refresh();
            Check(g.stage==GuildStage.Assault && stair.GetOtherMap()==map && !g.Pay(board,"Silver"),"Withdraw and return");
            Move(actor,map,stair.GetDestinationLocation());
            g.Refresh();
            if(!GenCommandLine.CommandLineArgPassed("rrcomplete")){
                File.WriteAllText(path,State());
                GameDataSaveLoader.SaveGame("Expedition");
                return;
            }
        }
        Check(r.Done("Cache") && !g.Pay(board,"Silver"),"No repeat cache or early claim");
        Use(quiet?"Parley":"Key");
        var scout=g.captive;
        Check(scout.IsPrisoner && actor.CanReach(scout,PathEndMode.Touch,Danger.Deadly),"Prison path");
        Walk(GenAdj.CellsAdjacent8Way(scout).First(c=>c.Standable(map)));
        actor.drafter.Drafted=false;
        var options=FloatMenuMakerMap.GetOptions(new(){actor},scout.DrawPos,out _);
        var free=options.First(o=>!o.Disabled && o.Label.Contains("FreePrisoner".Translate().ToString()));
        free.action();
        for(int n=0;n<600 && !g.rescued;n++)Find.TickManager.DoSingleTick();
        g.Refresh();
        Check(g.stage==GuildStage.Return && g.rescued,"Native prisoner rescue");
        Move(actor,home,stair.Position);
        g.Refresh();
        Check(g.stage==GuildStage.Return,"Scout also required");
        Move(scout,home,stair.Position);
        g.Refresh();
        Check(g.stage==GuildStage.Claim,"Returned");
        File.WriteAllText(path,State());
        GameDataSaveLoader.SaveGame("Owed");
    }
}

public sealed partial class OriginComp
{
    internal string TrialBook=>string.Join(" ",RaidKit(PathClass.Wizard).Where(id=>AvailablePage(SpellLists.Index(id)) && Prepared(id)));
    internal void PrepareFrontierTrial(bool magic){
        if(Build.Rank(PathClass.Wizard)>0 && !GenCommandLine.CommandLineArgPassed("rrkit")){
            toLearn=null;
            divineReady=null;
            spells=new SpellState();
            unprepared=new(Pages.Where(page=>page.id is not ("bolt" or "shield" or "ray") &&
                (!magic || page.id is not ("web" or "magicalSilence" or "flight"))).Select(page=>page.id));
            ResetPreparation();
            SetMode("magicalSilence",magic?AutoMode.Balanced:AutoMode.Off);
        }
        SetDelegate(3);
        SetMovement(8);
    }
    internal void OpenFrontierTrial(string spell,Pawn ally,IntVec3 target,Action<bool,string> check){
        check(Prepared("magicalSilence") && Prepared(spell),"Prepared "+spell+" and Counterspell");
        if(spell=="flight")check(ally.Position.InHorDistOf(Caster.Position,BoonRange(spell)),"Fly in touch range");
        bool started=spell=="web"?BeginGround(spell,2,target):BeginSpell(spell,3,ally);
        check(started && ReleaseSpell(),"Cast "+spell+" started="+started+" "+(started?"":CastProblem(spell,spell=="web"?2:3)));
    }
}
