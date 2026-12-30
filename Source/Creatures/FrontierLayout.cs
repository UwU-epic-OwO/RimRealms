using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal static class FrontierLayout
{
    [ThreadStatic] internal static FrontierRun Request;

    // Validate the floor graph before changing the map. The only prison approach is one cell wide.
    internal static HashSet<IntVec3> Plan(Map map,FrontierRun run,bool fallback){
        var floor=new HashSet<IntVec3>();
        IntVec3 At(int x,int z)=>run.At(map,x,z);
        void Room(int x,int z,int w,int h){
            foreach(var c in CellRect.CenteredOn(At(x,z),2*w+1,2*h+1))floor.Add(c);
        }
        int bend=fallback?-7:-6-(int)((uint)run.seed%4);
        Room(0,-17,5,4);
        Room(0,-10,1,8);
        Room(0,bend,15,1);
        Room(0,bend,3,3);
        Room(0,6,1,9);
        Room(0,14,5,5);
        Room(0,0,4,3);
        foreach(int x in new[]{-14,14}){
            Room(x,0,4,4);
            Room(x,-5,1,5);
            Room(x,14,4,4);
            Room(x,7,x==14?0:1,4);
        }
        Room(-7,14,7,1);
        if(run.Mine || run.Hold)Room(7,14,7,1);
        if(run.Mine || !fallback && (run.seed&4)!=0)Room(0,0,14,1);
        return floor;
    }
    internal static bool Safe(Map map,FrontierRun run,HashSet<IntVec3> floor){
        if(floor.Any(c=>!c.InBounds(map) || c.CloseToEdge(map,1)))return false;
        IntVec3 At(int x,int z)=>run.At(map,x,z);
        var gate=At(14,7);
        HashSet<IntVec3> Walk(bool closed){
            var seen=new HashSet<IntVec3>();
            var queue=new Queue<IntVec3>();
            queue.Enqueue(At(0,-17));
            while(queue.Count>0){
                var c=queue.Dequeue();
                if(!floor.Contains(c) || closed && c==gate || !seen.Add(c))continue;
                foreach(var d in GenAdj.CardinalDirections)queue.Enqueue(c+d);
            }
            return seen;
        }
        var open=Walk(false);
        var shut=Walk(true);
        return open.Count==floor.Count && open.Contains(gate) && open.Contains(At(14,14)) &&
            shut.Contains(At(14,0)) && shut.Contains(At(-14,0)) && shut.Contains(At(0,14)) &&
            shut.Contains(At(-14,14)) && shut.Contains(At(14,5)) &&
            (!FrontierRun.Rescue(run.job) || !shut.Contains(At(14,14)));
    }
    internal static void Build(Map map,FrontierRun run){
        var floor=Plan(map,run,false);
        if(!Safe(map,run,floor)){
            floor=Plan(map,run,true);
            if(!Safe(map,run,floor))throw new InvalidOperationException("Frontier map too small");
        }
        var dark=DefDatabase<TerrainDef>.GetNamed("TileGranite");
        foreach(var c in floor){
            foreach(var thing in c.GetThingList(map).ToArray())thing.Destroy();
            map.terrainGrid.SetTerrain(c,run.Mine || GenAdj.CardinalDirections.Any(d=>!floor.Contains(c+d))?dark:TerrainDefOf.TileSandstone);
            map.roofGrid.SetRoof(c,RoofDefOf.RoofRockThick);
        }
        foreach(var c in floor)
            foreach(var d in GenAdj.CardinalDirections){
                var n=c+d;
                if(!floor.Contains(n) && n.GetEdifice(map)==null)
                    GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.BlocksGranite),n,map);
            }
        var torch=ThingDef.Named("TorchLamp");
        foreach(var (x,z) in new[]{(-3,-16),(-17,3),(17,3),(-3,17),(17,17),(-17,17)})
            GenSpawn.Spawn(ThingMaker.MakeThing(torch,torch.MadeFromStuff?GenStuff.DefaultStuffFor(torch):null),run.At(map,x,z),map);
        MapGenerator.PlayerStartSpot=run.At(map,0,-17);
        GenSpawn.Spawn(ThingDef.Named("RR_StairExit"),MapGenerator.PlayerStartSpot,map);
    }
}
