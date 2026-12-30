using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

// Match provider-owned definitions, never a pawn label or a translated name.
// No HAR assembly reference, and no changes to a provider's ThingDefs.
internal static class AlliedFolk
{
    internal sealed class Entry(string owner,string family,string id,int art){
        internal readonly string Owner=owner,Family=family,Id=id;
        internal readonly int Art=art;
    }
    static readonly Dictionary<string,Entry> races=new(StringComparer.Ordinal);
    internal static readonly Dictionary<string,Entry> Profiles=new(StringComparer.Ordinal);
    static AlliedFolk(){
        void Add(string owner,string family,string id,int art,params string[] defs){
            var entry=new Entry(owner,family,id,art);
            Profiles.Add(family,entry);
            foreach(var def in defs)races.Add(def,entry);
        }
        Add("FS.ReviaRace","Revia","bloodHunt",FeatureArt.Surge,"ReviaRaceAlien");
        Add("ASEL.MonolynRace","Monolyn","guardianLantern",FeatureArt.Boon,"MNRace");
        Add("Solaris.RatkinRaceMod","Ratkin","warrenRun",FeatureArt.Haste,"Ratkin");
        Add("Ancot.MiliraRace","Milira","dawnMantle",FeatureArt.Recovery,"Milira_Race");
        Add("MelonDove.WolfeinRace","Wolfein","packHowl",FeatureArt.Style,"Wolfein_Race");
        Add("Ancot.KiiroRace","Kiiro","kiiroFlurry",FeatureArt.Surge,"Kiiro_Race");
        Add("RunneLatki.RabbieRaceMod","Rabbie","moonVolley",FeatureArt.Ray,"Rabbie");
        Add("Seioch.Kurin.HAR","Kurin","foxFireVeil",FeatureArt.Evocation,"Kurin_Race");
        Add("HenTaiLoliTeam.Axolotl","MoeLotl","secondSpring",FeatureArt.Recovery,"Axolotl");
        Add("miho.fortifiedoutremer","Miho","spiritBalm",FeatureArt.Boon,"Alien_Miho");
        Add("SpankyH.BunRace.core","Bun","springStep",FeatureArt.Haste,"Alien_BunTribe");
        Add("BreadMo.Cinders","Cinder","polymerStride",FeatureArt.Haste,"Alien_Cinder");
    }
    internal static string Family(ThingDef race)=>race?.defName is string name && name!="Human" && races.TryGetValue(name,out var e) &&
        e.Owner.Equals(race.modContentPack?.PackageIdPlayerFacing,StringComparison.OrdinalIgnoreCase)?e.Family:null;
    // The Biotech edition reuses the Human race. Individual genes and display names
    // are deliberately insufficient to identify the full provider xenotype.
    internal static bool Revian(XenotypeDef x)=>x?.defName=="RevianXenotype" &&
        "FS.ReviaRaceBiotech".Equals(x.modContentPack?.PackageIdPlayerFacing,StringComparison.OrdinalIgnoreCase);
    static bool FromCinders(Def def)=>Profiles["Cinder"].Owner.Equals(def?.modContentPack?.PackageIdPlayerFacing,StringComparison.OrdinalIgnoreCase);
    internal static string HumanFamily(XenotypeDef x)=>Revian(x)?"Revia":
        x?.defName=="Cinder_Xenotype" && FromCinders(x)?"Cinder":null;

