using System;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// CE's armor API requires a Pawn and an outside body part. This calculation
// context never enters a map, pawn generator, health tracker or save file.
// The dummy supplies a uniform natural layer on a human-sized torso.
internal sealed class PracticeTorso : Pawn
{
    delegate DamageInfo Resolver(DamageInfo hit,Pawn pawn,BodyPartRecord part,
        out bool deflected,out bool reduced,out bool absorbed);
    static readonly Resolver Resolve=AccessTools.MethodDelegate<Resolver>(
        AccessTools.DeclaredMethod(AccessTools.TypeByName("CombatExtended.ArmorUtilityCE"),"GetAfterArmorDamage"));
    readonly DummyDefenses settings;
    float trauma;
    float? sharpDensity,bluntDensity;

    internal PracticeTorso(DummyDefenses settings){
        this.settings=settings;
        def=ThingDefOf.Human;
    }

    // CE's density workers multiply their base by health scale. A full-sized
    // test torso has scale 1. Never run a live pawn's health/stat pipeline here.
    internal float Rating(StatDef stat){
        if(stat.defName=="BodyPartSharpArmor")return sharpDensity??=Density(stat);
        if(stat.defName=="BodyPartBluntArmor")return bluntDensity??=Density(stat);
        return settings.Armor(stat);
    }
    float Density(StatDef stat){
        var worker=stat.Worker;
        var method=AccessTools.Method(worker.GetType(),"GetBaseValueFor",new[]{typeof(StatRequest)});
        return (float)method.Invoke(worker,new object[]{StatRequest.For(this)});
    }

    internal float Measure(TrainingDummy board,DamageInfo hit,ref DamageDef type){
        var part=RaceProps.body.corePart;
        trauma=0f;
        hit.SetHitPart(part);
        // Preserve the same physical spell AP conversion used on living pawns.
        using var tag=TypedResistance.IsSpellImpact(board,hit)
            ?TypedResistance.Spell(this,hit.Instigator,hit.Def,"practice"):null;
        var result=Resolve(hit,this,part,out _,out _,out _);
        type=result.Def;
        return result.Amount+trauma;
    }

    // CE applies a separate blunt wound for partial penetration. Resolve its
    // armor once and fold it into the same projectile's reading. No injuries.
    internal static DamageWorker.DamageResult Secondary(Thing target,DamageInfo hit){
        if(target is not PracticeTorso torso)return target.TakeDamage(hit);
        torso.trauma+=Resolve(hit,torso,torso.RaceProps.body.corePart,out _,out _,out _).Amount;
        return null;
    }
}
