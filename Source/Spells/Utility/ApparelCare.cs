using Verse;

namespace RimDND;

internal static class ApparelCare
{
    internal static void ClearTaint(Pawn pawn)
    {
        if(pawn?.apparel==null)return;
        foreach(var item in pawn.apparel.WornApparel)
            item.WornByCorpse=false;
    }
}
