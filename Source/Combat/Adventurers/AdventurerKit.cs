using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using C=RimDND.PathClass;
using Q=RimWorld.QualityCategory;

namespace RimDND;

// An optional def extension for equipment providers. Never relax pawn, body or layer checks.
public sealed class AdventurerGearRule : DefModExtension
{
    public bool exclude;
    public int minimumLevel=1;
    public int preference;
    public List<string> classes;
}

public sealed partial class OriginComp
{
    // A loaded pawn (including an unspawned world pawn from an old save) is never a new arrival.
    bool initialKit=true;
    // Generation-only settlement. Loaded pawns are never billed or fitted again.
    internal float IssuedGearPoints{get;private set;}
    internal void CloseFirstFit()=>initialKit=false;
    internal void FitOnArrival(bool loaded){
        if(!initialKit)return;
        if(!loaded && !Active && AdventurerRaid.DeferFit(this))return;
        if(!loaded && Active && !HasForm)FitNewAdventurer();
        initialKit=false;
    }
    internal void FitNewAdventurer(bool company=false,Map destination=null,TechLevel? supplier=null){
        if(!initialKit || !Active)return;
        initialKit=false;
        var p=Caster;
        if(p.Faction==null || p.Faction.IsPlayer || p.Dead || p.Downed || p.IsPrisoner || p.IsSlave ||
            p.IsMutant || !p.RaceProps.Humanlike || p.DevelopmentalStage!=DevelopmentalStage.Adult ||
            p.apparel==null || p.kindDef.destroyGearOnDrop || !p.questTags.NullOrEmpty() ||
            p.kindDef.forceNormalGearQuality || p.kindDef.trader || p is SummonedPawn)return;
        if(RimDndMod.Settings?.adventurerGear==false && !company)return;
        Rand.PushState(Gen.HashCombineInt(p.thingIDNumber,71719));
        try{
            int level=RimDndMod.Settings?.adventurerGear==false?1:Build.Level;
            var before=AdventurerKit.Defense(p);
            float weapon=AdventurerKit.Fit(p,Build.ClassAt(1),level,company,destination??p.MapHeld,supplier);
            if(!company)IssuedGearPoints=RaidLevels.GearCost(level)*AdventurerKit.Charge(weapon,AdventurerKit.Defense(p)-before);
            if(!company && level>=5 && HostileAdventurer && !GuildAlly && p.inventory!=null &&
                p.thingIDNumber%3==0 && !p.inventory.innerContainer.Any(t=>t.def.defName=="RR_PotionHealing")){
                var dose=ThingMaker.MakeThing(ThingDef.Named("RR_PotionHealing"));
                if(!p.inventory.innerContainer.TryAdd(dose))dose.Destroy();
            }
        }finally{Rand.PopState();}
    }
}

