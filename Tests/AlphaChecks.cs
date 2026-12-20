using System;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void AlphaChecks(Action<bool,string> check){
        if(!ModsConfig.IsActive("sarg.alphaanimals"))return;
        foreach(var (race,tag) in new[]{
            ("Behemoth",CreatureType.Dragon),("DecayDrake",CreatureType.Dragon),
            ("EngorgedTentacularAberration",CreatureType.Aberration),("UnblinkingEye",CreatureType.Aberration),
            ("GreenGoo",CreatureType.Ooze),("RedGoo",CreatureType.Ooze),("Mantrap",CreatureType.Plant),
            ("Mime",CreatureType.Monstrosity),("AuroraSylph",CreatureType.Elemental),("FungalHusk",CreatureType.Undead)
        }){
            var def=DefDatabase<ThingDef>.GetNamed("AA_"+race);
            check(Creatures.Mapping(def)?.types==tag && !Creatures.BeastForm(def),"Alpha Animals "+race+" counts as "+tag);
        }
        var worm=DefDatabase<ThingDef>.GetNamed("AA_FrostboundBehemoth");
        check(Creatures.Mapping(worm)==null && Creatures.BeastForm(worm),"Frostbound behemoth stays an ordinary arthropod");

        var map=Caster.Map;
        Pawn Spawn(string kind,float years){
            var p=PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDef.Named("AA_"+kind),
                Faction.OfPlayer,tile:map.Tile,forceGenerateNewPawn:true,canGeneratePawnRelations:false,
                allowPregnant:false,fixedBiologicalAge:years));
            GenSpawn.Spawn(p,Arrivals(Caster.Position,20,false).First(c=>!c.Roofed(map) && !c.GetThingList(map).Any()),map);
            return p;
        }
        var adult=Spawn("Behemoth",5f);
        var calf=Spawn("Behemoth",.1f);
        foreach(var p in new[]{calf,adult}){
            var v=Creatures.Of(p);
            check(v.Is(CreatureType.Dragon) && !CanBond(p) && !v.CanReward &&
                p.GetComp<SkywyrmComp>()==null && p.RaceProps.body.defName=="QuadrupedAnimalWithPawsAndTail",
                "Behemoth keeps original anatomy without skywyrm abilities");
        }
        check(calf.ageTracker.CurLifeStageIndex<adult.ageTracker.CurLifeStageIndex &&
            adult.RaceProps.packAnimal && adult.RaceProps.trainability.defName=="Advanced" &&
            adult.def.tools.Count>=4 && adult.kindDef.combatPower==600,"Behemoth keeps growth, melee, training and provider combat power");
        // VEF grants the power on its first rare tick after spawning.
        var grant=adult.AllComps.Single(c=>c.GetType().FullName=="VEF.AnimalBehaviours.CompInitialAbility");
        grant.CompTickRare();
        grant.CompTickRare();
        check(adult.abilities?.AllAbilitiesForReading.Count(a=>a.def.defName=="AA_FlameBreathAnimated")==1,
            "Behemoth retains one Alpha Animals flame breath");
        var husk=Spawn("FungalHusk",1f);
        check(Unliving(husk) && !Creatures.Of(husk).CanHeal && !Unliving(adult),"Fungal husk uses undead targeting");
    }
}
