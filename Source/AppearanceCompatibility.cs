using System;
using HarmonyLib;
using Verse;

namespace RimDND;

// Both mods work on the original human pawn even when its sprite is replaced.
// Leave their settings, caches, component lists and normal apparel untouched.
[StaticConstructorOnStartup]
internal static class AppearanceCompatibility
{
    internal const string Id="rimrealms.appearance";
    internal const string Hands="Mlie.ShowMeYourHands",Face="Nals.FacialAnimation";
    static AppearanceCompatibility(){
        if(ModsConfig.IsActive(Hands))Install(Hands,"ShowMeYourHands.HandDrawer","DrawHandsAfterPawn",
            Type.EmptyTypes,typeof(void),nameof(HandsVisible),true);
        if(ModsConfig.IsActive(Face))Install(Face,"FacialAnimation.DrawFaceGraphicsComp","CheckEnableDrawing",
            new[]{typeof(Pawn)},typeof(bool),nameof(FilterFace),false);
    }

    static void Install(string package,string typeName,string method,Type[] args,Type result,string filter,bool prefix){
        try{
            var type=AccessTools.TypeByName(typeName);
            var target=type==null?null:AccessTools.DeclaredMethod(type,method,args);
            if(target==null || target.ReturnType!=result || target.IsStatic==prefix ||
                !typeof(ThingComp).IsAssignableFrom(type)){
                Log.Warning($"[RimRealms] {package} changed its rendering API. Form overlay filtering is unavailable.");
                return;
            }
            var hook=new HarmonyMethod(typeof(AppearanceCompatibility),filter);
            new Harmony(Id).Patch(target,prefix:prefix?hook:null,postfix:prefix?null:hook);
        }catch(Exception e){
            Log.Warning($"[RimRealms] Could not filter {package} overlays on transformed pawns. {e.Message}");
        }
    }
    internal static bool HandsVisible(ThingComp __instance)=>
        __instance.parent?.GetComp<OriginComp>()?.ReplacesPawnArt!=true;
    static void FilterFace(Pawn __0,ref bool __result){
        if(__result && __0?.GetComp<OriginComp>()?.ReplacesPawnArt==true)__result=false;
    }
}
