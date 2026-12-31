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
    public sealed class Resident {
        public string family;
        public int weight;
    }
    public List<Resident> population=new();
    public List<string> sites=new();

    internal XenotypeDef Draw(bool combat,float roll,XenotypeDef fallback){
        var legal=new List<(int weight,XenotypeDef[] choices)>();
        int total=0;
        foreach(var entry in population){
            if(entry.weight<=0)continue;
            var choices=entry.family=="Human"?new[]{fallback}:AncestryGeneration.Families
                .FirstOrDefault(f=>f.native.defName=="RR_"+entry.family)?.Residents(RimDndMod.Settings)
                .Where(x=>!combat || x.canGenerateAsCombatant).ToArray();
            if(choices==null || choices.Length==0)continue;
            legal.Add((entry.weight,choices));
            total+=entry.weight;
        }
        float position=roll*total;
        foreach(var (weight,choices) in legal){
            if(position<weight)return choices[Math.Min(choices.Length-1,(int)(position/weight*choices.Length))];
            position-=weight;
        }
        return fallback;
    }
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
        h.Patch(AccessTools.Method(typeof(PawnGroupMakerUtility),nameof(PawnGroupMakerUtility.GetOptions)),
            postfix:new HarmonyMethod(typeof(AncestryGeneration),nameof(PriceCombatOptions)));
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
        if(!ModsConfig.BiotechActive || !SetupControls.NativeLineages)return null;
        return Families.FirstOrDefault(f=>f.native.defName=="RR_"+people)?.Residents(RimDndMod.Settings)
            .Where(x=>x.canGenerateAsCombatant).RandomElementWithFallback();
    }
    internal static FolkCommunity Community(Faction f)=>f?.def.GetModExtension<FolkCommunity>();
    static bool Participates(Faction f)=>f!=null && !AdventurerRaid.SkipAncestry(f) && (Community(f)!=null ||
        RimDndMod.Settings.ancestryFactions && !RimDndMod.Settings.excludedFactions.Contains(f.def.defName));
    // Resolve combat candidates before vanilla reads Cost. A later gene swap
    // would let a whole band of giants through at the price of baseliners.
    static void PriceCombatOptions(PawnGroupMakerParms __0,float __3,float __4,float? __5,List<PawnGenOptionWithXenotype> __6,
        List<PawnGenOptionWithXenotype> __result){
        if(__6==null || __0?.groupKind!=PawnGroupKindDefOf.Combat || __0.raidAgeRestriction!=null ||
            __0.faction is not {IsPlayer:false} faction || !SetupControls.NativeLineages ||
            !Participates(faction))return;
        float cap=__5??PawnGroupMakerUtility.MaxPawnCost(faction,__3,__0.raidStrategy,__0.groupKind);
        for(int i=__result.Count-1;i>=0;i--){
            var entry=__result[i];
            var kind=entry.Option.kind;
            if(entry.Xenotype!=XenotypeDefOf.Baseliner ||
                (kind.pawnGroupDevelopmentStage??DevelopmentalStage.Adult)!=DevelopmentalStage.Adult)continue;
            var request=new PawnGenerationRequest(kind,faction,mustBeCapableOfViolence:true);
            if(!Unrestricted(request,entry.Xenotype))continue;
            var chosen=Pick(request,entry.Xenotype,Rand.Value);
            if(chosen==entry.Xenotype)continue;
            var priced=new PawnGenOptionWithXenotype(entry.Option,chosen,entry.SelectionWeight);
            if(priced.Cost<=__4 && priced.Cost<=cap)__result[i]=priced;
        }
    }
    // Vanilla passes the group's random draw as a forced xenotype. Allow it
    // only while the worker consumes that exact baseliner entry, never for
    // a standalone request (e.g. a quest that explicitly requires a human).
    [ThreadStatic] static (Faction faction,PawnKindDef kind,bool priced) groupDraw;
    static void GroupChoices(PawnGroupMakerParms __2,ref IEnumerable<PawnGenOptionWithXenotype> __result){
        if(__result!=null && __2?.faction is {IsPlayer:false} && __2.raidAgeRestriction==null &&
            SetupControls.NativeLineages && Participates(__2.faction))
            __result=ScopedDraws(__2.faction,__result,__2.groupKind==PawnGroupKindDefOf.Combat);
    }
    static IEnumerable<PawnGenOptionWithXenotype> ScopedDraws(Faction faction,IEnumerable<PawnGenOptionWithXenotype> draws,bool priced){
        foreach(var entry in draws){
            var previous=groupDraw;
            try{
                groupDraw=entry.Xenotype==XenotypeDefOf.Baseliner?(faction,entry.Option.kind,priced):default;
                yield return entry;
            }finally{groupDraw=previous;}
        }
    }
    static bool Unrestricted(PawnGenerationRequest request,XenotypeDef original){
        if(!SetupControls.NativeLineages || original!=XenotypeDefOf.Baseliner || !Participates(request.Faction) ||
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

    static XenotypeDef Pick(PawnGenerationRequest request,XenotypeDef original,float roll){
        if(Community(request.Faction) is {} org)
            return org.Draw(request.MustBeCapableOfViolence || request.KindDef.isFighter,roll,original);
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
    // Quote and apply the same seeded draw. Only the additional cost of
    // converting a remaining baseliner belongs to the adventurer reserve.
    internal static XenotypeDef SpecialistFor(Pawn p,bool raidArrival){
        if(p.GetComp<OriginComp>() is not {} c || c.ancestryRollTick!=GenTicks.TicksGame ||
            !SetupControls.NativeLineages || RimDndMod.Settings is not {ancestryFactions:true,adventurerAncestries:true} ||
            p.def!=ThingDefOf.Human || (p.Spawned && !raidArrival) || p.IsWorldPawn() || p.Faction==null || p.Faction.IsPlayer ||
            p.DevelopmentalStage!=DevelopmentalStage.Adult || !p.questTags.NullOrEmpty() || p.genes==null ||
            p.genes.Xenotype!=XenotypeDefOf.Baseliner || p.genes.UniqueXenotype || p.genes.hybrid ||
            p.genes.Xenogenes.Count!=0 || c.familyOrigins?.Count>0)return null;
        Rand.PushState(Gen.HashCombineInt(p.thingIDNumber,463267));
        try{
            var choice=Specialist(Rand.Value);
            return choice==null || p.Faction.def.xenotypeSet?.Contains(choice)==true ||
                p.Faction.ideos?.PrimaryIdeo?.memes?.Any(m=>m.xenotypeSet?.Contains(choice)==true)==true?null:choice;
        }
        finally{Rand.PopState();}
    }
    internal static void Specialize(OriginComp c,Pawn p,bool raidArrival){
        if(c.ancestryRollTick!=GenTicks.TicksGame)return;
        var x=SpecialistFor(p,raidArrival);
        c.ancestryRollTick=-1;
        if(x==null)return;
        p.genes.SetXenotype(x);
        if(p.Spawned)p.Drawer.renderer.SetAllGraphicsDirty();
        c.Invalidate();
    }
    internal static XenotypeDef Choose(PawnGenerationRequest request,XenotypeDef original,float roll)=>
        Unrestricted(request,original)?Pick(request,original,roll):original;

    static void AfterChoice(PawnGenerationRequest __0,ref XenotypeDef __result){
        if(groupDraw.priced && groupDraw.faction==__0.Faction && groupDraw.kind==__0.KindDef && __0.ForcedXenotype!=null)return;
        if(Unrestricted(__0,__result))__result=Pick(__0,__result,Rand.Value);
    }
}
