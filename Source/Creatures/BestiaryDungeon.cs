using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

// Each plan includes a through route to the strongroom and a flanking route.
// @ is the stash, g a sentry, t a torch, + a column. Lowercase o is open sky.
internal static class BestiaryDungeon
{
    static readonly string[] Vault={
        "#####################",
        "#.....#...@...#.....#",
        "#..g..#.......#..g..#",
        "#.....#t.....t#.....#",
        "###.#####...#####.###",
        "#.........g.........#",
        "#..+..#########..+..#",
        "#.....#.......#.....#",
        "#..g..#...g...#..g..#",
        "#.....#.......#.....#",
        "##..#####...#####..##",
        "#....t#.......#t....#",
        "#..+.....+.+.....+..#",
        "#.....#.......#.....#",
        "#########...#########",
    };
    static readonly string[] Keep={
        "######  ####### #####",
        "#....####..@..###...#",
        "#.g..#.........#..g.#",
        "#....#t..+.+..t#....#",
        "##..#####...#####..##",
        "#ooooooooogooooooooo#",
        "#ooogooooooooooogooo#",
        " ooooo+ooooooo+ooooo#",
        " ooooooooooooooooooo#",
        "#ooooooooogooooooooo#",
        "###..#####o#####..###",
        "#....#ooooooooo#....#",
        "#....#ooooooooo#....#",
        "#....#ooooooooo#....#",
        "#########ooo#########",
    };
    internal static List<IntVec3> Build(Map map,SitePart stash,bool keep,List<IntVec3> fallback){
        var plan=keep?Keep:Vault;
        int w=plan[0].Length/2,h=plan.Length/2;
        int dx=Rand.Bool?1:-1,dz=Rand.Bool?1:-1;
        IntVec3 Cell(IntVec3 c,int x,int y)=>c+new IntVec3((x-w)*dx,0,(h-y)*dz);
        bool Clear(IntVec3 c){
            if(!c.InBounds(map) || c.Roofed(map) || c.GetEdifice(map)!=null || c.GetFirstPawn(map)!=null ||
                !c.GetTerrain(map).affordances.Contains(TerrainAffordanceDefOf.Heavy))return false;
            return c.GetThingList(map).All(t=>t is Plant || t is Filth);
        }
        bool Fits(IntVec3 center){
            var approach=Cell(center,w,plan.Length);
            if(!approach.InBounds(map) || !approach.Standable(map))return false;
            foreach(var c in CellRect.CenteredOn(center,2*w+1,2*h+1))
                if(!Clear(c))return false;
            return map.reachability.CanReachMapEdge(approach,TraverseParms.For(TraverseMode.PassDoors));
        }
        var center=GenRadial.RadialCellsAround(map.Center,42,true).FirstOrDefault(Fits);
        // Exceptionally rocky islands and modded biomes may not have room.
        // Never overwrite an existing structure or strand the quest rewards.
        if(center==default){
            var drop=fallback.Count>0?fallback[0]:CellFinder.RandomClosewalkCellNear(map.Center,map,35);
            stash.things?.TryDropAll(drop,map,ThingPlaceMode.Near);
            return fallback;
        }
        var sentries=new List<IntVec3>();
        var roofs=new List<IntVec3>();
        IntVec3 treasure=center;
        for(int y=0;y<plan.Length;y++)for(int x=0;x<plan[y].Length;x++){
            char mark=plan[y][x];
            if(mark==' ')continue;
            var c=Cell(center,x,y);
            foreach(var thing in c.GetThingList(map).OfType<Plant>().ToArray())thing.Destroy();
            map.terrainGrid.SetTerrain(c,mark=='o'?TerrainDefOf.FlagstoneSandstone:TerrainDefOf.TileSandstone);
            if(mark=='#' || mark=='+'){
                var wall=ThingMaker.MakeThing(mark=='#'?ThingDefOf.Wall:ThingDefOf.Column,ThingDefOf.BlocksGranite);
                GenSpawn.Spawn(wall,c,map);
                if(keep)wall.HitPoints=Rand.RangeInclusive(wall.MaxHitPoints/3,wall.MaxHitPoints);
            }else if(mark=='t')GenSpawn.Spawn(ThingDefOf.TorchLamp,c,map);
            else if(mark=='@')treasure=c;
            else if(mark=='g')sentries.Add(c);
            if(mark!='o' && (!keep || y<=4 || y>=10 && (x<=5 || x>=15)))roofs.Add(c);
        }
        foreach(var c in roofs)map.roofGrid.SetRoof(c,RoofDefOf.RoofConstructed);
        stash.things?.TryDropAll(treasure,map,ThingPlaceMode.Near);
        sentries.Shuffle();
        return sentries;
    }
}
