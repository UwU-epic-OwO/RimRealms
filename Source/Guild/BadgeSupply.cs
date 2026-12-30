using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

public sealed class BadgeStock : StockGenerator
{
    internal int chance;
    public override bool HandlesThingDef(ThingDef def)=>def==GuildBadge.Def;
    public override Tradeability TradeabilityFor(ThingDef def)=>HandlesThingDef(def)?Tradeability.All:Tradeability.None;
    public override IEnumerable<Thing> GenerateThings(PlanetTile tile,Faction faction=null){
        if(GuildBadge.Roll(chance,AdventureRules.Now.trade))
            yield return GuildBadge.Create(chance>=35?Rand.RangeInclusive(1,2):1);
    }
}

[StaticConstructorOnStartup]
internal static class BadgeSupply
{
    static readonly HashSet<ThingSetMaker> ruins=new();
    static readonly ThingSetMaker rewards;
    static BadgeSupply(){
        foreach(var trader in DefDatabase<TraderKindDef>.AllDefsListForReading){
            string id=trader.defName.ToLowerInvariant();
            if(id.Contains("visitor") || trader.stockGenerators==null)continue;
            int chance=id.Contains("exotic")?(trader.orbital?40:35):
                id.Contains("combat")?20:id.Contains("bulk")?15:
                id.StartsWith("base_")?(id.Contains("neolithic") || id.Contains("tribal")?10:30):0;
            if(chance==0)continue;
            var stock=new BadgeStock{chance=chance};
            stock.ResolveReferences(trader);
            trader.stockGenerators=new(trader.stockGenerators){stock};
        }
        foreach(var def in DefDatabase<ThingSetMakerDef>.AllDefsListForReading){
            string id=def.defName;
            if(id=="Reward_ItemsStandard")rewards=def.root;
            if(id=="MapGen_AncientTempleContents" || id.StartsWith("MapGen_AncientComplexRoomLoot") ||
                id.Contains("HermeticCrate") || id=="MapGen_OrbitalItemStash")ruins.Add(def.root);
        }
        new Harmony("rimrealms.badges").Patch(AccessTools.DeclaredMethod(typeof(ThingSetMaker),"Generate",
            new[]{typeof(ThingSetMakerParams)}),prefix:new HarmonyMethod(typeof(BadgeSupply),nameof(Reserve)),
            postfix:new HarmonyMethod(typeof(BadgeSupply),nameof(Include)));
    }

    // Reserve the value before vanilla chooses the rest, without removing generated quest targets.
    static bool Allowed(ThingSetMakerParams p)=>p.validator?.Invoke(GuildBadge.Def)!=false &&
        p.filter?.Allows(GuildBadge.Def)!=false && !(p.maxThingMarketValue<GuildBadge.Def.BaseMarketValue);
    static bool Reserve(ThingSetMaker __instance,ref ThingSetMakerParams __0,ref List<Thing> __result,out bool __state){
        __state=false;
        if(__instance!=rewards || __0.totalMarketValueRange is not FloatRange range ||
            range.max<GuildBadge.Def.BaseMarketValue || !Allowed(__0) || !GuildBadge.Roll(15,AdventureRules.Now.quest))return true;
        float cost=GuildBadge.Def.BaseMarketValue;
        if(range.min<=cost && !(__0.countRange?.min>1)){
            __result=new(){GuildBadge.Create()};
            return false;
        }
        if(range.min<=cost)return true;
        if(__0.countRange is IntRange count){
            if(count.max<2)return true;
            __0.countRange=new IntRange(Math.Max(1,count.min-1),count.max-1);
        }
        __0.totalMarketValueRange=new FloatRange(range.min-cost,range.max-cost);
        __state=true;
        return true;
    }
    static void Include(ThingSetMaker __instance,ThingSetMakerParams __0,List<Thing> __result,bool __state){
        if(__result==null)return;
        if(__state || (ruins.Contains(__instance) && Allowed(__0) && GuildBadge.Roll(18,AdventureRules.Now.loot)))
            __result.Add(GuildBadge.Create());
    }
}
