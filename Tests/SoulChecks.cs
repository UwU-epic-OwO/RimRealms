using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeSouls(Action<bool,string> check){
        check(DivineIndex("clone")>=0 && DivineIndex("magicJar")>=0 && Concentration("magicJar") &&
            CanRetry("magicJar") && SaveAbility("magicJar")==Ability.CHA,"Soul spell registration");
        var map=Caster.Map;
        var queue=map.GetComponent<CloneReturns>();
        check(queue!=null,"Clone map queue registered");
        var sample=PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist,Faction.OfPlayer,map.Tile);
        var near=GenAdj.CellsAdjacent8Way(Caster).First(c=>c.Standable(map) && c.GetFirstPawn(map)==null && !c.Fogged(map));
        sample.health.Reset();
        GenSpawn.Spawn(sample,near,map);
        try{
            var subject=sample.GetComp<OriginComp>();
            var jacket=(Apparel)ThingMaker.MakeThing(ThingDefOf.Apparel_Parka,ThingDefOf.Cloth);
            sample.apparel.Wear(jacket);
            check(!SoulTarget("magicJar",sample),"Magic Jar refuses allies");
            var arms=sample.RaceProps.body.AllParts.Where(x=>x.def==BodyPartDefOf.Arm).ToArray();
            var implant=sample.health.AddHediff(DefDatabase<HediffDef>.GetNamed("BionicArm"),arms[0]);
            sample.health.AddHediff(HediffDefOf.MissingBodyPart,arms[1]);
            subject.cloneBound=true;
            var anchor=GenRadial.RadialCellsAround(Caster.Position,8,false).First(c=>c.InBounds(map) &&
                c.Standable(map) && !c.Fogged(map) && c.GetFirstPawn(map)==null && !c.ContainsStaticFire(map) && !near.InHorDistOf(c,3));
            subject.cloneMap=map.uniqueID;
            subject.cloneAnchor=anchor;
            check(!SoulTarget("clone",sample),"No double Clone");
            sample.Kill(null);
            check(sample.Dead && sample.Corpse?.Spawned==true && !subject.cloneBound,"Clone defers resurrection until after death");
            queue.ResolveDue(PowerTick+59);
            check(sample.Dead,"Clone waits for corpse processing");
            queue.ResolveDue(PowerTick+60);
            check(!sample.Dead && sample.Spawned && sample.Map==map && !jacket.WornByCorpse &&
                sample.apparel.WornApparel.Count(a=>a==jacket)==1,"Clone restores the original pawn and coat once");
            check(sample.Position==anchor && sample.health.hediffSet.hediffs.Contains(implant) &&
                !sample.health.hediffSet.PartIsMissing(arms[1]),"Clone returns at anchor with implant and regenerated natural arm");
            sample.Kill(null);
            queue.ResolveDue(PowerTick+120);
            check(sample.Dead,"Clone spent after the first death");
            check(!subject.TryCloneReturn(null),"No resurrection on another map");
        }finally{
            if(sample.Spawned)sample.DeSpawn();
            if(sample.Corpse?.Spawned==true)sample.Corpse.Destroy();
        }
    }
}
