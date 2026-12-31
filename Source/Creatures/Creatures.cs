using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using D=RimDND.DamageFamily;

namespace RimDND;

[Flags]
public enum CreatureType {
    Unknown=0, Aberration=1, Beast=2, Celestial=4, Construct=8, Dragon=16, Elemental=32,
    Fey=64, Fiend=128, Giant=256, Humanoid=512, Monstrosity=1024, Ooze=2048, Plant=4096, Undead=8192
}

// Adapters use names rather than Def references so absent providers are harmless.
// A race describes the body. A xenotype describes heritage. Powers can move via genes.
public sealed class CreatureProfileDef : Def
{
    public string packageId,race,xenotype,concept;
    public CreatureType types;
    public D resistance,immunity,formBreath;
    public int formFlight;
    public string powers,wingPart;
    public bool denyHealing,denyForms,useRaceIcon;

    // Leave concept untouched for provider matching. Some names double as
    // spells or Warlock patrons, with a different translation for creatures.
    internal string DisplayConcept=>concept switch{
        "Fiend" or "Simulacrum" or "Guardian" or "Mimic" or "Valstrax" or "Rathalos"=>
            ("RR_CreatureName_"+concept).Translate().ToString(),
        "FrostSkywyrm"=>DisplayText.Get("Frost skywyrm"),
        "StormSkywyrm"=>DisplayText.Get("Storm skywyrm"),
        "VenomSkywyrm"=>DisplayText.Get("Venom skywyrm"),
        "WinterWolf"=>DisplayText.Get("Winter wolf"),
        _=>DisplayText.Get(concept)
    };
}

[StaticConstructorOnStartup]
internal static class Creatures
{
    static readonly Dictionary<Def,CreatureProfileDef> mappings=new();
    static readonly HashSet<Def> ambiguous=new();
    static Creatures(){
        foreach(var spec in DefDatabase<CreatureProfileDef>.AllDefsListForReading){
            if(string.IsNullOrEmpty(spec.packageId) || !ModsConfig.IsActive(spec.packageId))continue;
            Def target=spec.race!=null?DefDatabase<ThingDef>.GetNamedSilentFail(spec.race):
                ModsConfig.BiotechActive && spec.xenotype!=null?DefDatabase<XenotypeDef>.GetNamedSilentFail(spec.xenotype):null;
            if(target==null || target is ThingDef {race:null} ||
                !string.Equals(target.modContentPack?.PackageIdPlayerFacing,spec.packageId,StringComparison.OrdinalIgnoreCase)){
                Log.Warning("[RimRealms] Skipping unverified creature mapping "+spec.defName);
                continue;
            }
            if(ambiguous.Contains(target))continue;
            if(mappings.ContainsKey(target)){
                mappings.Remove(target);
                ambiguous.Add(target);
                Log.Warning("[RimRealms] Multiple profiles for "+target.defName+". Using its native behavior.");
            }else mappings.Add(target,spec);
        }
    }
    internal static bool Conflict(Def d)=>d!=null && ambiguous.Contains(d);
    internal static CreatureProfileDef Mapping(Def d)=>d!=null && mappings.TryGetValue(d,out var spec)?spec:null;
    internal static CreatureType DefaultType(ThingDef body)=>body?.race switch{
        {FleshType.defName:"EntityMechanical"}=>CreatureType.Aberration|CreatureType.Construct,
        {IsMechanoid:true}=>CreatureType.Construct,
        {FleshType.defName:"Fleshbeast" or "EntityFlesh"}=>CreatureType.Aberration,
        {Insect:true}=>CreatureType.Monstrosity,
        {Humanlike:true}=>CreatureType.Humanoid,
        {Animal:true}=>CreatureType.Beast,
        _=>CreatureType.Unknown
    };
    internal static bool BeastForm(ThingDef race){
        var mapped=Mapping(race);
        return mapped?.denyForms!=true && ((mapped?.types??DefaultType(race))&CreatureType.Beast)!=0
            && race.GetModExtension<FormProfile>()?.beast!=false;
    }
    internal static CreatureView Of(Pawn p)=>new(p,p.GetComp<OriginComp>());
}

