using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void SteedChecks(Action<bool,string> check,Action<string> log){
        var map=Caster.Map;
        foreach(var id in new[]{"findSteed","phantomSteed"}){
            var cell=Arrivals(Caster.Position,9,false).First(c=>!c.GetThingList(map).Any() && CallAim(id,c));
            CastCall(id,cell,id=="findSteed"?2:3);
            var animal=Spirit(CallKind(id));
            check(animal!=null && animal.IsSteed && animal.RaceProps.allowedOnCaravan && animal.RaceProps.packAnimal &&
                animal.training.HasLearned(TrainableDefOf.Tameness) && animal.ageTracker.Adult &&
                animal.GetStatValue(StatDefOf.CaravanRidingSpeedFactor)>1f,id+" summons a trained caravan mount");
            var rider=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist,Faction.OfPlayer,
                tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:25));
            GenSpawn.Spawn(rider,cell,map);
            rider.drafter.Drafted=true;
            if(DragonRiding.Available){
                var gu=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="GiddyUpCore");
                var menu=new List<FloatMenuOption>();
                gu.GetType("GiddyUp.Harmony.FloatMenuUtility").GetMethod("AddMountingOptions").Invoke(null,new object[]{animal,rider,menu});
                var order=menu.FirstOrDefault(o=>!o.Disabled);
                check(order!=null,id+" Giddy-Up offers mount order · "+string.Join(", ",menu.Select(o=>o.Label)));
                order.action();
                for(int i=0;i<1200 && !DragonRiding.Riding(rider);i++)Find.TickManager.DoSingleTick();
                check(DragonRiding.Riding(rider),id+" completes the ride order");
                for(int i=0;i<10;i++)Find.TickManager.DoSingleTick();
                log($"{id} rider {rider.CurJobDef}, mount {animal.CurJobDef}");
                check(DragonRiding.Rider(animal)==rider && !animal.GetGizmos().OfType<Command_Toggle>()
                    .Any(c=>c.defaultLabel=="Draft"),id+" carries rider without conflicting draft command");
            }
            if(id=="findSteed")animal.Kill(null);
            else{
                animal.ExtendCall(0);
                for(int i=0;i<60 && !animal.Destroyed;i++)Find.TickManager.DoSingleTick();
            }
            check(animal.Destroyed && Spirit(CallKind(id))==null && rider.Spawned && !rider.Dead &&
                !DragonRiding.Riding(rider),id+" safely releases rider and bond on loss");
        }
    }
}
