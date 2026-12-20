using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void CaravanRideChecks(Action<bool,string> check,Action<string> log){
        var home=Caster.Map;
        var cells=new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(home.Tile,cells);
        var tile=cells.First(t=>Find.WorldPathGrid.Passable(t) && !Find.WorldObjects.AnyWorldObjectAt(t));
        var pairs=new List<(Pawn rider,Pawn mount)>();
        foreach(string kind in new[]{SkywyrmComp.Race,"steed","phantom"}){
            var spot=Arrivals(Caster.Position,20,false).First(c=>!c.Roofed(home) && !c.GetThingList(home).Any());
            Pawn New(PawnKindDef def,float age){
                var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(def,Faction.OfPlayer,tile:home.Tile,
                    forceGenerateNewPawn:true,canGeneratePawnRelations:false,allowPregnant:false,fixedBiologicalAge:age));
                GenSpawn.Spawn(p,spot,home);
                return p;
            }
            var rider=New(PawnKindDefOf.Colonist,27);
            rider.drafter.Drafted=true;
            Pawn mount;
            if(kind==SkywyrmComp.Race){
                mount=New(PawnKindDef.Named(kind),6);
                foreach(var skill in new[]{TrainableDefOf.Tameness,TrainableDefOf.Obedience,TrainableDefOf.Release})
                    mount.training.Train(skill,rider,true);
                mount.GetComp<SkywyrmComp>().manualOnly=true;
            }else{
                var spirit=SummonedPawn.BindSpirit(rider,kind,spot);
                (rider.GetComp<OriginComp>().spiritsBound??=new()).Add(spirit);
                mount=spirit;
            }
            check(mount.GetStatValue(StatDefOf.CaravanRidingSpeedFactor)>1f,"Contributes to caravan speed "+kind);
            check(DragonRiding.TryMount(rider,mount),"Mount before departure "+kind);
            pairs.Add((rider,mount));
        }
        var people=pairs.SelectMany(t=>new[]{t.rider,t.mount}).ToArray();
        void Tick(){for(int i=0;i<10;i++)Find.TickManager.DoSingleTick();}
        Tick();
        void CheckPairs(Map where){
            foreach(var (rider,animal) in pairs){
                log($"{animal.def.defName} {animal.CurJobDef} mounted {DragonRiding.Riding(rider)}");
                check(animal.Map==where && rider.Map==where && DragonRiding.Rider(animal)==rider &&
                    animal.Position==rider.Position,"Mounted pair on map "+where.uniqueID+" "+animal.def.defName);
                if(animal is SummonedPawn spirit)
                    check(rider.GetComp<OriginComp>().Spirit(spirit.SpiritId)==spirit,"Preserved summon contract "+spirit.SpiritId);
                else check(animal.GetComp<SkywyrmComp>().manualOnly,"Manual breath policy retained");
            }
        }
        CheckPairs(home);
        Caravan Depart(Map from,Map to){
            var caravan=CaravanExitMapUtility.ExitMapAndCreateCaravan(people,Faction.OfPlayer,from.Tile,to.Tile,to.Tile,false);
            check(caravan!=null && caravan.Spawned && people.All(p=>!p.Spawned && p.GetCaravan()==caravan),"Mounted caravan exit "+from.uniqueID);
            check(pairs.All(pair=>!DragonRiding.Riding(pair.rider)),"No active riding job on world map");
            caravan.Tile=to.Tile;
            caravan.Notify_Teleported();
            return caravan;
        }
        // An empty ambush map can be discarded during the mount job.
        // Generate it only when ready to enter, just as a caravan arrival does.
        var camp=GetOrGenerateMapUtility.GetOrGenerateMap(tile,new IntVec3(100,1,100),WorldObjectDefOf.Ambush);
        check(camp!=null && camp!=home,"Separate caravan destination map");
        var outbound=Depart(home,camp);
        CaravanEnterMapUtility.Enter(outbound,camp,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,true);
        Tick();
        CheckPairs(camp);
        var incoming=Depart(camp,home);
        var phantom=(SummonedPawn)pairs[2].mount;
        var cargo=ThingMaker.MakeThing(ThingDefOf.Steel);
        cargo.stackCount=7;
        check(phantom.inventory.innerContainer.TryAdd(cargo),"Phantom carries cargo");
        phantom.ExtendCall(0);
        incoming.GetComponent<CaravanMagic>().RefreshSteeds();
        check(phantom.Destroyed && !incoming.ContainsPawn(phantom) && pairs[2].rider.GetComp<OriginComp>().Spirit("phantom")==null,
            "Expired phantom safely leaves caravan");
        check(incoming.PawnsListForReading.SelectMany(p=>p.inventory.innerContainer).Any(t=>t==cargo && t.stackCount==7),
            "Phantom cargo retained on caravan");
        var dragon=pairs[0].mount;
        incoming.RemovePawn(dragon);
        incoming.RemovePawn(pairs[2].rider);
        var split=CaravanMaker.MakeCaravan(new[]{dragon,pairs[2].rider},Faction.OfPlayer,tile,false);
        log("Split dragon into a separate caravan");
        TravelArrival.Move(incoming,home.Tile);
        check(!DragonRiding.Riding(pairs[0].rider) && dragon.GetCaravan()==split,
            "Rider cannot mount a dragon in another caravan");
        check(DragonRiding.Rider(pairs[1].mount)==pairs[1].rider,"Home entry restores intact steed pair");
        TravelArrival.Move(split,home.Tile);
        check(pairs[2].rider.Spawned && !DragonRiding.Riding(pairs[2].rider) && dragon.Map==home &&
            people.Where(p=>p!=phantom).All(p=>p.Map==home),"Split parties reunite without stale riders");
    }
}
