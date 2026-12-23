using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimDND;

// Match the provider and its actual race, never a pawn label or a xenotype name.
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
        Add("Solaris.RatkinRaceMod","Ratkin","warrenRun",FeatureArt.Haste,"Ratkin");
        Add("Ancot.MiliraRace","Milira","dawnMantle",FeatureArt.Recovery,"Milira_Race");
        Add("MelonDove.WolfeinRace","Wolfein","packHowl",FeatureArt.Style,"Wolfein_Race");
        Add("Ancot.KiiroRace","Kiiro","kiiroFlurry",FeatureArt.Surge,"Kiiro_Race");
        Add("RunneLatki.RabbieRaceMod","Rabbie","moonVolley",FeatureArt.Ray,"Rabbie");
        Add("Seioch.Kurin.HAR","Kurin","foxFireVeil",FeatureArt.Evocation,"Kurin_Race");
        Add("HenTaiLoliTeam.Axolotl","MoeLotl","secondSpring",FeatureArt.Recovery,"Axolotl");
        Add("miho.fortifiedoutremer","Miho","spiritBalm",FeatureArt.Boon,"Alien_Miho");
        Add("SpankyH.BunRace.core","Bun","springStep",FeatureArt.Haste,"Alien_BunTribe");
    }
    internal static string Family(ThingDef race)=>race?.defName is string name && name!="Human" && races.TryGetValue(name,out var e) &&
        e.Owner.Equals(race.modContentPack?.PackageIdPlayerFacing,StringComparison.OrdinalIgnoreCase)?e.Family:null;
    internal static bool Known(string family)=>family!=null && Profiles.ContainsKey(family);
    internal static string Text(string family,string key)=>("RR_"+family+key).Translate().ToString();
}

public sealed partial class OriginComp
{
    int warrenEnd,howlEnd,folkEnd;
    string folkForm;
    bool PersonalFolk(string family)=>folkEnd>PowerTick && folkForm==family;
    void AlliedSummary(List<string> lines){
        if(HasForm)return;
        if(howlEnd>PowerTick)lines.Add(AlliedFolk.Text("Wolfein","Power")+" · "+Remaining(howlEnd));
        if(warrenEnd>PowerTick && HasHeritage("Ratkin"))lines.Add(AlliedFolk.Text("Ratkin","Power")+" · "+Remaining(warrenEnd));
        if(folkEnd>PowerTick && folkForm is not ("Miho" or "MoeLotl") && AlliedFolk.Known(folkForm) && HasHeritage(folkForm))
            lines.Add(AlliedFolk.Text(folkForm,"Power")+" · "+Remaining(folkEnd));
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
    internal bool HasAlliedEffects=>howlEnd>PowerTick || AlliedFolk.Family(Caster.def)!=null;
    internal double AlliedFactor(string stat){
        if(HasForm || !RimDndMod.Included(Caster))return 1;
        double factor=stat=="MeleeDamageFactor" && howlEnd>PowerTick?1.35:1;
        if(AlliedFolk.Family(Caster.def) is not string family)return factor;
        return factor*((family,stat) switch{
            ("MoeLotl","ImmunityGainSpeed")=>1.15,
            ("Miho","MedicalTendQuality")=>1.15,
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
        Cue(BattleCue.Heal);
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
    void UseAllied(string family,int minimum=0){
        if(!HeritageReady || AlliedFolk.Family(Caster.def)!=family || FolkBusy(family))return;
        if(family is "Miho" or "MoeLotl"){ApplyBalm(family,minimum);return;}
        if(!SpendCharge(AlliedFolk.Profiles[family].Id,FolkUses))return;
        if(family=="Ratkin"){
            warrenEnd=PowerTick+360;
            Cue(BattleCue.Dash);
        }else if(family=="Milira"){
            GrantTemp(8*FolkUses,AlliedFolk.Text(family,"Power"),PowerTick+1800);
            Cue(BattleCue.Focus);
        }else if(family=="Wolfein"){
            foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned){
                if(p.Faction!=Caster.Faction || p.Downed || p.InMentalState || !p.Position.InHorDistOf(Caster.Position,8) ||
                    !GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map) || p.GetComp<OriginComp>() is not {} c)continue;
                c.howlEnd=PowerTick+720;
                c.Invalidate();
            }
            howlEnd=PowerTick+720;
            Cue(BattleCue.Fury);
        }else{
            folkForm=family;
            folkEnd=PowerTick+(family switch{"Rabbie"=>600,"Bun"=>360,_=>480});
            if(family=="Kurin")SenseFoes(9,true,true);
            Cue(family switch{"Kiiro"=>BattleCue.Strike,"Kurin"=>BattleCue.Vision,
                "Rabbie"=>BattleCue.Focus,_=>BattleCue.Dash});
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
            "Rabbie"=>VolleyTarget(mode==1?12:mode==2?20:30),
            _=>SenseFoes(3+3*mode,false)
        };
        if(trigger)UseAllied(family);
    }
    bool VolleyTarget(int range){
        if(Caster.equipment?.Primary?.def.IsRangedWeapon!=true)return false;
        foreach(var p in Caster.Map.mapPawns.AllPawnsSpawned){
            if(p.Downed || !p.Position.InHorDistOf(Caster.Position,range) || !p.HostileTo(Caster) ||
                p.Position.Fogged(Caster.Map) || p.IsPsychologicallyInvisible() ||
                p.GetComp<OriginComp>()?.Controlled(Condition.Veiled)==true)continue;
            if(GenSight.LineOfSight(Caster.Position,p.Position,Caster.Map))return true;
        }
        return false;
    }
}
