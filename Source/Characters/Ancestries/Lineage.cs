using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;
using HarmonyLib;

namespace RimDND;

public sealed partial class OriginComp
{
    // Family names are identity, not a list of ability packages to add together.
    // A mixed child can claim one tradition. Biological effects stay on the genes.
    static readonly Dictionary<string,string[]> paths=new(){
        ["Loxodon"]=new[]{"Loxodon"},["Tabaxi"]=new[]{"Tabaxi"},["Shifter"]=new[]{"Shifter"},
        ["Human"]=new[]{"Artisan","Scholar","Scout"},
        ["Dwarf"]=new[]{"Dwarf"},["Halfling"]=new[]{"Halfling"},["Orc"]=new[]{"Orc"},
        ["Goblin"]=new[]{"Goblin"},["Kobold"]=new[]{"Kobold"},
        ["Goliath"]=new[]{"Cloud","Fire","Frost","Hill","Stone","Storm"},
        ["Aasimar"]=new[]{"Heavenly Wings","Inner Radiance","Necrotic Shroud"},
        ["Dragonborn"]=new[]{"Red","Blue","White","Green","Black","Gold","Silver","Bronze","Copper","Brass"},
        ["Elf"]=new[]{"High","Wood","Drow"},["Gnome"]=new[]{"Forest","Rock"},
        ["Tiefling"]=new[]{"Infernal","Abyssal","Chthonic"}
    };
    static readonly Dictionary<string,string[]> alliedPaths=AlliedFolk.Profiles.Keys.ToDictionary(x=>x,x=>new[]{x});
    string chosenFamily,chosenPath;
    internal bool ExternalHeritage=>Caster.genes?.Xenotype?.modContentPack?.PackageIdPlayerFacing
        ?.Equals("JoeOwnage.5eXenos",StringComparison.OrdinalIgnoreCase)==true;
    bool HeritageBody=>RimDndMod.Included(Caster) && (AlliedFolk.ForPawn(Caster)!=null ||
        Heritage.NativeEnabled && Caster.def==ThingDefOf.Human &&
        Caster.genes!=null && (SetupControls.NativeLineages || familyOrigins?.Count>0 || ExternalHeritage));
    string NativeFamily{
        get{
            if(!HeritageBody)return null;
            var genes=Caster.genes;
            if(genes.Xenotype==XenotypeDefOf.Baseliner)
                return !genes.UniqueXenotype && !genes.hybrid?"Human":null;
            if(!genes.UniqueXenotype && !genes.hybrid && VanillaLineages.For(genes.Xenotype?.defName) is {} gift)
                return gift.paths[0];
            if(!ExternalHeritage && !Ancestry.Native(genes.Xenotype))return null;
            return Ancestry.Mapped(genes.Xenotype);
        }
    }
    internal IEnumerable<string> Families{
        get{
            if(!HeritageBody)yield break;
            if(AlliedFolk.ForPawn(Caster) is string ally){yield return ally;yield break;}
            if(familyOrigins?.Count>0){
                foreach(var name in familyOrigins)if(paths.ContainsKey(name) && !AlliedFolk.Known(name))yield return name;
            }else if(NativeFamily is string name && (paths.ContainsKey(name) || VanillaLineages.For(name)!=null))yield return name;
        }
    }
    internal string HeritageName{
        get{
            if(!HeritageBody)return null;
            if(AlliedFolk.ForPawn(Caster) is string ally)return ally;
            if(familyOrigins?.Count==1)return paths.ContainsKey(familyOrigins[0]) && !AlliedFolk.Known(familyOrigins[0])?familyOrigins[0]:null;
            if(familyOrigins?.Count>1)return chosenFamily!=null && familyOrigins.Contains(chosenFamily)?chosenFamily:null;
            var name=NativeFamily;
            return name!=null && (paths.ContainsKey(name) || VanillaLineages.For(name)!=null)?name:null;
        }
    }
    internal bool HasHeritage(string name)=>!HasForm && HeritageName==name;
    internal bool HeritageReady=>CanCommandHero && !HasForm && !Caster.Downed && !Caster.InMentalState &&
        Caster.Awake() && Caster.stances?.stunner?.Stunned!=true;
    static readonly string[] tordune={"Tordune"};
    static readonly string[] joeWood={"Wood"},joeDark={"Drow"},joeRed={"Red"};
    internal string[] OptionsForFamily(string family){
        if(VanillaLineages.For(family) is {} gift)return gift.paths;
        if(ExternalHeritage){
            if(family=="Loxodon" && Caster.genes.Xenotype.defName=="Joe_TorduneLoxo_Xeno")return tordune;
            if(family=="Elf")return Caster.genes.Xenotype.defName=="Joe_DarkElf_Xeno"?joeDark:joeWood;
            if(family=="Dragonborn")return joeRed;
        }
        return alliedPaths.TryGetValue(family,out var allied)?allied:paths[family];
    }
    internal string Lineage(string family){
        var options=OptionsForFamily(family);
        return chosenFamily==family && chosenPath!=null && options.Contains(chosenPath)?chosenPath:options[0];
    }
    internal bool HeritageLocked=>chosenFamily!=null && Families.Contains(chosenFamily) ||
        Families.Count()==1 && OptionsForFamily(Families.First()).Length==1;
    internal bool CanChoosePath=>CanRetrain && !HeritageLocked && !Caster.Downed && !CastingSpell && !Approaching;
    internal bool ChoosePath(string family,string path){
        if(!CanChoosePath || !Families.Contains(family) || !OptionsForFamily(family).Contains(path))return false;
        RememberColors();
        chosenFamily=family;chosenPath=path;
        RefreshPalette();
        StatDefOf.ComfyTemperatureMin.Worker.ClearCacheForThing(parent);
        StatDefOf.ComfyTemperatureMax.Worker.ClearCacheForThing(parent);
        trayKinds=null;
        ResetPreparation();
        CharacterSheet.RefreshLineage(Caster);
        Invalidate();
        return true;
    }
    internal static string HeritageText(string family,string path)=>family switch{
        "Goliath" or "Aasimar" or "Dragonborn"=>GiantDescription(family,path),
        "Elf" or "Tiefling" or "Gnome"=>LineageMagicDescription(family,path),
        "Loxodon" or "Tabaxi" or "Shifter"=>JoeDescription(family,path),
        _ when VanillaLineages.For(family) is {} gift=>gift.Description,
        _ when AlliedFolk.Known(family)=>AlliedFolk.Text(family,"Traits"),
        _=>FolkDescription(family,path)
    };
    internal bool ReplacesFire=>!ExternalHeritage && HasHeritage("Dragonborn") && Lineage("Dragonborn")!="Red" &&
        GiantResistance!=DamageFamily.Unknown && Ancestry.Of(Caster).HasAbility("FireSpew");
    void ExposeHeritage(){
        Scribe_Values.Look(ref chosenFamily,"rrChosenFamily");
        Scribe_Values.Look(ref chosenPath,"rrChosenPath");
        Scribe_Values.Look(ref baseHair,"rrBaseHair");
        Scribe_Values.Look(ref baseSkin,"rrBaseSkin");
        Scribe_Values.Look(ref naturalColors,"rrNaturalColors");
        Scribe_Values.Look(ref haloEnabled,"rrHaloEnabled");
        Scribe_Values.Look(ref warrenEnd,"rrWarrenEnd");
        Scribe_Values.Look(ref folkEnd,"rrFolkPowerEnd");
        Scribe_Values.Look(ref folkForm,"rrFolkPowerFamily");
        Scribe_Values.Look(ref howlEnd,"rrHowlEnd");
        ExposeFolk();
        ExposeJoe();
        ExposeGiants();
    }
}

