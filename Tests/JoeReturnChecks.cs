using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void CheckJoeReturn(Action<bool,string> check,Pawn war,Pawn undead){
        // The provider can migrate the soul on death. Check the same gate used
        // at targeting and release without provoking that migration here.
        string[] returns={"revivify","raise","resurrect","reincarnate","trueReturn"};
        check(returns.Concat(new[]{"clone","animate","createUndead","repose"}).All(id=>!CorpseEligible(id,undead)) &&
            !SoulTarget("clone",undead),"Joe undead retain provider ownership of their soul");
        var kind=war.genes.Xenotype;
        var genes=war.genes.GenesListForReading.Select(g=>g.def).ToArray();
        var identity=war.GetComp<OriginComp>();
        var arm=war.RaceProps.body.AllParts.First(b=>b.def==BodyPartDefOf.Arm && !war.health.hediffSet.PartIsMissing(b));
        var bionic=war.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicArm"),arm);
        war.Kill(null);
        var body=war.Corpse;
        check(body?.Spawned==true && returns.All(id=>ReturnCandidate(id,body)) && ReturnCandidate("repose",body),
            "Warforged corpse accepts ordinary return tiers and Gentle Repose");
        check(!ReturnCandidate("animate",body) && !ReturnCandidate("createUndead",body) &&
            !body.GetComp<ReposeComp>().Bind(Caster),"Warforged cannot become a thrall");
        check(ReturnPlan(war,true,out var parts) && RebuildBody(war,parts) &&
            !war.Dead && war.Spawned && war.Faction==Faction.OfPlayer && war.GetComp<OriginComp>()==identity &&
            war.genes.Xenotype==kind && genes.All(g=>war.genes.GenesListForReading.Any(h=>h.def==g)) &&
            war.health.hediffSet.hediffs.Contains(bionic),"Warforged return preserves pawn, xenotype, genes and bionic arm");
    }
}
