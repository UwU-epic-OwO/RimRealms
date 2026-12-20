using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void MonsterChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        if(!reload){
            MenagerieChecks(check);
            AlphaChecks(check);
        }
        foreach(string id in new[]{"DND_FaerieDragon","AA_DecayDrake","AA_Behemoth"}){
            var kind=DefDatabase<PawnKindDef>.GetNamedSilentFail(id);
            if(kind==null)continue;
            float previous=0;
            for(int stage=0;stage<3;stage++){
                Pawn p;
                if(reload)p=map.mapPawns.AllPawnsSpawned.First(x=>x.kindDef==kind && x.Faction==null && x.ageTracker.CurLifeStageIndex==stage);
                else{
                    var age=kind.race.race.lifeStageAges[stage].minAge+.05f;
                    p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,null,tile:map.Tile,
                        forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:age));
                    GenSpawn.Spawn(p,Arrivals(Caster.Position,20,false).First(c=>!c.Roofed(map) && !c.GetThingList(map).Any()),map);
                }
                var view=Creatures.Of(p);
                log($"{id} {p.ageTracker.CurLifeStage.defName} {view.CombatPower}");
                check(view.ExternalDragon && view.CanReward && view.CombatPower>previous && p.ageTracker.CurLifeStageIndex==stage &&
                    (stage!=2 || view.CombatPower==kind.combatPower),"Growth scales dragon XP only");
                previous=view.CombatPower;
                check(SkywyrmArrival.BlocksVisit(p,false) && !SkywyrmArrival.BlocksVisit(p,true) &&
                    !AnimalTarget("friendship",p) && !CanAsk(Caster,p) && !Creatures.BeastForm(p.def),"Wild dragon visitor rules and targeting");
                var details=p.GetComp<OriginComp>().CreatureDetails().ToArray();
                check(details.Any(row=>row.key=="Wing health")==(id!="AA_Behemoth"),"Only anatomical wings appear");
                check(details.Any(row=>row.key=="Fire defenses") &&
                    p.GetComp<SkywyrmComp>()==null && p.verbTracker.AllVerbs.Any(v=>v.tool!=null),"Provider anatomy, melee and sheet");
            }
        }
        if(reload && ModsConfig.IsActive("sarg.alphaanimals"))
            check(map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Single(p=>p.def.defName=="AA_Behemoth" &&
                p.ageTracker.CurLifeStageIndex==2).abilities.AllAbilitiesForReading.Count(a=>a.def.defName=="AA_FlameBreathAnimated")==1,
                "One provider flame breath on reload");
        foreach(var p in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Where(p=>Creatures.Of(p).ExternalDragon))
            check(!SkywyrmArrival.BlocksVisit(p,false) && !AnimalTarget("awaken",p) && !AnimalTarget("messenger",p),"Tame dragon keeps provider training");
    }
}
