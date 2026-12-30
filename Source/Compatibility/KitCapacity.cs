using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// CE retains its original gun, loaded magazine, reserves, backpacks and belts.
// Rebuild CE's own caches on both commit and rollback.
internal sealed class KitCapacity
{
    static readonly Type inventory=ExtendedCombat.Enabled?AccessTools.TypeByName("CombatExtended.CompInventory"):null;
    static object Bag(Pawn p)=>inventory==null?null:p.AllComps.FirstOrDefault(c=>inventory.IsInstanceOfType(c));
    static float Read(object bag,string name)=>Convert.ToSingle(bag.GetType().GetProperty(name)?.GetValue(bag));
    static int Rounds(Pawn p){
        var mag=ArtificerReload.Magazine(p.equipment?.Primary);
        return mag==null?0:Convert.ToInt32(mag.GetType().GetProperty("CurMagCount")?.GetValue(mag));
    }
    internal static void Refresh(Pawn p){
        if(Bag(p) is object bag)inventory.GetMethod("UpdateInventory",Type.EmptyTypes)?.Invoke(bag,null);
    }
    readonly float weight,bulk,speed;
    readonly int rounds;
    readonly (Thing item,int n)[] carried;
    readonly Apparel[] shields;
    KitCapacity(Pawn p){
        Refresh(p);
        shields=p.apparel.WornApparel.Where(OptionalShields.IsPhysical).ToArray();
        if(Bag(p) is not object bag)return;
        weight=Math.Max(0,Read(bag,"currentWeight")-Read(bag,"capacityWeight"));
        bulk=Math.Max(0,Read(bag,"currentBulk")-Read(bag,"capacityBulk"));
        speed=Read(bag,"moveSpeedFactor");
        rounds=Rounds(p);
        carried=p.inventory.innerContainer.Select(t=>(t,t.stackCount)).ToArray();
    }
    internal static KitCapacity Capture(Pawn p)=>new(p);
    internal bool Accepts(Pawn p){
        Refresh(p);
        if(shields.Any(a=>!OptionalShields.IsPhysical(a)) || p.GetStatValue(StatDefOf.MoveSpeed)<=0)return false;
        if(!ExtendedCombat.Enabled)return true;
        return Bag(p) is object bag && carried!=null && rounds==Rounds(p) &&
            carried.All(t=>p.inventory.innerContainer.Contains(t.item) && t.item.stackCount==t.n) &&
            Read(bag,"currentWeight")<=Read(bag,"capacityWeight")+weight+.01f &&
            Read(bag,"currentBulk")<=Read(bag,"capacityBulk")+bulk+.01f &&
            Read(bag,"moveSpeedFactor")>=speed*.8f;
    }
}
