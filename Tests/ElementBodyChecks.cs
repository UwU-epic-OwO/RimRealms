using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeElementBody(Action<bool,string> check){
        var map=Caster.Map;
        var start=GenRadial.RadialCellsAround(Caster.Position,30,false).First(c=>c.InBounds(map) &&
            !c.Fogged(map) && c.Standable(map) && c.GetFirstPawn(map)==null && !c.ContainsStaticFire(map) &&
            (c+IntVec3.East).InBounds(map) && !(c+IntVec3.East).Fogged(map) &&
            (c+IntVec3.East).Standable(map) && !(c+IntVec3.East).GetThingList(map).Any());
        var stone=SummonedPawn.CallEarth(Caster,start);
        var rock=GenSpawn.Spawn(ThingDef.Named("Granite"),start+IntVec3.East,map);
        try{
            var core=stone.RaceProps.body.AllParts.Single(p=>p.def.defName=="RR_TerraCore");
            var fists=stone.RaceProps.body.AllParts.Where(p=>p.def.defName=="RR_TerraFist").ToArray();
            check(stone.EarthFunctional && stone.EarthCanHaul && fists.Length==2 && !stone.Downed &&
                stone.RaceProps.Animal && !Creatures.Of(stone).CanHeal,"Basalt mantle has two working fists and a resonance core");
            map.designationManager.AddDesignation(new Designation(rock.Position,DesignationDefOf.Mine));
            var job=TerraMiner.FindMine(stone);
            check(job?.def==JobDefOf.Mine && job.targetA.Thing==rock,"Elemental accepts a vanilla mining designation");
            stone.health.AddHediff(HediffDefOf.MissingBodyPart,fists[0]);
            check(stone.EarthFunctional && stone.EarthCanHaul && stone.TerraParts=="_l" &&
                TerraMiner.FindMine(stone)!=null,"One stone fist is sufficient for work");
            stone.health.AddHediff(HediffDefOf.MissingBodyPart,core);
            check(!stone.EarthFunctional && stone.EarthCanHaul && !stone.Downed && stone.TerraParts=="_lc" &&
                TerraMiner.FindMine(stone)==null,"Core loss disables mining and Stone fist but leaves hauling intact");
            stone.health.RestorePart(core);
            stone.health.AddHediff(HediffDefOf.MissingBodyPart,fists[1]);
            check(!stone.EarthFunctional && !stone.EarthCanHaul && stone.TerraParts=="_lr" &&
                TerraMiner.FindMine(stone)==null,"Losing both fists stops all labor");
        }finally{
            map.designationManager.DesignationAt(rock.Position,DesignationDefOf.Mine)?.Delete();
            if(!rock.Destroyed)rock.Destroy();
            if(stone.Spawned)stone.Dissolve();
        }
    }
}
