using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;

namespace RimDND;

// Suspend spawned things at their tick boundary. World time, quests, map services
// and absolute deadlines still progress. Never edit the game's tick counter.
public sealed partial class StillTime : MapComponent
{
    // Keep the common tick path free of per-thing map lookups outside a spell.
    internal const int Duration=12*60;
    static int latest;
    Pawn owner;
    int until;
    Dictionary<Pawn,int> sealedPawns=new();
    public StillTime(Map map):base(map){}
    public override void ExposeData(){
        base.ExposeData();
        ExposeSentences();
        Scribe_References.Look(ref owner,"rrClockOwner");
        Scribe_Values.Look(ref until,"rrClockEnd");
        Scribe_Collections.Look(ref sealedPawns,"rrSealedPawns",LookMode.Reference,LookMode.Value,ref keys,ref values);
        if(Scribe.mode==LoadSaveMode.PostLoadInit){
            sealedPawns??=new();
            if(owner!=null || sealedPawns.Count>0)ClockHooks.RequireTickFilter();
            if(owner!=null)latest=Math.Max(latest,until);
            foreach(int end in sealedPawns.Values)latest=Math.Max(latest,end);
        }
    }
    List<Pawn> keys;
    List<int> values;
    internal void Seal(Pawn p,int deadline){
        ClockHooks.RequireTickFilter();
        sealedPawns[p]=deadline;
        latest=Math.Max(latest,deadline);
    }
    internal static bool TicksNormally(Thing thing){
        if(latest==0)return true;
        if(GenTicks.TicksGame>=latest){latest=0;return true;}
        return thing.Map?.GetComponent<StillTime>()?.Frozen(thing)!=true;
    }
    internal void Free(Pawn p){if(p!=null)sealedPawns.Remove(p);}
    internal static bool MovingInTime(Pawn pawn)=>latest>GenTicks.TicksGame &&
        pawn.Map?.GetComponent<StillTime>()?.owner==pawn;
    internal void Start(Pawn p){
        ClockHooks.RequireTickFilter();
        owner=p;
        until=GenTicks.TicksGame+Duration;
        latest=Math.Max(latest,until);
        CombatFeedback.Play(BattleCue.Freeze,p.DrawPos,map,true);
        CombatFeedback.Play(BattleCue.Drone,p.DrawPos,map);
        MoteMaker.ThrowText(p.DrawPos,map,DisplayText.Get("Time stands still"));
    }
    internal void Interrupt(Pawn actor){
        if(owner==null || actor!=owner)return;
        if(owner.Spawned && owner.Map==map)CombatFeedback.Play(BattleCue.Resume,owner.DrawPos,map,true);
        owner=null;
    }
    internal bool Frozen(Thing t)=>sentences!=null && t is Pawn victim && Condemned(victim) ||
        owner!=null && t!=owner && GenTicks.TicksGame<until ||
        t is Pawn p && sealedPawns.Count>0 && sealedPawns.TryGetValue(p,out int end) && end>GenTicks.TicksGame;
    public override void MapComponentTick(){
        int now=GenTicks.TicksGame;
        if(sentences!=null)FinishSentences(now);
        if(owner!=null){
            if(!owner.Spawned || owner.Map!=map || owner.Downed || owner.Dead || now>=until)Interrupt(owner);
            else if(until-now<Duration && until-now>360 && (until-now)%120==0)
                CombatFeedback.Play(BattleCue.Drone,owner.DrawPos,map);
            else if(until-now<=360 && (until-now)%60==0){
                CombatFeedback.Play((until-now)%120==0?BattleCue.ClockTock:BattleCue.ClockTick,owner.DrawPos,map);
                MoteMaker.ThrowText(owner.DrawPos,map,DisplayText.Get("◷  "+((until-now)/60)+"s"),Color.cyan);
            }
        }
        if(sealedPawns.Count!=0 && now%12==0)
            foreach(var p in new List<Pawn>(sealedPawns.Keys))
                if(!p.Spawned || p.Map!=map || sealedPawns[p]<=now)sealedPawns.Remove(p);
    }
    public override void MapComponentUpdate(){
        if(sentences!=null && Find.CurrentMap==map && !RimWorld.Planet.WorldRendererUtility.WorldRendered)DrawSentences();
        if(owner?.Spawned!=true || Find.CurrentMap!=map || owner.Map!=map)return;
        if(RimWorld.Planet.WorldRendererUtility.WorldRendered)return;
        TimeLens.Draw(map,Mathf.Clamp(until-GenTicks.TicksGame,0,Duration));
        if(!owner.Position.Fogged(map) && !owner.IsPsychologicallyInvisible())
            SpellBursts.Clock(owner.DrawPos,Mathf.Clamp01((until-GenTicks.TicksGame)/(float)Duration));
    }
}

static class ClockHooks
{
    // A Harmony wrapper on every ticking thing has a cost even on quiet maps.
    // Install once on first use (including a loaded spell), never per cast.
    internal static bool Installed { get; private set; }
    internal static void RequireTickFilter(){
        if(Installed)return;
        new Harmony("rimrealms.clock").Patch(AccessTools.Method(typeof(Thing),"DoTick"),
            prefix:new HarmonyMethod(typeof(ClockHooks),nameof(AllowTick)));
        Installed=true;
    }
    static bool AllowTick(Thing __instance)=>StillTime.TicksNormally(__instance);
}
