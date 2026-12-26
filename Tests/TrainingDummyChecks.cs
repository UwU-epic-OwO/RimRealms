using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Disposable map only. Drive the normal building damage worker and spell
    // resolution paths on real definitions, without forging a pawn victim.
    internal void ProbeTrainingDummy(Action<bool,string> check){
        var map=Caster.Map;
        var def=ThingDef.Named("RimRealms_TrainingDummy");
        check(def.designationCategory?.defName=="Security" && def.blueprintDef!=null &&
            def.frameDef!=null && def.minifiedDef!=null,"Training dummy can be built and reinstalled");
        var center=GenRadial.RadialCellsAround(map.Center,65,true).First(pos=>
            GenRadial.RadialCellsAround(pos,5,true).All(cell=>cell.InBounds(map) && cell.Standable(map) &&
                !cell.Fogged(map) && cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null));
        var dummy=(TrainingDummy)ThingMaker.MakeThing(def);
        dummy.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(dummy,center,map);
        var user=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
            tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
            allowPregnant:false,mustBeCapableOfViolence:true,fixedBiologicalAge:25));
        GenSpawn.Spawn(user,center+IntVec3.East*5,map);
        try{
            var actor=user.GetComp<OriginComp>();
            actor.build=AdventurerDraft(PathClass.Wizard,9,false,actor.GeneratedScores().Scores);
            actor.Invalidate();
            user.drafter.Drafted=true;
            user.equipment.DestroyAllEquipment();
            user.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle")));
            check(center.GetEdifice(map)==dummy && dummy.GetFloatMenuOptions(user).Count(o=>!o.Disabled)>=2,
                "Drafted colonist can practice a strike or one burst");
            check(actor.ManualTarget("bolt",dummy) && actor.ManualTarget("magicMissile",dummy) &&
                !actor.ManualTarget("hold",dummy),"Object spells accept the dummy, creature-only spells reject it");
            int xp=actor.Build.XP,full=dummy.HitPoints;
            dummy.TakeDamage(new DamageInfo(DamageDefOf.Blunt,15));
            int damaged=dummy.HitPoints;
            check(damaged<full && dummy.Impacts==0,"Outside damage persists and does not count as practice");
            var blow=dummy.TakeDamage(new DamageInfo(DamageDefOf.Blunt,16,.1f,-1,user));
            check(blow.totalDamageDealt>0 && dummy.Total==blow.totalDamageDealt && dummy.HitPoints==damaged,
                "Dummy reports worker damage and restores only the practice hit");
            actor.StrikeObjectImpact("magicMissile",dummy,1);
            check(dummy.Impacts==4 && dummy.Total>blow.totalDamageDealt && dummy.HitPoints==damaged,
                "All three missiles are counted in the same readout");
            float before=dummy.Total;
            actor.ReleaseBlast("shatter",2,center);
            check(dummy.Impacts==5 && dummy.Total>before && dummy.HitPoints==damaged,
                "Shatter reaches the installed target through the shared blast footprint");
            check(actor.Build.XP==xp && actor.combatToday==0,"Practice awards no class XP");
            dummy.TakeDamage(new DamageInfo(DamageDefOf.Blunt,5000));
            check(dummy.Destroyed,"The dummy cannot withstand lethal damage");
        }finally{
            if(!dummy.Destroyed)dummy.Destroy();
            user.Destroy();
        }
    }
}
