using System;
using System.IO;
using HarmonyLib;
using Verse;

// Author tool, deliberately built and loaded separately from the published mod.
namespace RimRealms.LocalPreview;
public sealed class Preview : Mod
{
    static string gif;
    public Preview(ModContentPack pack) : base(pack){
        gif=Path.Combine(pack.RootDir,"Cover.gif");
        new Harmony("local.rimrealms.workshoppreview").Patch(
            AccessTools.Method(typeof(ModMetaData),"GetWorkshopPreviewImagePath"),
            postfix:new HarmonyMethod(typeof(Preview),nameof(SelectCover)));
    }
    static void SelectCover(ModMetaData __instance,ref string __result){
        if(!string.Equals(__instance.PackageId,"rimdnd.attributes",StringComparison.OrdinalIgnoreCase) ||
            __instance.Source!=ContentSource.ModsFolder || string.IsNullOrEmpty(__result))return;
        if(new FileInfo(gif) is {Exists:true,Length:>0 and <1000000})__result=gif;
    }
}
