using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    void GiantDragonChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        if(ModsConfig.IsActive("sanguo.giantcreatureframework")){
            var drops=DefDatabase<ThingDef>.GetNamed("GCF_MechScorpion").killedLeavingsPlayerHostile;
            var chip=DefDatabase<ThingDef>.GetNamedSilentFail("SignalChip");
            check(drops?.Any(d=>d.thingDef==null)!=true &&
                (chip==null || drops?.SingleOrDefault(d=>d.thingDef==chip)?.count==2),
                "GCF mech scorpion drops resolve with available DLC");
        }
        foreach(var name in new[]{"Valstrax","Rathalos"}){
            if(!ModsConfig.IsActive("sanguo.giantcreatureframework."+name.ToLowerInvariant()))continue;
            string id="GCF_"+name;
            var kind=PawnKindDef.Named(id);
            foreach(var faction in new[]{null,Faction.OfPlayer}){
                Pawn dragon;
                if(reload){
                    // A wild arrival can be saved inside GCF's incoming skyfaller.
                    for(int i=0;i<600 && !map.mapPawns.AllPawnsSpawned.Any(p=>p.kindDef==kind && p.Faction==faction);i++)
                        Find.TickManager.DoSingleTick();
                    dragon=map.mapPawns.AllPawnsSpawned.Single(p=>p.kindDef==kind && p.Faction==faction);
                }else{
                    dragon=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:map.Tile,
                        forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false));
                    GenSpawn.Spawn(dragon,Arrivals(Caster.Position,12,false).First(c=>!c.Roofed(map) &&
                        !c.GetThingList(map).Any() && GenSight.LineOfSight(Caster.Position,c,map)),map);
                    for(int i=0;i<600 && !dragon.Spawned;i++)Find.TickManager.DoSingleTick();
                }
                check(dragon.Spawned && dragon.Faction==faction,id+" arrived on map");
                var view=Creatures.Of(dragon);
                bool wild=faction==null;
                var details=dragon.GetComp<OriginComp>().CreatureDetails().ToArray();
                var powers=details.FirstOrDefault(row=>row.key=="Innate abilities").value;
                log($"{id} wild={wild} {view.type} {view.Concept} {powers} friendship={AnimalTarget("friendship",dragon)} awaken={AnimalTarget("awaken",dragon)}");
                check(view.ExternalDragon && !Creatures.BeastForm(kind.race) && view.CanReward==wild &&
                    view.CombatPower==kind.combatPower && SkywyrmArrival.BlocksVisit(dragon,false)==wild &&
                    !SkywyrmArrival.BlocksVisit(dragon,true),id+" dragon visits and XP");
                check(!AnimalTarget("friendship",dragon) && !AnimalTarget("awaken",dragon) &&
                    !AnimalTarget("messenger",dragon) && !CanAsk(Caster,dragon),id+" excludes beast magic");
                check(view.profile.denyForms && !Forms.Bodies.ContainsKey(id) && dragon.GetComp<SkywyrmComp>()==null &&
                    kind.abilities.All(a=>dragon.abilities.AllAbilitiesForReading.Count(v=>v.def==a)==1),
                    id+" provider owns body and attacks");
                check(view.profile.useRaceIcon && dragon.def.uiIcon!=null && dragon.def.uiIcon!=BaseContent.BadTex,
                    id+" custom rig has a usable sheet icon");
                bool chinese=GenCommandLine.CommandLineArgPassed("rrchinese");
                check(view.Concept==(chinese?(name=="Valstrax"?"天彗龙":"雄火龙"):name) &&
                    DisplayText.Get(dragon.def.modContentPack.Name)==dragon.def.modContentPack.Name &&
                    powers?.Contains(chinese?"无法变形为此生物":"Unavailable as a form")==true,id+" localized identity and form limit");
            }
        }
    }

    void DescentChecks(Action<bool,string> check){
        if(!ModsConfig.IsActive("onyxae.dragonsdescent"))return;
        foreach(var color in new[]{"Black","Blue","Green","Purple","Red","White","Yellow","Gold","Silver","Jade","True"}){
            var id=color+"_Dragon";
            var race=DefDatabase<ThingDef>.GetNamed(id);
            check(Creatures.Mapping(race)?.types==CreatureType.Dragon && !Forms.Legal("wild",id) &&
                !Forms.Legal("poly",id) && Forms.Legal("shapechange",id) && Forms.Legal("truePoly",id) &&
                FlightFor(race)==15 && BreathFor(race)==DamageFamily.Fire,id+" type and borrowed powers");
        }
        foreach(var id in new[]{"DD_Drake","Talbuk"})
            check(Creatures.Mapping(Forms.Race(id))?.types==CreatureType.Beast && Forms.Legal("wild",id),id+" stays a beast");
    }

    internal void MonsterChecks(bool reload,Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        GiantDragonChecks(reload,check,log);
        DescentChecks(check);
        if(!reload){
            MenagerieChecks(check);
            AlphaChecks(check);
        }
        foreach(string id in new[]{"DND_FaerieDragon","AA_DecayDrake","AA_Behemoth","Red_Dragon"}){
            if(id=="Red_Dragon" && !ModsConfig.IsActive("onyxae.dragonsdescent"))continue;
            var kind=DefDatabase<PawnKindDef>.GetNamedSilentFail(id);
            if(kind==null)continue;
            float previous=0;
            int stages=id=="Red_Dragon"?5:3;
            for(int stage=0;stage<stages;stage++){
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
