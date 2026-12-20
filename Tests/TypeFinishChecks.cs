using System;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal void TypeFinishChecks(Action<bool,string> check,Action<string> log){
        void Race(string name,CreatureType expected){
            var def=ThingDef.Named(name);
            var type=Creatures.DefaultType(def);
            log($"{name} {def.race.FleshType.defName} {type}");
            check(type==expected && Creatures.BeastForm(def)==(expected==CreatureType.Beast),
                "Current body targeting and Beast forms · "+name);
        }
        Race("Wolf_Timber",CreatureType.Beast);
        Race("Human",CreatureType.Humanoid);
        Race("Megaspider",CreatureType.Monstrosity);
        Race("Mech_Scyther",CreatureType.Construct);
        if(ModsConfig.AnomalyActive){
            Race("Sightstealer",CreatureType.Aberration);
            Race("Fingerspike",CreatureType.Aberration);
            Race("Nociosphere",CreatureType.Aberration|CreatureType.Construct);
        }
        var fiend=SummonedPawn.BindSpirit(Caster,"fiend",Caster.Position);
        try{
            check(WardedFoe(fiend) && WardedFoe(fiend,true) && DetectNature(fiend)=="Fiend" && SmitePower(fiend)==27 &&
                !Unliving(fiend),"Fiend detected, warded and vulnerable to Smite but never turned");
        }finally{fiend.Dissolve();}
        var beast=SummonedPawn.BindSpirit(Caster,"beast",Caster.Position);
        try{
            check(!WardedFoe(beast) && WardedFoe(beast,true) && DetectNature(beast)=="Summoned" && SmitePower(beast)==18,
                "A summoned Beast triggers Magic Circle without becoming a Fiend");
        }finally{beast.Dissolve();}
    }
}