internal static class AdventurerKit
{
    static readonly HashSet<string> basics=new(StringComparer.Ordinal){
        "Apparel_BasicShirt","Apparel_CollarShirt","Apparel_Pants","Apparel_Robe","Apparel_Duster","Apparel_CowboyHat",
        "Apparel_Tuque","Apparel_Parka","Apparel_Jacket","Apparel_TribalA","Apparel_BowlerHat",
        "Apparel_SimpleHelmet","Apparel_PlateArmor","Apparel_FlakVest","Apparel_FlakPants",
        "Apparel_FlakJacket","Apparel_AdvancedHelmet","Apparel_PowerArmor","Apparel_PowerArmorHelmet"
    };
    static ThingDef[] clothes,weapons;
    static readonly Dictionary<ThingDef,ThingDef[]> materials=new();
    static bool Ordinary(ThingDef d)=>d!=null && !d.destroyOnDrop && d.tradeability!=Tradeability.None &&
        !d.defName.StartsWith("RR_",StringComparison.Ordinal) && !d.HasModExtension<GuildReward>() &&
        d.GetModExtension<AdventurerGearRule>()?.exclude!=true && d.HasComp(typeof(CompQuality)) &&
        d.generateAllowChance>0 && d.comps?.Any(c=>c.compClass?.Name.Contains("Reloadable")==true)!=true;
    static bool Clothing(ThingDef d)=>d.IsApparel && d.thingClass==typeof(Apparel) && Ordinary(d) &&
        d.apparel.layers?.Count>0 && !d.apparel.slaveApparel && !d.apparel.mechanitorApparel &&
        !d.apparel.layers.Contains(ApparelLayerDefOf.Belt) && (basics.Contains(d.defName) || !string.IsNullOrEmpty(d.apparel.wornGraphicPath)) &&
        (basics.Contains(d.defName) || d.HasModExtension<AdventurerGearRule>() ||
         d.apparel.tags?.Contains("MedievalMilitary")==true || d.tradeTags?.Contains("Armor")==true);
    static bool Weapon(ThingDef d)=>d.IsWeapon && d.thingClass==typeof(ThingWithComps) &&
        d.equipmentType==EquipmentType.Primary && Ordinary(d) && d.HasComp(typeof(CompEquippable)) &&
        (d.IsMeleeWeapon && d.tools?.Any(t=>t.power>0)==true || d.IsRangedWeapon &&
         d.Verbs.Any(v=>v.range>0 && v.defaultProjectile?.projectile!=null &&
            v.defaultProjectile.projectile.explosionRadius<=0 && typeof(Verb_LaunchProjectile).IsAssignableFrom(v.verbClass)));
    static bool Protected(ThingWithComps t)=>!Ordinary(t.def) || !t.questTags.NullOrEmpty() ||
        CompBiocodable.IsBiocoded(t) || t.TryGetComp<GuildEnchantment>() is {level:>0} or {effect:not null} ||
        t.TryGetQuality(out var q) && q==Q.Legendary || t.StyleDef!=null || t.IsRelic();
    internal static Q Quality(int level)=>level switch{<=4=>Q.Normal,<=8=>Q.Good,<=14=>Q.Excellent,_=>Q.Masterwork};
    static Q Grade(Thing t)=>t.TryGetQuality(out var q)?q:Q.Normal;
    static bool Legal(ThingDef d,Pawn p,C path,int level,TechLevel tech){
        var rule=d.GetModExtension<AdventurerGearRule>();
        if(rule!=null && (rule.exclude || rule.minimumLevel>level ||
            !rule.classes.NullOrEmpty() && !rule.classes.Contains(path.ToString())))return false;
        if(RimDndMod.Settings?.nativeGearOnly==true && d.modContentPack?.IsOfficialMod!=true)return false;
        if(d.techLevel>tech || d.techLevel>=TechLevel.Spacer && level<13)return false;
        return !d.IsApparel || d.apparel.CorrectAgeForWearing(p) && d.apparel.PawnCanWear(p) &&
            ApparelUtility.HasPartsToWear(p,d) && (p.kindDef.apparelAllowHeadgearChance>0 || !PawnApparelGenerator.IsHeadgear(d)) &&
            p.kindDef.apparelDisallowTags?.Any(tag=>d.apparel.tags?.Contains(tag)==true)!=true;
    }
    static ThingDef Material(Pawn p,ThingDef d,int rank,TechLevel tech){
        if(!d.MadeFromStuff)return null;
        if(!materials.TryGetValue(d,out var list)){
            list=GenStuff.AllowedStuffsFor(d).Where(s=>s.stuffProps.allowedInStuffGeneration &&
                s.GetModExtension<AdventurerGearRule>()?.exclude!=true && s.BaseMarketValue>0)
                .OrderBy(s=>s.defName,StringComparer.Ordinal).ToArray();
            materials[d]=list;
        }
        float limit=rank switch{<=4=>2.5f,<=8=>5,<=12=>9,<=16=>14,_=>30};
        // Core leaves techLevel undefined for several manufactured textiles and rare metals.
        return list.Where(s=>s.techLevel<=tech && s.BaseMarketValue<=limit &&
            (s.defName switch{
                "Hyperweave"=>tech>=TechLevel.Spacer && rank>=17,
                "Synthread" or "Plasteel"=>tech>=TechLevel.Industrial && rank>=9,
                "Gold" or "Silver" or "Uranium"=>false,
                _=>true
            }) && (!d.IsApparel ||
            p.kindDef.ignoreFactionApparelStuffRequirements || p.Faction.def.CanUseStuffForApparel(s)) &&
            (RimDndMod.Settings?.nativeGearOnly!=true || s.modContentPack?.IsOfficialMod==true) &&
            (d.IsApparel || p.kindDef.weaponStuffOverride==null || s==p.kindDef.weaponStuffOverride))
            .OrderByDescending(s=>s.defName=="Hyperweave" && rank>=17?100f:
                s.defName=="DevilstrandCloth" && tech==TechLevel.Medieval?50f:
                s==ThingDefOf.Steel && rank<9?5f:s.BaseMarketValue).FirstOrDefault();
    }
    static ThingWithComps Create(ThingDef d,ThingDef stuff,Q quality){
        var item=(ThingWithComps)ThingMaker.MakeThing(d,stuff);
        item.TryGetComp<CompQuality>()?.SetQuality(quality,ArtGenerationContext.Outsider);
        return item;
    }
    static float Protection(ThingDef d,ThingDef stuff)=>d.GetStatValueAbstract(StatDefOf.ArmorRating_Sharp,stuff)+
        d.GetStatValueAbstract(StatDefOf.ArmorRating_Blunt,stuff)*.5f;
    static float Move(ThingDef d)=>d.equippedStatOffsets?.FirstOrDefault(s=>s.stat==StatDefOf.MoveSpeed)?.value??0;
    static bool Armor(ThingDef d)=>d.IsWithinCategory(DefDatabase<ThingCategoryDef>.GetNamed("ApparelArmor"));
    static bool CanReplace(Pawn p,Apparel a){
        if(Protected(a) || p.apparel.IsLocked(a) || OptionalShields.IsPhysical(a) || OptionalShields.IsBubble(a) ||
            p.kindDef.specificApparelRequirements?.Any(r=>PawnApparelGenerator.ApparelRequirementHandlesThing(r,a.def))==true)return false;
        return p.kindDef.apparelRequired?.Contains(a.def)!=true &&
            (basics.Contains(a.def.defName) || Clothing(a.def));
    }

