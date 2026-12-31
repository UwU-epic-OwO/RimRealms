using System;
using System.IO;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace RimDND;

// -rrfrontier -rrexpedition, then reload Expedition or Owed with -rimdndreload.
public sealed partial class GuildLedger
{
    internal void TrialPosting(int n)=>posting=n;
}

public sealed partial class FrontierChecks
{
    FrontierRun.Briefing? offeredIntel;
    void ShowDeployment(FrontierRun run,Map map,bool close){
        var focus=run.force.company switch{
            CompanyKind.Mercenaries or CompanyKind.Undead or CompanyKind.Greenskins=>run.At(map,0,0),
            CompanyKind.Hunters=>run.At(map,-14,0),
            _=>run.guards[0].Position
        };
        if(Find.CurrentMap!=map)CameraJumper.TryJump(focus,map);
        Find.Selector.ClearSelection();
        if(run.job!=GuildJob.GreenTide)foreach(var cell in FrontierLayout.Plan(map,run,false))
            if(cell.Fogged(map))FloodFillerFog.FloodUnfog(cell,map);
        Find.CameraDriver.SetRootPosAndSize((close?focus:map.Center).ToVector3Shifted()+new UnityEngine.Vector3(close?2f:0,0,close?-1f:0),close?7f:26f);
    }