// Retain the inheritable ability itself. Replace only the native elemental
// Dragonborn command, leaving other providers' Fire Spew orders alone.
[StaticConstructorOnStartup]
internal static class BreathOverride
{
    static BreathOverride(){
        if(!Heritage.NativeEnabled)return;
        var h=new Harmony("rimrealms.draconicbreath");
        h.Patch(AccessTools.Method(typeof(RimWorld.Ability),nameof(RimWorld.Ability.GetGizmos)),prefix:new HarmonyMethod(typeof(BreathOverride),nameof(Show)));
        h.Patch(AccessTools.PropertyGetter(typeof(RimWorld.Ability),nameof(RimWorld.Ability.CanCast)),postfix:new HarmonyMethod(typeof(BreathOverride),nameof(Allow)));
    }
    static bool Replaced(RimWorld.Ability a)=>a.def?.defName=="FireSpew" && a.pawn?.GetComp<OriginComp>()?.ReplacesFire==true;
    static bool Show(RimWorld.Ability __instance,ref IEnumerable<Command> __result){
        if(!Replaced(__instance))return true;
        __result=Array.Empty<Command>();
        return false;
    }
    static void Allow(RimWorld.Ability __instance,ref AcceptanceReport __result){
        if(Replaced(__instance))__result="RR_BreathTray".Translate().ToString();
    }
}
