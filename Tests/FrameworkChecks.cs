using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Verse;

namespace RimDND;

// Development probe only. VEF is optional in both builds.
internal static class FrameworkChecks
{
    // Observe one pawn only. Run in the isolated process that exits after ConditionTest.
    static Pawn walker;
    static int steps,invalid;
    internal static void ObserveSteps(Pawn pawn){
        var assembly=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="0Harmony");
        var api=assembly.GetType("HarmonyLib.Harmony",true);
        var descriptor=assembly.GetType("HarmonyLib.HarmonyMethod",true);
        var harmony=Activator.CreateInstance(api,"rimrealms.tests.movement");
        var target=pawn.pather.GetType().GetMethod("TryEnterNextPathCell",BindingFlags.NonPublic|BindingFlags.Instance);
        object Hook(string name)=>Activator.CreateInstance(descriptor,
            typeof(FrameworkChecks).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static));
        walker=pawn;
        api.GetMethod("Patch",new[]{typeof(MethodBase),descriptor,descriptor,descriptor,descriptor})
            .Invoke(harmony,new[]{target,Hook(nameof(Before)),Hook(nameof(After)),null,null});
    }
    static void Before(Pawn ___pawn,out IntVec3 __state)=>__state=___pawn.Position;
    static void After(Pawn ___pawn,IntVec3 __state){
        if(___pawn!=walker || __state==walker.Position)return;
        if(!__state.AdjacentTo8WayOrInside(walker.Position) || walker.GetComp<OriginComp>().Controlled(Condition.Restrained))invalid++;
        steps++;
    }
    internal static void VerifySteps(Action<bool,string> check){
        if(walker!=null)check(steps>0 && invalid==0,$"Observed {steps} ordinary steps, {invalid} unexpected transitions");
    }
    internal static void Verify(Action<bool,string> check,Action<string> report){
        var order=LoadedModManager.RunningModsListForReading.Select(m=>m.PackageId.ToLowerInvariant()).ToList();
        report("Load order "+string.Join(" > ",order));
        int harmony=order.IndexOf("brrainz.harmony"),core=order.IndexOf("ludeon.rimworld"),
            vef=order.IndexOf("oskarpotocki.vanillafactionsexpanded.core");
        int rr=order.IndexOf("rimdnd.attributes");
        check(harmony>=0 && harmony<core && core<rr && (vef<0 || core<vef && vef<rr),"Framework load order");
        check((OptionalShields.Physical!=null)==(vef>=0) && (OptionalShields.Bubble!=null)==(vef>=0),"Optional VEF shield types");
        var assemblies=AppDomain.CurrentDomain.GetAssemblies();
        foreach(string name in new[]{"0Harmony","HarmonyMod"}){
            var asm=assemblies.Single(a=>a.GetName().Name==name);
            report("Loaded "+asm.GetName().FullName);
        }
        var api=assemblies.Single(a=>a.GetName().Name=="0Harmony").GetType("HarmonyLib.Harmony",true);
        var methods=((IEnumerable<MethodBase>)api.GetMethod("GetAllPatchedMethods",Type.EmptyTypes).Invoke(null,null)).ToArray();
        check(methods.Length>0,"Harmony patches active");
        report("Patched methods "+methods.Length);
        foreach(var m in methods.Where(m=>m.DeclaringType?.Name is "Pawn_PathFollower" or "Pawn_HealthTracker" or
            "Verb_MeleeAttack" or "Projectile" or "Verb_LaunchProjectile" or "Pawn" or "Verb" or "Ability" or
            "Pawn_JobTracker" or "MentalStateHandler" or "Page_ConfigureStartingPawns" or "Thing" or "StunHandler")){
            var patches=api.GetMethod("GetPatchInfo",new[]{typeof(MethodBase)}).Invoke(null,new object[]{m});
            var owners=patches?.GetType().GetProperty("Owners")?.GetValue(patches) as IEnumerable<string>;
            report($"Patched {m.DeclaringType.Name}.{m.Name}  {string.Join(", ",owners??Array.Empty<string>())}");
        }
    }
}
