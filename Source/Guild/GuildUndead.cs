using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

internal static class GuildUndead
{
    const string Kind="RR_CryptUndead";
    internal static bool IsUndead(Pawn pawn)=>pawn?.mutant?.Def?.defName==Kind;

    // Use the same Core mutant machinery as bound dead, without a summoner or a timer.
    // Turning clears the old lord, so assign defense duties after conversion.
    internal static void Prepare(Pawn lich){
        if(IsUndead(lich))return;
        // Turning normally drops the weapon. Keep the exact weapon (including CE ammo).
        var held=lich.equipment?.Primary;
        if(held!=null)lich.equipment.Remove(held);
        try{MutantUtility.SetPawnAsMutantInstantly(lich,DefDatabase<MutantDef>.GetNamed(Kind),RotStage.Dessicated);}
        finally{if(held!=null)lich.equipment.AddEquipment(held);}
    }

    internal static void Guard(Map map,IntVec3 vesselPosition,int level){
        var faction=Faction.OfAncientsHostile;
        var guards=new List<Pawn>();
        var cells=GenRadial.RadialCellsAround(vesselPosition,5f,false).Where(c=>
            c.InBounds(map) && c.Standable(map) && c.GetFirstPawn(map)==null && c.GetEdifice(map)==null &&
            !c.GetThingList(map).Any(t=>t is Building_Trap) && GenSight.LineOfSight(c,vesselPosition,map,true)).ToList();
        foreach(var offset in GenAdj.CardinalDirections){
            if(cells.Count==0)break;
            var cell=cells.OrderBy(c=>c.DistanceToSquared(vesselPosition+offset*3)).First();
            cells.Remove(cell);
            var role=guards.Count%2==0?PathClass.Fighter:PathClass.Ranger;
            var guard=GuildCompany.Spawn(map,cell,faction,role,Math.Clamp(level/2,3,10),false);
            if(guard==null)continue;
            Prepare(guard);
            guard.Name=new NameSingle("RR_BoneSentinel".Translate(guards.Count+1));
            guards.Add(guard);
        }
        if(guards.Count>0)LordMaker.MakeNewLord(faction,new LordJob_DefendPoint(vesselPosition,5f,12f),map,guards);
    }

    internal static void Provision(Pawn pawn)=>pawn.Map.GetComponent<GuildProvisions>().Add(pawn);
}

// Only the original defenders have supplies. A captive, recruit or departing
// pawn returns to ordinary hunger and sleep, even if it later comes back.
public sealed class GuildProvisions : MapComponent
{
    List<Pawn> defenders=new();
    public GuildProvisions(Map map):base(map){}
    internal void Add(Pawn pawn)=>defenders.Add(pawn);
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Collections.Look(ref defenders,"rrSuppliedGuards",LookMode.Reference);
        defenders??=new();
    }
    public override void MapComponentTick(){
        if(defenders.Count!=0 && GenTicks.TicksGame%600==0)Resupply();
    }
    internal void Resupply(){
        for(int i=defenders.Count-1;i>=0;i--){
            var p=defenders[i];
            if(p?.Map!=map || p.Dead || p.IsPrisoner || p.IsSlave || !p.HostileTo(Faction.OfPlayer) || GuildUndead.IsUndead(p)){
                defenders.RemoveAt(i);
                continue;
            }
            if(p.needs?.food is { } food)food.CurLevelPercentage=Math.Max(food.CurLevelPercentage,.8f);
            if(p.needs?.rest is { } rest)rest.CurLevelPercentage=Math.Max(rest.CurLevelPercentage,.8f);
        }
    }
}
