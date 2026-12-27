using System;
using System.Linq;
using Verse;
using Verse.AI;
using Verse.AI.Group;
using RimWorld;

namespace RimDND;

// -rrcontracts -rrsurvey / -rrroadblock / -rrwatch / -rrsalvage / -rrdispatch / -rrseal.
// Keep the fresh Halfway copy. Repeat its reload with -rrloss to exercise the failure path.
internal static class GuildErrandChecks
{
    internal static void Verify(GuildLedger g,Pawn actor,bool reload,Action<bool,string> check){
        var e=g.errand;
        var map=actor.Map;
        bool lost=reload && GenCommandLine.CommandLineArgPassed("rrloss");
        check(e!=null && e.kind==g.job && e.posts.Count>0 && g.stage==GuildStage.Assault &&
            !g.ErrandProgress.Contains("{") && g.ErrandProgress.Length>2,"Active objective "+g.ErrandProgress);
        var posts=e.posts;
        void Place(IntVec3 where){
            actor.jobs.StopAll();
            actor.drafter.FireAtWill=false;
            actor.stances.CancelBusyStanceHard();
            actor.Position=where;
            actor.Notify_Teleported();
            if(where.Fogged(map))FloodFillerFog.FloodUnfog(where,map);
            CameraJumper.TryJumpAndSelect(actor);
        }
        void Step(int ticks=1){
            for(int k=0;k<ticks;k++){
                Find.TickManager.DebugSetTicksGame(GuildLedger.Now+1);
                g.Refresh();g.Refresh();
            }
        }
        void Break(int i){
            posts[i].TakeDamage(new DamageInfo(DamageDefOf.Blunt,9999,2,-1,actor));
        }
        void Work(int ticks){
            for(int j=0;j<ticks && actor.jobs.curDriver is GuildErrandDriver;j++)actor.jobs.curDriver.DriverTick();
        }
        void Order(int i,string key,int ticks=180){
            Place(posts[i].Position+IntVec3.North);
            actor.drafter.Drafted=true;
            var options=FloatMenuMakerMap.GetOptions(new(){actor},posts[i].DrawPos,out _);
            var label=key.Translate().ToString();
            var option=options.FirstOrDefault(o=>!o.Disabled && o.Label.Contains(label));
            check(option!=null,"Right-click "+label+" · "+string.Join(", ",options.Select(o=>o.Label)));
            option.action();
            check(actor.jobs.curDriver is GuildErrandDriver && actor.CurJob.targetA.Thing==posts[i],
                "Active work order at "+i+" ticks="+actor.jobs.curDriver?.ticksLeftThisToil);
            // A new order can begin in GotoThing while a previous forced
            // stance winds down. Start counting only after the pawn arrives.
            for(int k=0;k<90 && actor.jobs.curDriver is GuildErrandDriver && actor.jobs.curDriver.ticksLeftThisToil>180;k++)
                Find.TickManager.DoSingleTick();
            int left=actor.jobs.curDriver?.ticksLeftThisToil??0;
            check(actor.jobs.curDriver is GuildErrandDriver && left>0 && left<=180,"At work site "+i+" with "+left+" ticks left");
            Work(ticks-(180-left));
            if(ticks<180)check(actor.jobs.curDriver?.ticksLeftThisToil==180-ticks,"Work remains");
            else check(actor.jobs.curDriver is not GuildErrandDriver,
                "Order complete, mask="+e.done+" job="+actor.CurJob?.def.defName+" ticks="+actor.jobs.curDriver?.ticksLeftThisToil);
        }
        int Raiders()=>map.mapPawns.AllPawnsSpawned.Count(p=>p.GetLord()?.LordJob is LordJob_AssaultColony);
        if(!reload){
            check(posts.All(p=>p.Map==map && p.Spawned && !p.ClaimableBy(Faction.OfPlayer) &&
                !p.DeconstructibleBy(Faction.OfPlayer) && actor.CanReach(p,PathEndMode.Touch,Danger.Deadly)),
                "Approach to all fixed targets");
            check(posts.All(p=>p.GetInspectString().Contains(g.ErrandProgress)),"Objectives report progress in the field");
        }
        switch(g.job){
            case GuildJob.Survey:
                if(!reload){
                    Place(posts[0].Position+IntVec3.North*2);
                    Step(179);
                    check(e.survey[0]==179 && e.done==0,"One tick short without duplicate credit");
                    Place(posts[0].Position+IntVec3.North*3);
                    Step();
                    check(e.survey[0]==0,"Loss of coverage resets the current survey");
                    Place(posts[0].Position+IntVec3.North);
                    Step(180);
                    Place(map.Center+IntVec3.South*16);
                    Step();
                    check(e.done==1,"A completed sighting survives departure");
                }else{
                    check(e.done==1,"First marker recorded");
                    Break(1);
                    if(lost)Break(2);
                    else{Place(posts[2].Position+IntVec3.North);Step(180);}
                }
                break;
            case GuildJob.Roadblock:
                if(!reload){
                    var gap=posts[0].Position;
                    Break(0);
                    Place(posts[2].Position);Step();
                    check(g.stage==GuildStage.Assault && e.done==1,"No bypass by visiting just the far end");
                    Place(gap);Step();
                    check(e.crossing.ContainsKey(actor.thingIDNumber),"Specific scout passed a cleared gap");
                }else{
                    check(e.done==1 && posts[0]==null && e.crossing.Count==1,"Passage saved despite lost rockfall");
                    if(lost){Break(2);Break(3);}
                    else{Place(posts[2].Position);Step();}
                }
                break;
            case GuildJob.Watch:
                int units=g.portalMode?4:40;
                var food=ThingDef.Named(units==4?"MealSurvivalPack":"Pemmican");
                string action=units==4?"RR_ErrandMeals":"RR_ErrandPemmican";
                if(!reload){
                    var local=ThingMaker.MakeThing(food);
                    local.stackCount=units;
                    GenSpawn.Spawn(local,posts[0].Position+IntVec3.West,map);
                    check(e.CargoAt(posts[0],actor,units)==null,"Site provisions excluded");
                    var imported=ThingMaker.MakeThing(food);
                    imported.stackCount=units+1;
                    var entrance=g.missionGate??g.site.Map.listerThings.AllThings.OfType<GuildStair>().Single();
                    check(entrance.GetDirectlyHeldThings().TryAdd(imported,false) && imported.Map==map &&
                        e.Portion(imported)==units+1,"Native portal loose cargo recognized at destination");
                    imported.DeSpawn();
                    var chunk=imported.SplitOff(units/2);
                    check(actor.inventory.innerContainer.TryAdd(imported,false),"Loaded the first portion");
                    GenSpawn.Spawn(chunk,posts[0].Position+IntVec3.East,map);
                    check(e.Portion(imported)+e.Portion(chunk)==units+1,"Split conserves cargo eligibility");
                    check(local.TryAbsorbStack(chunk,false) && e.Portion(local)==units/2,
                        "Local provisions do not gain eligibility by merging");
                    check(e.CargoAt(posts[1],actor,units)==null,"Distant pile excluded");
                    Order(0,action,45);
                    actor.jobs.StopAll();
                    check(e.Portion(imported)+e.Portion(local)==units+1 && e.done==0,"Cancelled delivery spent nothing");
                    Order(0,action,60);
                }else{
                    check(e.cargo.Values.Sum()>=units+1 && actor.jobs.curDriver is GuildErrandDriver,"Reserved cargo order restored");
                    Work(actor.jobs.curDriver.ticksLeftThisToil-1);
                    check(e.done==0 && g.stage==GuildStage.Assault,"No payment before handoff");
                    int before=e.cargo.Values.Sum();
                    if(lost){Break(0);Break(1);}
                    Work(1);
                    check(e.cargo.Values.Sum()==before-(lost?0:units),"Exactly one real lot consumed on success");
                }
                break;
            case GuildJob.Salvage:
                if(!reload){
                    Order(1,"RR_ErrandMark");
                    Break(1);
                    check(e.done==2,"Marked scrap keeps credit if destroyed");
                    Order(0,"RR_ErrandMark",60);
                }else{
                    check(e.done==2 && actor.jobs.curDriver is GuildErrandDriver,"Scrap order restored");
                    Work(actor.jobs.curDriver.ticksLeftThisToil-1);
                    check(e.done==2,"Second pile not yet marked");
                    if(lost)Break(0);
                    Work(1);
                }
                break;
            case GuildJob.Dispatch:
                if(!reload){
                    Order(0,"RR_ErrandCopyRoute",60);
                    check(e.done==0 && Raiders()==0,"Copy alone must finish before alarm");
                    actor.jobs.StopAll();
                    Order(0,"RR_ErrandCopyRoute");
                    check(e.done==1 && Raiders()==2,"Both attackers arrived after copying");
                    Place(posts[1].Position+IntVec3.South*2);Step(599);
                    Place(map.Center);Step(4);
                    check(e.signal==599,"One tick left, paused outside circle");
                }else{
                    check(e.signal==599 && Raiders()==2,"No repeat wave or time catch-up");
                    if(lost)Break(1);
                    else{Place(posts[1].Position);Step();}
                }
                break;
            case GuildJob.Seal:
                int correct=posts.FindIndex(p=>p?.Card==e.answer);
                if(!reload){
                    for(int mask=3;mask<=6;mask++)if(mask!=4)
                        check(Enumerable.Range(0,4).Select(c=>GuildErrand.Code(c)&mask).Distinct().Count()==4,
                            "Any two clues discriminate all four seals, mask "+mask);
                    check(e.Order(correct)==null,"Stamp unavailable without evidence");
                    Order(0,"RR_ErrandExamine");
                    Order(2,"RR_ErrandExamine");
                    check(e.done==5 && e.Order(correct)!=null,"Two clues permit stamping, mask="+e.done+", answer="+e.answer+", index="+correct);
                    int wrong=correct==3?4:3;
                    Order(wrong,"RR_ErrandStamp");
                    Order(wrong,"RR_ErrandStamp");
                    check(Raiders()==2 && e.done==5,"One ambush even after two wrong stamps");
                }else{
                    check(e.done==5 && Raiders()==2 && correct>=3,"Clues, authentic card and ambush persisted");
                    if(lost)Break(correct);
                    else Order(correct,"RR_ErrandStamp");
                }
                break;
            default:throw new InvalidOperationException(g.job.ToString());
        }
        g.Refresh();
        var expected=reload?(lost?GuildStage.Failed:GuildStage.Return):GuildStage.Assault;
        check(g.stage==expected && (!lost || !g.Pay(g.Board(),g.Choices.First())),"Expected stage "+expected+", actual "+g.stage);
    }
}