// Recompute the small dynamic part on demand. No pawn, age, gene or form state is
// cached on a shared ThingDef. Equipment and health always use the original pawn.
internal readonly struct CreatureView
{
    internal readonly Pawn pawn;
    internal readonly ThingDef body;
    internal readonly CreatureProfileDef profile,ancestry;
    internal readonly CreatureType type;
    internal readonly bool transformed;
    internal CreatureView(Pawn p,OriginComp c){
        pawn=p;
        transformed=c?.HasForm==true;
        body=transformed?c.FormRace:p.def;
        profile=Creatures.Mapping(body);
        ancestry=ModsConfig.BiotechActive?Creatures.Mapping(p.genes?.Xenotype):null;
        type=profile?.types??(!transformed?ancestry?.types:null)??Creatures.DefaultType(body);
        if(!transformed && (GuildUndead.IsUndead(p) || ModsConfig.AnomalyActive && p.mutant?.Def?.defName is "Shambler" or "Ghoul"))
            type=CreatureType.Undead;
        else if(!transformed && ModsConfig.AnomalyActive && p.health?.hediffSet?.hediffs is { } conditions){
            for(int i=0;i<conditions.Count;i++)
                if(conditions[i].def.defName is "Shambler" or "Ghoul"){type=CreatureType.Undead;break;}
        }
    }
    internal bool Is(CreatureType tags)=>(type&tags)!=0;
    internal bool Warforged=>!transformed && ancestry?.defName=="RR_Profile_Joe_Warforged_Xeno" && !Is(CreatureType.Undead);
    internal bool JoeUndead=>!transformed && ancestry?.defName=="RR_Profile_Joe_Undead_Xeno";
    internal bool LivingBody=>!Is(CreatureType.Undead) && (Warforged ||
        pawn.RaceProps.IsFlesh && !Is(CreatureType.Construct));
    internal bool CanHeal=>!Is(CreatureType.Undead) && profile?.denyHealing!=true &&
        (Warforged || pawn.RaceProps.IsFlesh && pawn.RaceProps.FleshType?.defName!="EntityMechanical") &&
        (transformed || ancestry?.denyHealing!=true);
    internal bool Temporary=>pawn is SummonedPawn;
    internal bool ExternalDragon=>!transformed && profile?.race!=null && Is(CreatureType.Dragon) &&
        !string.Equals(profile.packageId,"rimdnd.attributes",StringComparison.OrdinalIgnoreCase);
    // Use the original animal's stage, even during a change of shape. A
    // borrowed dragon body must never inflate the reward for its owner.
    internal float Growth{
        get{
            if(SkywyrmComp.IsNative(pawn))return SkywyrmComp.PowerFactor(pawn);
            if(!pawn.RaceProps.Animal || Creatures.Mapping(pawn.def) is not {types:var tags} ||
                (tags&CreatureType.Dragon)==0 || pawn.ageTracker?.CurLifeStage is not LifeStageDef stage)return 1f;
            return Math.Max(.1f,Math.Min(2f,(stage.healthScaleFactor+stage.meleeDamageFactor)*.5f));
        }
    }
    internal float CombatPower=>pawn.kindDef.combatPower*Growth;
    internal bool CanReward=>!Temporary && !pawn.IsPrisoner && pawn.Faction!=Faction.OfPlayer;
    internal string Concept=>profile?.DisplayConcept??(!transformed?Ancestry.Of(pawn).Concept:null)??body?.label??"Mist";
    // A body may have multiple types (e.g. Aberration, Construct).
    internal string TypeLabel=>string.Join(", ",type.ToString().Split(',').Select(
        name=>("RR_CreatureType_"+name.Trim()).Translate().ToString()));
}

