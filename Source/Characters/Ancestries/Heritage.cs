using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    // Identity survives gene editing. No powers are granted by this list.
    internal List<string> familyOrigins;
}

[StaticConstructorOnStartup]
internal static class Heritage
{
    // A provider can supply a playable lineage without installing our xenotypes.
    internal static readonly bool NativeEnabled=ModsConfig.BiotechActive && ModsConfig.IsActive("rimrealms.ancestors");
    // During LoadingVars the gene tracker may not yet exist. Read the saved
    // policy and charge fields before deciding which powers the pawn owns.
    internal static readonly bool Enabled=NativeEnabled || ModsConfig.BiotechActive &&
        (ModsConfig.IsActive("JoeOwnage.5eXenos") || ModsConfig.IsActive("FS.ReviaRaceBiotech"));
    internal static readonly bool HumanPowers=Enabled || ModsConfig.IsActive("BreadMo.Cinders");
    static readonly Dictionary<GeneDef,Vector3> builds=new();
    static Heritage(){
        if(!ModsConfig.BiotechActive)return;
        if(NativeEnabled){
            foreach(var stat in new[]{StatDefOf.ComfyTemperatureMin,StatDefOf.ComfyTemperatureMax}){
                stat.parts=stat.parts==null?new():new(stat.parts);
                stat.parts.Add(new ScaleClimatePart{parentStat=stat});
            }
            void Build(string name,float width,float height){
                if(DefDatabase<GeneDef>.GetNamedSilentFail(name) is GeneDef g)builds[g]=new Vector3(width,1,height);
            }
            Build("RR_Small",.79f,.73f);
            Build("RR_Stocky",1.02f,.85f);
            Build("RR_Burly",1.06f,1.06f);
            Build("RR_Tall",1.16f,1.22f);
        }
        var h=new Harmony("rimrealms.heritage");
        if(NativeEnabled)Longevity.Install(h);
        h.Patch(AccessTools.Method(typeof(PregnancyUtility),"ApplyBirthOutcome"),
            postfix:new HarmonyMethod(typeof(Heritage),nameof(Born)));
    }
    internal static Vector3 Stature(Pawn p){
        if(NativeEnabled && p.def==ThingDefOf.Human && p.genes!=null)
            foreach(var gene in p.genes.GenesListForReading)
                if(builds.TryGetValue(gene.def,out var size) && gene.Active)return size;
        return Vector3.one;
    }
    static IEnumerable<string> Family(Pawn p){
        if(p.GetComp<OriginComp>()?.familyOrigins is {Count:>0} family)return family;
        var heritage=Ancestry.Mapped(p.genes?.Xenotype)??Ancestry.Mapped(p.def);
        if(heritage==null && p.def==ThingDefOf.Human && p.genes?.Xenotype==XenotypeDefOf.Baseliner &&
            !p.genes.UniqueXenotype && !p.genes.hybrid)heritage="Human";
        return heritage==null?null:new[]{heritage};
    }
    // Use the genetic mother, including for surrogate and vat births. Biotech
    // owns the actual gene draw, metabolic budget, exclusions and abilities.
    static void Born(Thing __result,Pawn geneticMother,Pawn father){
        if(__result is not Pawn child || child.genes==null || child.Dead ||
            geneticMother==null || father==null || child.GetComp<OriginComp>() is not OriginComp comp)return;
        Longevity.Inherit(child,geneticMother,father);
        var left=Family(geneticMother);
        var right=Family(father);
        if(left==null || right==null)return;
        var names=left.Concat(right).Distinct().OrderBy(s=>s,System.StringComparer.Ordinal).ToList();
        // Different providers can supply distinct xenotypes for the same family.
        // Vanilla labels their child a hybrid Baseliner, losing both source defs.
        if(names.Count>1 || names.Count==1 && names[0]!="Human" && child.genes.Xenotype==XenotypeDefOf.Baseliner)
            comp.familyOrigins=names;
    }
}
