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
        check(!StrikeSingle("ensnaringStrike") && !StrikeSingle("shiningSmite") && !StrikeSingle("lightningArrow") &&
            HazardousStrike("iceKnife") && !HazardousStrike("chainLightning"),"Primed strikes and friendly fire classification");
        var map=Caster.Map;
        var cell=GenRadial.RadialCellsAround(Caster.Position,4,false).First(c=>c.InBounds(map) &&
            c.Standable(map) && c.GetFirstPawn(map)==null && !c.Fogged(map) && GenSight.LineOfSight(Caster.Position,c,map,true));
        var prior=(primedStrike,primeUntil,primeRank,primeDC,bindVictims,strikeBody);
        Pawn victim=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        try{
            GenSpawn.Spawn(victim,cell,map);
            var patient=victim.GetComp<OriginComp>();
            if(patient.CanInfect){
                patient.ContractFever(Caster,100);
                var fever=victim.health.hediffSet.GetFirstHediffOfDef(FeverDef);
                check(fever!=null && !StrikeTarget("contagion",victim) && Remedy("restore",fever) && Remedy("antidote",fever),
                    "Contagion cannot stack and can be cured");
                for(int i=0;i<2;i++){
                    patient.feverNext=PowerTick;
                    patient.TickContagion();
                }
                check(fever.CurStageIndex==2 && patient.feverNext==patient.feverEnd,"Three failures lock in spell fever until expiry");
                ClearRemedies("antidote",victim);
                patient.ContractFever(Caster,-100);
                for(int i=0;i<3;i++){
                    patient.feverNext=PowerTick;
                    patient.TickContagion();
                }
                check(patient.feverSuccess==3 && patient.CanInfect,"Three successful retries cure spell fever");
            }else check(!StrikeTarget("contagion",victim),"Poison immunity prevents spell fever");
            check(StrikeTarget("ensnaringStrike",Caster) && !StrikeTarget("ensnaringStrike",victim),"Arm a strike on the caster only");
            CastStrike("shiningSmite",Caster,2);
            WeaponSpellHit(victim,false);
            check(Primed && !StrikeTarget("ensnaringStrike",Caster),"Melee smites ignore ranged attacks and block a second blessing");
            WeaponSpellHit(victim,true);
            check(!Primed,"A qualifying hit consumes a single blessing");
            if(!victim.Dead)victim.Kill(null);
            var corpse=victim.Corpse;
            bindVictims=false;
            check(!BindVictim(corpse),"Lethal spells require opt-in before binding");
            bindVictims=true;
            check(BindVictim(corpse) && !BindVictim(corpse),"A single servant binds to the caster");
            var minion=corpse.GetComp<ReposeComp>().Servant;
            check(StrikeTarget("negativeFlood",minion),"Negative Energy Flood can strengthen friendly undead");
            CastStrike("negativeFlood",minion,5);
            check(minion.GetComp<OriginComp>().TempHP==48,"Undead receive temporary health");
        }finally{
            if(victim.Spawned)victim.Destroy();
            if(victim.Corpse?.Spawned==true)victim.Corpse.Destroy();
            (primedStrike,primeUntil,primeRank,primeDC,bindVictims,strikeBody)=prior;
        }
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
        foe=PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate,Faction.OfPirates,map.Tile);
        try{
            GenSpawn.Spawn(foe,cell,map);
            int before=foe.health.hediffSet.hediffs.Count;
            CastZone("conjureMinor",cell,4);
            check(zoneCenter==Caster.Position && zoneWeaponReady==0 && foe.health.hediffSet.hediffs.Count==before,
                "Minor elementals circle the caster and deal no pulse damage");
            WeaponSpellHit(foe,false);
            check(zoneWeaponReady==PowerTick+60,"Minor elementals imbue nearby weapon hits once per second");
        }finally{
            EndZoneFocus();
            if(foe.Spawned)foe.Destroy();
            if(foe.Corpse?.Spawned==true)foe.Corpse.Destroy();
        }
    }
}
