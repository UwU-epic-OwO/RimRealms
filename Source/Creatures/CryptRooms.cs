using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

internal enum CryptPlan { Aisles, Split, Winding, Gatehouse, Cloister, Foundry, Volcanic, Toxic, Ice }

// The seven quest anchors stay fixed for GuildEncounter. Vary how they connect,
// including which side rooms can be reached without crossing the central hall.
public sealed class CryptRooms : GenStep
{
    public override int SeedPart=>718428;

    // Map generation is synchronous. The source map alone cannot distinguish
    // a contract gate from an independent lead on the same home map.
    [ThreadStatic] internal static CryptPlan? Requested;

    public override void Generate(Map map,GenStepParams parms){
        if(FrontierLayout.Request is {} run && FrontierRun.Outdoors(run.job)){run.Landscape(map);return;}
        var plan=Requested??(CryptPlan)Rand.Range(0,9);
        if(FrontierLayout.Request!=null){FrontierLayout.Build(map,FrontierLayout.Request);return;}
        var rock=plan switch{
            CryptPlan.Volcanic=>ThingDef.Named("Slate"),
            CryptPlan.Toxic=>ThingDef.Named("Limestone"),
            CryptPlan.Ice=>ThingDef.Named("Marble"),
            _=>null
        };
        var floor=new Dictionary<IntVec3,TerrainDef>();
        var doors=new List<(IntVec3 cell,IntVec3 across)>();
        var props=new List<(IntVec3 cell,string vanilla,string medieval)>();
        var tile=TerrainDefOf.TileSandstone;
        var dark=DefDatabase<TerrainDef>.GetNamed("TileGranite");
        var wood=DefDatabase<TerrainDef>.GetNamed("WoodPlankFloor");
        IntVec3 At(int x,int z)=>map.Center+new IntVec3(x,0,z);

        void Room(int x,int z,bool barracks=false){
            int w=Rand.RangeInclusive(4,6),h=Rand.RangeInclusive(4,6);
            if(plan==CryptPlan.Cloister && x!=0)w=Math.Min(w,5);
            if(plan==CryptPlan.Foundry && z==0)w=h=4;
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

        if(rock!=null)Cavern();
        else{
            Room(0,-17);
            foreach(int x in new[]{-17,0,17}){
                if(x!=0 || plan is not (CryptPlan.Cloister or CryptPlan.Foundry))
                    Room(x,0,x!=0 && Rand.Bool);
                Room(x,17);
            }
            // North gallery joins the two possible reliquaries to the throne.
            Link(-17,17,1,0);
            Link(0,17,1,0);
        }
        int side=Rand.Bool?1:-1;
        void Wing(int sign){
            Room(sign*17,-17,true);
            Link(0,-17,sign,0);
            Link(17*sign,-17,0,1);
        }
        switch(plan){
            case CryptPlan.Aisles: // Three parallel aisles.
                Link(0,-17,0,1);
                Link(-17,0,1,0);
                Link(0,0,1,0);
                foreach(int x in new[]{-17,0,17})Link(x,0,0,1);
                break;
            case CryptPlan.Split: // Split entrance, central blind vault.
                Wing(-1);
                Wing(1);
                Link(-17,0,0,1);
                Link(17,0,0,1);
                Link(0,0,0,1);
                break;
            case CryptPlan.Winding: // Winding route with a shortcut through one barracks.
                Wing(side);
                Link(0,-17,0,1);
                Link(0,0,-side,0);
                Link(-17,0,0,1);
                Link(17,0,0,1);
                break;
            case CryptPlan.Gatehouse: // Off-center approach with a fork at the gatehouse.
                Wing(side);
                Link(-17,0,1,0);
                Link(0,0,1,0);
                Link(0,0,0,1);
                Link(-17*side,0,0,1);
                break;
            case CryptPlan.Cloister:
                Cloister();
                break;
            case CryptPlan.Foundry:
                Foundry();
                break;
        }

        void Pave(int x,int z,int halfWidth,int halfHeight,TerrainDef material){
            foreach(var c in CellRect.CenteredOn(At(x,z),halfWidth*2+1,halfHeight*2+1))
                floor[c]=material;
        }

        void Cloister(){
            // Marble leads straight to the north gallery. Two rows of stone
            // screens break crossfire while leaving the central aisle exposed.
            var marble=DefDatabase<TerrainDef>.GetNamed("TileMarble");
            for(int z=-8;z<=8;z++){
                int span=Math.Min(7,12-Math.Abs(z));
                for(int x=-span;x<=span;x++)
                    floor[At(x,z)]=Math.Abs(x) switch{0 or 1=>marble,2 or 6=>dark,_=>tile};
            }
            Link(0,-17,0,1);
            Link(0,0,0,1);
            Pave(0,-13,1,4,marble);
            foreach(int s in new[]{-1,1}){
                for(int z=-6;z<=6;z+=3){
                    if(z==0)continue;
                    props.Add((At(3*s,z),"Column",null));
                    floor.Remove(At(3*s,z-Math.Sign(z)));
                }
                props.Add((At(6*s,3),"TorchLamp",null));
                props.Add((At(6*s,-3),"Urn","DankPyon_Vase"));
                Link(0,0,s,0);

                // A longer processional walk reaches the reliquary behind
                // the sentry room. A side door lets the party turn in for loot.
                Link(0,-17,s,0);
                Pave(7*s,-17,5,0,dark);
                Pave(17*s,-17,5,3,dark);
                Pave(17*s,-17,4,2,marble);
                Pave(25*s,0,1,18,dark);
                Pave(25*s,0,0,17,marble);
                props.Add((At(26*s,0),"TorchLamp",null));
                foreach(int z in new[]{-17,0,17}){
                    Pave(22*s,z,2,1,tile);
                    doors.Add((At(23*s,z),IntVec3.North));
                    if(z!=0)props.Add((At(25*s,z-Math.Sign(z)*3),"TorchLamp",null));
                }
                foreach(int dx in new[]{-3,0,3}){
                    props.Add((At(17*s+dx,-19),"Urn","DankPyon_Vase"));
                    props.Add((At(17*s+dx,-15),dx==0?"TorchLamp":"Column",null));
                }
            }
        }

        void Foundry(){
            // No straight path from the stair. Choose either kiln, then
            // take its guarded north door or cut inward through the slag hall.
            var slate=DefDatabase<TerrainDef>.GetNamed("TileSlate");
            Pave(0,0,5,4,slate);
            Pave(0,0,4,3,wood);
            Link(0,0,0,1);
            foreach(int s in new[]{-1,1}){
                Link(0,-17,s,0);
                Pave(16*s,-16,6,6,dark);
                Pave(16*s,-16,5,5,slate);
                Pave(6*s,-17,4,1,slate);
                Pave(12*s,-18,9,0,wood);
                Link(17*s,-17,0,1);
                Link(17*s,0,0,1);
                // Keep the hearth behind a deep stone jamb. The open
                // loading apron is a firing lane, barrels supply low cover.
                int kiln=17*s;
                for(int i=-2;i<=2;i++)floor.Remove(At(kiln+i,-13));
                foreach(int dx in new[]{-2,2}){
                    floor.Remove(At(kiln+dx,-14));
                    floor.Remove(At(kiln+dx,-15));
                    props.Add((At(kiln+dx,-20),"AncientBarrel",null));
                }
                props.Add((At(kiln,-14),"TorchLamp",null));
                props.Add((At(kiln+s,-11),"TorchLamp",null));
                props.Add((At(12*s,-20),"TorchLamp",null));
                props.Add((At(21*s,-16),"AncientBarrel",null));
                Pave(11*s,-9,1,3,wood);
                Pave(8*s,-5,1,3,wood);
                Pave(9*s,-7,1,1,wood);
                Pave(6*s,-2,1,1,wood);
                props.Add((At(7*s,-7),"TorchLamp",null));
                doors.Add((At(11*s,-9),IntVec3.East));
                doors.Add((At(6*s,-2),IntVec3.North));
                props.Add((At(3*s,2),"AncientBarrel",null));
                props.Add((At(4*s,3),"TorchLamp",null));
            }
        }

        void Cavern(){
            bool lava=plan==CryptPlan.Volcanic, toxic=plan==CryptPlan.Toxic;
            var ground=DefDatabase<TerrainDef>.GetNamed(lava?"TileSlate":toxic?"MossyTerrain":"TileLimestone");
            var trail=DefDatabase<TerrainDef>.GetNamed(lava?"MetalTile":toxic?"AncientTile":"TileMarble");
            void Prop(int x,int z,string id)=>props.Add((At(x,z),id,null));

            // Vary each lobe independently. Its inner apron stays free of
            // pinches at the chest, guard posts and both possible lich vaults.
            void Hollow(int x,int z,int rx,int rz){
                float phase=Rand.Value*6.28f;
                for(int i=-rx;i<=rx;i++)
                    for(int j=-rz;j<=rz;j++){
                        double u=(double)i/rx,v=(double)j/rz,a=Math.Atan2(v,u);
                        if(u*u+v*v<.91+.23*Math.Sin(3*a+phase)+.15*Math.Cos(7*a-phase) ||
                            Math.Max(Math.Abs(i),Math.Abs(j))<=3)
                            floor[At(x+i,z+j)]=ground;
                    }
            }
            // Sweep an uninterrupted three-wide path along the bends, with
            // paving only on the fast lanes. The necks keep fog between areas.
            void Cut(bool paved,params (int x,int z)[] points){
                for(int i=1;i<points.Length;i++){
                    var (x,z)=points[i-1];
                    int dx=points[i].x-x,dz=points[i].z-z,n=Math.Max(Math.Abs(dx),Math.Abs(dz));
                    for(int j=0;j<=n;j++){
                        int cx=x+dx*j/n,cz=z+dz*j/n;
                        foreach(var c in CellRect.CenteredOn(At(cx,cz),3,3))
                            if(!floor.ContainsKey(c))floor.Add(c,ground);
                        if(paved)floor[At(cx,cz)]=trail;
                    }
                }
            }
            void Neck(int x,int z,IntVec3 across){
                var c=At(x,z);
                for(int i=-4;i<=4;i++)
                    if(Math.Abs(i)>1)floor.Remove(c+across*i);
                doors.Add((c,across));
            }
            // Distinct silhouettes at the stairs, junction and north objective.
            Hollow(0,-17,lava?7:toxic?6:5,lava?5:toxic?7:8);
            Hollow(0,0,lava?10:toxic?7:5,lava?8:toxic?6:8);
            Hollow(0,17,lava?6:toxic?7:8,lava?7:toxic?6:5);
            Cut(true,(0,-17),(0,17));
            Neck(0,-9,IntVec3.East);
            foreach(int s in new[]{-1,1}){
                Hollow(17*s,0,lava?7:toxic?8:5,lava?6:toxic?5:8);
                Hollow(17*s,17,lava?6:toxic?5:7,lava?6:toxic?8:6);
                if(lava){
                    // Three unbarred approaches meet on a riveted platform.
                    // Slag ribs shelter defenders without blocking the waves.
                    Cut(true,(0,0),(17*s,0));
                    Cut(false,(0,-17),(10*s,-17),(16*s,-12),(19*s,-7),(17*s,0));
                    Neck(9*s,-17,IntVec3.North);
                    Cut(false,(17*s,0),(14*s,7),(20*s,12),(17*s,17));
                    Cut(false,(17*s,17),(8*s,21),(0,17));
                    Neck(16*s,9,IntVec3.East);
                    foreach(int dz in new[]{-1,1}){
                        floor.Remove(At(5*s,4*dz));
                        floor.Remove(At(6*s,4*dz));
                        Prop(4*s,3*dz,"ChunkSlate");
                    }
                    Prop(3*s,-19,"TorchLamp");
                    Prop(3*s,-15,"ChunkSlate");
                    Prop(19*s,-3,"TorchLamp");
                    Prop(20*s,19,"ChunkSlate");
                    Prop(s*3,14,"TorchLamp");
                }else if(toxic){
                    // The short paved lane goes past both archive posts.
                    // A meandering western drain and the eastern fungus beds
                    // each reach a rear door behind the rock at the lectern.
                    Cut(false,(17*s,0),((s<0?21:14)*s,7),(17*s,13),(17*s,17));
                    Cut(false,(17*s,17),(12*s,20),(6*s,20),(0,18));
                    Neck(9*s,20,IntVec3.North);
                    Prop(3*s,-19,"AncientBarrel");
                    Prop(20*s,-2,"AncientBarrel");
                    Prop(20*s,19,"Glowstool");
                    Prop(3*s,18,"AncientSmallCrate");
                }else{
                    Cut(true,(17*s,17),(10*s,16),(0,17));
                    Neck(9*s,16,IntVec3.North);
                    Prop(3*s,-16,"ChunkMarble");
                    Prop(3*s,2,"ChunkMarble");
                    Prop(19*s,-3,"ChunkMarble");
                    Prop(20*s,19,"ChunkMarble");
                    Prop(3*s,15,"Urn");
                }
            }
            if(lava){
                Pave(0,-17,2,2,trail);
                for(int i=-4;i<=4;i++)Pave(0,i,Math.Min(4,6-Math.Abs(i)),0,trail);
            }else if(toxic){
                Pave(0,-19,1,1,trail);
                Cut(false,(0,-17),(-10,-17),(-19,-13),(-22,-6),(-17,0));
                Neck(-9,-17,IntVec3.North);
                Cut(false,(0,0),(9,-4),(17,0));
                Neck(8,-3,IntVec3.North);
                Neck(0,8,IntVec3.East);
                // Keep the rear entrance out of the guards' sightline.
                for(int i=-2;i<=2;i++)floor.Remove(At(i,15));
                foreach(var (x,z) in new[]{(-3,-14),(3,-15),(-3,2),(3,3),(-15,-2),(-20,2),(15,-3),(20,1)}){
                    floor[At(x,z)]=ground;
                    Prop(x,z,"Glowstool");
                }
            }else{
                // The long outside crescent enters the cell from the east.
                // A second fissure cuts diagonally past the northern watch.
                Cut(false,(0,-17),(9,-17),(17,-20),(24,-13),(24,-6),(17,0));
                Neck(9,-17,IntVec3.North);
                Cut(false,(17,0),(24,4),(26,10),(24,16),(17,17));
                Cut(false,(0,0),(7,4),(11,6),(13,12),(17,17));
                Neck(11,7,IntVec3.East);
                Cut(false,(0,0),(-8,-3),(-13,-5),(-17,0));
                Cut(true,(-17,0),(-20,8),(-17,17));
                Neck(0,10,IntVec3.East);
                foreach(int z in new[]{-4,4,7})floor.Remove(At(-2,z));
                Prop(-2,-20,"Urn");
                Prop(2,-20,"Urn");
            }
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
                if(floor.ContainsKey(n))continue;
                var existing=n.GetEdifice(map);
                if(rock!=null){
                    if(existing?.def==rock)continue;
                    existing?.Destroy();
                    GenSpawn.Spawn(rock,n,map);
                }else if(existing==null)
                    GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,ThingDefOf.BlocksGranite),n,map);
            }
        var doorStuff=plan switch{
            CryptPlan.Volcanic=>ThingDefOf.Steel,
            CryptPlan.Toxic=>ThingDef.Named("BlocksLimestone"),
            CryptPlan.Ice=>ThingDef.Named("BlocksMarble"),
            _=>ThingDefOf.WoodLog
        };
        foreach(var (cell,across) in doors){
            GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Door,doorStuff),cell,map);
            foreach(int sign in new[]{-1,1})
                GenSpawn.Spawn(ThingMaker.MakeThing(ThingDefOf.Wall,doorStuff),cell+new IntVec3(across.x*sign,0,across.z*sign),map);
        }
        foreach(var (cell,vanilla,medieval) in props){
            var def=medieval==null?null:DefDatabase<ThingDef>.GetNamedSilentFail(medieval);
            if(def==null || def.size.x!=1 || def.size.z!=1)def=ThingDef.Named(vanilla);
            GenSpawn.Spawn(ThingMaker.MakeThing(def,def.MadeFromStuff?GenStuff.DefaultStuffFor(def):null),cell,map);
        }

        // Never trap the arrival chamber, a single-width doorway, or a captive.
        // Alternating offset plates leave a walkable lane around each trap.
        foreach(int sign in new[]{-1,1}){
            Trap(map,At(15*sign,plan==CryptPlan.Volcanic?-3:Rand.Bool?1:-1));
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
        if(rock!=null)GuildCaverns.Dress(map,plan,floor);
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
