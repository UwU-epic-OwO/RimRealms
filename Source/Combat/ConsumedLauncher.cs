using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// A one-use launcher consumes itself on equipment loss after its first
// shot. A normal drop would then try to spawn that same destroyed item.
[StaticConstructorOnStartup]
static class ConsumedLauncher
{
    static readonly AccessTools.FieldRef<Verb,int> Remaining=AccessTools.FieldRefAccess<Verb,int>("burstShotsLeft");
    static ConsumedLauncher(){
        new Harmony("rimrealms.launcher").Patch(AccessTools.Method(typeof(Pawn_EquipmentTracker),
            nameof(Pawn_EquipmentTracker.TryDropEquipment)),prefix:new HarmonyMethod(typeof(ConsumedLauncher),nameof(BeforeDrop)));
    }
    static bool BeforeDrop(Pawn_EquipmentTracker __instance,ThingWithComps __0,ref ThingWithComps __1,IntVec3 __2,ref bool __result){
        if(!__2.IsValid || __0==null || __0!=__instance.Primary ||
            __0.TryGetComp<CompEquippable>()?.PrimaryVerb is not Verb_ShootOneUse verb ||
            verb.GetType()!=typeof(Verb_ShootOneUse) || !verb.Bursting || Remaining(verb)>=verb.BurstShotCount)return true;
        __instance.Remove(__0);
        if(!__0.Destroyed)__0.Destroy();
        __1=null;
        __result=true;
        return false;
    }
}
