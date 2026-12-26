using System;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace RimDND;

public sealed partial class OriginComp
{
    Thing StockTestMetal(ThingDef def,int count,int minDistance=0)
    {
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,16,false).First(c=>
            c.InBounds(map) && c.Standable(map) && !c.Fogged(map) && c.GetZone(map)==null &&
            (minDistance==0 || !c.InHorDistOf(Caster.Position,minDistance)) &&
            c.GetEdifice(map)==null && !c.GetThingList(map).Any(t=>t.def.category==ThingCategory.Item) &&
            Caster.CanReach(c,PathEndMode.Touch,Danger.Some));
        var stock=new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile,map.zoneManager);
        map.zoneManager.RegisterZone(stock);
        stock.GetStoreSettings().filter.SetDisallowAll();
        stock.GetStoreSettings().filter.SetAllow(def,true);
        stock.AddCell(cell);
        var item=ThingMaker.MakeThing(def);
        item.stackCount=count;
        GenSpawn.Spawn(item,cell,map);
        item.SetForbidden(false);
        return item;
    }

    internal void FundTestMagic()
    {
        foreach(var def in new[]{ThingDefOf.Silver,ThingDefOf.Gold}){
            int count=def==ThingDefOf.Silver ? 500 : 4000;
            while(count>0)count-=StockTestMetal(def,Math.Min(count,def.stackLimit)).stackCount;
        }
    }

    internal void ProbeMaterial(Action<bool,string> check)
    {
        check(MaterialProblem("greater")!=null && MaterialProblem("cure")==null,"Unfunded spell components");
        var silver=StockTestMetal(ThingDefOf.Silver,97);
        var gold=StockTestMetal(ThingDefOf.Gold,91);
        gold.SetForbidden(true);
        check(MaterialProblem("greater")!=null,"Forbidden gold");
        gold.SetForbidden(false);
        var reservations=Caster.Map.reservationManager;
        var job=JobMaker.MakeJob(JobDefOf.Goto,gold.Position);
        check(reservations.Reserve(Caster,job,gold) && MaterialProblem("greater")!=null,"Reserved gold");
        reservations.Release(gold,Caster,job);
        check(MaterialProblem("holyAura")==null && MaterialProblem("bless")==null,"Reusable foci");
        PayMaterial("holyAura");
        PayMaterial("bless");
        check(MaterialProblem("greater")==null && silver.stackCount==97 && gold.stackCount==91,"Checks and foci preserve funds");
        PayMaterial("greater");
        check(silver.stackCount==7 && gold.stackCount==90 && MaterialProblem("holyAura")!=null,"Exact mixed payment");
        foreach(var item in new[]{silver,gold}){
            var zone=item.Position.GetZone(Caster.Map);
            item.Destroy();
            zone.Delete();
        }
    }
}