    // With neither HAR nor Biotech, Cinder_BasePawn is Human. Its starting
    // conditions survive recruitment even if RimWorld changes the pawn kind.
    static class CinderBody
    {
        internal static readonly bool Fallback=ModsConfig.IsActive("BreadMo.Cinders") &&
            !FromCinders(DefDatabase<ThingDef>.GetNamedSilentFail("Alien_Cinder"));
        internal static readonly HediffDef Tentacles=Marker("Cinder_UncontrollableTentacles"),Regen=Marker("Cinder_Regen");
        static HediffDef Marker(string name){
            if(!Fallback)return null;
            var def=DefDatabase<HediffDef>.GetNamedSilentFail(name);
            return FromCinders(def)?def:null;
        }
    }
    internal static HediffDef CinderOrigin(Pawn p)=>!ModsConfig.BiotechActive && p.def==ThingDefOf.Human &&
        CinderBody.Tentacles!=null && CinderBody.Regen!=null && p.health?.hediffSet is {} set &&
        set.HasHediff(CinderBody.Tentacles) && set.HasHediff(CinderBody.Regen)?CinderBody.Tentacles:null;
    internal static string ForPawn(Pawn p)=>p.def!=ThingDefOf.Human?Family(p.def):
        ModsConfig.BiotechActive?HumanFamily(p.genes?.Xenotype):CinderOrigin(p)!=null?"Cinder":null;
    internal static bool Known(string family)=>family!=null && Profiles.ContainsKey(family);
    internal static string Text(string family,string key)=>("RR_"+family+key).Translate().ToString();
}

