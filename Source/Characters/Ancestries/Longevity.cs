using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public sealed partial class OriginComp
{
    internal float inheritedLongevity;
    internal bool? externalAging;
    bool legacyAncestry;
    void ExposeAncestry(){
        Scribe_Values.Look(ref inheritedLongevity,"rrInheritedLongevity");
        if(!Heritage.NativeEnabled || parent is not Pawn p || p.def!=ThingDefOf.Human)return;
        if(Scribe.mode==LoadSaveMode.Saving){
            bool current=true;
            Scribe_Values.Look(ref current,"rrMetabolismV1");
        }
        if(Scribe.mode==LoadSaveMode.LoadingVars){
            bool current=false;
            Scribe_Values.Look(ref current,"rrMetabolismV1");
            legacyAncestry=!current;
        }
        if(Scribe.mode==LoadSaveMode.PostLoadInit && legacyAncestry){
            legacyAncestry=false;
            if(familyOrigins?.Count>0 || Longevity.Native(p.genes?.Xenotype))
                LongEventHandler.ExecuteWhenFinished(()=>Longevity.Migrate(p,this));
        }
    }
}

internal static class Longevity
{
    internal static void Install(Harmony h){
        h.Patch(AccessTools.PropertyGetter(typeof(Pawn_GeneTracker),"BiologicalAgeTickFactor"),
            postfix:new HarmonyMethod(typeof(Longevity),nameof(Adjust)));
        h.Patch(AccessTools.Method(typeof(Pawn_GeneTracker),"Notify_GenesChanged"),
            postfix:new HarmonyMethod(typeof(Longevity),nameof(Invalidate)));
    }
    static void Invalidate(Pawn ___pawn){
        if(___pawn?.GetComp<OriginComp>() is {} c)c.externalAging=null;
    }
    static float Years(string family)=>family switch{
        "Elf" or "RR_Elf"=>6f,"Dwarf" or "RR_Dwarf"=>3.5f,"Gnome" or "RR_Gnome"=>4f,
        "Tiefling" or "RR_Tiefling"=>1.25f,
        "Halfling" or "RR_Halfling" or "Aasimar" or "RR_Aasimar"=>1.75f,_=>1f
    };
    internal static bool Native(XenotypeDef x)=>x?.modContentPack?.PackageIdPlayerFacing=="rimrealms.ancestors";
    static float Profile(Pawn p,int depth=0){
        if(p?.def!=ThingDefOf.Human || p.genes==null || depth>12)return 1;
        var c=p.GetComp<OriginComp>();
        if(c?.inheritedLongevity>=1 && (p.genes.Xenotype==XenotypeDefOf.Baseliner || p.genes.hybrid))
            return c.inheritedLongevity;
        if(Native(p.genes.Xenotype))return Years(p.genes.Xenotype.defName);
        if(p.genes.Xenotype!=XenotypeDefOf.Baseliner || c?.familyOrigins is not {Count:>0} family)return 1;
        // Older saves stored a unique list of names, losing generation weights.
        var mother=p.GetMother();
        var father=p.GetFather();
        return c.inheritedLongevity=mother!=null && father!=null ?
            (Profile(mother,depth+1)+Profile(father,depth+1))/2 :
            family.Average(name=>Ancestry.HasExternal(name)?1f:Years(name));
    }
    internal static void Inherit(Pawn child,Pawn mother,Pawn father){
        if(!Heritage.NativeEnabled || child.GetComp<OriginComp>() is not {} c)return;
        float left=Profile(mother),right=Profile(father);
        if(left>1 || right>1 || Ancestry.IsExternal(mother.genes?.Xenotype) || Ancestry.IsExternal(father.genes?.Xenotype))
            c.inheritedLongevity=(left+right)/2;
    }
    static bool OtherClock(Pawn p){
        foreach(var g in p.genes.GenesListForReading){
            if(!g.Active)continue;
            if(g.def.biologicalAgeTickFactorFromAgeCurve!=null)return true;
            if(g.def.statFactors!=null)
                foreach(var s in g.def.statFactors)
                    if(s.stat==StatDefOf.LifespanFactor && s.value>1)return true;
        }
        return false;
    }
    internal static float Factor(Pawn p){
        if(!Heritage.NativeEnabled)return 1;
        float factor=Profile(p);
        if(factor<=1 || p.GetComp<OriginComp>() is not {} c)return 1;
        return (c.externalAging??=OtherClock(p))?1:factor;
    }
    internal static float AgeRate(Pawn p)=>p?.ageTracker?.AgeBiologicalYears>=18?1f/Factor(p):1;
    static void Adjust(Pawn ___pawn,ref float __result){
        if(__result==1f)__result=AgeRate(___pawn);
    }
    internal static void Migrate(Pawn p,OriginComp c){
        if(p.Destroyed || p.genes is not {} genes)return;
        if(c.familyOrigins?.Count>0 || genes.hybrid){Profile(p);return;}
        var x=genes.Xenotype;
        if(!Native(x) || genes.UniqueXenotype || x.genes==null)return;
        var adapter=x.genes.FirstOrDefault(g=>g.defName.StartsWith("RR_MetabolicAdaptation"));
        if(adapter==null || genes.GenesListForReading.Any(g=>g.def.defName.StartsWith("RR_MetabolicAdaptation")))return;
        // An edited genome stays edited. Cosmetic variation and implanted xenogenes are fine.
        if(x.genes.Any(g=>g!=adapter && !genes.HasEndogene(g)))return;
        if(genes.Endogenes.Any(g=>!x.genes.Contains(g.def) &&
            g.def.endogeneCategory is not (EndogeneCategory.HairColor or EndogeneCategory.Melanin)))return;
        genes.AddGene(adapter,false);
    }
}
