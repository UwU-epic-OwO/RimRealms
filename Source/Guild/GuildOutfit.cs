using RimWorld;
using Verse;

namespace RimDND;

// Guild parties use tribal pawn templates for their combat verbs and CE ammunition.
// Their outfit belongs to the company even when an encounter lends them a faction.
internal static class GuildOutfit
{
    internal const TechLevel Tech=TechLevel.Medieval;
    internal static void Dress(Pawn pawn,Map map)=>pawn.GetComp<OriginComp>().FitNewAdventurer(company:true,destination:map);
}
