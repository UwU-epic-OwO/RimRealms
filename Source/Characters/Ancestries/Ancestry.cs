using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimDND;

// Ancestry is an identity on the original pawn. It grants no genes, defenses,
// targeting tags or actions. Even a transplanted power belongs to its live gene.
internal readonly struct Ancestry
{
    const string Joe="JoeOwnage.5eXenos";
    const string OurPackage="rimdnd.attributes";
    internal const string LegacyPackage="rimrealms.ancestors";
    internal static bool Native(Def def)=>def?.modContentPack?.PackageIdPlayerFacing is string id &&
        (id.Equals(OurPackage,StringComparison.OrdinalIgnoreCase) || id.Equals(LegacyPackage,StringComparison.OrdinalIgnoreCase));

    static readonly Dictionary<string,string> joeLineages=new(){
        ["Joe_DarkElf_Xeno"]="Elf", ["Joe_WoodElf_Xeno"]="Elf",
        ["Joe_HillDwarf_Xeno"]="Dwarf", ["Joe_MountainDwarf_Xeno"]="Dwarf",
        ["Joe_Loxodon_Xeno"]="Loxodon", ["Joe_TorduneLoxo_Xeno"]="Loxodon",
        ["Joe_Orc_Xeno"]="Orc", ["Joe_Tabaxi_Xeno"]="Tabaxi",
        ["Joe_Shifter_Xeno"]="Shifter"
    };
    readonly Pawn pawn;
    readonly Def source;
    internal readonly string Concept,Lineage;
    internal string Provider=>source?.modContentPack?.PackageIdPlayerFacing;
    internal bool External=>IsExternal(source);
    internal static bool IsExternal(Def d)=>d?.modContentPack?.PackageIdPlayerFacing is string id &&
        !Native(d) &&
        !id.StartsWith("ludeon.rimworld",StringComparison.OrdinalIgnoreCase);

    internal static string Mapped(Def d){
        if(d==null || Creatures.Conflict(d))return null;
        if(d is XenotypeDef x && AlliedFolk.HumanFamily(x) is string family)return family;
        if(d is ThingDef t && AlliedFolk.Family(t) is string ally)return ally;
        if(Creatures.Mapping(d) is { } profile)return profile.concept;
        return d is XenotypeDef && string.Equals(d.modContentPack?.PackageIdPlayerFacing,Joe,StringComparison.OrdinalIgnoreCase)
            && joeLineages.TryGetValue(d.defName,out var concept)?concept:null;
    }

    // Check definition ownership, never translated labels or the presence of a
    // single gene. A second provider does not replace the first one's pawns.
    internal static bool HasExternal(string concept){
        if(string.IsNullOrEmpty(concept))return false;
        if(ModsConfig.BiotechActive && DefDatabase<XenotypeDef>.AllDefsListForReading
            .Any(x=>IsExternal(x) && Mapped(x)==concept))return true;
        return DefDatabase<ThingDef>.AllDefsListForReading
            .Any(t=>t.race?.Humanlike==true && IsExternal(t) && Mapped(t)==concept);
    }

    internal static Ancestry Of(Pawn p)=>p?.RaceProps?.Humanlike==true && p is not SummonedPawn?new Ancestry(p):default;
    Ancestry(Pawn p){
        pawn=p;
        var genes=ModsConfig.BiotechActive?p.genes:null;
        var x=genes?.Xenotype;
        var heritage=AlliedFolk.Family(p.def)==null?Mapped(x):null;
        // Keep an unrecognized alien body visible even if its gene tracker
        // defaults to Baseliner. Custom and hybrid names are display only.
        bool useXeno=heritage!=null || (p.def==ThingDefOf.Human && x!=null && x!=XenotypeDefOf.Baseliner);
        var cinder=AlliedFolk.CinderOrigin(p);
        source=useXeno?x:(Def)cinder??p.def;
        var family=p.GetComp<OriginComp>()?.familyOrigins;
        Concept=family?.Count>0?string.Join(" / ",family):heritage??Mapped(p.def)??
            (cinder!=null?"Cinder":source==ThingDefOf.Human?"Human":source.LabelCap.ToString());
        Lineage=genes?.XenotypeLabelCap??Concept;
    }
    internal bool HasAbility(string name){
        if(!ModsConfig.BiotechActive || pawn?.genes==null)return false;
        foreach(var g in pawn.genes.GenesListForReading)
            if(g.Active && g.def.abilities?.Any(a=>a.defName==name)==true)return true;
        return false;
    }
}
