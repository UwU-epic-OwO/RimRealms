using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    static int SilverCost(string id) => id switch {
        "bless" => 5,
        "circle" or "continualFlame" or "secretChest" => 50,
        "reincarnate" or "awaken"=>1000,
        "createUndead"=>150,
        "arcaneLock" or "shadowCreation"=>25,
        "script"=>10,
        "simulacrum"=>1500, "summonDragon"=>500, "planarShift"=>250, "greatGate"=>5000, "astralScout"=>1100,
        "clone"=>3000, "magicJar"=>500,
        "planarBinding"=>250,
        "planarAlly"=>500,
        "glyph"=>200,
        "symbol"=>1000,
        "hallow" or "forbiddance"=>1000,
        "guardsWards" or "magicMouth"=>10,
        "contingency" => 1500,
        "bindCircle" => 500,
        "familiar" => 10,
        "greater" or "stoneskin" => 100,
        "revivify" => 300,
        "raise" => 500,
        "beast" => 200,
        "earth" or "construct" or "aberration" => 400,
        "celestial" => 500,
        "fiend" => 600,
        "resurrect" or "holyAura" or "feast" => 1000,
        "trueReturn" => 25000,
        _ => 0
    };

    string MaterialProblem(string id)
    {
        int cost=SilverCost(id);
        // A raiding priest carries a reusable holy symbol in their loadout.
        // This never supplies consumables or survives as a free focus on recruitment.
        if(HostileAdventurer && id is ("holyAura" or "bless") && ReusableFocus(id) &&
            Array.IndexOf(RaidKit(Build.ClassAt(1)),id)>=0)return null;
        if(id=="revivify" && HostileAdventurer && RaidSilver(cost,false))return null;
        if(cost==0 || FindMaterials(cost,null))return null;
        string purpose=ReusableFocus(id) ? "a reusable focus worth" : "components worth";
        return $"Requires {purpose} {cost} silver in reachable colony storage. 1 gold counts as 10 silver. Forbidden and reserved stacks are excluded.";
    }

    void PayMaterial(string id)
    {
        int cost=SilverCost(id);
        if(cost==0 || ReusableFocus(id))return;
        if(id=="revivify" && HostileAdventurer && RaidSilver(cost,true))return;
        var payment=new List<(Thing stack,int count)>();
        if(!FindMaterials(cost,payment)){
            Log.Error($"[RimRealms] Components disappeared during resolution of {id}.");
            return;
        }
        foreach(var (stack,count) in payment)stack.SplitOff(count).Destroy();
    }

    bool FindMaterials(int cost,List<(Thing stack,int count)> payment)
    {
        var map=Caster.Map;
        if(map==null || Caster.Faction!=Faction.OfPlayer)return false;
        var area=Caster.playerSettings?.EffectiveAreaRestrictionInPawnCurrentMap;
        void Collect(ThingDef def,int value){
            foreach(var item in map.listerThings.ThingsOfDef(def)){
                if(item.Position.Fogged(map) || area!=null && !area[item.Position] ||
                    item.IsForbidden(Faction.OfPlayer) || map.reservationManager.IsReserved(item) ||
                    !item.IsInValidStorage())continue;
                var storage=item.GetSlotGroup()?.parent;
                if(storage is not Zone_Stockpile && !(storage is Thing shelf &&
                    shelf.Faction==Faction.OfPlayer && !shelf.IsForbidden(Faction.OfPlayer)))continue;
                if(!Caster.CanReserveAndReach(item,PathEndMode.Touch,Danger.Some))continue;
                int count=Math.Min(item.stackCount,cost/value);
                payment?.Add((item,count));
                cost-=count*value;
                if(cost==0)break;
            }
        }
        Collect(ThingDefOf.Silver,1);
        if(cost==0)return true;
        // Return loose change from the last silver stacks before taking whole gold.
        int change=(10-cost%10)%10;
        cost+=change;
        while(payment!=null && change>0){
            int index=payment.Count-1;
            var (stack,count)=payment[index];
            if(change<count)payment[index]=(stack,count-change);
            else payment.RemoveAt(index);
            change-=count;
        }
        Collect(ThingDefOf.Gold,10);
        return cost==0;
    }
}
