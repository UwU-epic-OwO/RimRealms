using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

internal sealed partial class GuildErrand
{
    static string Food(int units)=>units==4?"MealSurvivalPack":"Pemmican";
    internal static bool Ration(Thing t)=>t?.def.defName is "MealSurvivalPack" or "Pemmican";
    internal void Register(Thing t){
        if(Ration(t))cargo[t.thingIDNumber]=t.stackCount;
    }
    internal int Portion(Thing t)=>t!=null && cargo.TryGetValue(t.thingIDNumber,out var n)?Math.Min(n,t.stackCount):0;
    internal void MoveFood(Thing from,Thing to,int count){
        if(from==to || !cargo.TryGetValue(from.thingIDNumber,out var eligible))return;
        int moved=Math.Min(eligible,count);
        if(moved<=0)return;
        if(moved==eligible)cargo.Remove(from.thingIDNumber);
        else cargo[from.thingIDNumber]=eligible-moved;
        cargo.TryGetValue(to.thingIDNumber,out var old);
        cargo[to.thingIDNumber]=old+moved;
    }

    bool ReadyFood(GuildErrandPost post,Pawn worker,Thing stack,int units){
        if(stack?.Destroyed!=false || stack.def.defName!=Food(units) || Portion(stack)==0)return false;
        if(worker.inventory.innerContainer.Contains(stack) || worker.carryTracker.CarriedThing==stack)return true;
        return stack.Map==post.Map && !stack.IsForbidden(worker) && worker.CanReserve(stack) &&
            stack.Position.AdjacentTo8WayOrInside(post.Position) && GenSight.LineOfSight(post.Position,stack.Position,post.Map,true);
    }

    internal List<LocalTargetInfo> CargoAt(GuildErrandPost post,Pawn pawn,int units){
        var stacks=new List<LocalTargetInfo>();
        int left=units;
        foreach(var stack in pawn.inventory.innerContainer.Concat(new[]{pawn.carryTracker.CarriedThing})
            .Concat(GenAdj.AdjacentCellsAndInside.SelectMany(d=>(post.Position+d).GetThingList(post.Map))).Distinct()){
            if(!ReadyFood(post,pawn,stack,units))continue;
            stacks.Add(stack);
            left-=Portion(stack);
            if(left<=0)return stacks;
        }
        return null;
    }

    bool Deliver(GuildErrandPost post,Pawn p,Job order){
        int units=order.count;
        if(units is not (4 or 40) || order.targetQueueB==null)return false;
        var stacks=order.targetQueueB.Select(t=>t.Thing).Distinct().ToArray();
        if(stacks.Any(t=>!ReadyFood(post,p,t,units)) || stacks.Sum(Portion)<units)return false;
        foreach(var stack in stacks){
            int use=Math.Min(units,Portion(stack));
            var food=stack.SplitOff(use);
            cargo.Remove(food.thingIDNumber);
            food.Destroy();
            units-=use;
            if(units==0)break;
        }
        return true;
    }
}

// The portal receives loose cargo before dropping it. A traveller's inventory
// crosses intact. Keep credits with the transferred units through splits and
// merges, including a merge into provisions already lying inside the watch.
[StaticConstructorOnStartup]
internal static class WatchCargo
{
    static WatchCargo(){
        var h=new Harmony("rimrealms.guild.watch");
        h.Patch(AccessTools.Method(typeof(MapPortal),nameof(MapPortal.Notify_ThingAdded)),
            postfix:new HarmonyMethod(typeof(WatchCargo),nameof(Arrive)));
        h.Patch(AccessTools.Method(typeof(Thing),nameof(Thing.SplitOff)),
            postfix:new HarmonyMethod(typeof(WatchCargo),nameof(Split)));
        h.Patch(AccessTools.Method(typeof(Thing),nameof(Thing.TryAbsorbStack)),
            prefix:new HarmonyMethod(typeof(WatchCargo),nameof(BeforeMerge)),
            postfix:new HarmonyMethod(typeof(WatchCargo),nameof(AfterMerge)));
    }

    static GuildErrand Active=>Current.Game?.GetComponent<GuildLedger>()?.errand is {kind:GuildJob.Watch} e?e:null;
    static void Arrive(MapPortal __instance,Thing __0){
        if(__instance is not GuildStair stair || Active is not GuildErrand e)return;
        var g=GuildLedger.CurrentLedger;
        if(g.stage!=GuildStage.Assault || !(g.missionGate==stair ||
            g.missionGate==null && g.site!=null && g.site.Map==stair.Map))return;
        if(__0 is Pawn p){
            if(p.Faction!=Faction.OfPlayer || p is SummonedPawn)return;
            if(p.inventory!=null)foreach(var t in p.inventory.innerContainer)e.Register(t);
            e.Register(p.carryTracker?.CarriedThing);
        }else e.Register(__0);
    }

    static void Split(Thing __instance,Thing __result){
        if(__instance!=__result && GuildErrand.Ration(__instance))Active?.MoveFood(__instance,__result,__result.stackCount);
    }
    static void BeforeMerge(Thing __instance,out int __state)=>__state=GuildErrand.Ration(__instance)?__instance.stackCount:-1;
    static void AfterMerge(Thing __instance,Thing __0,int __state){
        if(__state>=0 && __instance.stackCount>__state)Active?.MoveFood(__0,__instance,__instance.stackCount-__state);
    }
}