    // Approximate the protection of commonly hit regions. Use actual
    // quality and condition, and penalize a loss of movement speed.
    internal static float Defense(Pawn p){
        float value=0;
        foreach(var a in p.apparel.WornApparel){
            var gear=a.def.apparel;
            float coverage=(gear.CoversBodyPartGroup(BodyPartGroupDefOf.Torso)?.55f:0)
                +(gear.CoversBodyPartGroup(BodyPartGroupDefOf.Legs)?.25f:0)
                +(gear.CoversBodyPartGroup(BodyPartGroupDefOf.FullHead) || gear.CoversBodyPartGroup(BodyPartGroupDefOf.UpperHead)?.2f:0);
            value+=coverage*(a.GetStatValue(StatDefOf.ArmorRating_Sharp)+.5f*a.GetStatValue(StatDefOf.ArmorRating_Blunt))
                +Move(a.def)*.2f;
        }
        return value;
    }
    // Zero for a sidegrade, half a band for a small gain, one band for
    // either a clear improvement or two independent modest gains.
    internal static float Charge(float weapon,float armor){
        if(weapon>=.2f || armor>=.15f || weapon>=.05f && armor>=.04f)return 1;
        return weapon>=.05f || armor>=.04f?.5f:0;
    }

    static float Performance(ThingWithComps item){
        if(item.def.IsMeleeWeapon)return item.GetStatValue(StatDefOf.MeleeWeapon_AverageDPS);
        var v=item.TryGetComp<CompEquippable>()?.PrimaryVerb?.verbProps;
        if(v?.defaultProjectile?.projectile==null || v.range<=0)return 0;
        int shots=Math.Max(1,v.burstShotCount);
        float cycle=v.warmupTime+item.GetStatValue(StatDefOf.RangedWeapon_Cooldown)+(shots-1)*v.ticksBetweenBurstShots/60f;
        float accuracy=(item.GetStatValue(StatDefOf.AccuracyShort)+item.GetStatValue(StatDefOf.AccuracyMedium))*.5f;
        return shots*v.defaultProjectile.projectile.GetDamageAmount(item)*accuracy/Math.Max(.25f,cycle);
    }

