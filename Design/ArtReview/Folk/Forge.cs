using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

// Only staged pawns in the disposable gallery. The preview is applied after saving.
public static class ForgeLook
{
    public static readonly Dictionary<Pawn, string> Trim = new();
    public static void Show(Pawn pawn, bool grey, bool beard)
    {
        string kind = pawn.genes.Xenotype.defName switch
        {
            "RR_Dwarf" => grey ? "Duergar" : "Dwarf",
            "RR_Goblin" => "Goblin",
            "RR_Kobold" => "Kobold",
            _ => null
        };
        if (kind == null) return;
        pawn.story.headType = DefDatabase<HeadTypeDef>.GetNamedSilentFail("Study_RR_" + kind)
            ?? throw new System.InvalidOperationException("Missing study head for " + kind);
        pawn.style.beardDef = BeardDefOf.NoBeard;
        Trim[pawn] = beard || kind is "Goblin" or "Kobold" ? kind : null;
        foreach (var comp in pawn.AllComps)
        {
            var type = comp.GetType();
            if (type.Namespace != "FacialAnimation") continue;
            var part = type.Name.Replace("ControllerComp", "");
            if (part is not ("Head" or "Eyeball" or "Brow" or "Lid" or "Mouth")) continue;
            AccessTools.Property(type, "FaceTypeDefName")?.SetValue(comp, "Study" + kind + part);
            // The irises are painted in color. Do not multiply them by the old human eye tint.
            if (part == "Eyeball")
            {
                AccessTools.Property(type, "FaceColor")?.SetValue(comp, UnityEngine.Color.white);
                AccessTools.Property(type, "FaceSecondColor")?.SetValue(comp, UnityEngine.Color.white);
            }
            AccessTools.Method(type, "SetDirty")?.Invoke(comp, null);
        }
    }
}

public sealed class ForgeTrim : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) =>
        ForgeLook.Trim.TryGetValue(parms.pawn, out var kind) && kind != null &&
        node.Props.texPath == "FolkStudy/" + kind + "/Trim";
}

public sealed class OriginalBrow : PawnRenderSubWorker
{
    public override bool CanDrawNowSub(PawnRenderNode node, PawnDrawParms parms) =>
        !ForgeLook.Trim.ContainsKey(parms.pawn);
}
