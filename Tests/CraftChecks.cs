using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeCraft(Action<bool,string> check){
        foreach(var page in CraftPages){
            int i=DivineIndex(page.id);
            check(i>=0 && CraftSpell(page.id) && GroundSpell(page.id) && CraftClasses(page.id).Split(' ')
                .All(name=>SpellLists.Required(Enum.Parse<PathClass>(name),"",i)>0),"Colony magic · "+page.name);
        }
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,12,false).First(c=>CraftAim("shadowCreation",c) && BlockLanding(c).IsValid);
        CastCraft("script",cell,1);
        var sign=cell.GetThingList(map).OfType<IllusorySign>().FirstOrDefault();
        try{
            check(sign!=null && !CraftAim("script",cell),"Script occupies one clear tile");
            if(sign!=null){
                sign.message="South caravan gate";
                check(sign.GetInspectString().Contains(sign.message) && sign.expires==PowerTick+600000,
                    "Script reveals its words on inspection for ten days");
            }
        }finally{if(sign?.Spawned==true)sign.Destroy();}
        var old=WaterParty(Caster.Position).ToDictionary(c=>c,c=>c.waterBreathingUntil);
        try{
            CastCraft("waterBreathing",Caster.Position,3);
            check(old.Count>0 && old.Count<=10 && old.Keys.All(c=>c.BreathingWater && c.waterBreathingUntil==PowerTick+60000),
                "Water Breathing protects up to ten allies for one day");
        }finally{foreach(var pair in old)pair.Key.waterBreathingUntil=pair.Value;}
        var drop=BlockLanding(cell);
        var rock=ThingMaker.MakeThing(ThingDef.Named("ChunkGranite"));
        GenSpawn.Spawn(rock,cell,map);
        try{
            rock.SetForbidden(false,false);
            check(!CraftAim("shadowCreation",cell) && CraftAim("fabricate",cell),"Fabricate needs one loose stone chunk");
            CastCraft("fabricate",cell,4);
            check(rock.Destroyed && drop.GetThingList(map).Any(t=>t.def.defName=="BlocksGranite" && t.stackCount==20),
                "Fabricate consumes one chunk for twenty blocks");
            check(!CraftAim("fabricate",cell),"A chunk cannot be spent twice");
        }finally{
            if(rock.Spawned)rock.Destroy();
            foreach(var t in drop.GetThingList(map).Where(t=>t.def.defName=="BlocksGranite").ToArray())t.Destroy();
        }
    }
}
