using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    int regenerationTicks;

    internal void ExposeMending() => Scribe_Values.Look(ref regenerationTicks, "regenerationTicks");

    internal void TickMending(int delta)
    {
        if (regenerationTicks <= 0 || delta <= 0) return;
        if (Caster.Dead) { regenerationTicks = 0; return; }
        int remaining = Math.Max(0, regenerationTicks - delta);
        int pulses = (regenerationTicks + 59) / 60 - (remaining + 59) / 60;
        regenerationTicks = remaining;
        if (pulses > 0 && Caster.Spawned && (RimDndMod.Included(Caster) || Caster is SummonedPawn {LivingSpirit:true})) HealWounds(Caster, pulses);
    }

    static bool WithinPart(BodyPartRecord part, BodyPartRecord root)
    {
        for (; part != null; part = part.parent)
            if (part == root) return true;
        return false;
    }

    static bool Hardware(Hediff h) => h is Hediff_AddedPart or Hediff_Implant ||
        h.def.addedPartProps != null || h.def.countsAsAddedPartOrImplant;

    // Modded replacements may identify themselves as implants without addedPartProps.
    // Treat the entire non-core branch as protected during structural changes.
    internal static bool ProtectedBranch(HediffSet set, BodyPartRecord part) =>
        set.PartOrAnyAncestorHasDirectlyAddedParts(part) ||
        set.hediffs.Any(h => h.Part!=null && Hardware(h) &&
            (WithinPart(h.Part,part) || !h.Part.IsCorePart && WithinPart(part,h.Part)));

    internal static bool NaturalPath(HediffSet set, BodyPartRecord part)
    {
        for (var node = part; node != null; node = node.parent)
            if (set.PartIsMissing(node)) return false;
        // An implant anchored to the torso does not turn the entire body artificial.
        if(set.PartOrAnyAncestorHasDirectlyAddedParts(part))return false;
        foreach(var h in set.hediffs)
            if(h.Part!=null && (h is Hediff_AddedPart || h.def.addedPartProps!=null) &&
                WithinPart(part,h.Part))return false;
        return true;
    }

    // Joe's fuel reactor inherits AddedBodyPartBase on the torso. It powers
    // the frame without replacing the torso or any of its descendants.
    static bool WoundPath(Hediff_Injury wound){
        var set=wound.pawn.health.hediffSet;
        if(NaturalPath(set,wound.Part))return true;
        if(!Creatures.Of(wound.pawn).Warforged)return false;
        for(var node=wound.Part;node!=null;node=node.parent)
            if(set.PartIsMissing(node))return false;
        bool reactor=false;
        foreach(var h in set.hediffs){
            if(h.Part==null || !WithinPart(wound.Part,h.Part) ||
                !(h is Hediff_AddedPart || h.def.addedPartProps!=null))continue;
            if(!h.Part.IsCorePart || h.def.defName!="Joe_InternalReactor_Hediff" ||
                !string.Equals(h.def.modContentPack?.PackageIdPlayerFacing,"JoeOwnage.5eXenos",StringComparison.OrdinalIgnoreCase))return false;
            reactor=true;
        }
        return reactor;
    }

    static bool SafeInjury(Hediff_Injury wound) => wound?.Part != null &&
        wound.def.injuryProps != null && wound.def.everCurableByItem && !Hardware(wound) &&
        wound.Severity > 0 && wound.CanHealNaturally() && WoundPath(wound);

    static BodyPartRecord RegrowthPart(Pawn p)
    {
        var set = p.health.hediffSet;
        foreach (var h in set.hediffs)
        {
            if (h is not Hediff_MissingPart || h.Part?.parent == null || !set.PartIsMissing(h.Part)) continue;
            var tags = h.Part.def.tags;
            if (tags == null || !tags.Any(t => t == BodyPartTagDefOf.ManipulationLimbCore ||
                t == BodyPartTagDefOf.ManipulationLimbSegment || t == BodyPartTagDefOf.ManipulationLimbDigit ||
                t == BodyPartTagDefOf.MovingLimbCore || t == BodyPartTagDefOf.MovingLimbSegment ||
                t == BodyPartTagDefOf.MovingLimbDigit)) continue;
            if (NaturalPath(set,h.Part.parent) && !ProtectedBranch(set,h.Part)) return h.Part;
        }
        return null;
    }

    static bool CanStabilize(Hediff h) => h is Hediff_Injury wound &&
        SafeInjury(wound) && wound.BleedRate > 0 && wound.TendableNow();

    internal bool CanMend(string id, Pawn target)
    {
        if (target == null || target.Dead || !target.Spawned || !Creatures.Of(target).CanHeal) return false;
        if (id is "heal" or "massHeal" && target.health.hediffSet.hediffs.Any(h=>Remedy(id,h)))return true;
        if (id == "spare") return target.health.hediffSet.hediffs.Any(CanStabilize);
        if (id == "regenerate") return target.GetComp<OriginComp>()?.regenerationTicks == 0 &&
            (WorstWound(target) != null || RegrowthPart(target) != null);
        return (id is "word" or "cure" or "massWord" or "massCure" or "heal" or "regenerate" or "massHeal")
            && WorstWound(target) != null;
    }

    internal int MendPriority(Pawn target)
    {
        if (target == null || target.Dead || !target.Spawned || WorstWound(target) == null) return 0;
        float health = target.health.summaryHealth.SummaryHealthPercent;
        if (target.Downed || health < .35f) return 3;
        if (health < .7f || target.health.hediffSet.hediffs.Any(CanStabilize)) return 2;
        return 1;
    }

    int MendAmount(string id)
    {
        int amount = id switch
        {
            "lifePrayer" => 11, "word" => 5, "cure" => 9, "massWord" => 7, "massCure" => 16,
            "heal" => 40, "regenerate" => 18, "massHeal" => 55, _ => 0
        };
        if (amount == 0) return 0;
        int modifier = SpellCastingMod(id);
        bool life = Build.Rank(PathClass.Cleric) >= 3 && Build.Subclass(PathClass.Cleric) == "Life";
        int supreme=life && Build.Rank(PathClass.Cleric)>=17?2*Pages[DivineIndex(id)].rank:0;
        return Math.Max(1, amount + modifier + (life ? 3 : 0) + supreme);
    }

    void BlessedHealer(string id,bool helpedOther){
        if(!helpedOther || !PathIs(PathClass.Cleric,6,"Life") || LostTraining)return;
        int rank=Pages[DivineIndex(id)].rank;
        if(rank>0 && HealWounds(Caster,2+rank))SpellBursts.RestoreAt(Caster,"blessedHealer",audible:false);
    }

    internal void Mend(string id, Pawn target)=>MendInjury(id,target);

    bool MendInjury(string id, Pawn target,int craft=0)
    {
        if (!CanMend(id, target)) return false;
        if (id == "spare")
        {
            // Vanilla shows the treatment and quality only for the first wound in a batch.
            int batchPosition=0;
            foreach (var wound in target.health.hediffSet.hediffs.Where(CanStabilize).ToArray())
                wound.Tended(1f, 1f, batchPosition++);
            return false;
        }
        if(id is "heal" or "massHeal")ClearRemedies(id,target);
        bool healed = HealWounds(target, MendAmount(id)+craft);
        if (id != "regenerate") return healed;
        bool closedWound=healed;
        if (RegrowthPart(target) is BodyPartRecord part &&
            target.health.hediffSet.GetMissingPartFor(part) is Hediff_MissingPart missing && missing.Part == part)
        {
            // The same amputation can leave a marker on every bone and digit.
            // Restrict cleanup to missing-part markers in this hardware-free branch.
            var set=target.health.hediffSet;
            foreach(var marker in set.hediffs.OfType<Hediff_MissingPart>().Where(m=>WithinPart(m.Part,part)).ToArray())
                if(set.hediffs.Contains(marker))target.health.RemoveHediff(marker);
            healed = true;
        }
        if (healed) target.GetComp<OriginComp>().regenerationTicks = 30 * 60;
        return closedWound;
    }
}
