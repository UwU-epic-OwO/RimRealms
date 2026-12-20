using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeWards(Action<bool,string> check){
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,10,false).First(c=>StructureAim("glyph",c) &&
            GenAdj.CardinalDirections.Any(d=>(c+d).InBounds(map) && (c+d).Standable(map) &&
            !(c+d).Fogged(map) && (c+d).GetFirstPawn(map)==null));
        var old=(runeTrigger,runePayload,storedTrigger);
        Pawn foe=null;
        try{
            check(AutomaticPrayer("magicalSilence") && !CounterThreat(null),"Counterspell supports filtered automation");
            storedTrigger=0;
            check(!MeetsSafeguard(new DamageInfo(DamageDefOf.Blunt,10)) && MeetsSafeguard(new DamageInfo(DamageDefOf.Blunt,20)),"Heavy hit contingency threshold");
            storedTrigger=2;
            check(!MeetsSafeguard(new DamageInfo(DamageDefOf.Blunt,30)) && MeetsSafeguard(new DamageInfo(DamageDefOf.Bullet,5)),"Ranged contingency ignores melee");
            CastStructure("forbiddance",cell,6);
            check(SealedArrival(map,cell) && !GroundTarget("misty",cell),"Forbiddance seals local teleport landings");
            cell.GetEdifice(map).Destroy();
            runePayload=null;runeTrigger=2;
            CastStructure("symbol",cell,7);
            var trap=(SpellStructure)cell.GetEdifice(map);
            check(trap.author==null && trap.trigger==2 && GroundSpell("symbol"),"Inscription persists independently of caster");
            foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
            var next=GenAdj.CardinalDirections.Select(d=>cell+d).First(c=>c.InBounds(map) && c.Standable(map) &&
                !c.Fogged(map) && c.GetFirstPawn(map)==null);
            GenSpawn.Spawn(foe,next,map);
            FireRune(trap,new[]{foe});
            check(trap.Spawned,"A silent enemy does not trigger a caster trap");
            trap.trigger=0;
            FireRune(trap,new[]{foe});
            check(trap.Destroyed,"Symbol bursts exactly once without its author");
        }finally{
            (runeTrigger,runePayload,storedTrigger)=old;
            if(foe?.Spawned==true)foe.Destroy();
            if(cell.GetEdifice(map) is SpellStructure s)s.Destroy();
        }
    }
}
