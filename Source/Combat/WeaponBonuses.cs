using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimDND;

public enum WeaponFamily { Melee, Thrown, Bow, Crossbow, Gun, Semi, Automatic, Single, Finesse }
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
        // Ranking must stay on the original scale. Otherwise a large per-hit
        // bonus can admit weak fists into the weapon's top selection band.
        h.Patch(AccessTools.Method(typeof(VerbUtility),"InitialVerbWeight"),
            prefix:new HarmonyMethod(typeof(WeaponBonuses),nameof(EnterSelection)),
            finalizer:new HarmonyMethod(typeof(WeaponBonuses),nameof(LeaveSelection)));
        // The live verb is shared by the pawn DPS worker, vanilla swings and CE.
        // Leave the tool-only overloads used for equipment comparisons alone.
        h.Patch(AccessTools.Method(typeof(VerbProperties),"AdjustedMeleeDamageAmount",new[]{typeof(Verb),typeof(Pawn)}),
            postfix:new HarmonyMethod(typeof(WeaponBonuses),nameof(Primary)));
        if(NativeArmor)h.Patch(AccessTools.Method(typeof(VerbProperties),"AdjustedArmorPenetration",new[]{typeof(Verb),typeof(Pawn)}),
            postfix:new HarmonyMethod(typeof(WeaponBonuses),nameof(Pierce)){priority=Priority.Last});
        h.Patch(AccessTools.PropertyGetter(typeof(StatDrawEntry),"LabelCap"),
            postfix:new HarmonyMethod(typeof(WeaponBonuses),nameof(WeaponLabel)));
        h.Patch(AccessTools.Method(typeof(StatWorker_MeleeDPS),"GetExplanationUnfinalized"),
            postfix:new HarmonyMethod(typeof(WeaponBonuses),nameof(Explain)));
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
        if(!def.IsRangedWeapon)return def.defName is "MeleeWeapon_Knife" or "MeleeWeapon_Gladius" ||
            def.defName.EndsWith("_Rapier",StringComparison.OrdinalIgnoreCase) ||
            def.defName.EndsWith("_Dagger",StringComparison.OrdinalIgnoreCase)?WeaponFamily.Finesse:WeaponFamily.Melee;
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
    static int Index(WeaponFamily family)=>family is WeaponFamily.Melee or WeaponFamily.Thrown?0:1;
    internal static readonly bool NativeArmor=!ModsConfig.IsActive("CETeam.CombatExtended");
    internal const int PenPoints=10;
    static int Modifier(Block data,WeaponFamily family,int[] scores){
        if(data==null)return 0;
        int Delta(int i)=>Effects.Mod((scores??data.Scores)[i])-Effects.Mod(data.Baseline[i]);
        return family==WeaponFamily.Finesse?Math.Max(Delta(0),Delta(1)):Delta(Index(family));
    }
    internal static float Penetration(Block data,WeaponFamily family,int[] scores=null)=>
        NativeArmor?Math.Max(0,Modifier(data,family,scores))*PenPoints/100f:0;
    internal static float ShotPen(Pawn p,ThingDef weapon,ThingDef ammo)=>
        ammo?.projectile is {explosionRadius:<=0} shot && shot.damageDef?.armorCategory?.defName is "Sharp" or "Blunt"
            ?Penetration(p.GetComp<OriginComp>()?.Read(),Family(weapon)):0;
    static WeaponFamily StrikeFamily(Pawn p,Verb v)=>
        Family(v.EquipmentSource?.def)==WeaponFamily.Finesse || (v.EquipmentSource==null && p.equipment?.Primary==null &&
        p.GetComp<OriginComp>()?.AgileFists==true)?WeaponFamily.Finesse:WeaponFamily.Melee;
    static void Pierce(VerbProperties __instance,Verb __0,Pawn __1,ref float __result){
        if(selecting!=0 || __1==null || __0==null || __instance.meleeDamageDef?.armorCategory?.defName is not ("Sharp" or "Blunt"))return;
        __result+=Penetration(__1.GetComp<OriginComp>()?.Read(),StrikeFamily(__1,__0));
    }
    internal static string PenLine(float total,float bonus)=>
        "RR_AttributePen".Translate(total.ToString("0.#%"),bonus.ToString("+0.#%;-0.#%;0%"));
    internal const int FullScale=4;
    static int Scale(WeaponFamily family)=>family switch{
        WeaponFamily.Melee or WeaponFamily.Thrown or WeaponFamily.Bow or WeaponFamily.Finesse=>FullScale,WeaponFamily.Crossbow=>FullScale/2,_=>0};
    internal static int Flat(Block data,WeaponFamily family,int[] scores=null){
        if(data==null || Scale(family)==0)return 0;
        int mod=Modifier(data,family,scores);
        return (int)Math.Round(mod*(mod<0?1:Scale(family))*AdventureRules.Now.damage/100d,MidpointRounding.AwayFromZero);
    }
    internal static int Ranged(Pawn pawn,ThingDef weapon,ThingDef projectile){
        if(projectile?.projectile is not {explosionRadius:<=0})return 0;
        var c=pawn.GetComp<OriginComp>();
        return Flat(c?.Read(),Family(weapon))+(c?.WeaponTraining(weapon)??0);
    }
    internal static float ProjectileFactor(ThingWithComps w)=>w?.GetStatValue(StatDefOf.RangedWeapon_DamageMultiplier)??1;
    internal static int Enhancement(ThingDef weapon,int level)=>level*(Scale(Family(weapon))==0?1:FullScale);

    [ThreadStatic] static int selecting;
    static void EnterSelection()=>selecting++;
    static void LeaveSelection()=>selecting--;
    static void Primary(VerbProperties __instance,Verb __0,Pawn __1,ref float __result){
        if(selecting!=0 || __1==null || __0==null || __result<=0 || __instance.meleeDamageDef?.armorCategory?.defName is not ("Sharp" or "Blunt"))return;
        var strike=Strike(__1,__0);
        if(strike.flat==0 && strike.gearFactor==1)return;
        __result=strike.Apply(__result,__instance.GetDamageFactorFor(__0,__1));
    }
    internal readonly struct Hit
    {
        internal readonly int flat;
        internal readonly float gearFactor;
        internal Hit(int flat,float gearFactor){this.flat=flat;this.gearFactor=gearFactor;}
        // Native damage already contains the pawn and linked body part factors.
        internal float Apply(float native,float factor)=>Math.Max(1,(native+flat*factor)*gearFactor);
    }
    internal static Hit Strike(Pawn p,Verb v,List<string> lines=null){
        var w=v.EquipmentSource;
        var c=p.GetComp<OriginComp>();
        var family=StrikeFamily(p,v);
        int bonus=Flat(c?.Read(),family);
        if(lines!=null){
            lines.Add(Label(family)+"  "+Signed(bonus));
            if(NativeArmor)lines.Add(PenLine(v.verbProps.AdjustedArmorPenetration(v,p),Penetration(c?.Read(),family)));
        }
        float gear=1;
        if(w?.def.IsMeleeWeapon==true){
            var level=w.TryGetComp<GuildEnchantment>()?.level??0;
            int rune=Enhancement(w.def,level);
            if(lines!=null && rune>0)lines.Add("RR_RunePhysicalDamage".Translate()+"  "+Signed(rune));
            bonus+=rune;
            gear+=w.TryGetComp<WorkTune>()?.Physical??0;
        }
        if(c!=null)bonus+=c.MeleePoints(w?.def,ref gear,lines);
        return new Hit(bonus,gear);
    }
    static void WeaponLabel(StatDrawEntry __instance,ref string __result){
        if(__instance.stat==StatDefOf.MeleeWeapon_AverageDPS)__result="RR_WeaponOnly".Translate();
    }
    static void Explain(StatRequest __0,ref string __result){
        if(__0.Thing is Pawn p && p.GetComp<OriginComp>()?.Read()!=null)
            __result=CombatReadout.Melee(p).details+"\n\n"+__result;
    }
    internal static string Signed(int value)=>value.ToString("+0;-0;0");
    internal static string Label(WeaponFamily family)=>("RR_Damage"+(Scale(family)==0?"Gun":family.ToString())).Translate();
    internal static string AbilityLabel(WeaponFamily f)=>f==WeaponFamily.Finesse?"RR_FinesseStat".Translate().ToString():DisplayText.Get(Index(f)==0?"STR":"DEX");
    internal static string Rule(WeaponFamily family)=>(Scale(family)==0?"RR_GunRule".Translate():
        "RR_WeaponRule".Translate(AbilityLabel(family),Scale(family),AdventureRules.Now.damage)).ToString()+
        (NativeArmor?"\n"+"RR_PenRule".Translate(AbilityLabel(family),PenPoints):"");
    internal static string DamageDetails(ThingWithComps w,Pawn holder){
        if(w.def.IsMeleeWeapon)return CombatReadout.Melee(holder).details;
        return CombatReadout.Ranged(holder,w).details;
    }
    static IEnumerable<StatDrawEntry> Cards(IEnumerable<StatDrawEntry> __result,ThingDef __instance,StatRequest req){
        foreach(var row in __result)yield return row;
        if(req.Thing is Pawn pawn && pawn.GetComp<OriginComp>()?.Read() is {} data){
            foreach(var f in new[]{WeaponFamily.Melee,WeaponFamily.Finesse,WeaponFamily.Thrown,WeaponFamily.Bow,WeaponFamily.Crossbow,WeaponFamily.Gun}){
                int i=Index(f);
                yield return new StatDrawEntry(StatCategoryDefOf.BasicsPawn,"RR_HitPlus".Translate()+" · "+Label(f),
                    Signed(Flat(data,f)),Rule(f)+(Scale(f)==0 || f==WeaponFamily.Finesse?"":"\n"+DisplayText.Get(i==0?"STR":"DEX")+" "+data.Scores[i]+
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
        string value=stats==null && Scale(family)>0?AbilityLabel(family)+" ×"+Scale(family):Signed(flat);
        var current=holder==null?default:w.def.IsMeleeWeapon?CombatReadout.Melee(holder):CombatReadout.Ranged(holder,w);
        if(holder!=null){
            report+="\n"+"RR_DamageWielder".Translate()+" · "+holder.LabelShortCap+"   "+Signed(flat);
            report+="\n\n"+current.details;
        }
        var category=__instance.IsRangedWeapon?StatCategoryDefOf.Weapon_Ranged:StatCategoryDefOf.Weapon_Melee;
        yield return new StatDrawEntry(category,"RR_WeaponBonus".Translate(),value,report,5510);
        if(holder!=null){
            if(current.dps>0)yield return new StatDrawEntry(category,current.title,current.dps.ToString("0.00"),current.details,5550);
        }
        if(__instance.IsRangedWeapon)yield return new StatDrawEntry(category,"RR_SpeedShare".Translate(),Share(__instance)+"%","RR_SpeedNote".Translate(),5509);
    }
}
