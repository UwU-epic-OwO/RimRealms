using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void TrickChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        var created=new List<Thing>();
        var center=GenRadial.RadialCellsAround(Caster.Position,50,false).First(c=>
            c.DistanceToSquared(Caster.Position)>400 && Enumerable.Range(0,6).All(i=>{
                var cell=c+IntVec3.East*i;
                return cell.InBounds(map) && cell.Standable(map) && !cell.Fogged(map) &&
                    cell.GetEdifice(map)==null && cell.GetFirstPawn(map)==null;
            }));
        Pawn Spawn(PawnKindDef kind,int offset,Faction faction){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind,faction,tile:map.Tile,
                forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,
                developmentalStages:DevelopmentalStage.Adult));
            GenSpawn.Spawn(p,center+IntVec3.East*offset,map);
            created.Add(p);
            return p;
        }
        try{
            var explorer=Spawn(PawnKindDefOf.Colonist,1,Faction.OfPlayer);
            var kind=PawnKindDef.Named("RimRealms_Mimic");
            check(BestiaryTrickComp.TryPlaceDisguise(kind,center,map),"Mimic starts as dungeon furniture");
            var chest=center.GetEdifice(map);
            created.Add(chest);
            chest.GetComp<BestiaryTrickComp>().Watch();
            check(chest.Spawned,"Proximity alone preserves the disguise");
            var open=chest.GetFloatMenuOptions(explorer).Single(o=>o.Label=="RR_OpenChest".Translate().ToString());
            check(!open.Disabled,"Open chest option");
            open.action();
            for(int i=0;i<600 && chest.Spawned;i++)Find.TickManager.DoSingleTick();
            var mimic=center.GetFirstPawn(map);
            check(chest.Destroyed && mimic?.kindDef==kind && mimic.HostileTo(explorer),"Completing Open wakes the concealed mimic");
            created.Add(mimic);
            var glue=mimic.GetComp<BestiaryTrickComp>();
            check(glue.Grasp(explorer) && !glue.Grasp(explorer),"Mimic tests Strength once before recovery");
            mimic.Destroy();
            var real=(GuildChest)GenSpawn.Spawn(ThingDef.Named("RR_GuildChest"),center+IntVec3.East*2,map);
            created.Add(real);
            real.slot=ChestSlot.East;
            real.plan=CryptPlan.Aisles;
            real.loot="RR_Holding";
            var offer=new GuildFind{plan=real.plan,east=real.loot};
            string[] Options(Thing t)=>t.GetFloatMenuOptions(explorer).Select(o=>o.Label).ToArray();
            bool saved=false,attacked=false;
            bool previous=RimDndMod.Settings.showSaveHistory;
            try{
                RimDndMod.Settings.showSaveHistory=true;
                for(int n=0;n<30 && !(saved && attacked);n++){
                    BestiaryTrickComp.TryPlaceDisguise(kind,center,map,offer);
                    var decoy=center.GetEdifice(map);
                    created.Add(decoy);
                    var trap=decoy.GetComp<BestiaryTrickComp>();
                    if(n==0)check(Options(real).Length>=2 && Options(real).SequenceEqual(Options(decoy)) &&
                        real.GetInspectString().Trim()==decoy.GetInspectString().Trim(),"Same east chest choices and inspection");
                    check(trap.Open(explorer) && !trap.Open(explorer),"Opener triggers once");
                    var beast=center.GetFirstPawn(map);
                    created.Add(beast);
                    var roll=SaveHistory.Current.Rows.Last(r=>r.actorId==beast.thingIDNumber && r.ability==Ability.WIS);
                    check(roll.targetId==explorer.thingIDNumber && roll.dc==14,"DC 14 WIS targets opener");
                    bool swung=beast.stances.FullBodyBusy || beast.LastAttackedTarget.Thing==explorer;
                    check(swung!=roll.Passed,"Attack matches save "+roll.Passed+" swing="+swung);
                    saved|=roll.Passed;
                    attacked|=swung;
                    beast.Destroy();
                }
                check(saved && attacked,"Both ambush outcomes");
            }finally{RimDndMod.Settings.showSaveHistory=previous;}
            real.Destroy();
            var far=center+IntVec3.East*5;
            BestiaryTrickComp.TryPlaceDisguise(kind,far,map);
            var hidden=far.GetEdifice(map);
            var watcher=hidden.GetComp<BestiaryTrickComp>();
            watcher.Watch();
            check(hidden.Spawned,"The chest stays hidden at four cells");
            explorer.GetComp<OriginComp>().UtilityBuff("trueSeeing");
            watcher.Watch();
            check(hidden.Destroyed && far.GetFirstPawn(map)?.kindDef==kind,"True Seeing reveals a disguised chest at range");
            far.GetFirstPawn(map).Destroy();
            BestiaryTrickComp.TryPlaceDisguise(kind,far,map);
            var struck=far.GetEdifice(map);
            struck.TakeDamage(new DamageInfo(DamageDefOf.Bullet,3,1,-1,explorer));
            var exposed=far.GetFirstPawn(map);
            check(struck.Destroyed && exposed?.kindDef==kind && exposed.health.hediffSet.hediffs.OfType<Hediff_Injury>().Any(),
                "Hitting a false chest reveals and wounds the mimic");
            exposed.Destroy();
            var cube=Spawn(PawnKindDef.Named("RimRealms_GelatinousCube"),3,Faction.OfPlayer);
            var acid=cube.GetComp<BestiaryTrickComp>();
            var prey=Spawn(PawnKindDefOf.Pirate,4,BestiaryGuards.Outlaws);
            check(!acid.Grasp(prey) && cube.GetComp<OriginComp>().Protection().Factor(DamageFamily.Acid)==0,
                "Cube resists acid and waits for training");
            cube.training.Train(TrainableDefOf.Obedience,Caster,true);
            cube.training.Train(TrainableDefOf.Release,Caster,true);
            var item=prey.apparel.WornApparel.First(a=>a.def.useHitPoints && a.HitPoints>1);
            int before=item.HitPoints;
            acid.Corrode(prey);
            check(item.HitPoints<before && item.HitPoints>0,"Cube corrodes worn equipment without destroying it");
            var cat=Spawn(PawnKindDef.Named("RimRealms_DisplacerBeast"),5,Faction.OfPlayer);
            var bend=cat.GetComp<BestiaryTrickComp>();
            var hit=new DamageInfo(DamageDefOf.Bullet,10,.5f,-1,prey);
            bend.PostPreApplyDamage(ref hit,out var evade);
            bend.PostPreApplyDamage(ref hit,out var repeat);
            check(evade && !repeat,"Displacement evades one hit before recovery");
        }finally{
            foreach(var thing in created)if(thing!=null && !thing.Destroyed)thing.Destroy();
        }
    }
}
