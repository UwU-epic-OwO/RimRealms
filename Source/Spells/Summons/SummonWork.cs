using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

// Optional PawnKindDef extension for specialist workers.
public sealed class SummonWork : DefModExtension
{
    public List<WorkTypeDef> specialties = new();

    static int Priority(WorkTypeDef work, SummonWork profile)
    {
        if (profile?.specialties.Contains(work) == true) return 2;
        // Patient and bed rest have no relevant skills either, but lack AllWork.
        if ((work.workTags & WorkTags.AllWork) == 0 || !work.relevantSkills.NullOrEmpty()) return 0;
        if ((work.workTags & WorkTags.Firefighting) != 0) return 1;
        if (work == WorkTypeDefOf.Cleaning) return 4;
        if (work == WorkTypeDefOf.Hauling) return 3;
        return 2;
    }

    internal static void Apply(SummonedPawn pawn)
    {
        var profile = pawn.kindDef.GetModExtension<SummonWork>();
        var settings = pawn.workSettings ??= new Pawn_WorkSettings(pawn);
        settings.EnableAndInitializeIfNotAlreadyInitialized();
        foreach (var work in DefDatabase<WorkTypeDef>.AllDefsListForReading)
            if (!pawn.WorkTypeIsDisabled(work))
                settings.SetPriority(work, pawn.SpiritId=="beast" ? (work==WorkTypeDefOf.Hauling?2:0) : Priority(work, profile));
    }
}
