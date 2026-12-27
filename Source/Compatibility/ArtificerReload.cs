using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Verse;
using Verse.AI;

namespace RimDND;

// Optional CE adapter. Limit the job to detachable magazines. The provider keeps
// its own ammo choice, reservations, inventory bookkeeping and failure handling.
[StaticConstructorOnStartup]
internal static class ArtificerReload
{
    static readonly Type ammo;
    static readonly PropertyInfo count,size;
    static readonly FieldInfo single;
    internal static readonly bool Supported;
    static ArtificerReload(){
        if(!ExtendedCombat.Enabled)return;
        var driver=AccessTools.TypeByName("CombatExtended.JobDriver_Reload");
        var props=AccessTools.TypeByName("CombatExtended.CompProperties_AmmoUser");
        ammo=AccessTools.TypeByName("CombatExtended.CompAmmoUser");
        if(driver==null || props==null || ammo==null)return;
        var build=AccessTools.DeclaredMethod(driver,"MakeNewToils");
        var finish=AccessTools.DeclaredMethod(driver,"DoReload");
        size=AccessTools.Property(ammo,"MagSize");
        count=AccessTools.Property(ammo,"CurMagCount");
        single=AccessTools.Field(props,"reloadOneAtATime");
        if(build?.ReturnType!=typeof(IEnumerable<Toil>) || finish==null || size==null || count==null || single==null)return;
        var h=new Harmony("rimrealms.industry.ce.reload");
        HarmonyMethod Hook(string name)=>new(typeof(ArtificerReload),name);
        h.Patch(build,postfix:Hook(nameof(Toils)));
        h.Patch(finish,prefix:Hook(nameof(Before)),postfix:Hook(nameof(After)));
        Supported=true;
    }
    internal static ThingComp Magazine(ThingWithComps w){
        if(!Supported || w?.def.IsRangedWeapon!=true)return null;
        var mag=w.AllComps.FirstOrDefault(c=>ammo.IsInstanceOfType(c));
        return mag!=null && single.GetValue(mag.props) is false && (int)size.GetValue(mag)>1?mag:null;
    }
    static ThingWithComps Weapon(JobDriver driver)=>driver.job?.targetB.Thing is ThingWithComps w &&
        w.GetComp<WorkTune>()?.Bearing(Adjustment.Reload)==true?w:null;
    static void Toils(JobDriver __instance,ref IEnumerable<Toil> __result)=>__result=Adjust(__instance,__result);
    static IEnumerable<Toil> Adjust(JobDriver driver,IEnumerable<Toil> steps){
        foreach(var toil in steps){
            if(toil.defaultCompleteMode==ToilCompleteMode.Delay && toil.defaultDuration>0 && Magazine(Weapon(driver))!=null)
                toil.defaultDuration=Math.Max(1,(int)Math.Ceiling(toil.defaultDuration/1.2));
            yield return toil;
        }
    }
    static void Before(JobDriver __instance,out (ThingComp mag,int rounds) __state){
        var m=Magazine(Weapon(__instance));
        __state=(m,m==null?0:(int)count.GetValue(m));
    }
    static void After((ThingComp mag,int rounds) __state){
        if(__state.mag!=null && (int)count.GetValue(__state.mag)>__state.rounds)
            __state.mag.parent.GetComp<WorkTune>().Spend(1);
    }
}
