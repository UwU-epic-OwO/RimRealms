using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal static class GuildCaverns
{
    // Keep the marked paths clear. Grow patches out from the cave walls, leaving
    // the center of each room free for actors, the beacon and future vaults.
    internal static void Dress(Map map,CryptPlan plan,Dictionary<IntVec3,TerrainDef> floor){
        bool ice=plan==CryptPlan.Ice, toxic=plan==CryptPlan.Toxic;
        var terrain=DefDatabase<TerrainDef>.GetNamed(ice?"RR_Glacier":toxic?"RR_SporeBed":"RR_CinderCrust");
        var prop=ThingDef.Named(ice?"RR_IceSpire":toxic?"RR_SporeCaps":"RR_SmokeVent");
        var placed=new List<IntVec3>();
        var center=map.Center;
        var edge=floor.Keys.Where(c=>GenAdj.CardinalDirections.Any(d=>!floor.ContainsKey(c+d))).ToList();
        edge.Shuffle();
        foreach(var c in edge){
            var offset=c-center;
            int x=Math.Abs(offset.x),z=offset.z;
            if(x<=2 && (Math.Abs(z)<=4 || z>=8 || Math.Abs(z+17)<=2) ||
                Math.Abs(x-17)<=3 && (Math.Abs(z)<=3 || Math.Abs(z-17)<=3) ||
                !ice && !toxic && offset.LengthHorizontalSquared<=16 ||
                c.GetThingList(map).Count!=0 || GenAdj.AdjacentCells.Any(d=>(c+d).GetEdifice(map) is Building_Door) ||
                placed.Any(p=>p.InHorDistOf(c,ice?5.5f:6.5f)))continue;
            // Avoid cluttering single-file passages.
            if(GenAdj.AdjacentCells.Count(d=>floor.ContainsKey(c+d))<4)continue;
            placed.Add(c);
            GenSpawn.Spawn(prop,c,map);
            foreach(var cell in GenRadial.RadialCellsAround(c,ice?4f:3f,true)){
                if(!floor.TryGetValue(cell,out var ground) || cell!=c && (cell.GetEdifice(map)!=null ||
                    cell==center+new IntVec3(0,0,-19) || ground.defName is "MetalTile" or "AncientTile" or "TileMarble"))continue;
                if(cell==c || cell.DistanceToSquared(c)<=(ice?9:4) || Rand.Chance(.45f))
                    map.terrainGrid.SetTerrain(cell,terrain);
            }
        }
    }
}

public sealed class GuildSmokeVent : Building
{
    public override void TickRare(){
        base.TickRare();
        if(!Spawned || Position.Fogged(Map))return;
        // A single-cell puff disperses before it can screen the adjacent lane.
        GasUtility.AddGas(Position,Map,GasType.BlindSmoke,255);
        foreach(var d in GenAdj.CardinalDirections){
            var c=Position+d;
            if(c.InBounds(Map) && c.Standable(Map) && c.GetEdifice(Map) is not Building_Door)
                GasUtility.AddGas(c,Map,GasType.BlindSmoke,180);
        }
        FleckMaker.ThrowSmoke(DrawPos,Map,2f);
    }
}

public sealed class GuildSporeCaps : Building
{
    public override void Destroy(DestroyMode mode=DestroyMode.Vanish){
        var map=Spawned && mode==DestroyMode.KillFinalize?Map:null;
        var center=Position;
        base.Destroy(mode);
        if(map==null)return;
        foreach(var p in map.mapPawns.AllPawnsSpawned.ToArray()){
            if(!p.RaceProps.IsFlesh || !p.Position.InHorDistOf(center,3) ||
                !GenSight.LineOfSight(center,p.Position,map,true))continue;
            float dose=.15f*Math.Clamp(1-p.GetStatValue(StatDefOf.ToxicResistance),0f,1f)*
                (p.GetComp<OriginComp>()?.CloudkillFactor??1f);
            if(dose>0)HealthUtility.AdjustSeverity(p,HediffDefOf.ToxicBuildup,dose);
        }
        MoteMaker.ThrowText(center.ToVector3Shifted(),map,"RR_Spores".Translate());
    }
}
