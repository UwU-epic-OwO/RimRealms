using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void BestiaryPowerChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var spawned=new List<Pawn>();
        var center=GenRadial.RadialCellsAround(Caster.Position,60,false).First(c=>
            c.DistanceToSquared(Caster.Position)>400 && Enumerable.Range(0,9).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null;
            }) && !map.mapPawns.AllPawnsSpawned.Any(p=>p.Position.InHorDistOf(c,9)));
        Pawn Spawn(string id,int offset,bool pirate=false){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(id),
                pirate?BestiaryGuards.Outlaws:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:4));
            GenSpawn.Spawn(p,center+IntVec3.East*offset,map);
            spawned.Add(p);
            return p;
        }
        void Train(Pawn p){
            p.training.Train(TrainableDefOf.Obedience,Caster,true);
            p.training.Train(TrainableDefOf.Release,Caster,true);
        }
        try{
            var victim=Spawn("Muffalo",1,true);
            var bear=Spawn("RimRealms_Owlbear",0);
            var wolf=Spawn("RimRealms_WinterWolf",6);
            var basilisk=Spawn("RimRealms_Basilisk",8);
            foreach(var p in new[]{bear,wolf,basilisk}){
                var power=p.GetComp<BestiaryPowerComp>();
                check(power!=null && Creatures.Of(p).Is(CreatureType.Monstrosity) && !Creatures.BeastForm(p.def),
                    p.def.label+" has a monster profile and cannot be a Beast form");
                check(!power.UsePower(victim),p.def.label+" waits for Attack training");
                Train(p);
                check(p.training.HasLearned(TrainableDefOf.Release) && !power.UsePower(p==bear?wolf:bear),
                    p.def.label+" rejects friendly targets");
                log(power.PowerName+" · "+power.Status);
            }
            var bearPower=bear.GetComp<BestiaryPowerComp>();
            check(bearPower.UsePower(victim) && !bearPower.UsePower(victim),"Adjacent owlbear tests Strength once");
            var gaze=basilisk.GetComp<BestiaryPowerComp>();
            var second=Spawn("Muffalo",3,true);
            check(gaze.UsePower(second) && !gaze.UsePower(second),"Basilisk gaze checks Constitution and goes on cooldown");
            var ice=wolf.GetComp<BestiaryPowerComp>();
            check(wolf.GetComp<OriginComp>().Protection().Factor(DamageFamily.Cold)==0,"Winter wolf ignores cold");
            var ally=Spawn("Muffalo",4);
            int Wounds(Pawn p)=>p.health.hediffSet.hediffs.OfType<Hediff_Injury>().Count();
            int hurt=Wounds(second),safe=Wounds(ally);
            check(ice.UsePower(second) && !ice.UsePower(second) && Wounds(second)>hurt && Wounds(ally)==safe,
                "Frost breath wounds only enemies in the cone");
            wolf.Destroy();
            var injured=Spawn("RimRealms_WinterWolf",6);
            Train(injured);
            injured.health.AddHediff(HediffDefOf.MissingBodyPart,
                injured.RaceProps.body.AllParts.First(part=>part.def.defName=="AnimalJaw"));
            check(!injured.GetComp<BestiaryPowerComp>().UsePower(second),"Missing jaw prevents breath");
        }finally{
            foreach(var p in spawned)if(!p.Destroyed)p.Destroy();
        }
    }
}
