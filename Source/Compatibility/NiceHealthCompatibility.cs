using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace RimDND;

// Nice Health Tab can replace the whole health card or just the hediff
// listing. Hook only its medical list, leaving the doll and orders alone.
internal static class NiceHealthCompatibility
{
    internal static void Install(){
        var harmony=new Harmony("rimrealms.health.nice");
        try{
            var table=AccessTools.TypeByName("NiceHealthTab.BodyPartTableWidget");
            var draw=table==null?null:AccessTools.DeclaredMethod(table,"Draw",Type.EmptyTypes);
            if(draw!=null && !draw.IsStatic && draw.ReturnType==typeof(void) &&
               AccessTools.Field(table,"Pawn")?.FieldType==typeof(Pawn) &&
               AccessTools.Field(table,"Geometry") is {FieldType:var rect,IsInitOnly:false} && rect==typeof(Rect))
                harmony.Patch(draw,prefix:new HarmonyMethod(typeof(NiceHealthCompatibility),nameof(BeforeTable)),
                    finalizer:new HarmonyMethod(typeof(NiceHealthCompatibility),nameof(RestoreTable)));
            else Log.Warning("[RimRealms] Nice Health Tab table changed. Use All effects on the character sheet.");
        }catch(Exception e){Log.Warning("[RimRealms] Nice Health Tab table hook unavailable. "+e.Message);}
        try{
            var legacy=AccessTools.TypeByName("NiceHealthTab.DollDrawer");
            var list=legacy==null?null:AccessTools.DeclaredMethod(legacy,"ListAllHediffs",new[]{typeof(Pawn),typeof(Rect)});
            if(list!=null)harmony.Patch(list,prefix:new HarmonyMethod(typeof(NiceHealthCompatibility),nameof(BeforeLegacy)));
        }catch(Exception e){Log.Warning("[RimRealms] Nice Health Tab legacy list hook unavailable. "+e.Message);}
    }

    // The renderer reuses this widget. Restore its allocated geometry even
    // if drawing exits early, so each repaint starts with the full height.
    static void BeforeTable(Pawn ___Pawn,ref Rect ___Geometry,out Rect? __state){
        __state=___Geometry;
        HealthEffects.Draw(ref ___Geometry,___Pawn);
    }
    static void RestoreTable(ref Rect ___Geometry,Rect? __state){
        if(__state.HasValue)___Geometry=__state.Value;
    }
    static void BeforeLegacy(Pawn __0,ref Rect __1)=>HealthEffects.Draw(ref __1,__0);
}
