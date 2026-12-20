using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

// Leave faction, ideology and pawn-kind distributions intact. Only a genuine
// baseliner result can be exchanged, before the game creates the pawn's genes.
[StaticConstructorOnStartup]
internal static class AncestryGeneration
{
    const string Module="rimrealms.ancestors";
    const float Share=.20f;
    static readonly XenotypeDef[] all=Array.Empty<XenotypeDef>(),fighters=Array.Empty<XenotypeDef>();

    static AncestryGeneration(){
        if(!ModsConfig.BiotechActive || !ModsConfig.IsActive(Module))return;
        // Joe's supplies its own faction weights. Leave each covered concept
        // to its provider even when several external lineages share a name.
        all=DefDatabase<XenotypeDef>.AllDefsListForReading
            .Where(x=>string.Equals(x.modContentPack?.PackageIdPlayerFacing,Module,StringComparison.OrdinalIgnoreCase)
                && Creatures.Mapping(x)?.concept is string name && name!="Human" && !Ancestry.HasExternal(name))
            .OrderBy(x=>x.defName,StringComparer.Ordinal).ToArray();
        fighters=all.Where(x=>x.canGenerateAsCombatant).ToArray();
        if(all.Length!=0)new Harmony("rimrealms.ancestries").Patch(
            AccessTools.Method(typeof(PawnGenerator),nameof(PawnGenerator.GetXenotypeForGeneratedPawn)),
            postfix:new HarmonyMethod(typeof(AncestryGeneration),nameof(AfterChoice)){priority=Priority.Last});
    }

    internal static XenotypeDef[] Pool(PawnGenerationRequest request)=>
        request.MustBeCapableOfViolence || request.KindDef?.isFighter==true ? fighters : all;

    static bool Eligible(PawnGenerationRequest request,XenotypeDef original){
        if(all.Length==0 || original!=XenotypeDefOf.Baseliner || RimDndMod.Settings?.ancestryFactions!=true ||
            request.Context!=PawnGenerationContext.NonPlayer || request.Faction==null || request.Faction.IsPlayer ||
            request.KindDef?.race!=ThingDefOf.Human || !request.KindDef.useFactionXenotypes ||
            request.KindDef.xenotypeSet!=null || request.ForcedXenotype!=null || request.ForcedCustomXenotype!=null ||
            request.ForceBaselinerChance>0 || request.AllowedXenotypes!=null || request.ForcedMutant!=null ||
            request.ForcedEndogenes!=null || request.ForcedXenogenes!=null || request.PawnKindDefGetter!=null ||
            request.AllowedDevelopmentalStages!=DevelopmentalStage.Adult || request.FixedBiologicalAge<13)return false;
        return request.Faction.def.defName is "Pirate" or "OutlanderCivil" or "OutlanderRough" or
            "TribeCivil" or "TribeRough" or "TribeSavage";
    }

    static XenotypeDef Pick(PawnGenerationRequest request,XenotypeDef original,float roll){
        var pool=Pool(request);
        if(roll<0 || roll>=Share || pool.Length==0)return original;
        var choice=pool[Math.Min((int)(roll/Share*pool.Length),pool.Length-1)];
        // An XML patch might already add this xenotype. Never boost its odds.
        if(request.Faction.def.xenotypeSet?.Contains(choice)==true ||
            request.Faction.ideos?.PrimaryIdeo?.memes?.Any(m=>m.xenotypeSet?.Contains(choice)==true)==true)return original;
        return choice;
    }
    internal static XenotypeDef Choose(PawnGenerationRequest request,XenotypeDef original,float roll)=>
        Eligible(request,original)?Pick(request,original,roll):original;

    static void AfterChoice(PawnGenerationRequest __0,ref XenotypeDef __result){
        if(Eligible(__0,__result))__result=Pick(__0,__result,Rand.Value);
    }
}
