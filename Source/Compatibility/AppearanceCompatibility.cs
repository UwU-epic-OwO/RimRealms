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
        // RimWorld attaches queued root children *after* CompRenderNodes has
        // run. Keep late apparel, cosmetics and gene overlays with the hidden
        // body before the tree records each node's ancestors.
        try{
            var target=AccessTools.DeclaredMethod(typeof(PawnRenderTree),"InitializeAncestors",Type.EmptyTypes);
            if(target==null || target.IsStatic || target.ReturnType!=typeof(void))
                Log.Warning("[RimRealms] Late appearance overlays cannot be filtered on this game version.");
            else new Harmony(Id).Patch(target,prefix:new HarmonyMethod(typeof(AppearanceCompatibility),nameof(GroupLateOverlays)));
        }catch(Exception e){
            Log.Warning($"[RimRealms] Could not filter late appearance overlays. {e.Message}");
        }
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
    internal static void GroupLateOverlays(PawnRenderTree __instance){
        var root=__instance.rootNode;
        var children=root?.children;
        if(children==null || children.Length<3 || children[0] is not BorrowedBodyNode)return;
        int i=1;
        while(i<children.Length && children[i] is BorrowedBodyNode)i++;
        if(i>=children.Length-1 || children[i]?.Props?.workerClass!=typeof(HiddenBodyWorker))return;
        var hidden=children[i];
        var late=new PawnRenderNode[children.Length-i-1];
        Array.Copy(children,i+1,late,0,late.Length);
        foreach(var node in late)if(node!=null)node.parent=hidden;
        hidden.AddChildren(late);
        Array.Resize(ref root.children,i+1);
    }
    // Hands draw outside the atlas. Rendering them on top of a composited
    // likeness would leave opaque, unblurred hands floating in the world.
    internal static bool HandsVisible(ThingComp __instance)=>
        __instance.parent?.GetComp<OriginComp>() is not OriginComp c ||
        !(c.ReplacesPawnArt || c.CompositePortrait || MartialPose.FreeHands(__instance.parent as Pawn));
    static void FilterFace(Pawn __0,ref bool __result){
        if(__result && __0?.GetComp<OriginComp>()?.ReplacesPawnArt==true)__result=false;
    }
}
