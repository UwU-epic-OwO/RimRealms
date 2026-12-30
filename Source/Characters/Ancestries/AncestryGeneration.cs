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
    const float Share=.20f;
    internal enum Policy { Auto, Native, External, Both, Off }
    internal sealed class Family
    {
        internal readonly XenotypeDef native;
        readonly XenotypeDef[] external;
        readonly bool covered;
        internal Family(XenotypeDef x){
            native=x;
            string name=Ancestry.Mapped(x);
            covered=Ancestry.HasExternal(name);
            external=DefDatabase<XenotypeDef>.AllDefsListForReading
                .Where(d=>Ancestry.IsExternal(d) && Ancestry.Mapped(d)==name)
                .OrderBy(d=>d.defName,StringComparer.Ordinal).ToArray();
        }
        internal Policy Mode(Options o)=>o.ancestryChoices.TryGetValue(native.defName,out int value) &&
            value>=0 && value<=(int)Policy.Off?(Policy)value:Policy.Auto;
        internal XenotypeDef[] Choices(Options o)=>Mode(o) switch {
            Policy.External=>external,
            Policy.Both=>new[]{native}.Concat(external).ToArray(),
            Policy.Off=>Array.Empty<XenotypeDef>(),
            Policy.Auto when covered=>Array.Empty<XenotypeDef>(),
            _=>new[]{native}
        };
        internal string Summary(Options o){
            if(Mode(o)==Policy.Auto && covered)return "RR_Module_ProviderOwns".Translate();
            var choices=Choices(o);
            return choices.Length==0?(Mode(o)==Policy.Off?"RR_Module_Omitted":"RR_Module_NoProvider").Translate().ToString():
                string.Join("   ·   ",choices.Select(x=>x.LabelCap.ToString()));
        }
    }
    internal static readonly Family[] Families=Array.Empty<Family>();
    static XenotypeDef[][] all=Array.Empty<XenotypeDef[]>(),fighters=Array.Empty<XenotypeDef[]>();

    static AncestryGeneration(){
        if(!Heritage.NativeEnabled)return;
        // Joe's supplies its own faction weights. Leave each covered concept
        // to its provider even when several external lineages share a name.
        Families=DefDatabase<XenotypeDef>.AllDefsListForReading
            .Where(x=>Ancestry.Native(x)
                && Ancestry.Mapped(x) is string name && name!="Human")
            .OrderBy(x=>x.defName,StringComparer.Ordinal).Select(x=>new Family(x)).ToArray();
        Refresh();
        if(Families.Length!=0)new Harmony("rimrealms.ancestries").Patch(
            AccessTools.Method(typeof(PawnGenerator),nameof(PawnGenerator.GetXenotypeForGeneratedPawn)),
            postfix:new HarmonyMethod(typeof(AncestryGeneration),nameof(AfterChoice)){priority=Priority.Last});
    }

    internal static void Refresh(){
        all=Families.Select(f=>f.Choices(RimDndMod.Settings)).Where(g=>g.Length>0).ToArray();
        fighters=all.Select(g=>g.Where(x=>x.canGenerateAsCombatant).ToArray()).Where(g=>g.Length>0).ToArray();
    }
    static XenotypeDef[][] Groups(PawnGenerationRequest request)=>
        request.MustBeCapableOfViolence || request.KindDef?.isFighter==true ? fighters : all;
    internal static XenotypeDef[] Pool(PawnGenerationRequest request)=>Groups(request).SelectMany(x=>x).ToArray();

    internal static XenotypeDef Frontier(string people){
        if(!ModsConfig.BiotechActive || !SetupControls.NativeLineages || !RimDndMod.Settings.ancestryFactions)return null;
        return Families.FirstOrDefault(f=>f.native.defName=="RR_"+people)?.Choices(RimDndMod.Settings)
            .Where(x=>x.canGenerateAsCombatant).RandomElementWithFallback();
    }
    static string Community(Faction f)=>f?.def.defName switch{
        "RR_GoblinFaction"=>"Goblin","RR_KoboldFaction"=>"Kobold","RR_OrcFaction"=>"Orc",_=>null};
    static bool Eligible(PawnGenerationRequest request,XenotypeDef original){
        if(!SetupControls.NativeLineages || all.Length==0 || original!=XenotypeDefOf.Baseliner || RimDndMod.Settings?.ancestryFactions!=true ||
            request.Context!=PawnGenerationContext.NonPlayer || request.Faction==null || request.Faction.IsPlayer ||
            request.KindDef?.race!=ThingDefOf.Human || !request.KindDef.useFactionXenotypes ||
            request.KindDef.xenotypeSet!=null || request.ForcedXenotype!=null || request.ForcedCustomXenotype!=null ||
            request.ForceBaselinerChance>0 || request.AllowedXenotypes!=null || request.ForcedMutant!=null ||
            request.ForcedEndogenes!=null || request.ForcedXenogenes!=null || request.PawnKindDefGetter!=null ||
            request.AllowedDevelopmentalStages!=DevelopmentalStage.Adult || request.FixedBiologicalAge<13)return false;
        return Community(request.Faction)!=null || request.Faction.def.defName is "Pirate" or "OutlanderCivil" or "OutlanderRough" or
            "TribeCivil" or "TribeRough" or "TribeSavage";
    }

    static XenotypeDef Pick(PawnGenerationRequest request,XenotypeDef original,float roll){
        if(Community(request.Faction) is string familyName)return Frontier(familyName)??original;
        var pool=Groups(request);
        if(!(roll>=0 && roll<Share) || pool.Length==0)return original;
        // Split a single draw by family, then provider. Adding two elf variants
        // must not triple the chance of meeting an elf or alter the RNG stream.
        float position=roll/Share*pool.Length;
        int index=Math.Min((int)position,pool.Length-1);
        var family=pool[index];
        var choice=family[Math.Min((int)((position-index)*family.Length),family.Length-1)];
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
