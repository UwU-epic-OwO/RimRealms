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
    }

    // A reachable chest is insufficient if the only approach crosses a spike
    // trap. Walk the real carved tiles, treating every trap as a solid wall.
    internal static void Routes(Map map,Action<bool,string> check){
        IntVec3 At(int x,int z)=>map.Center+new IntVec3(x,0,z);
        var start=At(0,-17);
        var all=map.listerThings.AllThings;
        bool Clear(IntVec3 c)=>c.InBounds(map) && c.GetTerrain(map).IsFloor &&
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
        bool cloister=At(0,0).GetTerrain(map).defName=="TileMarble";
        bool foundry=At(17,-17).GetTerrain(map).defName=="TileSlate";
        if(CryptRooms.Requested==CryptPlan.Cloister)check(cloister,"Cloister generated");
        if(CryptRooms.Requested==CryptPlan.Foundry || GuildLedger.CurrentLedger.job==GuildJob.Sabotage &&
            GuildLedger.CurrentLedger.stage==GuildStage.Assault && chests.Count==0)check(foundry,"Foundry generated");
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
