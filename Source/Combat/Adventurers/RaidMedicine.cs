using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace RimDND;

public sealed partial class OriginComp
{
    int nextRaidTriage;
    // A newly generated field medic carries one real material payment. It can be
    // looted, lost or consumed. Loading a save or changing the cap never refills it.
    void PackRaidMedicine(){
        if(!HostileAdventurer || Caster.inventory==null || !RaidKit(build.ClassAt(1)).Contains("revivify") ||
            !Prepared("revivify") || !AvailablePage(SpellLists.Index("revivify")) || !EnemySpellAllowed("revivify"))return;
        var supply=ThingMaker.MakeThing(ThingDefOf.Silver);
        supply.stackCount=SilverCost("revivify");
        if(!Caster.inventory.innerContainer.TryAdd(supply))supply.Destroy();
    }
    bool RaidSilver(int cost,bool spend){
        var bag=Caster.inventory?.innerContainer;
        if(bag==null || bag.TotalStackCountOfDef(ThingDefOf.Silver)<cost)return false;
        if(spend){
            for(int i=bag.Count-1;i>=0 && cost>0;i--){
                var stack=bag[i];
                if(stack.def!=ThingDefOf.Silver)continue;
                int count=Math.Min(stack.stackCount,cost);
                stack.SplitOff(count).Destroy();
                cost-=count;
            }
        }
        return true;
    }
    void RejoinParty(Pawn revived){
        // Resurrection restores a faction, but a dead pawn can have left its assault group.
        if(!HostileAdventurer || !revived.Spawned || revived.Map!=Caster.Map || revived.Faction!=Caster.Faction ||
            revived.GetLord()!=null || Caster.GetLord() is not Lord party || party.faction!=revived.Faction)return;
        party.AddPawn(revived);
    }
    bool RaidBody(Corpse body)=>body?.InnerPawn is Pawn p && p is not SummonedPawn &&
        p.RaceProps.Humanlike && !p.IsPrisoner && !p.IsSlave && ReturnTarget("revivify",body) &&
        ReturnPlan(p,false,out _);

    bool RaidMedicine(){
        if(PowerTick<nextRaidTriage || !SpellReady || Caster.stances.FullBodyBusy ||
            spells?.nextRaidCast>PowerTick)return false;
        var kit=RaidKit(build.ClassAt(1));
        if(!kit.Contains("word") && !kit.Contains("cure"))return false;
        nextRaidTriage=PowerTick+45;
        if(RaidTriage(kit))return true;
        const string id="revivify";
        if(!kit.Contains(id) || !Prepared(id) || !EnemySpellAllowed(id) ||
            !RaidSilver(SilverCost(id),false) || CastProblem(id,3,automatic:true)!=null)return false;
        Corpse chosen=null;
        int best=-1;
        foreach(var body in GenRadial.RadialDistinctThingsAround(Caster.Position,Caster.Map,6f,true).OfType<Corpse>()){
            if(!RaidBody(body))continue;
            int value=body.InnerPawn.GetComp<OriginComp>()?.Build.Level??0;
            if(value<=best || Caster.Map.mapPawns.SpawnedPawnsInFaction(Caster.Faction).Any(p=>
                p!=Caster && p.GetComp<OriginComp>()?.spells is {adventurerCast:true,cast:id} s && s.body==body))continue;
            best=value;chosen=body;
        }
        return chosen!=null && BeginReturn(id,3,chosen,adventurer:true);
    }
}
