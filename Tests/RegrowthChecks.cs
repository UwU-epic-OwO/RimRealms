using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void RegrowthChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var animals=new List<Pawn>();
        var pos=GenRadial.RadialCellsAround(Caster.Position,45,false).First(c=>
            Enumerable.Range(0,3).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null;
            }));
        Pawn Spawn(string name,int i){
            var pawn=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named(name),
                i==2?BestiaryGuards.Outlaws:Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,
                canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:4));
            animals.Add(pawn);
            GenSpawn.Spawn(pawn,pos+IntVec3.East*i,map);
            return pawn;
        }
        try{
            var troll=Spawn("RimRealms_Troll",0);
            var regen=troll.GetComp<RegrowthComp>();
            var cut=HediffMaker.MakeHediff(HediffDefOf.Cut,troll,troll.RaceProps.body.corePart);
            cut.Severity=12;
            troll.health.AddHediff(cut);
            regen.CompTickInterval(60);
            check(cut.Severity==7 && Creatures.Of(troll).Is(CreatureType.Giant),"Troll knits fresh injuries");
            var arm=troll.RaceProps.body.AllParts.First(x=>x.def.defName=="Arm");
            troll.health.AddHediff(HediffDefOf.MissingBodyPart,arm);
            regen.PostPostApplyDamage(new DamageInfo(DefDatabase<DamageDef>.GetNamed("AcidBurn"),1),1);
            regen.CompTickInterval(600);
            check(cut.Severity==7 && troll.health.hediffSet.PartIsMissing(arm),"Acid suppresses troll regeneration");
            regen.CompTickInterval(720);
            check(!troll.health.hediffSet.PartIsMissing(arm),"Troll regrows natural arm");
            var hydra=Spawn("RimRealms_Hydra",1);
            var many=hydra.GetComp<RegrowthComp>();
            var heads=hydra.RaceProps.body.AllParts.Where(x=>x.def.defName=="RR_HydraHead").ToArray();
            check(many.Heads==5 && many.Jaws==5 && !hydra.Downed,"Hydra has five independent jaws");
            hydra.health.AddHediff(HediffDefOf.MissingBodyPart,heads[1]);
            many.PostPostApplyDamage(new DamageInfo(DamageDefOf.Flame,1),1);
            many.CompTickInterval(720);
            check(many.Heads==4 && many.Jaws==4 && !hydra.Dead,"Fire delays regrowth after decapitation");
            many.CompTickInterval(600);
            check(many.Heads==5 && many.Jaws==5,"Hydra regrows the severed head and jaw");
            var enemy=Spawn("Muffalo",2);
            check(hydra.HostileTo(enemy),"Hostile test faction · "+enemy.Faction?.def.defName);
            var attack=hydra.GetComp<MonsterCombat>();
            check(!attack.Begin(enemy,"Teeth"),"Tamed hydra needs Attack training");
            hydra.training.Train(TrainableDefOf.Obedience,Caster,true);
            hydra.training.Train(TrainableDefOf.Release,Caster,true);
            check(attack.Begin(enemy,"Teeth") && !attack.Begin(enemy,"Teeth"),"Single hydra chain");
            for(int tick=0;tick<55 && !enemy.Dead;tick++)Find.TickManager.DoSingleTick();
            check(attack.swings>0 && enemy.health.hediffSet.hediffs.Any(h=>h is Hediff_Injury),
                "Many heads wounds the enemy and respects cooldown");
            foreach(var head in heads)if(!hydra.Dead)hydra.health.AddHediff(HediffDefOf.MissingBodyPart,head);
            many.CompTickInterval(1);
            check(hydra.Dead,"Severing every head kills the hydra");
        }finally{
            foreach(var p in animals){
                if(p.Corpse?.Spawned==true)p.Corpse.Destroy();
                else if(!p.Destroyed)p.Destroy();
            }
        }
    }
}
