using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

// Study only. Keep juvenile bodies, foreign xenotypes and nonstandard meshes intact.
[StaticConstructorOnStartup]
public static class FolkAppearance
{
    static FolkAppearance()
    {
        var harmony = new Harmony("local.folk.appearance");
        if (ModsConfig.IsActive("Nals.FacialAnimation"))
        {
            var controller = AccessTools.TypeByName("FacialAnimation.HeadControllerComp");
            headChoice = controller == null ? null : AccessTools.Property(controller, "FaceType");
            if (headChoice?.CanWrite == true)
            {
                if (ModsConfig.IsActive("UNAGI.FacialAnimation"))
                    earless = GenDefDatabase.GetDefSilentFail(headChoice.PropertyType, "HeadNormal_NoEar");
                earless ??= GenDefDatabase.GetDefSilentFail(headChoice.PropertyType, "StudyElfEarless");
            }
            if (earless != null)
                harmony.Patch(AccessTools.DeclaredMethod(controller, "LoadTextures"),
                    prefix: new HarmonyMethod(typeof(FolkAppearance), nameof(UseEarless)),
                    finalizer: new HarmonyMethod(typeof(FolkAppearance), nameof(RestoreChoice)));
        }
        harmony.Patch(AccessTools.Method(typeof(PawnRenderNodeWorker), "OffsetFor"), postfix: new HarmonyMethod(typeof(FolkAppearance), nameof(Brim)));
        harmony.Patch(AccessTools.Method(typeof(PawnGenerator), "GenerateBodyType"), postfix: new HarmonyMethod(typeof(FolkAppearance), nameof(Generated)));
        harmony.Patch(AccessTools.Method(typeof(Pawn), "SpawnSetup"), postfix: new HarmonyMethod(typeof(FolkAppearance), nameof(Spawned)));
    }

    // Substitute the texture source only during NL's load. Preserve the pawn's saved head.
    static readonly System.Reflection.PropertyInfo headChoice;
    static readonly Def earless;
    public static readonly Dictionary<int, string> EarlessLoads = new();

    static void UseEarless(ThingComp __instance, out Def __state)
    {
        __state = null;
        if (!FolkStudy.Preview || __instance.parent is not Pawn pawn || pawn.genes?.Xenotype?.defName != "RR_Elf")
            return;
        __state = headChoice.GetValue(__instance) as Def;
        if (__state == null)
            return;
        headChoice.SetValue(__instance, earless);
        EarlessLoads[pawn.thingIDNumber] = earless.defName;
    }

    static void RestoreChoice(ThingComp __instance, Def __state)
    {
        if (__state != null)
            headChoice.SetValue(__instance, __state);
    }

    public static void RefreshElf(Pawn pawn)
    {
        if (earless == null || pawn.genes?.Xenotype?.defName != "RR_Elf")
            return;
        var controller = pawn.AllComps.FirstOrDefault(c => c.GetType().FullName == "FacialAnimation.HeadControllerComp");
        if (controller != null)
            AccessTools.Method(controller.GetType(), "SetDirty").Invoke(controller, null);
    }

    static void Brim(PawnRenderNode __0, PawnDrawParms __1, ref Vector3 __result)
    {
        if (__0.apparel?.def.defName != "Apparel_SimpleHelmet")
            return;
        if (ForgeLook.Trim.ContainsKey(__1.pawn))
            __result.z += .115f;
        else if (__1.pawn.story?.headType?.defName is "Study_RR_Orc" or "Study_RR_Goliath" or "Study_RR_OrcF" or "Study_RR_GoliathF")
            __result.z += .10f;
    }