public sealed partial class OriginComp
{
    internal CreatureView Creature=>new(Caster,this);
    internal bool IsPerson=>Creature.Is(CreatureType.Humanoid);
    internal bool IsBeast=>Creature.Is(CreatureType.Beast);
    internal IEnumerable<(string key,string value)> CreatureDetails(){
        var p=Caster;
        var v=Creature;
        var identity=Creatures.Mapping(p.def);
        var heritage=Ancestry.Of(p);
        yield return heritage.Concept!=null?("Ancestry",heritage.Concept):
            ("Identity",identity?.DisplayConcept??p.def.LabelCap.ToString());
        if(familyOrigins?.Count>0 && p.genes!=null){
            var traits=p.genes.Endogenes.Where(g=>g.Active && Ancestry.Native(g.def) && g.def.defName.StartsWith("RR_",StringComparison.Ordinal))
                .Select(g=>g.def.label).ToArray();
            if(traits.Length>0)yield return ("Inherited traits",string.Join(", ",traits));
        }
        yield return ("Current form",v.transformed?Forms.Label(form.id):"Natural body");
        yield return ("Creature type",v.TypeLabel);
        if(p.GetComp<MonsterCombat>() is {} monster){
            if(monster.rank!=MonsterRank.Ordinary)yield return ("RR_BeastRank".Translate(),MonsterProfile.Name(monster.rank));
            var anatomy=MonsterProfile.For(p.def).Body;
            if(anatomy!=Anatomy.Single)yield return ("RR_BeastChain".Translate(),("RR_Chain"+anatomy).Translate());
            if(anatomy==Anatomy.Wyrm && p.Faction!=Faction.OfPlayer)
                yield return ("RR_BeastSweep".Translate(),"RR_SweepDetails".Translate());
        }
        if(Caster.GetComp<RegrowthComp>() is RegrowthComp regrowth)yield return (regrowth.PowerName,regrowth.Status);
        if(Caster.GetComp<BestiaryTrickComp>() is BestiaryTrickComp trick)yield return (trick.PowerName,trick.Status);
        if(Caster.GetComp<BestiaryPowerComp>() is BestiaryPowerComp beast)yield return (beast.PowerName,beast.Status);
        yield return ("Life stage",p.ageTracker?.CurLifeStage?.LabelCap.ToString()??"Unknown");
        var bodyDef=v.body??p.def;
        yield return ("Anatomy",bodyDef.race.body.LabelCap+"   ·   "+bodyDef.modContentPack?.Name);
        yield return ("Role",p is SummonedPawn spirit?spirit.ContractSummary:
            CompanionOwner is OriginComp ranger?"Companion of "+ranger.Caster.LabelShort:p.Faction?.Name??"Independent");
        if(ModsConfig.BiotechActive && p.genes?.Xenotype is XenotypeDef xeno)
            yield return ("Xenotype",(heritage.Lineage??p.genes.XenotypeLabelCap)+"   ·   "+xeno.modContentPack?.Name);
        yield return ("Profile",Creatures.Conflict(v.body) || (!v.transformed && Creatures.Conflict(p.genes?.Xenotype))?"Conflicting mappings · using native rules":
            (v.profile??(v.transformed?null:v.ancestry))?.defName??"Inferred from anatomy");
        if(SkywyrmComp.IsNative(p) && p.GetComp<SkywyrmComp>() is SkywyrmComp wyrm)
            foreach(var line in wyrm.Details())yield return line;
        if(v.ExternalDragon){
            yield return ("Dragon abilities",p.def.modContentPack.Name+" owns attacks and movement");
            if(v.profile.wingPart!=null){
                var wings=p.RaceProps.body.AllParts.Where(b=>b.def.defName==v.profile.wingPart)
                    .Select(b=>p.health.hediffSet.PartIsMissing(b)?"Missing":
                        $"{p.health.hediffSet.GetPartHealth(b):0.#}/{b.def.GetMaxHealth(p):0.#}").ToArray();
                if(wings.Length>0)yield return ("Wing health",string.Join("   ·   ",wings));
            }
            yield return ("Training",p.RaceProps.trainability?.LabelCap.ToString()??"None");
            yield return ("Spell targeting","Dragon · ineligible for Beast spells and ranger bonds");
            yield return ("Growth",$"{v.Growth:P0} of base combat power for XP");
            yield return ("Fire defenses","RR_CreatureFireDefenses".Translate(
                p.GetStatValue(StatDefOf.Flammability).ToString("P0"),p.GetStatValue(StatDefOf.ArmorRating_Heat).ToString("P0")).ToString());
        }
        if(p is SummonedPawn {Repairable:true} construct)yield return ("Field repair",construct.RepairStatus);
        if(p is SummonedPawn {Winged:true} lion){
            yield return ("Innate abilities",lion.def.defName==SummonedPawn.Skywyrm?"Soar · Dragon breath":lion.champion?"Soar · Interpose":"Soar · Healing light");
            yield return ("Flight",lion.WingsSound?"Both wings functional":"Grounded · each wing needs at least half health");
        }else if(v.transformed){
            if(BorrowedPowers && BorrowedLabels(FormRace) is {Length:>0} labels)
                yield return ("Innate abilities",labels);
        }else if(v.profile?.powers!=null)yield return ("Innate abilities",DisplayText.Get(v.profile.powers));
        if(p is SummonedPawn {NativeSpiritBody:true} worker && p.def.defName!=SummonedPawn.Seraph){
            yield return (worker.OrganName,(worker.GiftOrganReady?"RR_CreatureDuties":"RR_CreatureNoDuties")
                .Translate(DisplayText.Get(worker.Duties)).ToString());
            yield return ("Hauling",(worker.CanCarryCargo?"RR_CreatureCanHaul":"RR_CreatureNoHaul")
                .Translate(DisplayText.Get(worker.HaulParts)).ToString());
            yield return ("Recovery","Each required part needs at least half health.");
        }
        if(ModsConfig.BiotechActive && p.genes!=null)
            foreach(var g in p.genes.GenesListForReading)
                if(g.def.abilities?.Count>0)
                    yield return (!g.Active?"Inactive gene":p.genes.Xenogenes.Contains(g)?"Xenogene":"Endogene",
                        g.def.LabelCap+"   ·   "+string.Join(", ",g.def.abilities.Select(a=>a.label)));
        if(v.Warforged){
            yield return ("Field repair",WarforgedRepairStatus);
            yield return ("Wound healing","Healing magic and field repairs · fresh injuries");
            yield return ("After death","Resurrection allowed · cannot be animated");
        }else if(v.JoeUndead){
            yield return ("Wound healing","Negative Energy Flood · no ordinary wound magic");
            yield return ("Turning","Hostile clerics can turn this pawn.");
            yield return ("After death","Provider resurrection rules · no binding or duplicate return");
        }else yield return ("Wound healing",v.CanHeal?"Flesh · subject to spell restrictions":"Ineligible for ordinary wound magic");
        if(v.transformed)yield return ("Spellcasting",FormBlocksCasting?"Blocked by this form":"Form permits casting");
        var lines=new List<string>();
        Protection(lines);
        foreach(string line in lines)yield return ("Defense",line);
        if(lines.Count==0)yield return ("Defenses","Native armor and health rules");
        float power=v.CombatPower;
        int levels=Active?build.Level:0;
        yield return ("Combat power",$"{power:0.#}   ·   CR {Experience.Rating(power,levels)}   ·   {levels} class levels");
        yield return ("Defeat reward",!v.CanReward?"Excluded":paidDefeat?"Already awarded":Experience.Defeat(power,levels)+" XP shared by eligible combatants");
        if(Prefs.DevMode)yield return ("Definition",p.def.defName+"   ·   "+p.def.modContentPack?.PackageIdPlayerFacing);
    }
}
