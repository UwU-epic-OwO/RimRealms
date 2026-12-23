using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

// Color only what the player sees. The underlying pigmentation genes, dyes
// and player edits remain available after reverting or disabling the palette.
public sealed partial class OriginComp
{
    internal bool naturalColors;
    Color baseHair,baseSkin;
    internal bool HasPalette=>chosenPath!=null && Heritage.NativeEnabled && Caster.def==ThingDefOf.Human &&
        Longevity.Native(Caster.genes?.Xenotype) && (chosenFamily,Caster.genes.Xenotype.defName) is
        ("Elf","RR_Elf") or ("Dragonborn","RR_Dragonborn") or ("Tiefling","RR_Tiefling");
    void RememberColors(){
        if(Caster.story==null || !Longevity.Native(Caster.genes?.Xenotype))return;
        baseHair=Caster.story.HairColor;
        baseSkin=Caster.story.SkinColor;
    }
    internal void RefreshPalette(){
        if(Caster.story==null)return;
        Caster.Drawer?.renderer?.SetAllGraphicsDirty();
        PortraitsCache.SetDirty(Caster);
    }
    internal Color Palette(bool hair,Color original){
        if(!HasPalette || HasForm)return original;
        (int skin,int locks)=(chosenFamily,chosenPath) switch{
            ("Elf","Drow")=>(0x554966,0xebeaf4),
            ("Elf","Wood")=>(0xb47b54,0x56372a),
            ("Elf","High")=>(0xedd0ab,0xe5c582),
            ("Tiefling","Chthonic")=>(0x79628d,0xd4c6de),
            ("Tiefling","Infernal")=>(0xa24840,0x332126),
            ("Tiefling","Abyssal")=>(0x526d87,0x182738),
            ("Dragonborn",_)=>(chosenPath switch{
                "Red"=>0xb34230,"Blue"=>0x3867a9,"White"=>0xd6e4ee,"Green"=>0x528657,
                "Black"=>0x353839,"Gold"=>0xd4a241,"Silver"=>0xa8b7cc,"Bronze"=>0x986338,
                "Copper"=>0xbd6847,"Brass"=>0xb79755,_=>0
            },0),
            _=>(0,0)
        };
        int rgb=hair?locks:skin;
        if(rgb==0)return original;
        Color tint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        // Some renderers feed the displayed color back into the story tracker.
        // Keep the last untinted input, including changes from styling stations.
        ref Color saved=ref (hair?ref baseHair:ref baseSkin);
        // Scribe rounds color channels to three decimals on disk.
        if(Mathf.Abs(original.r-tint.r)>.001f || Mathf.Abs(original.g-tint.g)>.001f ||
            Mathf.Abs(original.b-tint.b)>.001f)saved=original;
        return naturalColors && saved.a>0?saved:tint;
    }
}

[StaticConstructorOnStartup]
internal static class LineageColors
{
    static LineageColors(){
        if(!Heritage.NativeEnabled)return;
        var h=new Harmony("rimrealms.lineagecolors");
        foreach(string property in new[]{"SkinColor","HairColor"})
            h.Patch(AccessTools.PropertyGetter(typeof(Pawn_StoryTracker),property),
                postfix:new HarmonyMethod(typeof(LineageColors),property));
    }
    static void SkinColor(Pawn ___pawn,ref Color __result){
        if(___pawn?.def==ThingDefOf.Human && ___pawn.GetComp<OriginComp>() is {} c)__result=c.Palette(false,__result);
    }
    static void HairColor(Pawn ___pawn,ref Color __result){
        if(___pawn?.def==ThingDefOf.Human && ___pawn.GetComp<OriginComp>() is {} c)__result=c.Palette(true,__result);
    }
}
