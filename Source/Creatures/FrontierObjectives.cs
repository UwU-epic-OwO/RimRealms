using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

internal sealed partial class FrontierRun
{
    // All points are inside the authored rooms. Mirror once with the floor plan.
    // Index zero is the marked target even when the actual leader is an override.
    (int x,int z) Station(int i){
        if(job==GuildJob.BridgeToll)return (0,0);
        if(job==GuildJob.Apiary)return (0,3);
        if(job==GuildJob.Gunposts)return force.members[i].role==PathClass.Fighter?(7+i/2%3,10):(-7-i/2%3,1);
        if(job==GuildJob.HungryVault)return i==0?(0,14):(i%2==0?3:-3,11+i%3);
        if(i==0)return job==GuildJob.Mine?(14,14):(0,14);
        int side=i%2==0?1:-1;
        int lane=side*(1+(i-1)/2%4);
        var member=force.members[i];
        if(force.company==CompanyKind.Cult && member.Caster){
            int row=force.members.Take(i).Count(m=>m.Caster);
            // Keep space for the ritual table. Later casters hold the side galleries.
            return row switch{
                0=>(-2,15),1=>(2,15),2=>(-4,17),3=>(4,17),
                4=>(-2,19),5=>(2,19),
                _=>(row%2==0?-13:13,11+row%3*2)
            };
        }
        return force.company switch{
            CompanyKind.Cave=> (i%3) switch {
                1=>(side,1),2=>(-14,1),_=>(14,1)},
            CompanyKind.Greenskins=>(i%4) switch{
                0=>(lane,11),1=>(-14,0),2=>(14,0),_=>(lane,0)},
            CompanyKind.Dragon=>i<=4?(lane,12):i%3==0?(lane,0):(side*14,1),
            CompanyKind.Hunters=>i%3==0?(lane,11):(side*12,0),
            CompanyKind.Mercenaries=>i%3==0?(side*2,11):(side*(2+i/3%3),1),
            CompanyKind.Cult=>i%3==0?(lane,0):(lane,11),
            CompanyKind.Undead=>i<=3?(lane,11):(i%3-1,i/3%4-1),
            _=>(lane,i%2==0?16:12)
        };
    }

    // Only low cover and furnishings. Keep the middle file, doors, cache,
    // trap switches and the return corridor clear. Cover is never an objective.
    void Furnish(Map map,Faction faction){
        void Place(string id,int x,int z,ThingDef material=null){
            var cell=At(map,x,z);
            if(cell.GetFirstPawn(map)!=null || cell.GetEdifice(map)!=null || !cell.Standable(map))return;
            var thing=ThingMaker.MakeThing(ThingDef.Named(id),material);
            if(thing.def.CanHaveFaction)thing.SetFactionDirect(faction);
            GenSpawn.Spawn(thing,cell,map);
        }
        if(Outdoors(job)){FieldWorks(map,faction);return;}
        if(job==GuildJob.HungryVault)Vault(map);
        Place("TorchLamp",4,3);
        Place("TorchLamp",4,12);
        Place("TorchLamp",-4,12);
        switch(force.company){
            case CompanyKind.Mercenaries:
                foreach(int x in new[]{-4,-3,-2,2,3,4}){
                    Place("Sandbags",x,0,ThingDefOf.Cloth);
                    if(System.Math.Abs(x)!=4)Place("Barricade",x,10,ThingDefOf.Steel);
                }
                break;
            case CompanyKind.Hunters:
                foreach(int side in new[]{-1,1})
                    foreach(int x in new[]{11,12,16,17})Place("Barricade",side*x,-1,ThingDefOf.WoodLog);
                break;
            case CompanyKind.Cult:
                Place("Table1x2c",0,17,ThingDefOf.BlocksGranite);
                foreach(int x in new[]{-2,2})Place("TorchLamp",x,17);
                break;
            case CompanyKind.Undead:
                foreach(int x in new[]{-4,4})Place("Sarcophagus",x,14,ThingDefOf.BlocksGranite);
                break;
        }
    }

    void Deploy(Map map,Faction faction){
        var squads=new Dictionary<IntVec3,List<Pawn>>();
        for(int i=0;i<count;i++){
            var (x,z)=Station(i);
            var anchor=At(map,x,z);
            // Search within this room, including at the maximum 48-member roll.
            var cell=GenRadial.RadialCellsAround(anchor,9,true).First(c=>c.InBounds(map) &&
                c.z>=map.Center.z-3 && c.Standable(map) && c.GetFirstPawn(map)==null &&
                !c.GetThingList(map).Any(t=>t is Building) && GenSight.LineOfSight(anchor,c,map,true));
            var pawn=force.Spawn(force.members[i],map,cell,faction);
            if(pawn==null)return;
            pawn.Rotation=Rot4.South;
            guards.Add(pawn);
            var rally=force.company switch{
                CompanyKind.Adventurers=>At(map,0,14),
                CompanyKind.Greenskins or CompanyKind.Hunters or CompanyKind.Dragon=>At(map,System.Math.Abs(x)>9?x:0,z>8?13:0),
                CompanyKind.Undead=>At(map,0,z>8?13:0),
                _=>anchor
            };
            if(!squads.TryGetValue(rally,out var squad))squads.Add(rally,squad=new());
            squad.Add(pawn);
        }
        foreach(var pair in squads)
            LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(pair.Key,pair.Value.Count>1?3f:1.5f,
                force.company==CompanyKind.Undead?16f:11f,addFleeToil:false),map,pair.Value);
    }

    // The all-target contract already persists its living roster. The changed
    // vanilla lord job also survives withdrawal and re-entry.
    internal void Rally(GuildLedger ledger,Map map){
        if(job!=GuildJob.WarrensRace || peaceful || ledger.targets.Count==0)return;
        var defenders=ledger.targets.Where(p=>p?.Map==map && !p.Downed && !p.Dead && p.HostileTo(Faction.OfPlayer));
        var groups=defenders.Select(p=>p.GetLord()).Where(l=>l?.LordJob is LordJob_DefendPoint).Distinct().ToList();
        if(groups.Count==0 || !defenders.Any(p=>ledger.party.Any(q=>q?.Map==map && !q.Downed &&
            q.Position.InHorDistOf(p.Position,13) && GenSight.LineOfSight(p.Position,q.Position,map))))return;
        foreach(var lord in groups){
            lord.SetJob(new LordJob_AssaultColony(lord.faction,false,false,false,false,false),false);
            lord.GotoToil(lord.Graph.StartingToil);
        }
    }
}
