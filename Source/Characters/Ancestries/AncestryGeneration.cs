using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace RimDND;

// Ordinary and community rolls run before gene generation. Raid specialists
// are selected later, after RimWorld has assembled the combat group.
public sealed class FolkCommunity : DefModExtension
{
    public string people;
}

[StaticConstructorOnStartup]
internal static class AncestryGeneration
{
    internal const float AdventurerShare=.95f;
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
        // A dedicated community needs a provider even when Auto leaves ordinary
        // faction rolls to another mod. Respect explicit Off and external-only.
        internal XenotypeDef[] Residents(Options o)=>Mode(o)==Policy.Auto && covered
            ? (external.Length>0?external:new[]{native}):Choices(o);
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
        if(Families.Length==0)return;
        var h=new Harmony("rimrealms.ancestries");
        h.Patch(AccessTools.Method(typeof(PawnGroupMakerUtility),nameof(PawnGroupMakerUtility.ChoosePawnGenOptionsByPoints)),
            postfix:new HarmonyMethod(typeof(AncestryGeneration),nameof(GroupChoices)));
        h.Patch(AccessTools.Method(typeof(PawnGenerator),"GenerateGenes"),
            postfix:new HarmonyMethod(typeof(AncestryGeneration),nameof(TrackNewPawn)));
        h.Patch(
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
        return Families.FirstOrDefault(f=>f.native.defName=="RR_"+people)?.Residents(RimDndMod.Settings)
            .Where(x=>x.canGenerateAsCombatant).RandomElementWithFallback();
    }
    internal static string Community(Faction f)=>f?.def.GetModExtension<FolkCommunity>()?.people;
    // Vanilla passes the group's random draw as a forced xenotype. Allow it
    // only while the worker consumes that exact baseliner entry, never for
    // a standalone request (e.g. a quest that explicitly requires a human).
    [ThreadStatic] static (Faction faction,PawnKindDef kind) groupDraw;
    static void GroupChoices(PawnGroupMakerParms __2,ref IEnumerable<PawnGenOptionWithXenotype> __result){
        if(__result!=null && __2?.faction is {IsPlayer:false} && __2.raidAgeRestriction==null &&
            SetupControls.NativeLineages && RimDndMod.Settings.ancestryFactions)
            __result=ScopedDraws(__2.faction,__result);
    }
    static IEnumerable<PawnGenOptionWithXenotype> ScopedDraws(Faction faction,IEnumerable<PawnGenOptionWithXenotype> draws){
        foreach(var entry in draws){
            var previous=groupDraw;
            try{
                groupDraw=entry.Xenotype==XenotypeDefOf.Baseliner?(faction,entry.Option.kind):default;
                yield return entry;
            }finally{groupDraw=previous;}
        }
    }
    static bool Unrestricted(PawnGenerationRequest request,XenotypeDef original){
        if(!SetupControls.NativeLineages || original!=XenotypeDefOf.Baseliner || RimDndMod.Settings?.ancestryFactions!=true ||
            request.Context!=PawnGenerationContext.NonPlayer || request.Faction==null || request.Faction.IsPlayer ||
            request.KindDef?.race!=ThingDefOf.Human || !request.KindDef.useFactionXenotypes ||
            request.KindDef.xenotypeSet!=null || request.ForcedCustomXenotype!=null ||
            request.ForcedXenotype!=null && (request.ForcedXenotype!=XenotypeDefOf.Baseliner ||
                groupDraw.faction!=request.Faction || groupDraw.kind!=request.KindDef || request.ForceGenerateNewPawn) ||
            request.ForceBaselinerChance>0 || request.AllowedXenotypes!=null || request.ForcedMutant!=null ||
            request.ForcedEndogenes!=null || request.ForcedXenogenes!=null || request.PawnKindDefGetter!=null ||
            request.AllowedDevelopmentalStages!=DevelopmentalStage.Adult || request.FixedBiologicalAge<13)return false;
        return true;
    }
    static bool Eligible(PawnGenerationRequest request,XenotypeDef original){
        if(!Unrestricted(request,original))return false;
        return Community(request.Faction)!=null || request.Faction.def.defName is "Pirate" or "OutlanderCivil" or "OutlanderRough" or
            "TribeCivil" or "TribeRough" or "TribeSavage";
    }

    static XenotypeDef Pick(PawnGenerationRequest request,XenotypeDef original,float roll){
        if(Community(request.Faction) is string familyName)return Frontier(familyName)??original;
        float share=RimDndMod.Settings.ancestryPercent/100f;
        var choice=Draw(Groups(request),roll,share);
        if(choice==null)return original;
        // An XML patch might already add this xenotype. Never boost its odds.
        if(request.Faction.def.xenotypeSet?.Contains(choice)==true ||
            request.Faction.ideos?.PrimaryIdeo?.memes?.Any(m=>m.xenotypeSet?.Contains(choice)==true)==true)return original;
        return choice;
    }
    static XenotypeDef Draw(XenotypeDef[][] pool,float roll,float share){
        if(!(roll>=0 && roll<share) || pool.Length==0)return null;
        // Split a single draw by family, then provider. Adding two elf variants
        // must not triple the chance of meeting an elf or alter the RNG stream.
        float position=roll/share*pool.Length;
        int index=Math.Min((int)position,pool.Length-1);
        var family=pool[index];
        return family[Math.Min((int)((position-index)*family.Length),family.Length-1)];
    }

    static void TrackNewPawn(Pawn __0,XenotypeDef __1,PawnGenerationRequest __2){
        if(RimDndMod.Settings?.adventurerAncestries!=true || !Unrestricted(__2,__1) ||
            Community(__2.Faction)!=null || __0.GetComp<OriginComp>() is not {} c)return;
        c.ancestryRollTick=GenTicks.TicksGame;
    }
    internal static XenotypeDef Specialist(float roll)=>Draw(fighters,roll,AdventurerShare);
    internal static void Specialize(OriginComp c,Pawn p,bool raidArrival){
        if(c.ancestryRollTick!=GenTicks.TicksGame)return;
        c.ancestryRollTick=-1;
        if(!SetupControls.NativeLineages || RimDndMod.Settings is not {ancestryFactions:true,adventurerAncestries:true} ||
            p.def!=ThingDefOf.Human || (p.Spawned && !raidArrival) || p.IsWorldPawn() || p.Faction==null || p.Faction.IsPlayer || p.DevelopmentalStage!=DevelopmentalStage.Adult ||
            !p.questTags.NullOrEmpty() || p.genes==null || p.genes.Xenotype!=XenotypeDefOf.Baseliner ||
            p.genes.UniqueXenotype || p.genes.hybrid || p.genes.Xenogenes.Count!=0 || c.familyOrigins?.Count>0)return;
        Rand.PushState(Gen.HashCombineInt(p.thingIDNumber,463267));
        try{
            if(Specialist(Rand.Value) is {} x){
                p.genes.SetXenotype(x);
                if(p.Spawned)p.Drawer.renderer.SetAllGraphicsDirty();
                c.Invalidate();
            }
        }finally{Rand.PopState();}
    }
    internal static XenotypeDef Choose(PawnGenerationRequest request,XenotypeDef original,float roll)=>
        Eligible(request,original)?Pick(request,original,roll):original;

    static void AfterChoice(PawnGenerationRequest __0,ref XenotypeDef __result){
        if(Eligible(__0,__result))__result=Pick(__0,__result,Rand.Value);
    }
}
