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
            cut.Severity=31;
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
            void Heart(Pawn p){
                var heart=p.RaceProps.body.AllParts.First(part=>part.def.defName=="Heart");
                p.health.AddHediff(HediffDefOf.MissingBodyPart,heart);
                check(!p.Dead && p.Downed && p.health.ShouldBeDead(),"Loss of heart incapacitates troll");
            }
            Heart(troll);
            var wound=HediffMaker.MakeHediff(HediffDefOf.Cut,troll,troll.RaceProps.body.corePart);
            wound.Severity=50;
            troll.health.AddHediff(wound);
            regen.CompTickInterval(60);
            check(troll.Downed && wound.Severity==26,"Troll stays down while mending");
            var origin=troll.GetComp<OriginComp>();
            origin.chillEnd=PowerTick+360;
            regen.CompTickInterval(660);
            troll.health.CheckForStateChange(null,null);
            check(!troll.Dead && troll.Downed && wound.Severity==26 && !troll.health.ShouldBeDead(),
                "Healing block leaves fresh injuries and prevents premature recovery");
            origin.chillEnd=0;
            regen.CompTickInterval(120);
            troll.health.CheckForStateChange(null,null);
            check(!troll.Dead && !troll.Downed && !troll.health.ShouldBeDead(),"Vital organ regrows and troll rises");
            troll.health.AddHediff(HediffDefOf.MissingBodyPart,troll.health.hediffSet.GetBrain());
            check(troll.Dead,"Brain destruction kills troll");
            troll.Corpse?.Destroy();
            foreach(var def in new[]{DamageDefOf.Flame,DefDatabase<DamageDef>.GetNamed("AcidBurn")}){
                var victim=Spawn("RimRealms_Troll",0);
                Heart(victim);
                victim.TakeDamage(new DamageInfo(def,7,2f,-1,Caster,victim.RaceProps.body.corePart));
                check(victim.Dead,def.defName+" kills downed troll");
                victim.Corpse?.Destroy();
            }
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
            // A lethal bite can leave only missing parts, with no remaining injury.
            var before=enemy.health.hediffSet.hediffs.ToHashSet();
            enemy.stances.stunner.StunFor(60,hydra);
            Rand.PushState(801);
            try{
                for(int tick=0;tick<55 && !enemy.Dead;tick++)Find.TickManager.DoSingleTick();
            }finally{Rand.PopState();}
            var wounds=enemy.health.hediffSet.hediffs.Where(h=>!before.Contains(h)).ToList();
            log($"Hydra follow-ups={attack.swings}, dead={enemy.Dead}, wounds={string.Join(",",wounds.Select(h=>h.def.defName))}");
            check(attack.swings>0 && wounds.Any(h=>h is Hediff_Injury or Hediff_MissingPart),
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
