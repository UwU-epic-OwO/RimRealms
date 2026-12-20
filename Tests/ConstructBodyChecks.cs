using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeConstructBody(Action<bool,string> check){
        var old=spiritsBound;
        var cell=GenRadial.RadialCellsAround(Caster.Position,25,false).First(c=>c.InBounds(Caster.Map) &&
            !c.Fogged(Caster.Map) && c.Standable(Caster.Map) && c.GetFirstPawn(Caster.Map)==null && !c.ContainsStaticFire(Caster.Map));
        var pawn=SummonedPawn.BindSpirit(Caster,"construct",cell);
        spiritsBound=new(){pawn};
        try{
            var parts=pawn.RaceProps.body.AllParts;
            var crystal=parts.Single(p=>p.def.defName=="RR_WardCrystal");
            var arms=parts.Where(p=>p.def.defName=="MechanicalArm").ToArray();
            check(arms.Length==2 && pawn.GuardFunctional && pawn.ConstructCanHaul &&
                !pawn.RaceProps.Humanlike && !pawn.Downed && !Creatures.Of(pawn).CanHeal,
                "Brass sentinel has two hammers, a ward crystal and an inorganic body");
            var injury=HediffMaker.MakeHediff(HediffDef.Named("Crush"),pawn,crystal);
            injury.Severity=crystal.def.GetMaxHealth(pawn)*.55f;
            pawn.health.AddHediff(injury);
            check(!pawn.GuardFunctional && pawn.ConstructCanHaul,"A damaged ward crystal only disables Interpose");
            pawn.health.RemoveHediff(injury);
            pawn.health.AddHediff(HediffDefOf.MissingBodyPart,arms[0]);
            check(pawn.GuardFunctional && !pawn.ConstructCanHaul && pawn.SentinelParts=="_leftgone",
                "One hammer can guard but cannot haul cargo");
            pawn.health.AddHediff(HediffDefOf.MissingBodyPart,arms[1]);
            check(!pawn.GuardFunctional && !pawn.ConstructCanHaul && pawn.SentinelParts=="_grounded",
                "Loss of both hammers disables both duties");
            pawn.health.RestorePart(arms[0]);
            pawn.health.RestorePart(arms[1]);
            check(pawn.GuardFunctional && pawn.ConstructCanHaul && pawn.SentinelParts=="",
                "Repaired arms recover both sentinel duties");
        }finally{
            if(pawn.Spawned)pawn.Dissolve();
            spiritsBound=old;
        }
    }
}
