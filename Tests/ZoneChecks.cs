using System;
using System.Linq;
using Verse;
using RimWorld;

namespace RimDND;
public sealed partial class OriginComp
{
    internal void ProbeZones(Action<bool,string> check){
        foreach(var page in ZonePages){
            int i=DivineIndex(page.id);
            check(i>=0 && ZoneSpell(page.id) && GroundSpell(page.id) && Concentration(page.id) &&
                GroundRange(page.id)==ZoneRange(page.id) && FieldRadius(page.id)==ZoneRadius(page.id) &&
                ZoneClasses(page.id).Split(' ').All(c=>SpellLists.Required(Enum.Parse<PathClass>(c),"",i)>0),
                "Zone setup · "+page.name);
        }
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,15,false).First(c=>GroundTarget("guardianFaith",c) &&
            c.GetFirstPawn(map)==null && !map.mapPawns.AllPawnsSpawned.Any(p=>p.Position.InHorDistOf(c,6)));
        var foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        try{
            GenSpawn.Spawn(foe,cell,map);
            CastZone("guardianFaith",cell,4);
            check(ZoneFocused && zoneBlows==1 && zoneNext>PowerTick,"Guardian attacks once on creation");
            TickZoneSpells();
            check(zoneBlows==1,"Guardian pulse respects cadence");
            CastZone("delayedFireball",cell,7);
            check(zoneId=="delayedFireball" && zoneEnd==PowerTick+360 && zoneBlows==0,"Delayed blast replaces guardian");
            EndConcentration();
            check(!ZoneFocused,"Dropping concentration safely disarms delayed blast");
            // The guardian can kill the first pirate or knock them out of the field.
            if(foe.Spawned)foe.Destroy();
            if(foe.Corpse?.Spawned==true)foe.Corpse.Destroy();
            foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            GenSpawn.Spawn(foe,cell,map);
            CastZone("antimagicField",cell,8);
            var other=foe.GetComp<OriginComp>();
            check(ZoneFocused && other.InAntimagic && !InAntimagic,"Antimagic respects the field boundary");
            EndConcentration();
            check(!other.InAntimagic,"Dropping the field immediately permits casting");
        }finally{
            EndZoneFocus();
            if(foe.Spawned)foe.Destroy();
            if(foe.Corpse?.Spawned==true)foe.Corpse.Destroy();
        }
    }
}
