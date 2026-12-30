using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public enum WeaponFamily { Melee, Thrown, Bow, Crossbow, Gun, Semi, Automatic, Single }
public sealed class WeaponScaling : DefModExtension
{
    public WeaponFamily family;
}

[StaticConstructorOnStartup]
internal static class WeaponBonuses
{
    static readonly Dictionary<ThingDef,WeaponFamily> families=new();
    static WeaponBonuses(){
        var h=new Harmony("rimrealms.weapon.bonus");
        void Melee(Type type){
            if(type!=null && AccessTools.DeclaredMethod(type,"DamageInfosToApply") is {} method)
                h.Patch(method,postfix:new HarmonyMethod(typeof(WeaponBonuses),nameof(Primary)));
        }
        Melee(typeof(Verb_MeleeAttackDamage));
        if(ModsConfig.IsActive("CETeam.CombatExtended"))Melee(AccessTools.TypeByName("CombatExtended.Verb_MeleeAttackCE"));
        h.Patch(AccessTools.DeclaredMethod(typeof(ThingDef),nameof(ThingDef.SpecialDisplayStats)),
            postfix:new HarmonyMethod(typeof(WeaponBonuses),nameof(Cards)));
    }
    internal static WeaponFamily Family(ThingDef def){
        if(def==null)return WeaponFamily.Melee;
        if(!families.TryGetValue(def,out var value))families[def]=value=Identify(def);
        return value;
    }
    static WeaponFamily Identify(ThingDef def){
        if(def.GetModExtension<WeaponScaling>() is {} rule)return rule.family;
        if(!def.IsRangedWeapon)return WeaponFamily.Melee;
        string id=def.defName.ToLowerInvariant();
        var verb=def.Verbs?.FirstOrDefault(v=>v.isPrimary)??def.Verbs?.FirstOrDefault();
        var projectile=verb?.defaultProjectile?.defName?.ToLowerInvariant()??"";
        if(id.Contains("grenade") || id.Contains("launcher") || verb?.defaultProjectile?.projectile?.explosionRadius>0)return WeaponFamily.Single;
        if(id.Contains("crossbow") || id.Contains("arbalest") || projectile.Contains("crossbow"))return WeaponFamily.Crossbow;
        if(id.Contains("bow") || projectile.Contains("arrow"))return WeaponFamily.Bow;
        if(id=="pila" || id.Contains("pilum") || id.Contains("javelin") || id.Contains("throw") || id.Contains("sling") ||
            projectile.Contains("pilum") || projectile.Contains("javelin"))return WeaponFamily.Thrown;
        if(def.Verbs?.Any(v=>v.burstShotCount>1)==true)return WeaponFamily.Automatic;
        if(id.Contains("sniper") || id.Contains("bolt") || id.Contains("pump") || id.Contains("musket") ||
            id.Contains("single") || id.Contains("flintlock"))return WeaponFamily.Single;
        return WeaponFamily.Semi;
    }
    internal static int Share(ThingDef def){
        var rules=AdventureRules.Now;
        return Family(def) switch{WeaponFamily.Automatic=>rules.auto,WeaponFamily.Semi=>rules.semi,_=>rules.other};
    }
    internal static double Delay(Pawn pawn,double factor,StatNotes notes=null){
        if(factor>=1 || pawn.equipment?.Primary is not {} w || !w.def.IsRangedWeapon)return factor;
        int pct=Share(w.def);
        notes?.Share(pct);
        return 1-(1-factor)*pct/100d;
    }
    static int Index(WeaponFamily family)=>family is WeaponFamily.Bow or WeaponFamily.Crossbow?1:0;
    static int Scale(WeaponFamily family)=>family switch{
        WeaponFamily.Melee or WeaponFamily.Thrown or WeaponFamily.Bow=>2,WeaponFamily.Crossbow=>1,_=>0};
    internal static int Flat(Block data,WeaponFamily family,int[] scores=null){
        if(data==null || Scale(family)==0)return 0;
        int i=Index(family);
        int mod=Effects.Mod((scores??data.Scores)[i])-Effects.Mod(data.Baseline[i]);
        return (int)Math.Round(mod*(mod<0?1:Scale(family))*AdventureRules.Now.damage/100d,MidpointRounding.AwayFromZero);
    }
    internal static int Ranged(Pawn pawn,ThingDef weapon,ThingDef projectile){
        if(projectile?.projectile is not {explosionRadius:<=0} || Scale(Family(weapon))==0)return 0;
        return Flat(pawn.GetComp<OriginComp>()?.Read(),Family(weapon));
    }
    // Only the first injury comes from the swing. Poison, elemental riders and tool extras stay unchanged.
    static IEnumerable<DamageInfo> Primary(IEnumerable<DamageInfo> __result,Verb __instance){
        bool first=true;
        foreach(var original in __result){
            var hit=original;
            if(first && hit.Amount>0 && __instance.Caster is Pawn pawn && hit.Def.armorCategory?.defName is "Sharp" or "Blunt"){
                int bonus=Flat(pawn.GetComp<OriginComp>()?.Read(),WeaponFamily.Melee);
                if(bonus!=0)hit.SetAmount(Math.Max(1,hit.Amount+bonus));
            }
            first=false;
            yield return hit;
        }
    }
    internal static string Signed(int value)=>value.ToString("+0;-0;0");
    internal static string Label(WeaponFamily family)=>("RR_Damage"+(Scale(family)==0?"Gun":family.ToString())).Translate();
    internal static string Rule(WeaponFamily family)=>Scale(family)==0?"RR_GunRule".Translate():
        "RR_WeaponRule".Translate(DisplayText.Get(Index(family)==0?"STR":"DEX"),Scale(family),AdventureRules.Now.damage);
    internal static string DamageDetails(ThingWithComps w,Pawn holder,int flat){
        string report="";
        string Preview(float amount,float cooldown=0){
            float adjusted=Math.Max(1,amount+flat);
            float enchant=.05f*(w.GetComp<GuildEnchantment>()?.level??0);
            float tune=(!w.def.IsRangedWeapon || !ExtendedCombat.Enabled)?w.GetComp<WorkTune>()?.Physical??0:0;
            float total=adjusted*(1+enchant+tune);
            string text="RR_DamagePreview".Translate(amount.ToString("0.##"),Signed(flat),adjusted.ToString("0.##"));
            if(enchant!=0 || tune!=0)text+="\n"+"RR_DamageTotal".Translate((enchant+tune).ToString("+0%;-0%"),total.ToString("0.##"));
            if(cooldown>0)text+="\n"+"RR_StrikeDps".Translate((total/cooldown).ToString("0.##"));
            return text;
        }
        var eq=w.TryGetComp<CompEquippable>();
        if(w.def.IsMeleeWeapon && eq!=null){
            foreach(var v in eq.AllVerbs.Where(v=>v.tool!=null && v.verbProps.IsMeleeAttack).GroupBy(v=>v.tool).Select(group=>group.First())){
                float amount=v.verbProps.AdjustedMeleeDamageAmount(v,holder);
                if(amount>0)report+="\n"+v.tool.label+" · "+Preview(amount,v.verbProps.AdjustedCooldown(v,holder));
            }
            report+="\n"+"RR_WeaponDps".Translate();
        }else if(eq?.PrimaryVerb is {} verb && ExtendedCombat.Loaded(verb) &&
            ExtendedCombat.Ammunition(verb) is {projectile:{} proj} ammo && proj.explosionRadius<=0){
            int amount=proj.GetDamageAmount(w);
            report+="\n"+ammo.LabelCap+" · "+Preview(amount);
            if(proj.GetType().GetField("pelletCount")?.GetValue(proj) is int count && count>1)
                report+="\n"+"RR_PerPellet".Translate(count);
        }
        return report;
    }
    static IEnumerable<StatDrawEntry> Cards(IEnumerable<StatDrawEntry> __result,ThingDef __instance,StatRequest req){
        foreach(var row in __result)yield return row;
        if(req.Thing is Pawn pawn && pawn.GetComp<OriginComp>()?.Read() is {} data){
            foreach(var f in new[]{WeaponFamily.Melee,WeaponFamily.Thrown,WeaponFamily.Bow,WeaponFamily.Crossbow,WeaponFamily.Gun}){
                int i=Index(f);
                yield return new StatDrawEntry(StatCategoryDefOf.BasicsPawn,"RR_HitPlus".Translate()+" · "+Label(f),
                    Signed(Flat(data,f)),Rule(f)+(Scale(f)==0?"":"\n"+DisplayText.Get(i==0?"STR":"DEX")+" "+data.Scores[i]+
                    " ("+Signed(Effects.Mod(data.Scores[i]))+")"),1120-(int)f);
            }
        }
        if(!__instance.IsWeapon)yield break;
        var family=Family(__instance);
        var w=req.Thing as ThingWithComps;
        var holder=(w?.ParentHolder as Pawn_EquipmentTracker)?.pawn;
        var stats=holder?.GetComp<OriginComp>()?.Read();
        int flat=Flat(stats,family);
        string report=Rule(family);
        string value=stats==null && Scale(family)>0?DisplayText.Get(Index(family)==0?"STR":"DEX")+" ×"+Scale(family):Signed(flat);
        if(holder!=null){
            report+="\n"+"RR_DamageWielder".Translate()+" · "+holder.LabelShortCap+"   "+Signed(flat);
            report+=DamageDetails(w,holder,flat);
        }
        var category=__instance.IsRangedWeapon?StatCategoryDefOf.Weapon_Ranged:StatCategoryDefOf.Weapon_Melee;
        yield return new StatDrawEntry(category,"RR_WeaponBonus".Translate(),value,report,5510);
        if(__instance.IsRangedWeapon)yield return new StatDrawEntry(category,"RR_SpeedShare".Translate(),Share(__instance)+"%","RR_SpeedNote".Translate(),5509);
    }
}
