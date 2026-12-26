using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// The seven quest anchors stay fixed for GuildEncounter. Vary how they connect,
// including which side rooms can be reached without crossing the central hall.
public sealed class CryptRooms : GenStep
{
    public override int SeedPart=>718428;

    public override void Generate(Map map,GenStepParams parms){
        var floor=new Dictionary<IntVec3,TerrainDef>();
        var doors=new List<(IntVec3 cell,IntVec3 across)>();
        var props=new List<(IntVec3 cell,string vanilla,string medieval)>();
        var tile=TerrainDefOf.TileSandstone;
        var dark=DefDatabase<TerrainDef>.GetNamed("TileGranite");
        var wood=DefDatabase<TerrainDef>.GetNamed("WoodPlankFloor");
        IntVec3 At(int x,int z)=>map.Center+new IntVec3(x,0,z);

        void Room(int x,int z,bool barracks=false){
            int w=Rand.RangeInclusive(4,6),h=Rand.RangeInclusive(4,6);
            bool bevel=Rand.Bool;
            var center=At(x,z);
            foreach(var c in CellRect.CenteredOn(center,w*2+1,h*2+1)){
                int inset=Math.Min(w-Math.Abs(c.x-center.x),h-Math.Abs(c.z-center.z));
                if(bevel && Math.Abs(c.x-center.x)+Math.Abs(c.z-center.z)>w+h-2)continue;
                floor[c]=inset==1?dark:barracks?wood:tile;
            }
            // Keep the axes, chest alcoves and both southern approach lanes clear.
            void Prop(int dx,int dz,string id,string optional=null)=>
                props.Add((At(x+dx,z+dz),id,optional));
            Prop(-3,3,"TorchLamp");
            if(x==0 && z==-17){
                Prop(3,-3,"TorchLamp");
                return;
            }
            if(barracks){
                Prop(-3,-2,"Stool");
                Prop(3,-2,"Stool");
                Prop(3,2,"PlantPot","DankPyon_CandleStand");
                Prop(-3,-3,"PlantPot","DankPyon_Vase");
            }else{
                foreach(int dx in new[]{-3,3}){
                    Prop(dx,-3,"Column");
                    if(z==17 && x!=0)Prop(dx,2,"SculptureSmall","DankPyon_ArmorStatue");
                }
                if(z==0)Prop(3,3,"PlantPot","DankPyon_Vase");
            }
        }

        // Each passage joins two neighboring rooms. The middle three tiles
        // form a doorway, with the rest of the tunnel wide enough to flank.
        void Link(int x,int z,int dx,int dz){
            var across=new IntVec3(dz,0,dx);
            for(int i=1;i<17;i++)
                for(int j=-1;j<=1;j++){
                    var cell=At(x+dx*i+dz*j,z+dz*i+dx*j);
                    if(!floor.ContainsKey(cell))floor.Add(cell,j==0?tile:dark);
                }
            doors.Add((At(x+8*dx,z+8*dz),across));
        }

        Room(0,-17);
        foreach(int x in new[]{-17,0,17}){
            Room(x,0,x!=0 && Rand.Bool);
            Room(x,17);
        }
        int side=Rand.Bool?1:-1;
        void Wing(int sign){
            Room(sign*17,-17,true);
            Link(0,-17,sign,0);
            Link(17*sign,-17,0,1);
        }
        // North gallery joins the two possible reliquaries to the throne.
        Link(-17,17,1,0);
        Link(0,17,1,0);
        switch(Rand.Range(0,4)){
            case 0: // Three parallel aisles.
                Link(0,-17,0,1);
                Link(-17,0,1,0);
                Link(0,0,1,0);
                foreach(int x in new[]{-17,0,17})Link(x,0,0,1);
                break;
            case 1: // Split entrance, central blind vault.
                Wing(-1);
                Wing(1);
                Link(-17,0,0,1);
                Link(17,0,0,1);
                Link(0,0,0,1);
                break;
            case 2: // Winding route with a shortcut through one barracks.
                Wing(side);
                Link(0,-17,0,1);
                Link(0,0,-side,0);
                Link(-17,0,0,1);
                Link(17,0,0,1);
                break;
            default: // Off-center approach with a fork at the gatehouse.
                Wing(side);
                Link(-17,0,1,0);
                Link(0,0,1,0);
                Link(0,0,0,1);
                Link(-17*side,0,0,1);
                break;
        }

        foreach(var pair in floor){
            var c=pair.Key;
            foreach(var t in c.GetThingList(map).ToArray())t.Destroy();
            map.terrainGrid.SetTerrain(c,pair.Value);
            map.roofGrid.SetRoof(c,RoofDefOf.RoofRockThick);
        }
        foreach(var c in floor.Keys)
            foreach(var d in GenAdj.CardinalDirections){
                var n=c+d;
                if(!floor.ContainsKey(n) && n.GetEdifice(map)==null)
                    GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.BlocksGranite),n,map);
            }
        foreach(var (cell,across) in doors){
            GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Door,ThingDefOf.WoodLog),cell,map);
            foreach(int sign in new[]{-1,1})
                GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.WoodLog),cell+new IntVec3(across.x*sign,0,across.z*sign),map);
        }
        foreach(var (cell,vanilla,medieval) in props){
            var def=medieval==null?null:DefDatabase<ThingDef>.GetNamedSilentFail(medieval);
            if(def==null || def.size.x!=1 || def.size.z!=1)def=ThingDef.Named(vanilla);
            GenSpawn.Spawn(ThingMaker.MakeThing(def,def.MadeFromStuff?GenStuff.DefaultStuffFor(def):null),cell,map);
        }

        // Never trap the arrival chamber, a single-width doorway, or a captive.
        // Alternating offset plates leave a walkable lane around each trap.
        foreach(int sign in new[]{-1,1}){
            Trap(map,At(17*sign-2*sign,Rand.Bool?1:-1));
            Trap(map,At(4*sign,17+(Rand.Bool?1:-1)));
            Trap(map,At(17*sign+sign,3));
        }
        void Scatter(int x,int z,string id,int count){
            var item=ThingMaker.MakeThing(ThingDef.Named(id));
            item.stackCount=Math.Min(count,item.def.stackLimit);
            GenSpawn.Spawn(item,At(x,z),map);
        }
        Scatter(-2,19,"Silver",Rand.RangeInclusive(30,85));
        Scatter(-19,15,"Gold",Rand.RangeInclusive(2,6));
        Scatter(19,15,"ComponentIndustrial",Rand.RangeInclusive(1,3));
        foreach(int sign in new[]{-1,1})
            Scatter(17*sign+2*sign,-2,new[]{"Beer","MealSurvivalPack","MedicineHerbal"}.RandomElement(),Rand.RangeInclusive(2,5));

        MapGenerator.PlayerStartSpot=At(0,-17);
        GenSpawn.Spawn(ThingDef.Named("RR_StairExit"),MapGenerator.PlayerStartSpot,map);
    }

    static void Trap(Map map,IntVec3 cell){
        var trap=ThingMaker.MakeThing(ThingDef.Named("TrapSpike"),ThingDefOf.WoodLog);
        trap.SetFactionDirect(Faction.OfAncientsHostile);
        GenSpawn.Spawn(trap,cell,map);
    }

    internal static void Fortify(Map map,IntVec3 vessel,int side){
        // Seal the vessel itself. The party needs to breach one segment,
        // even when it can fire down the corridor or bypass the guards.
        foreach(var offset in GenAdj.AdjacentCells){
            var wall=ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.Plasteel);
            wall.SetFactionDirect(Faction.OfAncientsHostile);
            GenSpawn.Spawn(wall,vessel+offset,map);
        }
        foreach(var offset in new[]{new IntVec3(0,0,-2),new IntVec3(-2*side,0,0)})
            GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.BlocksGranite),vessel+offset,map);
        Trap(map,vessel+new IntVec3(side,0,-2));
        Trap(map,vessel+new IntVec3(-2*side,0,1));
    }
}
