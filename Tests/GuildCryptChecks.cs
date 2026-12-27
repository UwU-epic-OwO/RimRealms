using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

internal static class GuildCryptChecks
{
    internal static void Prepare(){
        if(GenCommandLine.CommandLineArgPassed("rrcloister"))CryptRooms.Requested=CryptPlan.Cloister;
        if(GenCommandLine.CommandLineArgPassed("rrfoundry"))CryptRooms.Requested=CryptPlan.Foundry;
        if(GenCommandLine.CommandLineArgPassed("rrvolcanic"))CryptRooms.Requested=CryptPlan.Volcanic;
        if(GenCommandLine.CommandLineArgPassed("rrtoxic"))CryptRooms.Requested=CryptPlan.Toxic;
        if(GenCommandLine.CommandLineArgPassed("rrice"))CryptRooms.Requested=CryptPlan.Ice;
    }

    // A reachable chest is insufficient if the only approach crosses a spike
    // trap. Walk the real carved tiles, treating every trap as a solid wall.
    internal static void Routes(Map map,Action<bool,string> check){
        IntVec3 At(int x,int z)=>map.Center+new IntVec3(x,0,z);
        var start=At(0,-17);
        var all=map.listerThings.AllThings;
        bool Clear(IntVec3 c)=>c.InBounds(map) && c.Roofed(map) &&
            (c.Walkable(map) || c.GetEdifice(map) is Building_Door) &&
            !c.GetThingList(map).Any(t=>t is Building_Trap);
        HashSet<IntVec3> Flood(Func<int,int,bool> allowed){
            var seen=new HashSet<IntVec3>{start};
            var queue=new Queue<IntVec3>();
            queue.Enqueue(start);
            while(queue.Count>0){
                var cell=queue.Dequeue();
                foreach(var d in GenAdj.CardinalDirections){
                    var next=cell+d;
                    if(!seen.Contains(next) && allowed(next.x-map.Center.x,next.z-map.Center.z) && Clear(next)){
                        seen.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }
            return seen;
        }
        var reached=Flood((x,z)=>true);
        bool Touch(IntVec3 c)=>GenAdj.CardinalDirections.Any(d=>reached.Contains(c+d)) &&
            map.reachability.CanReach(start,c,PathEndMode.Touch,TraverseParms.For(TraverseMode.PassDoors));
        var vessel=all.FirstOrDefault(t=>t.def.defName=="RR_Phylactery");
        var anchors=new[]{At(0,0),At(0,17),At(-17,0),At(17,0),At(-17,17),At(17,17)};
        check(all.Single(t=>t.def.defName=="RR_StairExit").Position==start && Clear(start) &&
            anchors.Where(c=>vessel?.Position!=c).All(Touch),"Safe lanes to all unsealed rooms and targets");
        if(vessel!=null)check(!reached.Contains(vessel.Position) && GenAdj.AdjacentCells.All(d=>
            (vessel.Position+d).GetEdifice(map)?.Stuff==ThingDefOf.Plasteel) &&
            GenAdj.CardinalDirections.Any(d=>Touch(vessel.Position+d)),"A breachable vault with no free path to its heart");
        var chests=all.OfType<GuildChest>().ToList();
        if(GenCommandLine.CommandLineArgPassed("rrcrypt") || GenCommandLine.CommandLineArgPassed("rrlich"))
            check(chests.Count is 2 or 3 && chests.Count(c=>c.def.defName=="RR_GuildCache" &&
                GuildGoods.Runes.Contains(c.loot))==1 && chests.All(c=>Touch(c.Position)) &&
                map.GetComponent<GuildAmbush>().Armed,"One sealed rune cache, at most two other chests and a sentry");
        var traps=all.Where(t=>t.def.defName=="TrapSpike" && t.Faction==Faction.OfAncientsHostile).ToList();
        check(traps.Count==(vessel==null?6:8) && traps.All(t=>t.Position.DistanceTo(start)>7f),
            "Exactly six traps plus two at the phylactery");
        var geology=At(0,-19).GetTerrain(map).defName;
        var expected=CryptRooms.Requested;
        var guild=GuildLedger.CurrentLedger;
        if(guild.stage==GuildStage.Assault && chests.Count==0)
            expected=guild.job switch{
                GuildJob.Sabotage=>CryptPlan.Foundry,
                GuildJob.Signal=>CryptPlan.Volcanic,
                GuildJob.Archive=>CryptPlan.Toxic,
                GuildJob.Rescue=>CryptPlan.Ice,
                _=>expected
            };
        if(expected==CryptPlan.Volcanic)check(geology=="MetalTile","Volcanic cavern generated");
        if(expected==CryptPlan.Toxic)check(geology=="AncientTile","Toxic grotto generated");
        if(expected==CryptPlan.Ice)check(geology=="TileLimestone","Ice cave generated");
        if(geology is "MetalTile" or "AncientTile" or "TileLimestone"){
            var (surface,light)=geology switch{
                "MetalTile"=>("RR_CinderCrust","RR_SmokeVent"),
                "AncientTile"=>("RR_SporeBed","RR_SporeCaps"),
                _=>("RR_Glacier","RR_IceSpire")
            };
            check(reached.Count(c=>c.GetTerrain(map).defName==surface)>=10 &&
                all.Count(t=>t.def.defName==light && t.TryGetComp<CompGlower>()!=null)>=3,
                "Lit cavern features and reachable "+surface);
            if(chests.Count!=0)check(!start.Fogged(map) && anchors.All(c=>c.Fogged(map)),
                "Arrival room revealed without exposing the cave");
            if(geology=="MetalTile"){
                check(GenRadial.RadialCellsAround(map.Center,4,false).All(Clear),"Open defense ring");
                foreach(var direction in new[]{IntVec3.East,IntVec3.West,IntVec3.North})
                    check(Enumerable.Range(1,17).All(i=>Clear(map.Center+direction*i) &&
                        (map.Center+direction*i).GetEdifice(map) is not Building_Door),
                        "Unbarred approach from wave spawn "+direction);
            }else if(geology=="AncientTile"){
                check(reached.Contains(At(0,10)) && reached.Contains(At(0,14)) &&
                    !GenSight.LineOfSight(At(0,14),At(0,18),map),"Blind spot behind the archive posts");
                foreach(int s in new[]{-1,1})
                    check(Flood((x,z)=>x*s>=-1 && (z<6 || z>=18 || x*s>=6)).Contains(At(0,18)),
                        "Rear path outside both guard posts "+s);
            }else{
                check(Flood((x,z)=>x>=-2 && (z<=-12 || x>=14)).Contains(At(17,14)),
                    "Rescue through the outer ice crescent");
                check(Flood((x,z)=>x>=-2 && (x<=6 || z>=3) && (z<10 || x>=10)).Contains(At(17,14)),
                    "Rescue through the inner fissure past the watch");
            }
            return;
        }
        bool cloister=At(0,0).GetTerrain(map).defName=="TileMarble";
        bool foundry=At(17,-17).GetTerrain(map).defName=="TileSlate";
        if(expected==CryptPlan.Cloister)check(cloister,"Cloister generated");
        if(expected==CryptPlan.Foundry)check(foundry,"Foundry generated");
        if(!cloister && !foundry)return;
        bool North(Func<int,int,bool> rule)=>Flood(rule).Contains(At(0,17));
        if(cloister)check(North((x,z)=>Math.Abs(x)<=2),"Direct marble aisle");
        foreach(int side in new[]{-1,1}){
            if(cloister)check(North((x,z)=>x*side>=0 && (Math.Abs(z)>=12 || x*side>=24)),
                "Outer walk avoids both sentries "+side);
            else{
                check(North((x,z)=>x*side>=0 && (Math.Abs(z)>=12 || x*side>=13)),"Guarded kiln lane "+side);
                check(North((x,z)=>x*side>=0 && x*side<=12),"Workshop crosscut avoids both sentries "+side);
            }
        }
    }

    internal static void Verify(Map map,Action<bool,string> check){
        Routes(map,check);
        var all=map.listerThings.AllThings;
        check(all.OfType<GuildChest>().Any(c=>c.def.defName=="RR_GuildCache" && c.loot!=null) &&
            all.Any(t=>t.def==ThingDefOf.Silver),"Sealed crate and loose treasure");
        check(all.Count(t=>t.def.defName=="TrapSpike" && t.Faction==Faction.OfAncientsHostile)>=6 &&
            map.GetComponent<GuildAmbush>().Armed,"Hostile traps and concealed sentry");

        // Use a spare chest. The live cache and potential mimic must survive for the save test.
        var cell=map.Center+new IntVec3(2,0,-17);
        var chest=(GuildChest)GenSpawn.Spawn(ThingDef.Named("RR_GuildChest"),cell,map);
        chest.loot="RR_Holding";
        int Count()=>all.Count(t=>t.def.defName=="RR_Holding");
        int before=Count();
        chest.TakeDamage(new DamageInfo(DamageDefOf.Bullet,1000f,10f));
        check(chest.Destroyed && chest.loot==null && Count()==before+1,"Shooting the chest releases its item exactly once");
    }
}
