using System.Collections.Generic;
using RimWorld;
using Verse;
using C = RimDND.PathClass;

namespace RimDND;

// Keep only potential aura sources. The map owns the cache, so references never cross saves.
public sealed class PaladinAuras : MapComponent
{
    readonly List<OriginComp> sources = new();
    // Trickery projections begin and end between paladin refreshes. Track
    // their owners at cast/spawn time, never save or cache the final bonus.
    internal readonly List<OriginComp> Projections = new();
    int refreshAt;
    public PaladinAuras(Map map) : base(map) { }
    internal List<OriginComp> Sources()
    {
        if (GenTicks.TicksGame >= refreshAt)
        {
            refreshAt = GenTicks.TicksGame + 250;
            sources.Clear();
            foreach (var pawn in map.mapPawns.AllPawnsSpawned)
                if (pawn.GetComp<OriginComp>() is OriginComp comp && comp.Active && comp.Build.Rank(C.Paladin) >= 6)
                    sources.Add(comp);
        }
        return sources;
    }
}

public sealed partial class OriginComp
{
    int deflectReady, zealReady, openerReady;

    public static string ReactionText(C c,string subclass,int rank) => (c,subclass,rank) switch
    {
        (C.Monk,_,3) => "Deflect Attacks blocks 15 + Monk rank + positive DEX modifier in damage from a physical hit every 6 seconds.",
        (C.Rogue,"Assassin",3) => "Your first physical hit on a hostile pawn deals 40% more damage. Rearms after 15 seconds without landing another hostile physical hit.",
        (C.Ranger,"Beast Master",3) => "Your chosen companion takes 20% less attack damage within 12 cells while you are ready.",
        (C.Paladin,_,6) => "You and allied colony pawns within 6 cells take 10% less attack damage. Multiple copies do not stack.",
        (C.Paladin,_,18) => "Paladin auras reach allies within 12 cells.",
        _ => ""
    };

    void ExposeReactions()
    {
        ExposePaths();
        Scribe_Values.Look(ref deflectReady,"rimDndDeflectReady");
        Scribe_Values.Look(ref zealReady,"rimDndZealReady");
        Scribe_Values.Look(ref openerReady,"rimDndOpenerReady");
    }

    // Evaluated only on incoming hits. No aura stat queries, periodic map scans or nested damage events.
    float AllyProtection()
    {
        if (Caster.Faction != Faction.OfPlayer) return 1;
        float f = 1;
        if(GuardedCompanion)f=.8f;
        if(HasAura(6))return f*.9f;
        return f;
    }

    void ReactToHit(ref DamageInfo hit,ref bool absorbed)
    {
        float amount = hit.Amount;
        absorbed = amount <= 0;
        if (!absorbed) amount *= AllyProtection();
        if (amount != hit.Amount) hit.SetAmount(amount);
    }
}