    internal static float Fit(Pawn p,C path,int rank,bool company,Map destination,TechLevel? supplier=null){
        var tech=RimDndMod.Settings?.limitGearTech==false?TechLevel.Spacer:supplier??p.Faction.def.techLevel;
        if(company)tech=GuildOutfit.Tech;
        bool heavy=path is C.Paladin or C.Fighter or C.Cleric;
        bool light=path is C.Ranger or C.Rogue or C.Monk or C.Barbarian;
        bool mage=path is C.Wizard or C.Sorcerer or C.Warlock or C.Druid;
        var original=p.apparel.WornApparel.ToArray();
        var quality=Quality(rank);
        bool cold=original.Any(a=>a.def.defName is "Apparel_Parka" or "Apparel_Tuque") ||
            destination?.mapTemperature.OutdoorTemp<5;
        bool hot=destination?.mapTemperature.OutdoorTemp>30;
        bool Allowed(ThingDef d){
            if(!Legal(d,p,path,rank,tech) || !basics.Contains(d.defName) &&
                !d.HasModExtension<AdventurerGearRule>() && !d.apparel.CoversBodyPartGroup(BodyPartGroupDefOf.Torso) &&
                !PawnApparelGenerator.IsHeadgear(d))return false;
            if(rank<=4 && d.techLevel>=TechLevel.Industrial && Armor(d) && !original.Any(a=>a.def==d))return false;
            bool armor=Armor(d);
            if(armor && (!heavy && !light || path is C.Monk or C.Barbarian || light && Move(d)<0))return false;
            if(!company && !p.kindDef.apparelTags.NullOrEmpty() && !p.kindDef.apparelTags.Any(t=>d.apparel.tags?.Contains(t)==true) &&
                !original.Any(a=>a.def==d))return false;
            return !PawnApparelGenerator.IsHeadgear(d) || d.defName!="Apparel_Tuque" || cold;
        }
        float Score(ThingDef d,ThingDef stuff){
            float preference=d.GetModExtension<AdventurerGearRule>()?.preference??0;
            if(d.defName=="Apparel_Robe" && mage)preference+=24;
            if(d.defName=="Apparel_CollarShirt")preference+=1;
            if(d.defName=="Apparel_Duster" && (hot || light))preference+=hot?40:12;
            if(d.defName=="Apparel_Parka")preference+=cold?40:-20;
            if(d.defName=="Apparel_Tuque" && cold)preference+=40;
            if(d.defName=="Apparel_TribalA")preference-=30;
            return preference+Protection(d,stuff)*(heavy?20:4)+Move(d)*(heavy?3:22)
                -d.GetStatValueAbstract(StatDefOf.Mass,stuff)*(light?.7f:.08f)+(stuff?.BaseMarketValue??0)*.1f;
        }
        var worn=new List<Apparel>(original);
        var created=new List<Apparel>();
        var locked=original.Where(a=>!CanReplace(p,a)).ToHashSet();
        var catalogue=clothes??=DefDatabase<ThingDef>.AllDefsListForReading.Where(Clothing).ToArray();
        var choices=catalogue.Where(Allowed).Select(d=>(d,s:Material(p,d,rank,tech)))
            .Where(x=>!x.d.MadeFromStuff || x.s!=null).OrderByDescending(x=>Score(x.d,x.s)).ThenBy(x=>x.d.defName,StringComparer.Ordinal);
        foreach(var (d,s) in choices){
            var conflict=worn.Where(a=>a.def==d || !ApparelUtility.CanWearTogether(a.def,d,p.RaceProps.body)).ToList();
            if(conflict.Any(a=>locked.Contains(a) || created.Contains(a) || Grade(a)>quality ||
                a.def==d && a.Stuff==s && Grade(a)>=quality ||
                a.def.defName!="Apparel_TribalA" && (Score(a.def,a.Stuff)>Score(d,s)+.01f ||
                Armor(a.def) && Protection(a.def,a.Stuff)>Protection(d,s)+.01f)))continue;
            var item=(Apparel)Create(d,s,quality);
            if(!EquipmentUtility.CanEquip(item,p)){item.Destroy();continue;}
            foreach(var old in conflict)worn.Remove(old);
            created.Add(item);worn.Add(item);
        }
        bool Covered(BodyPartGroupDef part)=>worn.Any(a=>a.def.apparel.CoversBodyPartGroup(part));
        var removed=original.Except(worn).ToList();
        if(!Covered(BodyPartGroupDefOf.Torso) || !Covered(BodyPartGroupDefOf.Legs) ||
            hot && worn.Sum(a=>a.GetStatValue(StatDefOf.Insulation_Heat))+.1f<original.Sum(a=>a.GetStatValue(StatDefOf.Insulation_Heat)) ||
            cold && worn.Sum(a=>a.GetStatValue(StatDefOf.Insulation_Cold))+.1f<original.Sum(a=>a.GetStatValue(StatDefOf.Insulation_Cold))){
            foreach(var a in created)a.Destroy();
        }else if(created.Count>0)CommitClothes(p,removed,created);
        return UpgradeWeapon(p,path,rank,tech,quality);
    }