    public static BodyTypeDef Allowed(string race, BodyTypeDef current, Gender gender)
    {
        if (current != BodyTypeDefOf.Female && current != BodyTypeDefOf.Male && current != BodyTypeDefOf.Thin && current != BodyTypeDefOf.Fat && current != BodyTypeDefOf.Hulk)
            return current;
        var standard = gender == Gender.Female ? BodyTypeDefOf.Female : BodyTypeDefOf.Male;
        switch (race)
        {
            case "RR_Elf":
                return current == BodyTypeDefOf.Hulk || current == BodyTypeDefOf.Fat ? standard : current;
            case "RR_Gnome":
            case "RR_Halfling":
                return current == BodyTypeDefOf.Hulk ? standard : current;
            case "RR_Dwarf":
                return current == BodyTypeDefOf.Thin ? standard : current;
            case "RR_Goliath":
            case "RR_Orc":
                return BodyTypeDefOf.Hulk;
            default:
                return current;
        }
    }

    static void Generated(Pawn __0) => Apply(__0, false);
    static void Spawned(Pawn __instance) => Apply(__instance, true);
    public static void Apply(Pawn pawn, bool refresh)
    {
        if (pawn.def != ThingDefOf.Human || pawn.story == null || pawn.genes == null || pawn.DevelopmentalStage != DevelopmentalStage.Adult)
            return;
        string race = pawn.genes.Xenotype?.defName;
        var body = Allowed(race, pawn.story.bodyType, pawn.gender);
        var head = pawn.story.headType;
        if (race is "RR_Orc" or "RR_Goliath")
            head = DefDatabase<HeadTypeDef>.GetNamed("Study_" + race + (pawn.gender == Gender.Female ? "F" : ""));
        if (pawn.story.headType == head && pawn.story.bodyType == body)
            return;
        pawn.story.bodyType = body;
        pawn.story.headType = head;
        if (refresh)
        {
            pawn.Drawer.renderer.SetAllGraphicsDirty();
            PortraitsCache.SetDirty(pawn);
        }
    }
}

public class SpadeTail : PawnRenderNode
{
    public SpadeTail(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree) : base(pawn, props, tree)
    {
    }

    protected override IEnumerable<Graphic> GraphicsFor(Pawn pawn)
    {
        for (int i = 0; i <= 12; i++)
            yield return GraphicDatabase.Get<Graphic_Multi>("FolkStudy/Tail" + i, ShaderFor(pawn), Vector2.one, ColorFor(pawn));
    }
}

public class SpadeMotion : PawnRenderNodeWorker_AttachmentBody
{
    protected override Graphic GetGraphic(PawnRenderNode node, PawnDrawParms parms)
    {
        if (node.Graphics.Count < 13)
            return base.GetGraphic(node, parms);
        var pawn = parms.pawn;
        if (parms.Portrait || parms.dead || parms.facing.IsHorizontal)
            return node.Graphics[6];
        int tick = Find.TickManager.TicksGame;
        var frame = (int)Math.Round(6 + 6 * Math.Sin((tick + pawn.thingIDNumber * 13L) * Math.PI / 90));
        return node.Graphics[frame];
    }
}

public sealed class SkipDuplicateJaw : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) => parms.pawn.story?.headType?.defName is not ("Study_RR_Orc" or "Study_RR_OrcF");
}

public sealed class TailRoot : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) => OriginalFolkArt.Part(parms.pawn, node.gene?.def.defName) == "Tail";
}

// Reveal the core head's own eyes under the gray gene in the static Aasimar preview.
public sealed class GrayEyeOverlay : PawnRenderSubWorker
{
    static readonly bool animated = ModsConfig.IsActive("Nals.FacialAnimation");
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) =>
        !FolkStudy.Preview || animated || parms.pawn.genes?.Xenotype?.defName != "RR_Aasimar";
}

public sealed class NoAnimationEyes : PawnRenderSubWorker
{
    static readonly bool animated = ModsConfig.IsActive("Nals.FacialAnimation");
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms)
    {
        var head = parms.pawn.story?.headType?.defName;
        return !animated && FolkStudy.Preview && head?.StartsWith("Study_RR_") == true &&
            node.Props.texPath == "FolkStudy/" + head.Substring("Study_RR_".Length) + "/StaticEyes";
    }
}