public sealed partial class OriginComp
{
    int warrenEnd,howlEnd,folkEnd;
    string folkForm;
    bool PersonalFolk(string family)=>folkEnd>PowerTick && folkForm==family;
    void AlliedSummary(EffectLines lines){
        if(HasForm)return;
        if(folkEnd>PowerTick && VanillaLineages.For(folkForm) is {} gift && HasHeritage(folkForm))
            lines.Timed(gift.Power,folkEnd," · ");
        if(howlEnd>PowerTick)lines.Timed(AlliedFolk.Text("Wolfein","Power"),howlEnd," · ");
        if(warrenEnd>PowerTick && HasHeritage("Ratkin"))lines.Timed(AlliedFolk.Text("Ratkin","Power"),warrenEnd," · ");
        if(folkEnd>PowerTick && folkForm is not ("Miho" or "MoeLotl") && AlliedFolk.Known(folkForm) && HasHeritage(folkForm))
            lines.Timed(AlliedFolk.Text(folkForm,"Power"),folkEnd," · ");
    }
    void ExpireAllied(){
        if(Expired(ref warrenEnd) | Expired(ref howlEnd) | Expired(ref folkEnd)){
            if(folkEnd==0)folkForm=null;
            Invalidate();
        }
        bool Expired(ref int end){
            if(end==0 || end>PowerTick)return false;
            end=0;
            return true;
        }
    }
    internal double AlliedFactor(string stat){
        var family=AlliedFolk.ForPawn(Caster);
        bool howl=howlEnd!=0 && stat=="MeleeDamageFactor" && howlEnd>PowerTick;
        if(family==null && !howl || HasForm || !RimDndMod.Included(Caster))return 1;
        double factor=howl?1.35:1;
        if(family==null)return factor;
        return factor*((family,stat) switch{
            ("MoeLotl","ImmunityGainSpeed")=>1.15,
            ("Miho","MedicalTendQuality")=>1.15,
            ("Revia","HuntingStealth")=>1.2,
            ("Revia","MoveSpeed") when PersonalFolk(family)=>1.25,
            ("Revia","MeleeCooldownFactor") when PersonalFolk(family)=>.7,
            ("Monolyn","SocialImpact")=>1.2,
            ("Cinder","GeneralLaborSpeed")=>1.15,
            ("Cinder","MoveSpeed") when PersonalFolk(family)=>1.25,
            ("Cinder","StaggerDurationFactor") when PersonalFolk(family)=>.25,
            ("Kiiro","PlantWorkSpeed")=>1.2,
            ("Kiiro","MeleeCooldownFactor") when PersonalFolk(family)=>.6,
            ("Kiiro","StaggerDurationFactor") when PersonalFolk(family)=>.25,
            ("Rabbie","ConstructionSpeed")=>1.2,
            ("Rabbie","AimingDelayFactor") when PersonalFolk(family)=>.5,
            ("Rabbie","RangedCooldownFactor") when PersonalFolk(family)=>.7,
            ("Kurin","NegotiationAbility")=>1.2,
            ("Kurin","IncomingDamageFactor") when PersonalFolk(family)=>.65,
            ("Bun","ForagedNutritionPerDay")=>1.25,
            ("Bun","MoveSpeed") when PersonalFolk(family)=>2,
            ("Bun","PawnTrapSpringChance") when PersonalFolk(family)=>.1,
            ("Ratkin","MiningSpeed" or "PlantWorkSpeed")=>1.2,
            ("Ratkin","MoveSpeed") when warrenEnd>PowerTick=>1.75,
            ("Ratkin","IncomingDamageFactor") when warrenEnd>PowerTick=>.65,
            ("Milira","ResearchSpeed")=>1.2,
            ("Wolfein","MoveSpeed")=>1.08,
            _=>1
        });
    }
    bool FolkBusy(string family)=>family switch{
        "Ratkin"=>warrenEnd>PowerTick,"Milira"=>TempHP>=8*FolkUses,"Wolfein"=>howlEnd>PowerTick,_=>PersonalFolk(family)
    };
    // Use the same injury, hardware and healing gates as cleric spells.
    // The strongest single eligible wound determines priority, including downed allies.
    Pawn BalmTarget(string family,int minimum){
        if(!Caster.Spawned || Caster.Faction==null)return null;
        if(family=="MoeLotl")return WorstWound(Caster)?.Severity>=minimum?Caster:null;
        Pawn target=null;
        float worst=0;
        foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned){
            if(p.Faction!=Caster.Faction || p.Dead || p.InMentalState ||
                !p.Position.InHorDistOf(Caster.Position,6) || p.Position.Fogged(Caster.Map) ||
                WorstWound(p) is not {} wound || wound.Severity<minimum || wound.Severity<=worst ||
                p!=Caster && !GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map))continue;
            worst=wound.Severity;
            target=p;
        }
        return target;
    }
    void ApplyBalm(string family,int minimum){
        string id=AlliedFolk.Profiles[family].Id;
        if(Charges(id,FolkUses)==0 || BalmTarget(family,minimum) is not Pawn target ||
            !HealWounds(target,(family=="MoeLotl"?6:4)*FolkUses))return;
        SpendCharge(id,FolkUses);
        folkForm=family;
        folkEnd=PowerTick+360;
        Invalidate();
        SpellBursts.RestoreAt(target,id,Caster);
    }
    CombatAction AlliedAction(string family){
        string id=AlliedFolk.Profiles[family].Id;
        int n=Charges(id,FolkUses);
        return new CombatAction{
            Id=id,Name=AlliedFolk.Text(family,"Power"),Kind=TrayKind.Martial,
            Icon=AlliedFolk.Profiles[family].Art,
            Description=AlliedFolk.Text(family,"Effect")+"\n"+ChargeForecast(id),
            Count=PersonalFolk(family)?Remaining(folkEnd):$"{n}/{FolkUses}",CanReserve=true,Policy=AlliedFolk.Text(family,"Auto"),
            Disabled=!HeritageReady?"Unavailable.":FolkBusy(family)?
                (family is "MoeLotl" or "Miho"?"RR_BalmCooldown".Translate(Remaining(folkEnd)).ToString():"Already active."):
                n==0?"No uses left.":null,
            Use=()=>UseAllied(family)
        };
    }
    // Reuse the provider's combat voice, including its mute, chance and cooldown rules.
    static void WarrenCry(Pawn pawn){
        if(!ModsConfig.IsActive("coahuilite.squeakyratkin"))return;
        try{
            foreach(var comp in pawn.AllComps){
                var type=comp.GetType();
                if(type.FullName!="SqueakyRatkin.CompSqueaker")continue;
                type.GetMethod("Notify_Attack",Type.EmptyTypes)?.Invoke(comp,null);
                break;
            }
        }catch(Exception e){
            Log.WarningOnce("[RimRealms] Squeaky Ratkin voice unavailable. "+e.GetBaseException().Message,81733212);
        }
    }
    void UseAllied(string family,int minimum=0){
        if(!HeritageReady || AlliedFolk.ForPawn(Caster)!=family || FolkBusy(family))return;
        if(family is "Miho" or "MoeLotl"){ApplyBalm(family,minimum);return;}
        if(!SpendCharge(AlliedFolk.Profiles[family].Id,FolkUses))return;
        if(family=="Ratkin"){
            warrenEnd=PowerTick+360;
            SpellBursts.AccentAt(Signature.Escape,Caster);
            WarrenCry(Caster);
        }else if(family=="Milira"){
            GrantTemp(8*FolkUses,AlliedFolk.Text(family,"Power"),PowerTick+1800);
            SpellBursts.AncestryAt(Caster,family);
        }else if(family=="Monolyn"){
            folkForm=family;
            folkEnd=PowerTick+720;
            string name=AlliedFolk.Text(family,"Power");
            foreach(var ally in Caster.Map.mapPawns.AllPawnsSpawned){
                if(ally.Faction!=Caster.Faction || ally.InMentalState || ally.Dead ||
                    !ally.Position.InHorDistOf(Caster.Position,6) ||
                    ally!=Caster && !GenSight.LineOfSight(Caster.Position,ally.Position,Caster.Map))continue;
                ally.GetComp<OriginComp>()?.GrantTemp(5*FolkUses,name,folkEnd);
            }
            UpdateHalo();
            SpellBursts.AncestryAt(Caster,family);
        }else if(family=="Wolfein"){
            foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned){
                if(p.Faction!=Caster.Faction || p.Downed || p.InMentalState || !p.Position.InHorDistOf(Caster.Position,8) ||
                    !GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map) || p.GetComp<OriginComp>() is not {} c)continue;
                c.howlEnd=PowerTick+720;
                c.Invalidate();
            }
            howlEnd=PowerTick+720;
            SpellBursts.AncestryAt(Caster,family);
        }else{
            folkForm=family;
            folkEnd=PowerTick+(family switch{"Revia"=>720,"Rabbie"=>600,"Bun"=>360,_=>480});
            if(family=="Kurin"){
                SpellBursts.FolkSense(Caster,AlliedFolk.Profiles[family].Id,9);
                SenseFoes(9,true,true);
            }else if(family=="Bun")SpellBursts.AccentAt(Signature.Step,Caster);
            else if(family=="Cinder")SpellBursts.AccentAt(Signature.Surge,Caster);
            else SpellBursts.AncestryAt(Caster,family);
        }
        Invalidate();
    }
    void AutoAllied(string family){
        string id=AlliedFolk.Profiles[family].Id;
        int mode=(int)Mode(id);
        if(mode==0 || FolkBusy(family) || (family is "Ratkin" or "Bun") && !Caster.pather.Moving ||
            family=="Milira" && TempHP>0)return;
        int n=Charges(id,FolkUses);
        if(n<=0 || !Auto(id,last:n==1))return;
        if(family is "Miho" or "MoeLotl"){
            UseAllied(family,mode==1?16:mode==2?10:5);
            return;
        }
        bool trigger=family switch{
            "Kiiro"=>SenseFoes(mode+1,false),
            "Kurin"=>SenseFoes(mode==1?4:mode==2?6:9,true),
            "Rabbie"=>Caster.equipment?.Primary?.def.IsRangedWeapon==true && VisibleFoe(mode==1?12:mode==2?20:30),
            "Revia"=>VisibleFoe(3+3*mode,true),
            "Cinder"=>VisibleFoe(3+3*mode),
            "Monolyn"=>TempHP==0 && VisibleFoe(3+3*mode),
            _=>SenseFoes(3+3*mode,false)
        };
        if(trigger)UseAllied(family);
    }
    bool VisibleFoe(int range,bool wounded=false){
        foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned){
            if(p.Downed || !p.Position.InHorDistOf(Caster.Position,range) || !p.HostileTo(Caster) ||
                p.Position.Fogged(Caster.Map) || p.IsPsychologicallyInvisible() ||
                p.GetComp<OriginComp>()?.Controlled(Condition.Veiled)==true)continue;
            if(wounded && !p.health.hediffSet.hediffs.Exists(h=>h is Hediff_Injury wound && SafeInjury(wound)))continue;
            if(GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map))return true;
        }
        return false;
    }
}