    static void CommitClothes(Pawn p,List<Apparel> removed,List<Apparel> added){
        var before=KitCapacity.Capture(p);
        bool ok=false;
        try{
            foreach(var a in removed)p.apparel.Remove(a);
            foreach(var a in added)p.apparel.Wear(a,false);
            ok=added.All(a=>a.Wearer==p) && before.Accepts(p);
        }finally{
            if(ok){foreach(var old in removed)old.Destroy();}
            else{
                foreach(var a in added){if(a.Wearer==p)p.apparel.Remove(a);if(!a.Destroyed)a.Destroy();}
                foreach(var old in removed)if(old.Wearer==null)p.apparel.Wear(old,false);
                KitCapacity.Refresh(p);
            }
        }
    }

    static float UpgradeWeapon(Pawn p,C path,int rank,TechLevel tech,Q quality){
        var old=p.equipment?.Primary;
        if(old==null || ExtendedCombat.Enabled || !Weapon(old.def) || Protected(old) || Grade(old)>quality ||
            p.kindDef.forceWeaponQuality!=null || p.kindDef.weaponStyleDef!=null || p.kindDef.weaponTags.NullOrEmpty() ||
            p.apparel.WornApparel.Any(a=>OptionalShields.IsPhysical(a)))return 0;
        float baseline=Performance(old);
        if(baseline<=0)return 0;
        bool ranged=old.def.IsRangedWeapon;
        float Score(ThingDef d){
            var verb=d.Verbs.FirstOrDefault(v=>v.defaultProjectile!=null);
            float power=ranged?(verb?.range??0)*(path==C.Ranger?2:1)+Math.Min(6,verb?.burstShotCount??0)*3:
                d.tools.Max(t=>t.power/Math.Max(.5f,t.cooldownTime));
            return power+(d.GetModExtension<AdventurerGearRule>()?.preference??0);
        }
        var defs=weapons??=DefDatabase<ThingDef>.AllDefsListForReading.Where(Weapon).ToArray();
        foreach(var d in defs.Where(d=>d.IsRangedWeapon==ranged && Legal(d,p,path,rank,tech) &&
            d.weaponTags?.Any(t=>p.kindDef.weaponTags.Contains(t))==true && (rank>=9 || d==old.def) &&
            d.GetStatValueAbstract(StatDefOf.Mass)<=old.GetStatValue(StatDefOf.Mass)+(path==C.Fighter?3:1) && Score(d)>=Score(old.def)).OrderByDescending(Score).ThenBy(d=>d.defName,StringComparer.Ordinal)){
            var stuff=Material(p,d,rank,tech);
            if(d.MadeFromStuff && stuff==null)continue;
            if(d==old.def && stuff==old.Stuff && quality<=Grade(old))return 0;
            var item=Create(d,stuff,quality);
            var verb=item.TryGetComp<CompEquippable>()?.PrimaryVerb;
            if(!EquipmentUtility.CanEquip(item,p) ||
                ranged && (verb==null || !ExtendedCombat.FiresProjectile(verb) || ExtendedCombat.Ammunition(verb)==null)){
                item.Destroy();continue;
            }
            float gain=Performance(item)/baseline-1;
            if(gain<.05f || ranged && verb.verbProps.range<old.TryGetComp<CompEquippable>().PrimaryVerb.verbProps.range){
                item.Destroy();continue;
            }
            p.equipment.Remove(old);
            p.equipment.AddEquipment(item);
            old.Destroy();
            return gain;
        }
        return 0;
    }
}