    // An isolated combat slice. Measure actual combat separately from scripted objective checks.
    void Battle(GuildLedger g,Map map,Pawn scout){
        var r=g.frontier;
        bool finish=GenCommandLine.CommandLineArgPassed("rrfinish");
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
                if(elapsed%600==0)LogLine($"At {elapsed} {r.Progress} defenders={Enemies()} party="+string.Join(" ",party.Select(p=>p.Dead?"dead":p.Downed?"down":p.Map==home?"home":p.Position+"/"+p.CurJobDef?.defName)));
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
            if(transfer){
                LogLine($"Transfer orders={orders} home={party.Count(p=>p.MapHeld==home)} loading={gate.LoadInProgress} stage={g.stage}");
                bool returned=party.All(p=>p.Map==home || p.Dead);
                if(village && !finish)Check(returned && party.Count(p=>p.Dead)==(loss?1:0),"All expected survivors withdrew from the entrance");
                if(returned)Check(!gate.LoadInProgress && g.stage==(finish?GuildStage.Claim:GuildStage.Assault),"Return stage and loading cleared");
            }
            LogLine($"Chief standing={!chief.Dead && !chief.Downed} status={r.Progress}");
            int near=team.Count(p=>p.Map==map && !p.Downed && p.Position.InHorDistOf(exit,5));
            LogLine($"Directed={withdraw} orders={orders} everNear={arrived.Count} endNear={near} msPerTick={timer.Elapsed.TotalMilliseconds/Math.Max(1,elapsed):F2}");
            if(withdraw)Check(orders>0,"Player movement accepted during delegation");
            int loot=(int)map.listerThings.AllThings.Where(t=>t.def.category==ThingCategory.Item).Sum(t=>t.MarketValue*t.stackCount);
            LogLine($"Battle seed={seed} magic={magic} ticks={elapsed} defenders={Enemies()} fallen={team.Count(p=>p.Dead)} down={team.Count(p=>p.Downed && !p.Dead)} spent={before-Slots()} looseLoot={loot}");
        }finally{Rand.PopState();}
    }
    void FieldBattle(GuildLedger g,Map map,int frame){
        var run=g.frontier;
        var target=run.guards[0];
        bool home=g.job==GuildJob.GreenTide;
        if(frame==39){
            var start=home?UnityEngine.Vector3.Lerp(target.DrawPos,map.Center.ToVector3Shifted(),.12f).ToIntVec3():run.At(map,0,g.job==GuildJob.HungryVault?7:-9);
            var roles=new[]{PathClass.Fighter,PathClass.Cleric,PathClass.Wizard,PathClass.Warlock};
            foreach(var role in roles.Take(GenCommandLine.CommandLineArgPassed("rrsolo")?1:4)){
                var cell=CellFinder.RandomClosewalkCellNear(start,map,3);
                var p=GuildCompany.Spawn(map,cell,GuildCompany.Register(),role,run.level,false);
                p.SetFaction(Faction.OfPlayer);
                p.drafter.Drafted=true;
                p.GetComp<OriginComp>().PrepareFrontierTrial(false);
                testers.Add(p);
                LogLine($"ALLY {role} {p.Position} {p.equipment.Primary?.def}");
            }
        }
        int limit=frame==39?(home?240:120):2400;
        for(;clock<limit && (home?g.stage==GuildStage.Assault:!target.Dead && !target.Downed) && testers.Any(p=>!p.Dead && !p.Downed);clock++){
            Find.TickManager.DoSingleTick();
            if(contact<0 && testers.Any(p=>p.Dead || p.health.summaryHealth.SummaryHealthPercent<.9999f))contact=clock;
            if(adjacent<0 && target.Spawned && testers.Any(p=>p.Spawned && target.Position.AdjacentTo8WayOrInside(p.Position)))adjacent=clock;
        }
        if(frame==39){
            var centre=UnityEngine.Vector3.Lerp(testers[0].DrawPos,target.PositionHeld.ToVector3Shifted(),.5f).ToIntVec3();
            Find.CameraDriver.SetRootPosAndSize(centre.ToVector3Shifted(),12f);
        }
        LogLine($"FIELD ticks={clock} firstWound={contact} adjacent={adjacent} stage={g.stage} left={g.targets.Count} dealt={target.records?.GetValue(RecordDefOf.DamageDealt)} target={target.health.summaryHealth.SummaryHealthPercent:F3} defeated={target.Dead||target.Downed} party="+
            string.Join(" ",testers.Select(p=>p.Dead?"dead":p.Downed?"down":p.health.summaryHealth.SummaryHealthPercent.ToString("F3"))));
    }
    int clock,contact=-1,adjacent=-1;
    readonly System.Collections.Generic.List<Pawn> testers=new();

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
                if(GenCommandLine.CommandLineArgPassed("rrsecondposting"))g.TrialPosting(2);
                if(GenCommandLine.CommandLineArgPassed("rrthirdposting"))g.TrialPosting(3);
                Check(g.SelectOffer(home,key),"Board offer");
                if(!quiet)offeredIntel=FrontierRun.Preview(home,key,GuildLedger.LevelFor(1,key));
            }else Check(g.frontier!=null && g.job==key,"Contract restored");
            Find.WindowStack.Add(new GuildBoard(board));
        }
        if(tick==10)UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"board.png"));
        bool deploy=GenCommandLine.CommandLineArgPassed("rrdeploy");
        if(deploy && tick>15){
            if(tick==25)UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"layout.png"));
            var scene=g.missionGate?.GetOtherMap()??home;
            if(tick>=28 && tick<=38)ShowDeployment(g.frontier,scene,true);
            if(GenCommandLine.CommandLineArgPassed("rrfieldbattle")){
                if(tick is 39 or 44)FieldBattle(g,scene,tick);
                if(tick==42)UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"battle.png"));
            }
            if(tick==38)UnityEngine.ScreenCapture.CaptureScreenshot(Path.Combine(Dir,"formation.png"));
            return;
        }
        if(tick!=15)return;
        Find.WindowStack.WindowOfType<GuildBoard>().Close();
        bool allied=GenCommandLine.CommandLineArgPassed("rrally");
        bool friendly=allied || GenCommandLine.CommandLineArgPassed("rrneutral");
        int goodwill=allied?90:0;
        if(friendly){
            foreach(var faction in Find.FactionManager.AllFactionsListForReading.Where(f=>f.def.defName=="RR_IronTusk"))
                faction.TryAffectGoodwillWith(Faction.OfPlayer,goodwill-faction.PlayerGoodwill,false,false);
        }
        if(!reload)Check(g.Accept(board) && (key==GuildJob.GreenTide?g.missionGate==null && g.site==null:g.missionGate!=null) && g.quest.description.ToString().Contains(g.Silver.ToString()),"Gate and reward");
        var r=g.frontier;
        if(friendly)Check(r.partner?.PlayerGoodwill==goodwill && !r.partner.HostileTo(Faction.OfPlayer) &&
            r.partner.RelationKindWith(Faction.OfPlayer)==(allied?FactionRelationKind.Ally:FactionRelationKind.Neutral),
            "Accepted without changing relations "+goodwill);
        if(!reload && !r.peaceful){
            string sides=key==GuildJob.GreenTide?r.Intel.Sides:r.force.company==CompanyKind.Quarry?"RR_WildTarget".Translate().ToString():
                r.HostilePartner is {} enemy?"RR_FrontierEnemy".Translate(enemy.Name).ToString():"RR_FrontierLocal".Translate().ToString();
            if(!friendly)Check(offeredIntel==r.Intel,"Preview matches acceptance");
            LogLine("INTEL "+r.Summary);
            Check(g.quest.description.ToString().Contains(sides) && g.Terms.Contains(sides),"Guard affiliation "+sides);
        }
        var stair=g.missionGate;
        string State()=>$"{r.seed} {r.force?.company} {r.force?.reserved} {r.count} {g.Silver} {g.XP} {r.level} {r.completed} {r.partner?.loadID}";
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
        if(key==GuildJob.GreenTide){
            Check(g.stage==GuildStage.Travel && g.targets.Count==0,"Warning first");
            for(int i=0;i<2750 && g.stage==GuildStage.Travel;i++)Find.TickManager.DoSingleTick();
            Check(g.stage==GuildStage.Assault && g.targets.Count==r.count,"Home attack");
            foreach(var p in r.guards)LogLine($"HOME {p.Position} {p.genes?.Xenotype} {p.equipment?.Primary?.def} {p.apparel?.WornApparel.ToStringSafeEnumerable()}");
            Check(r.guards.All(p=>p.GetLord()?.LordJob is LordJob_AssaultColony),"Attack lord");
            ShowDeployment(r,home,true);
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
            for(int n=0;n<1500 && !r.Finished(t) && (g.stage is GuildStage.Assault or GuildStage.Return);n++)Find.TickManager.DoSingleTick();
            Check(r.Finished(t) && !r.Can(t,actor),"Single completion "+id);
        }
        if(!reload){
            var hero=actor.GetComp<OriginComp>();
            if(!hero.Active)hero.Build.Take(PathClass.Wizard,hero.Build.NeedsTraining(PathClass.Wizard)?
                hero.Build.AvailableTrainings(PathClass.Wizard).First():"","","");
            Move(actor,map,stair.GetDestinationLocation());
            g.Refresh();
            Check(g.stage==GuildStage.Assault && r.guards.Count==r.count,"Generated defenders "+State());
            if(!quiet){
                var bill=new EncounterBill();
                foreach(var guard in r.guards)bill.Add(guard);
                Check(bill.Total<=r.force.reserved+.05f && r.force.reserved<=r.force.budget+.01f,
                    $"Issued {bill.Total} reserved {r.force.reserved} budget {r.force.budget}");
                Check(r.guards.Select(p=>p.kindDef).SequenceEqual(r.force.members.Select(m=>m.kind)),"Spawned the committed kinds");
                Check(r.guards.Select(p=>p.Position).Distinct().Count()==r.count &&
                    r.guards.All(p=>p.GetLord()!=null && actor.CanReach(p,PathEndMode.Touch,Danger.Deadly)),"Reachable guard posts with lords");
                foreach(var p in r.guards)LogLine($"POST {p.Position-map.Center} {p.kindDef} {p.genes?.Xenotype} {p.GetComp<OriginComp>()?.Build?.Level} {p.equipment?.Primary?.def} {p.apparel?.WornApparel.ToStringSafeEnumerable()}");
                if(key==GuildJob.HungryVault)
                    Check(map.listerThings.ThingsOfDef(ThingDef.Named("RR_MimicChest")).Count==1 &&
                        map.listerThings.ThingsOfDef(ThingDef.Named("RR_GuildChest")).Count==2,"Two real chests and one disguise");
                if(FrontierRun.Outdoors(key))Check(!map.Center.Roofed(map) && map.Biome.defName=="RR_FieldCountry","Open sky");
                if(key==GuildJob.Gunposts && ExtendedCombat.Enabled)
                    foreach(var pawn in r.guards){
                        var gun=pawn.equipment.Primary.GetComp<CompEquippable>().PrimaryVerb;
                        Check(ExtendedCombat.FiresProjectile(gun) && ExtendedCombat.Loaded(gun) &&
                            ExtendedCombat.Ammunition(gun)!=null,"CE gun ready "+pawn.equipment.Primary.def+" "+ExtendedCombat.Ammunition(gun));
                    }
                if(key==GuildJob.Gunposts && !ExtendedCombat.Enabled)Check(r.guards.Select((p,i)=>
                    p.equipment.Primary.def.defName==(r.force.members[i].role==PathClass.Fighter?"Gun_BoltActionRifle":"Gun_HeavySMG") &&
                    p.apparel.WornApparel.All(a=>a.Stuff?.defName!="Hyperweave" && (!a.TryGetQuality(out var q) || q<=QualityCategory.Good))).All(b=>b),"Issued weapons and uniforms survive spawning");
                if(deploy){
                    ShowDeployment(r,map,false);
                    return;
                }
                if(key==GuildJob.WarrensRace){
                    Walk(r.At(map,0,-2));
                    g.Refresh();
                    Check(r.guards.All(p=>p.GetLord()?.LordJob is LordJob_AssaultColony),"Warband rallies on sight");
                }
                Check(GuildLedger.LevelFor(1,key)==GuildLedger.LevelFor(20,key),"Fixed contract level");
            }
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
            Check(r.posts.All(t=>t.def.defName is "RR_FrontierCache" or "RR_FrontierSwitch" or "RR_FrontierSurvey"),"No mandatory stations");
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
        Check(!g.Pay(board,"Silver"),"No early claim");
        if(!quiet){
            Check(g.targets.Count==(key==GuildJob.WarrensRace?r.count:1),"Marked targets");
            if(key==GuildJob.MineCollapse)Check(g.targets.Single().kindDef.defName==r.force.members[0].kind.defName,"Dragon objective");
            foreach(var t in g.targets.ToList()){
                t.Kill(null);
                g.Refresh();
                Check(g.stage==(g.targets.Count==0?GuildStage.Return:GuildStage.Assault),"Only required targets");
            }
            Check(g.stage==GuildStage.Return && !g.rescued,"No captive or station required");
            if(key==GuildJob.Warrens && !reload)Use("Cache");
        }else if(key==GuildJob.Mine){
            Use("Survey");
            g.Refresh();
        }else{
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
        }
        Check(g.stage==GuildStage.Return,"Objective complete");
        Move(actor,home,stair.Position);
        g.Refresh();
        if(quiet && key==GuildJob.Warrens){
            Check(g.stage==GuildStage.Return,"Scout also required");
            Move(g.captive,home,stair.Position);
            g.Refresh();
        }
        Check(g.stage==GuildStage.Claim,"Returned");
        if(reload){
            File.WriteAllText(path,State());
            GameDataSaveLoader.SaveGame("Owed");
        }else{
            Check(g.Pay(board,"Silver") && !g.Pay(board,"Silver"),"Paid once");
            if(friendly)Check(r.partner.PlayerGoodwill==goodwill,"No goodwill loss");
        }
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
