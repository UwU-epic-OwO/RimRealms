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
        bool phase=GenCommandLine.CommandLineArgPassed("rrphase");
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
            bool colonyChecks=GenCommandLine.CommandLineArgPassed("rrcolonychecks");
            director=Find.CurrentMap.mapPawns.FreeColonistsSpawned.First(p=>p.Awake() &&
                (!colonyChecks || !p.WorkTypeIsDisabled(WorkTypeDefOf.Crafting))).GetComp<OriginComp>();
            if(colonyChecks || GenCommandLine.CommandLineArgPassed("rrtriage")){
                director.FundTestMagic();
                director.PersonalPaused=true;
                ((Pawn)director.parent).drafter.Drafted=true;
                director.ProbeDivine(check);
                if(colonyChecks){
                    director.ProbeRestoration(check);
                    director.ProbeLimbs(check);
                    director.ProbeReturns(check);
                    ((Pawn)director.parent).drafter.Drafted=false;
                    director.ProbeCraft(check);
                    director.ProbeUtility(check);
                    director.ProbeDivinations(check);
                    director.ProbeStructures(check);
                    director.ProbeBoonSpells(check);
                    log("Colony checks complete");
                }else log("Triage complete");
                UnityEngine.Application.Quit();
                return;
            }
            bool adventure=OriginComp.AdventureScene!=null;
            bool arcana=OriginComp.ArcanaScene!=null;
            if(arcana || adventure){
                crowdFrame=director.SetupAdventureReview(check,log,out reviewCenter,out reviewFinish);
                phase=true;
            }else if(GenCommandLine.CommandLineArgPassed("rrworkfilm") || GenCommandLine.CommandLineArgPassed("rrmercyfilm") || GenCommandLine.CommandLineArgPassed("rromensfilm")){
                crowdFrame=director.SetupColonyReview(check,log,out reviewCenter,out reviewFinish);
                phase=true;
            }else if(phase){
                crowdFrame=director.SetupPhaseReview(check,log,out reviewCenter);
                reviewFinish=650;
            }
            else if(corner)reviewMage=director.SetupCorner(check,log,out reviewCenter,out reviewActors,out _);
            else if(box)reviewMage=director.SetupBox(check,log,out reviewCenter,out reviewActors,out _);
            else crowdFrame=director.SetupCrowd(check,log,out reviewCenter,out reviewActors);
            if(reviewMage!=null)releaseTrace=reviewMage.GetComp<OriginComp>().BeginReviewTrace(log);
            reviewStart=tm.TicksGame;
            Find.CameraDriver.SetRootPosAndSize(reviewCenter.ToVector3Shifted(),arcana?5.8f:adventure?5.5f:phase?8f:box?10.5f:corner?9.6f:11f);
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
    internal Action SetupPhaseReview(Action<bool,string> check,Action<string> log,out IntVec3 center){
        var map=Caster.Map;
        var origin=center=PrepareCombatField(map);
        IntVec3 At(int x,int z=0)=>origin+new IntVec3(x,0,z);
        var walls=new List<Building>();
        for(int x=-10;x<=10;x++)for(int z=-4;z<=4;z++){
            bool outer=Math.Abs(x)>4;
            if(!outer || Math.Abs(z)<=1)map.terrainGrid.SetTerrain(At(x,z),outer?TerrainDefOf.Concrete:TerrainDefOf.MetalTile);
            if(!outer && (Math.Abs(x)==4 || Math.Abs(z)==4)){
                var wall=(Building)ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Steel);
                wall.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(wall,At(x,z),map);
                walls.Add(wall);
            }
        }
        var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
            mustBeCapableOfViolence:true,fixedBiologicalAge:24));
        p.equipment.DestroyAllEquipment();
        p.apparel.DestroyAll();
        foreach(var id in new[]{"Apparel_Pants","Apparel_BasicShirt","Apparel_Duster"}){
            var gear=(Apparel)ThingMaker.MakeThing(ThingDef.Named(id),ThingDefOf.Cloth);
            gear.SetColor(new UnityEngine.Color(.24f,.45f,.90f));
            p.apparel.Wear(gear);
        }
        GenSpawn.Spawn(p,At(-9),map);
        p.Rotation=Rot4.East;
        var c=p.GetComp<OriginComp>();
        c.build=AdventurerDraft(PathClass.Wizard,15,true,c.GeneratedScores()?.Scores,"Illusion");
        c.Invalidate();
        c.ProbeLoadout("ethereal");
        p.drafter.Drafted=true;
        c.PersonalPaused=true;
        int step=0,started=GenTicks.TicksGame;
        bool Reached(int x)=>p.Position==At(x) && !p.pather.Moving;
        void Walk(int x)=>p.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto,At(x)));
        return ()=>{
            int t=GenTicks.TicksGame-started;
            if(step==0 && t>=55){
                check(c.BeginSpell("ethereal",7,p),"Begin Etherealness");
                step++;
            }
            if(step==1 && c.HasBoon("ethereal") && t>=160){
                log($"Phase {t} walk to west wall");
                Walk(-6);step++;
            }
            if(step==2 && t>=250 && Reached(-6)){
                check(!p.CanReach(At(-2),Verse.AI.PathEndMode.OnCell,Danger.Deadly),
                    "Normal pathing respects a sealed room");
                check(!c.CanPhaseTo(At(-4)) && !c.CanPhaseTo(At(3)) && c.CanPhaseTo(At(-2)),
                    "Reject solid and distant destinations, accept a clear interior");
                c.PhaseTo(At(-2));log($"Phase {t} enter");
                check(p.Position==At(-2) && !p.pather.Moving,"Cross west wall and clear movement");
                step++;
            }
            if(step==3 && t>=315){Walk(2);step++;}
            if(step==4 && t>=410 && Reached(2)){
                check(c.CanPhaseTo(At(6)),"Walk inside then find east exit");
                c.PhaseTo(At(6));log($"Phase {t} exit");
                check(p.Position==At(6),"Cross east wall");step++;
            }
            if(step==5 && t>=472){Walk(9);step++;}
            if(step==6 && Reached(9)){
                check(walls.All(w=>w.Spawned && w.HitPoints==w.MaxHitPoints) && c.HasBoon("ethereal") &&
                    c.spells.Used(7)==1,"Normal movement resumed after two steps, intact walls, one slot spent");
                step++;
            }
            if(t>=635 && step<7)check(false,$"Phase stage {step}, pos {p.Position-origin}, job {p.CurJob}, cast {c.spells?.cast}");
        };
    }
    internal Action BeginReviewTrace(Action<string> log){
        var h=new Harmony("rimrealms.test.liverelease");
        var list=new List<string>(); records=new(){{this,list}};
        var method=AccessTools.Method(typeof(OriginComp),"ReleaseSpell");
        h.Patch(method,prefix:new HarmonyMethod(typeof(OriginComp),nameof(RecordStart)),
            postfix:new HarmonyMethod(typeof(OriginComp),nameof(RecordEnd)));
        int index=0,start=GenTicks.TicksGame,next=0;
        log($"Mage entry armor={Armored} slots1={SlotsLeft(1)}");
        int shieldAt=0;
        string aim=null;
        return ()=>{
            int t=GenTicks.TicksGame-start;
            if(spells!=null && spells.shieldReady>shieldAt){
                shieldAt=spells.shieldReady;
                log($"Mage {t} reaction shield remaining={spells.shield} slots1={SlotsLeft(1)}");
            }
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
