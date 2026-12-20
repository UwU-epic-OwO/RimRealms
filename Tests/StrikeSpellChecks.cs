using System;
using System.Linq;
using Verse;
using RimWorld;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void ProbeStrikeSpells(Action<bool,string> check){
        foreach(var page in StrikePages){
            int index=DivineIndex(page.id);
            check(index>=0 && StrikeSpell(page.id) && !string.IsNullOrEmpty(StrikeProse(page.id)) &&
                StrikeRange(page.id)>0 && (StrikeAmount(page.id,page.rank)>0 || page.id is "gustWind" or "elementalism") &&
                StrikeClasses(page.id).Split(' ').All(name=>SpellLists.Required(Enum.Parse<PathClass>(name),"",index)>0),
                "Strike catalog and classes · "+page.name);
            using(TypedResistance.Spell(Caster,Caster,DamageDefOf.Blunt,page.id)){
                var tagged=TypedResistance.Classify(Caster,new DamageInfo(DamageDefOf.Blunt,10,instigator:Caster));
                check(tagged==(DamageFamily.Spell|StrikeFamily(page.id)),"Strike resistance · "+page.name);
            }
        }
        check(StrikeAmount("disintegrate",9)==130 && StrikeAmount("acidArrow",4)==20 &&
            !StrikeUpcast("eldritch") && StrikeUpcast("chainLightning"),"Strike upcasting");
        check(!StrikeSingle("chromaticOrb") && !StrikeSingle("iceKnife") && !StrikeSingle("produceFlame") &&
            StrikeSingle("magicMissile") && StrikeSingle("shockGrasp"),"Single-target attack selection");
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,9,false).First(c=>c.InBounds(map) &&
            c.Standable(map) && c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        Pawn foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        try{
            GenSpawn.Spawn(foe,cell,map);
            var target=foe.GetComp<OriginComp>();
            target.spells=new SpellState{shield=30,shieldUntil=PowerTick+360};
            check(!StrikeTarget("magicMissile",Caster) && StrikeTarget("magicMissile",foe),"Strike target restrictions");
            int before=foe.health.hediffSet.hediffs.Count;
            CastStrike("magicMissile",foe,1);
            check(foe.health.hediffSet.hediffs.Count==before && target.spells.shield==30,"Shield turns aside Magic Missile");
            target.spells.shield=0;
            CastStrike("thornWhip",foe,0);
            check(foe.Dead || foe.Downed || foe.Position.DistanceToSquared(Caster.Position)<=cell.DistanceToSquared(Caster.Position),"Thorn Whip pulls toward the caster");
        }finally{
            if(foe.Spawned)foe.Destroy();
            if(foe.Corpse?.Spawned==true)foe.Corpse.Destroy();
        }
    }
}
