using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

internal sealed partial class FrontierRun
{
    // An outdoor pocket has its own surface biome, daylight and terrain. The
    // gate still owns its lifetime, just like a hall, including repeated visits.
    internal void Landscape(Map map){
        TerrainDef Ground(string id)=>DefDatabase<TerrainDef>.GetNamed(id);
        var water=Ground("WaterDeep");
        var ford=Ground("WaterShallow");
        var bridge=Ground("Bridge");
        var road=Ground("PackedDirt");
        var rich=Ground("SoilRich");
        foreach(var c in map.AllCells){
            int x=c.x-map.Center.x,z=c.z-map.Center.z;
            int dx=Math.Abs(x);
            if(job==GuildJob.BridgeToll && Math.Abs(z-(int)(2*Math.Sin(x*.18)))<=3){
                map.terrainGrid.SetTerrain(c,dx<=1 || dx>=12 && dx<=15?ford:water);
                if(dx<=1)map.terrainGrid.SetTerrain(c,bridge);
                continue;
            }
            bool trail=dx<=1 || job==GuildJob.Gunposts && Math.Abs(z-6)<=1 && dx<14;
            bool flowers=job==GuildJob.Apiary && dx>=4 && dx<=12 && z>=-5 && z<=11;
            map.terrainGrid.SetTerrain(c,trail?road:flowers?rich:TerrainDefOf.Soil);
            if(trail || c.CloseToEdge(map,1))continue;
            bool grove=dx>17 || Math.Abs(z)>20;
            string plant=grove && Rand.Chance(.24f)?"Plant_TreeOak":
                flowers && Rand.Chance(.38f)?"Plant_Dandelion":Rand.Chance(.19f)?"Plant_Grass":null;
            if(plant!=null)((Plant)GenSpawn.Spawn(ThingDef.Named(plant),c,map)).Growth=Rand.Range(.55f,1f);
        }
        MapGenerator.PlayerStartSpot=At(map,0,-17);
        GenSpawn.Spawn(ThingDef.Named("RR_StairExit"),MapGenerator.PlayerStartSpot,map);
    }

    void FieldWorks(Map map,Faction faction){
        void Put(string id,int x,int z,ThingDef stuff=null){
            var thing=ThingMaker.MakeThing(ThingDef.Named(id),stuff);
            if(thing.def.CanHaveFaction)thing.SetFactionDirect(faction);
            GenSpawn.Spawn(thing,At(map,x,z),map);
        }
        foreach(int s in new[]{-1,1}){
            switch(job){
                case GuildJob.Apiary:
                    for(int j=-7;j<=13;j++)Put("Fence",s*14,j,ThingDefOf.WoodLog);
                    for(int i=3;i<=13;i++){
                        if(i!=8)Put("Fence",s*i,-7,ThingDefOf.WoodLog);
                        Put("Fence",s*i,13,ThingDefOf.WoodLog);
                    }
                    foreach(int x in new[]{5,10})
                        foreach(int z in new[]{-3,2,7})Put("RR_ApiaryBox",s*x,z);
                    break;
                case GuildJob.BridgeToll:
                    Put("TorchLamp",s*2,5);
                    Put("TorchLamp",s*2,-5);
                    for(int i=3;i<8;i++)Put("Barricade",s*i,6,ThingDefOf.WoodLog);
                    break;
                case GuildJob.Gunposts:
                    int line=s<0?0:9;
                    for(int j=4;j<=11;j++){
                        Put("Sandbags",s*j,line,ThingDefOf.Cloth);
                        Put("Wall",s*j,line+5,ThingDefOf.BlocksGranite);
                    }
                    for(int j=1;j<=4;j++)Put("Barricade",s*11,line+j,ThingDefOf.Steel);
                    Put("TorchLamp",s*10,line+4);
                    Put("Table1x2c",s*5,line+3,ThingDefOf.WoodLog);
                    break;
            }
        }
    }

    void Vault(Map map){
        int fake=Rand.Range(0,3);
        for(int i=0;i<3;i++){
            var c=At(map,(i-1)*3,16);
            if(i==fake && BestiaryTrickComp.TryPlaceDisguise(ambusher,c,map))continue;
            var chest=(GuildChest)GenSpawn.Spawn(ThingDef.Named("RR_GuildChest"),c,map);
            chest.loot=i==1?"Gold":"Silver";
            chest.count=i==1?6:55;
        }
    }

    Map settlement;
    IntVec3 entry;
    Rot4 direction;
    int arrival;

    bool ValidEntry(Map map,IntVec3 c)=>c.Standable(map) && !c.Fogged(map) && c.GetEdifice(map)==null &&
        map.reachability.CanReachColony(c);

    internal bool Due=>GuildLedger.Now>=arrival;
    internal bool PrepareRaid(Map map){
        settlement=map;
        arrival=GuildLedger.Now+2500;
        entry=CellRect.WholeMap(map).GetEdgeCells(direction).Where(c=>ValidEntry(map,c))
            .OrderBy(c=>c.DistanceToSquared(map.Center)).DefaultIfEmpty(IntVec3.Invalid).First();
        return entry.IsValid;
    }

    internal bool Defend(GuildLedger g){
        var map=settlement;
        if(map==null || !Find.Maps.Contains(map) || !map.IsPlayerHome)return false;
        if(g.stage==GuildStage.Travel){
            if(!Due)return true;
            var cells=CellRect.WholeMap(map).GetEdgeCells(direction)
                .SelectMany(c=>Enumerable.Range(0,6).Select(depth=>c-direction.FacingCell*depth))
                .OrderBy(c=>c.DistanceToSquared(entry))
                .Where(c=>c.GetFirstPawn(map)==null && ValidEntry(map,c)).Take(count).ToArray();
            if(cells.Length<count)return false;
            var enemy=HostilePartner??Faction.OfAncientsHostile;
            for(int i=0;i<count;i++){
                var p=force.Spawn(force.members[i],map,cells[i],enemy);
                if(p==null){
                    foreach(var other in guards)other.Destroy();
                    return false;
                }
                guards.Add(p);
            }
            LordMaker.MakeNewLord(enemy,new LordJob_AssaultColony(enemy,false,false,false,false,true),map,guards);
            g.MarkTargets(guards,true);
        }
        g.targets.RemoveAll(p=>p==null || p.Dead || p.Downed || p.IsPrisoner || p.MapHeld!=map || !p.HostileTo(Faction.OfPlayer));
        if(g.targets.Count==0){
            g.party.AddRange(map.mapPawns.FreeColonistsSpawned);
            g.stage=GuildStage.Return;
        }
        return true;
    }
}
