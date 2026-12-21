using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CombatExtendedChecks(Action<bool,string> check,Action<string> log){
        check(ModsConfig.IsActive("CETeam.CombatExtended"),"Combat Extended enabled");
        var map=Caster.Map;
        var pos=GenRadial.RadialCellsAround(Caster.Position,50,false).First(c=>
            c.DistanceToSquared(Caster.Position)>100 && Enumerable.Range(0,7).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null;
            }));
        Pawn Spawn(PawnKindDef kind,Faction faction,int offset){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:map.Tile,
                forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                developmentalStages:DevelopmentalStage.Adult));
            GenSpawn.Spawn(p,pos+IntVec3.East*offset,map);
            return p;
        }
        var fighter=Spawn(PawnKindDefOf.Colonist,Faction.OfPlayer,0);
        var foe=Spawn(PawnKindDef.Named("Muffalo"),Faction.OfPirates,5);
        Thing missile=null;
        try{
            fighter.equipment.DestroyAllEquipment();
            var gun=(ThingWithComps)ThingMaker.MakeThing(ThingDef.Named("Gun_AssaultRifle"));
            fighter.equipment.AddEquipment(gun);
            var verb=fighter.equipment.PrimaryEq.PrimaryVerb;
            log("Rifle verb "+verb.GetType().FullName);
            check(verb is not Verb_LaunchProjectile && ExtendedCombat.FiresProjectile(verb),
                "CE weapon is eligible for Precision Attack");
            var ammo=AccessTools.Property(verb.GetType(),"CompAmmo").GetValue(verb);
            var count=AccessTools.Property(ammo.GetType(),"CurMagCount");
            count.SetValue(ammo,1);
            check(ExtendedCombat.Loaded(verb) && ExtendedCombat.Ammunition(verb)?.projectile!=null,
                "War Priest reads the CE magazine and its actual projectile");
            AccessTools.Method(ammo.GetType(),"Notify_ShotFired").Invoke(ammo,new object[]{1});
            check((int)count.GetValue(ammo)==0 && !ExtendedCombat.Loaded(verb) &&
                fighter.GetComp<OriginComp>().PriestAttack(foe)==null,"CE shot empties magazine and blocks bonus ranged attacks");
            var def=ThingDef.Named("Pilum_Thrown");
            log("Pilum type "+def.thingClass.FullName);
            missile=ExtendedCombat.ThrowPilum(def,fighter,foe);
            check(missile!=null && missile.Spawned && missile is not Projectile,
                "Quick Toss launches a native CE projectile");
            var tick=AccessTools.Method(missile.GetType(),"Tick",Type.EmptyTypes);
            for(int i=0;i<90 && missile.Spawned;i++)tick.Invoke(missile,null);
            check(!missile.Spawned,"CE pilum resolves its ballistic flight");
            log("CE pilum injuries "+foe.health.hediffSet.hediffs.OfType<Hediff_Injury>().Count());
        }finally{
            if(missile?.Spawned==true)missile.Destroy();
            if(fighter.Spawned)fighter.Destroy();
            if(foe.Spawned)foe.Destroy();
        }
    }
}
