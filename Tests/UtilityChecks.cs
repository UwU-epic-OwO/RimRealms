using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeUtility(Action<bool,string> check){
        check(Pages.Select(p=>p.id).Distinct().Count()==Pages.Length,"All spell keys unique");
        foreach(var page in UtilityPages){
            int i=DivineIndex(page.id);
            check(i>=0 && UtilityData.Book[page.id].classes.Split(' ').All(name=>
                SpellLists.Required(Enum.Parse<PathClass>(name),"",i)>0),"Utility list · "+page.name);
        }
        var map=Caster.Map;
        var saved=utilityEffects;
        Thing item=null;
        try{
            utilityEffects=null;
            CastUtility("languages",Caster,0);
            check(UtilityActive("languages") && UtilityFactor("ResearchSpeed")==1.3 && Ritual("languages",0),
                "Comprehend Languages grants research as a ritual");
            utilityEffects["languages"]=PowerTick;
            TickUtility();
            check(UtilityFactor("ResearchSpeed")==1,"Expired research boost is removed");
            check(!UtilityTarget("magicalSilence",Caster) && !UtilityTarget("rebuke",null),"Reaction checks reject invalid attackers");
            var cell=Arrivals(Caster.Position,8,false).First(c=>!c.GetThingList(map).Any() && UtilityAim("goodberry",c));
            item=ThingMaker.MakeThing(ThingDefOf.Apparel_Parka,ThingDefOf.Cloth);
            GenSpawn.Spawn(item,cell,map);
            item.HitPoints=1;
            check(GroundTarget("mending",cell),"Mending targets damaged item");
            UtilityRelease("mending",cell);
            check(item.HitPoints==21,"Mending restores durability");
            item.Destroy();
            UtilityRelease("goodberry",cell);
            item=cell.GetThingList(map).FirstOrDefault(t=>t.def.defName=="RawBerries");
            check(item?.stackCount==10,"Goodberry creates ten edible berries");
        }finally{
            if(item?.Spawned==true)item.Destroy();
            utilityEffects=saved;
            Invalidate();
        }
    }
}
