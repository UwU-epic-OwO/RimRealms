using RimWorld;
using UnityEngine;
using Verse;

// The static gallery uses adult AverageBase heads and Core's eye render workers.
// Preserve the gene/implant texture and offsets relative to the native eye.
internal static class StudyEyeFit
{
    static readonly bool animated = ModsConfig.IsActive("Nals.FacialAnimation");

    public static void Align(PawnRenderNode node, PawnDrawParms parms, ref Vector3 offset)
    {
        if (animated || node.Props is not PawnRenderNodeProperties_Eye || parms.facing == Rot4.North)
            return;
        var head = parms.pawn.story?.headType?.defName;
        (int front, int profile, int y) = head switch
        {
            "RR_PilotDragon" => (107,148,122),
            "Study_RR_Gnome" or "Study_RR_Halfling" => (111,153,135),
            "Study_RR_Orc" or "Study_RR_OrcF" or "Study_RR_Goliath" or "Study_RR_GoliathF" => (111,154,133),
            "Study_RR_Dwarf" or "Study_RR_Duergar" => (109,153,132),
            "Study_RR_Goblin" => (109,152,132),
            "Study_RR_Kobold" => (109,144,132),
            _ => (0,0,0)
        };
        if (y == 0) return;
        const float unit = 1.5f / 256;
        bool side = parms.facing != Rot4.South;
        bool left = side ? parms.facing == Rot4.West :
            (node.bodyPart?.woundAnchorTag ?? node.Props.anchorTag) == "RightEye";
        // The lens is off-center in Core's BionicEye plate. Compare the lens
        // itself with the untreated pupil, independently of the outer casing.
        bool bionic = node.hediff?.def.defName == "BionicEye";
        float dx = side ? (profile - 128) * unit - .15f : (128 - front) * unit - .095f;
        if (bionic) dx += side ? -.034f : .018f;
        offset.x += left ? -dx : dx;
        offset.z += (128 - y) * unit + (side ? .09f : .07f);
        if (bionic) offset.z += side ? -.012f : .004f;
    }
}
