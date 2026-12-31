using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal static class GuildRepeatChecks
{
    static readonly GuildJob[] route={GuildJob.Survey,GuildJob.Salvage,GuildJob.Seal,GuildJob.Roadblock,
        GuildJob.RescuePorters,GuildJob.Stores,GuildJob.Siege};
    static readonly int[] day={0,1,2,3,4,7,9};
    internal static void Frame(int frame,bool reload,Action<bool,string> check,Action<string> report,Action<string> shot){
        var g=GuildLedger.CurrentLedger;
        var home=Find.Maps.First(m=>m.IsPlayerHome);
        if(frame==10){
            Find.TickManager.Pause();
            report("Repeatable payouts · "+LanguageDatabase.activeLanguage.folderName);
            Find.Storyteller.difficulty.allowViolentQuests=true;
            if(!reload){
                var board=ThingMaker.MakeThing(ThingDef.Named("RR_NoticeBoard"));
                board.SetFaction(Faction.OfPlayer);
                var cell=CellFinder.RandomClosewalkCellNear(home.mapPawns.FreeColonistsSpawned.First().Position,home,6);
                GenSpawn.Spawn(board,cell,home);
                var old=new GuildLedger(Current.Game);
                check(old.PayFor(GuildJob.Bounty,20)==787,"Legacy patrol keeps scaled silver");
                check(!old.Expanded && !old.CanTake(GuildJob.Survey) && old.Rewards(GuildJob.Bounty,false).Single()=="Silver" &&
                    old.Rewards(GuildJob.Warg,false).First()=="RR_RuneWarning","Pre-industry postings retain original rewards");
                g.portalMode=true;
                g.Open(home);
                check(GuildLedger.Groups.SelectMany(x=>x).Distinct().Count()==12 && g.Expanded,"12 repeatable jobs");
                check(GuildLedger.Groups.SelectMany(row=>row).All(k=>
                    Enumerable.Range(3,18).All(rank=>g.PayFor(k,rank)==150*(rank+1)/4)) &&
                    GuildLedger.Groups[0].All(k=>g.MaterialCount(k)==1) &&
                    GuildLedger.Groups[1].All(k=>g.MaterialCount(k)==2) &&
                    g.PayFor(GuildJob.Fallen,20)==1575,"Scaled silver on all twelve jobs without changing named pay or goods");
                check(g.ByPreference(0).All(g.CanTake) && GuildLedger.Groups.SelectMany(row=>row).Where(GuildLedger.Retired).All(k=>!g.CanTake(k)) && !g.CanTake(GuildJob.Salvage) && !g.CanTake(GuildJob.Siege),"Initial gates");
                check(g.MaterialCount(GuildJob.Warg)==2 && g.MaterialCount(GuildJob.Archive)==3 &&
                    g.Rewards(GuildJob.Ash,false).SequenceEqual(new[]{"RR_Ward","RR_RuneFlameTongue","RR_RunePlusTwo"}),"Industry and named promises");
                foreach(var k in GuildLedger.Jobs.Where(k=>k!=GuildJob.Bounty)){g.job=k;g.Close(false);}
                for(int i=0;i<route.Length;i++){
                    var key=route[i];
                    var group=GuildLedger.Group(key);
                    // Advance the colony clock in this isolated payment fixture only.
                    var tick=Find.TickManager.TicksGame+60000*(i==0?1:day[i]-day[i-1]);
                    Find.TickManager.DebugSetTicksGame(tick);
                    g.Open(home);
                    check(g.SelectOffer(home,key),"Day "+day[i]+" "+key);
                    if(i<3)g.level=20;
                    foreach(var row in GuildLedger.Groups)
                        check(row.Count(g.Suggested)==2 && row.Where(k=>!GuildLedger.Retired(k)).Select(g.CanTake).Distinct().Count()==1,"Two suggestions and one shared availability");
                    string id=group<2?GuildLedger.Part:i==2?"RR_RuneFlameTongue":"RR_RuneFrostBrand";
                    if(group==2){
                        foreach(var target in GuildLedger.CommissionItems)
                            check(g.PickCommission(target) && GuildLedger.Groups[2].All(k=>g.Rewards(k,false).Single()==target),"All four offer "+target);
                        g.PickCommission(id);
                    }
                    int Count(string def)=>home.listerThings.ThingsOfDef(ThingDef.Named(def)).Sum(t=>t.stackCount);
                    int before=Count(id),silver=Count("Silver"),pay=g.Silver,rep=g.reputation;
                    check((i>=3 || pay==787) && g.Terms.Contains(GuildLedger.Payment(pay,5)) &&
                        g.Terms.Contains(g.PrizeLabel(key,id)),"Terms show both silver and goods for "+key);
                    g.stage=GuildStage.Claim;
                    if(i==1){
                        var blockers=GenRadial.RadialCellsAround(board.Position,8,false)
                            .Where(c=>c.InBounds(home) && c.Standable(home) && !c.Fogged(home) && c.GetThingList(home).Count==0)
                            .Select(c=>GenSpawn.Spawn(ThingDefOf.WoodLog,c,home)).ToArray();
                        check(!g.Pay(board,id) && g.stage==GuildStage.Claim && g.Wait(group)==0 && Count(id)==before &&
                            Count("Silver")==silver && g.reputation==rep,"Full map cannot partially pay a stack or advance reputation");
                        foreach(var blocker in blockers)blocker.Destroy();
                    }
                    check(!g.PickCommission("RR_Jug") && !g.Pay(board,"RR_Cinder") && !g.Pay(null,id) && g.Wait(group)==0,"Wrong or blocked claim stays due");
                    check(g.Choices.Single()==id && g.Pay(board,id) && !g.Pay(board,id) && !g.Closed(key) &&
                        g.reputation==rep+5 && Count(id)==before+(group==1?2:1) && Count("Silver")==silver+pay,"Paid exactly once");
                    check(GuildLedger.Groups[group].All(k=>!g.CanTake(k)) && g.Wait(group)==GuildLedger.WaitDays[group]*60000,"Group locked across targets");
                }
                Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame+60000);
                g.Open(home);
                check(g.SelectOffer(home,GuildJob.Salvage),"Mature board ready");
                GameDataSaveLoader.SaveGame("Repeats");
            }else check(g.Expanded && g.job==GuildJob.Salvage && g.stage==GuildStage.Offered &&
                g.Commission=="RR_RuneFrostBrand" && !g.CanTake(GuildJob.Dispatch) && g.CanTake(GuildJob.Stores) &&
                GuildLedger.Jobs.Where(k=>k!=GuildJob.Bounty).All(g.Closed) && GuildLedger.Groups.All(row=>row.Count(g.Suggested)==2),
                "Closed jobs, pinned item, dates and pairs survived reload");
            if(reload)check(g.PayFor(GuildJob.Bounty,20)==787 &&
                g.PayFor(GuildJob.Salvage,20)==(GenCommandLine.CommandLineArgPassed("rrlegacyboard")?0:787),
                "Posted silver terms survived reload");
            Find.WindowStack.Add(new GuildBoard(g.Board()));
        }
        if(frame==18)shot("TwoParts");
        if(frame==22)Find.WindowStack.WindowOfType<GuildBoard>().StudySamples();
        if(frame==30)shot("StudyList");
        if(frame==34){
            Find.WindowStack.WindowOfType<GuildBoard>().Close();
            var old=GuildLedger.Groups.SelectMany(x=>x).Where(g.Suggested).ToList();
            g.Decline();
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame+60000);
            g.Open(home);
            check(g.PayFor(GuildJob.Salvage,20)==787,"Fresh board adds silver to two components");
            check(GuildLedger.Groups.All(row=>row.Count(k=>g.Suggested(k) && old.Contains(k))<=1 && row.Where(g.Suggested).All(k=>!GuildLedger.Retired(k))),"Each three-job row rotates in the unused choice");
            foreach(var item in GuildLedger.CommissionItems){
                Find.TickManager.DebugSetTicksGame(GuildLedger.Now+7*60000);
                g.Refresh();
                if(g.stage==GuildStage.Waiting)Find.TickManager.DebugSetTicksGame(g.deadline);
                g.Open(home);
                var key=g.FirstChoice(2);
                check(g.PickCommission(item) && g.SelectOffer(home,key) && g.Accept(g.Board()),"Accepted "+key+" for "+item);
                int Count()=>home.listerThings.AllThings.Sum(t=>(t is MinifiedThing m?m.InnerThing:t).def.defName==item?t.stackCount:0);
                int amount=Count();
                g.stage=GuildStage.Claim;
                check(g.Pay(g.Board(),item) && !g.Pay(g.Board(),item) && Count()==amount+1,"Single payout "+item);
            }
            report("Repeat checks PASS");
            UnityEngine.Application.Quit();
        }
    }
}
