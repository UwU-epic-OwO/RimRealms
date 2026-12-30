using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeUtility(Action<bool,string> check){
        check(Pages.Select(p=>p.id).Distinct().Count()==Pages.Length,"All spell keys unique");
        var rites=("alarm messenger augury beastSense commune communeNature languages contactPlane detectMagic detectPoison "+
            "divination instantSummons feignDeath familiar forbiddance repose identify script tinyHut locateLife magicMouth "+
            "meldStone phantomSteed purifyFood telepathicBond silence animals disk unseen waterBreathing waterWalk").Split(' ');
        check(rites.Length==31 && rites.Distinct().Count()==31 && OptionalRitual("detectEvil"),"PHB rituals and legacy Tome entry");
        foreach(string id in rites){
            int i=SpellLists.Index(id);
            check(i>=ArcanePages && Ritual(id,0) && !Ritual(id,Pages[i].rank) &&
                Warmup(id,0)>Warmup(id,Pages[i].rank) && PayCast(id,0)==Pages[i].rank,
                "Ritual and fast casting paths · "+id);
        }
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
            check(ConjureGoodberries(cell),"Goodberry places a whole stack");
            item=cell.GetThingList(map).FirstOrDefault(t=>t.def.defName=="RR_Goodberry");
            check(item is MagicSupply && item.stackCount==10 && item.IngestibleNow &&
                Math.Abs(item.GetStatValue(StatDefOf.Nutrition)-.8f)<.001f,"Goodberry creates ten edible healing supplies");
        }finally{
            if(item?.Spawned==true)item.Destroy();
            utilityEffects=saved;
            Invalidate();
        }
    }
}
