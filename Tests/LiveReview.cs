using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using HarmonyLib;
using Verse;
using RimWorld;

namespace RimDND;

// Real-time smoke scenes for reviewing the rendered game and its audio together.
// Launch one scenario per disposable game process. No gameplay clock stepping
// during capture. The timecode log preserves uneven frame pacing for muxing.
public sealed partial class GameProbe {
    int reviewStart,reviewFinish=1500,reviewImages;
    OriginComp director;
    Pawn reviewMage;
    List<Pawn> reviewActors;
    Action crowdFrame,releaseTrace;
    Stopwatch reviewTime;
    IntVec3 reviewCenter;
    StreamWriter reviewTimes;
    long nextImage;
    void ReviewFrame(string dir,Action<bool,string> check,Action<string> log,Action<string> shot){
        var tm=Find.TickManager;
        bool corner=GenCommandLine.CommandLineArgPassed("rrcorner");
        bool box=GenCommandLine.CommandLineArgPassed("rrbox");
        foreach(var w in Find.WindowStack.Windows.Where(w=>w.layer==WindowLayer.Dialog).ToArray())w.Close(false);
        int frame=++frames;
        if(frame<20){tm.Pause();return;}
        if(frame==20){
            tm.Pause();
            Find.ScreenshotModeHandler.Active=true;
            Find.Selector.ClearSelection();
            var map=Find.CurrentMap;
            map.weatherManager.TransitionTo(WeatherDefOf.Clear);
            tm.DebugSetTicksGame(tm.TicksGame+(int)((1.46f-GenLocalDate.DayPercent(map))*60000)%60000);
            director=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake()).GetComp<OriginComp>();
            if(GenCommandLine.CommandLineArgPassed("rrtriage")){
                director.FundTestMagic();
                director.AutoPaused=true;
                ((Pawn)director.parent).drafter.Drafted=true;
                director.ProbeDivine(check);
                log("Triage complete");
                UnityEngine.Application.Quit();
                return;
            }
            if(corner)reviewMage=director.SetupCorner(check,log,out reviewCenter,out reviewActors,out _);
            else if(box)reviewMage=director.SetupBox(check,log,out reviewCenter,out reviewActors,out _);
            else crowdFrame=director.SetupCrowd(check,log,out reviewCenter,out reviewActors);
            if(reviewMage!=null)releaseTrace=reviewMage.GetComp<OriginComp>().BeginReviewTrace(log);
            reviewStart=tm.TicksGame;
            Find.CameraDriver.SetRootPosAndSize(reviewCenter.ToVector3Shifted(),box?10.5f:corner?9.6f:11f);
            reviewTimes=new StreamWriter(Path.Combine(dir,"frames.tsv"));
            log($"Live scene at {reviewCenter} tick={reviewStart} CE={ExtendedArmor.Enabled}");
        }
        if(frame<30){tm.Pause();return;}
        if(frame==30)reviewTime=Stopwatch.StartNew();
        long now=reviewTime.ElapsedMilliseconds;
        int ticks=tm.TicksGame-reviewStart;
        if(now>=nextImage && !GenCommandLine.CommandLineArgPassed("rrnocapture")){
            reviewTimes.WriteLine($"{reviewImages}\t{DateTime.Now:HH:mm:ss.fff}\t{now}\t{ticks}");
            shot("live"+(reviewImages++).ToString("D5"));
            nextImage=Math.Max(now+1,((now*24/1000)+1)*1000/24+1);
        }
        if(now<950){tm.Pause();return;}
        tm.CurTimeSpeed=TimeSpeed.Normal;
        bool gone(Pawn p)=>!p.Spawned || p.Dead || p.Downed;
        if(reviewMage!=null && (gone(reviewMage) || reviewActors.All(gone)))
            reviewFinish=Math.Min(reviewFinish,ticks+138);
        bool done=ticks>=reviewFinish || now>70000;
        crowdFrame?.Invoke();
        if(corner)director.CornerFrame(done);
        if(box)director.BoxFrame(done);
        releaseTrace?.Invoke();
        if(!done)return;
        tm.Pause();
        reviewTimes.Dispose();
        foreach(var m in Log.Messages.Where(m=>m.type==LogMessageType.Error).Take(6))log("Engine error "+m.text);
        check(ticks>=reviewFinish,"Normal game clock reached review end");
        log($"Review complete frames={reviewImages} sim={ticks} ms={now}");
        UnityEngine.Application.Quit();
    }
}
public sealed partial class OriginComp {
    internal Action BeginReviewTrace(Action<string> log){
        var h=new Harmony("rimrealms.test.liverelease");
        var list=new List<string>(); records=new(){{this,list}};
        var method=AccessTools.Method(typeof(OriginComp),"ReleaseSpell");
        h.Patch(method,prefix:new HarmonyMethod(typeof(OriginComp),nameof(RecordStart)),
            postfix:new HarmonyMethod(typeof(OriginComp),nameof(RecordEnd)));
        int index=0,start=GenTicks.TicksGame,next=0;
        string aim=null;
        return ()=>{
            int t=GenTicks.TicksGame-start;
            if(spells?.cast!=aim){
                aim=spells?.cast;
                if(aim!=null)log($"Mage {t} aim {aim} at {spells.objectTarget?.def.defName??spells.target?.def.defName??"cell"}");
            }
            while(index<list.Count)log($"Mage {t} release {list[index++]}");
            if(t>=next){
                next=t+60;
                log($"Mage {t} cell {Caster.Position} job {Caster.CurJobDef} health {Caster.health.summaryHealth.SummaryHealthPercent:F2}");
            }
        };
    }
}
