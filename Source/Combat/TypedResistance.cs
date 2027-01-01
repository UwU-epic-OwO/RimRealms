using System;
using System.Collections.Generic;
using Verse;
using RimWorld;
using C = RimDND.PathClass;
using D = RimDND.DamageFamily;

namespace RimDND;

[Flags]
public enum DamageFamily
{
    Unknown=0, Bludgeoning=1, Piercing=2, Slashing=4, Acid=8, Cold=16, Fire=32,
    Force=64, Lightning=128, Necrotic=256, Poison=512, Psychic=1024, Radiant=2048, Thunder=4096,
    Spell=8192
}

// GeneDefs can supply more than one family. Keep these in the same union
// as class and spell defenses so duplicate sources never quarter a hit.
public sealed class AncestryResistance : DefModExtension
{
    public DamageFamily types;
}

// Optional modExtensions entry on a DamageDef. Each individual hit has one family.
public sealed class DamageFamilyExtension : DefModExtension
{
    public DamageFamily family;
}

// DamageInfo has no spell field. Scope the tag to one synchronous impact, matching
// source, victim and wound type so triggered hits don't inherit it.
internal sealed class TypedResistance : IDisposable
{
    [ThreadStatic] static TypedResistance current;
    readonly TypedResistance previous;
    readonly Thing victim, source;
    DamageDef wound;
    readonly string spell;
    bool consumed;

    TypedResistance(Thing victim,Thing source,DamageDef wound,string spell)
    {
        previous=current;
        this.victim=victim;
        this.source=source;
        this.wound=wound;
        this.spell=spell;
        current=this;
    }
    internal static TypedResistance Spell(Thing victim,Thing source,DamageDef wound,string id)
        =>new(victim,source,wound,id);
    public void Dispose()=>current=previous;

    internal static bool TaggedImpact(Thing target,DamageInfo hit)=>IsSpellImpact(target,hit) && !current.consumed;
    internal static bool IsSpellImpact(Thing target,DamageInfo hit)=>current!=null &&
        current.victim==target && current.source==hit.Instigator && current.wound==hit.Def;

    internal static bool SpellDeflection(DamageInfo hit)=>current!=null &&
        current.source==hit.Instigator && current.wound==hit.Def && current.victim is Pawn p &&
        (hit.HitPart==null || p.RaceProps.body.AllParts.Contains(hit.HitPart));

    // Both practice and live impacts arrive here after their own defenses.
    // Retain provenance for post-hit callbacks, without re-arming the tag.
    internal static void RouteImpact(Thing victim,D family,ref DamageInfo hit){
        if((family&D.Psychic)==0)return;
        bool scoped=IsSpellImpact(victim,hit);
        PsychicTrauma.Route(ref hit);
        if(scoped)current.wound=hit.Def;
    }

    internal static D Classify(Thing target,DamageInfo hit,bool consume=true)
    {
        var tag=current;
        if(TaggedImpact(target,hit)){
            if(consume)tag.consumed=true;
            if(tag.spell=="mercyHarm")return D.Necrotic;
            if(OriginComp.ZoneSpell(tag.spell))return D.Spell|OriginComp.ZoneFamily(tag.spell);
            if(OriginComp.StrikeSpell(tag.spell))return D.Spell|OriginComp.StrikeFamily(tag.spell);
            if(tag.spell=="magicJar" || OriginComp.ControlSpell(tag.spell))return D.Spell|D.Psychic;
            if(tag.spell=="psiStrike")return D.Force;
            if(tag.spell is "psychicBlade" or "hurlHell" or "awakenMind" or "mindLash")return D.Psychic;
            if(tag.spell is "divineSpark" or "turnDead" or "dawnBurst" or "starsArcher" or "blessedStrike" or "pledgedStrike" or "xdAvenger" or "xdArcana")return D.Radiant;
            if(tag.spell=="elementalFury")return D.Fire;
            if(tag.spell=="furyStorm")return D.Lightning;
            if(tag.spell is "seaWrath" or "furyCold")return D.Cold;
            return D.Spell | (tag.spell switch {
                "pactPsychic"=>D.Psychic,
                "steel" or "weapon"=>D.Force,
                "rebuke" or "bolt" or "ray" or "fireball"=>D.Fire,
                "lightningBolt"=>D.Lightning,
                "shatter" or "thunderwave"=>D.Thunder,
                "iceStorm"=>D.Cold,
                "sacred" or "spirits" or "sun" or "guiding" or "smite" or "radiantStrike" or "flare"=>D.Radiant,
                "strike"=>D.Fire|D.Radiant,
                _=>Family(hit.Def)
            });
        }
        return Family(hit.Def);
    }

    internal static D Family(DamageDef def)=>def?.GetModExtension<DamageFamilyExtension>()?.family ??
        (def?.defName switch {
            "Blunt" or "Crush"=>D.Bludgeoning,
            "Bullet" or "Stab" or "Bite" or "Arrow" or "RangedStab" or "ArrowHighVelocity" or "Poke" or "ToxicBite"=>D.Piercing,
            "Cut" or "Scratch" or "ScratchToxic"=>D.Slashing,
            "Flame" or "Burn"=>D.Fire,
            "Frostbite"=>D.Cold,
            "AcidBurn"=>D.Acid,
            "TornadoScratch"=>D.Slashing,
            "RimRealms_Necrotic"=>D.Necrotic,
            "RimRealms_Psychic"=>D.Psychic,
            _=>D.Unknown
        });
}

public sealed partial class OriginComp
{
    DamageWorker.DamageResult SpellHit(Pawn target,string id,DamageInfo hit,string sourcePage=null)
    {
        sourcePage??=id;
        return ApplySpellDamage(Caster,target,SpellDamageTag(id),hit,sourcePage);
    }

    string SpellDamageTag(string id)=>Patron("Great Old One") && id is "chill" or "drain" or "blight"?"pactPsychic":id;

    static partial void ObserveSpellImpact(Pawn target,string effect,float amount);
    static DamageWorker.DamageResult ApplySpellDamage(Pawn source,Pawn target,string id,DamageInfo hit,string sourcePage){
        // Damage type aliases (e.g. Meteor's physical half) do not set spell rank.
        string effect=sourcePage??id;
        int page=SpellLists.Index(effect);
        if(page>=0 && hit.Amount>0)hit.SetAmount(SpellBalance.Convert(Pages[page].rank,hit.Amount));
        DamageWorker.DamageResult result;
        ObserveSpellImpact(target,effect,hit.Amount);
        using(TypedResistance.Spell(target,hit.Instigator,hit.Def,id))
            result=target.TakeDamage(hit);
        bool ignites=effect switch{
            "stormVengeance"=>id=="shockGrasp",
            "dragonBreath"=>id is "produceFlame" or "shockGrasp",
            _=>SpellBalance.Ignites(effect)
        };
        if(target.Spawned && ignites && !target.Dead && !target.Downed &&
            FireUtility.CanEverAttachFire(target))
            FireUtility.TryAttachFire(target,.35f,source);
        return result;
    }

    struct Protections
    {
        internal D half,immune;
        internal List<string> lines;
        internal void Grant(D types,string name,bool immunity=false,string duration="Permanent")
        {
            if(immunity)immune|=types;
            else half|=types;
            if(lines!=null){
                string label=types==(D.Bludgeoning|D.Piercing|D.Slashing)?"Physical":types.ToString();
                lines.Add($"{name} ({duration}) · {label} {(immunity?"immune":"½ damage")}");
            }
        }
        internal void Nonmagical(Def def,ThingDef material){
            if(def?.GetModExtension<NonmagicalProtection>() is not {} rule)return;
            if(material!=null && rule.bypassMaterials?.Contains(material)==true)return;
            D resist=rule.resistance&MagicalDamage.Physical,block=rule.immunity&MagicalDamage.Physical;
            half|=resist;
            immune|=block;
            if(lines==null)return;
            if(resist!=0)lines.Add(Describe(rule,resist,false));
            if(block!=0)lines.Add(Describe(rule,block,true));
        }
        static string Describe(NonmagicalProtection rule,D types,bool immunity){
            var names=new List<string>();
            foreach(var family in new[]{D.Bludgeoning,D.Piercing,D.Slashing})
                if((family&types)!=0)names.Add(DisplayText.Get(family.ToString()));
            string line=(immunity?"RR_NonmagicImmune":"RR_NonmagicResist").Translate(string.Join(", ",names));
            if(rule.bypassMaterials is {Count:>0} materials)
                line+=" "+"RR_MaterialException".Translate(string.Join(", ",materials.ConvertAll(d=>d.LabelCap.ToString())));
            return line;
        }
        internal float Factor(D type)
        {
            // Flame Strike is one wound with two equal components. Reactions fire once.
            if(type==(D.Spell|D.Fire|D.Radiant))
                return .5f*(Factor(D.Spell|D.Fire)+Factor(D.Spell|D.Radiant));
            return (immune&type)!=0?0f:(half&type)!=0?.5f:1f;
        }
    }

    Protections Protection(List<string> lines=null,bool nonmagical=false,ThingDef material=null)
    {
        var result=new Protections{lines=lines};
        if(Caster is not SummonedPawn && !RimDndMod.Included(Caster))return result;
        GuildArmorProtection(ref result);
        var creature=Creature;
        if(nonmagical || lines!=null){
            result.Nonmagical(creature.body,material);
            result.Nonmagical(creature.profile,material);
            if(!creature.transformed){
                result.Nonmagical(Caster.kindDef,material);
                result.Nonmagical(creature.ancestry,material);
            }
        }
        void Apply(CreatureProfileDef profile,ref Protections effects){
            if(profile==null)return;
            if(profile.resistance!=0)effects.Grant(profile.resistance,profile.concept,
                profile==creature.profile && !creature.transformed && DragonScales.Adult(Caster) &&
                profile.resistance==SkywyrmComp.ElementOf(Caster.def.defName));
            if(profile.immunity!=0)effects.Grant(profile.immunity,profile.concept,true);
        }
        Apply(creature.profile,ref result);
        if(!creature.transformed)Apply(creature.ancestry,ref result);
        if(creature.Temporary)return result;
        if(ModsConfig.BiotechActive && Caster.genes!=null && !LostTraining){
            foreach(var gene in Caster.genes.GenesListForReading)
                if(gene.def.GetModExtension<AncestryResistance>() is { } resistance && gene.Active)
                {
                    var types=resistance.types;
                    // Ember scales are one defense, even in a mixed family.
                    if(gene.def.defName=="RR_EmberScales"){
                        if(HasHeritage("Tiefling"))types=Lineage("Tiefling") switch{
                            "Abyssal"=>D.Poison,"Chthonic"=>D.Necrotic,_=>D.Fire};
                        else if(HasHeritage("Dragonborn") && GiantResistance!=D.Unknown)types=GiantResistance;
                    }
                    result.Grant(types,gene.def.label);
                }
        }
        int shelter=SanctuaryUntil();
        int quiet=FieldSilenceEnd;
        if(quiet>PowerTick)result.Grant(D.Thunder,"Silence",true,lines==null?null:Remaining(quiet));
        if(shelter>PowerTick)result.Grant(D.Piercing|BiomeWard(),"Nature's Sanctuary",false,lines==null?null:Remaining(shelter));
        if(AncientsWard)result.Grant(D.Necrotic|D.Psychic|D.Radiant,"Aura of Warding");
        if(HasAura(7,GenieOath))result.Grant(D.Lightning|D.Thunder,"Aura of the Djinni");
        if(PoisonWard)result.Grant(D.Poison,"Protection from Poison",false,lines==null?null:Remaining(poisonWardEnd));
        if(IsMist)result.Grant(D.Bludgeoning|D.Piercing|D.Slashing,"Gaseous Form",false,Remaining(form.until));
        BoonResists(ref result);
        if(LostTraining || build==null || build.Level==0)return result;
        bool Has(C c,int rank,string sub)=>build.Rank(c)>=rank && build.Subclass(c)==sub;
        if(Has(C.Monk,17,"Warrior of the Elements") && attunedHits)
            result.Grant(TypedResistance.Family(ElementWound),"Elemental Epitome");
        if(SuperiorDefense)result.Grant(MonkResists,"Superior Defense",false,lines==null?null:Remaining(defenseReady-180));
        if(Has(C.Wizard,3,"Necromancer"))result.Grant(D.Necrotic,"Necromantic Tether");
        if(Has(C.Wizard,3,"Transmuter") && stone!=D.Unknown)result.Grant(stone,"Transmuter’s Stone");
        if(Has(C.Ranger,7,"Winter Walker"))result.Grant(D.Cold,"Winter Mantle");
        if(Has(C.Ranger,7,"Hollow Warden"))result.Grant(D.Necrotic,"Deathless Bark");
        const D physical=D.Bludgeoning|D.Piercing|D.Slashing;
        if(build.HasFeat("Boon of Energy Resistance"))result.Grant(FeatElement(Progression.EnergyA)|FeatElement(Progression.EnergyB),"Boon of Energy Resistance");
        if(build.HasFeat("Heavy Armor Master") && HeavyFeatArmor)result.Grant(physical,"Heavy Armor Master");
        if(Running(C.Barbarian)){
            string duration=lines==null?null:Remaining(heroUntil[C.Barbarian]);
            result.Grant(physical,"Rage",false,duration);
            if(WildAspect(3)=="Bear")
                result.Grant(D.Acid|D.Cold|D.Fire|D.Lightning|D.Poison|D.Thunder,"Bear",false,duration);
        }
        if(PsiWarrior && Fighter>=10)result.Grant(D.Psychic,"Guarded Mind");
        if(Has(C.Cleric,17,"War"))result.Grant(physical,"Avatar of Battle");
        if(Has(C.Wizard,14,"Abjuration"))result.Grant(D.Spell,"Spell Resistance");
        if(Has(C.Sorcerer,6,"Draconic"))result.Grant(AffinityElement,"Elemental Affinity");
        if(Has(C.Sorcerer,6,"Aberrant"))result.Grant(D.Psychic,"Psychic Defenses");
        if(Has(C.Warlock,10,"Great Old One"))result.Grant(D.Psychic,"Thought Shield");
        if(Has(C.Warlock,6,"Celestial"))result.Grant(D.Radiant,"Radiant Soul");
        if(Has(C.Warlock,10,"Fiend"))result.Grant(D.Piercing,"Fiendish Resilience");
        if(Has(C.Druid,10,"Sea") && constellation=="seaWrath" && circleEnd>PowerTick)
            result.Grant(D.Cold|D.Lightning|D.Thunder,"Stormborn",false,lines==null?null:Remaining(circleEnd));
        if(Has(C.Druid,10,"Land")){
            result.Grant(D.Poison,"Nature's Ward",true);
            if(Caster.Spawned){
                result.Grant(BiomeWard(),"Nature's Ward · "+Caster.Map.Biome.label);
            }
        }
        return result;
    }

    // ToxicResistance already includes Protection from Poison.
    internal float VenomFactor{
        get{
            if(!Creature.LivingBody)return 0f;
            float factor=Protection().Factor(D.Poison);
            return PoisonWard && factor>0 ? 1f : factor;
        }
    }
    internal float CloudkillFactor
    {
        get{
            if(!Creature.LivingBody)return 0f;
            float factor=Protection().Factor(D.Spell|D.Poison);
            return PoisonWard && factor>0 ? 1f : factor;
        }
    }

    internal string ResistanceSummary
    {
        get{
            var lines=new List<string>();
            Protection(lines);
            if(lines.Count>1)lines.Add("Immunity takes priority. Matching resistances halve damage once.");
            return string.Join("\n",lines);
        }
    }

    D AffinityElement=>build.Selected("Cold ancestry")?D.Cold:
        build.Selected("Lightning ancestry")?D.Lightning:build.Selected("Acid ancestry")?D.Acid:
        build.Selected("Poison ancestry")?D.Poison:D.Fire;

    int AffinityDamage(D type){
        if((type&D.Spell)==0 || !Active || LostTraining)return 0;
        int count=PathIs(C.Sorcerer,6,"Draconic") && (type&AffinityElement)!=0?1:0;
        if(PathIs(C.Warlock,6,"Celestial") && (type&(D.Fire|D.Radiant))!=0)count++;
        return count==0?0:count*Math.Max(0,SaveMod(Ability.CHA));
    }

    const D MonkEnergy=D.Acid|D.Cold|D.Fire|D.Lightning|D.Necrotic|D.Poison|D.Psychic|D.Radiant|D.Thunder;
    const D MonkResists=MonkEnergy|D.Bludgeoning|D.Piercing|D.Slashing;
    bool SuperiorDefense=>defenseReady>PowerTick+180 && build?.Rank(C.Monk)>=18 && !LostTraining;

    D TypedDamage(ref DamageInfo hit,ref bool absorbed,bool forceHit=false)
    {
        var type=TypedResistance.Classify(Caster,hit);
        if(type==D.Unknown || hit.Amount<=0)return type;
        if((type & (D.Bludgeoning|D.Piercing|D.Slashing))!=0 && (type & D.Spell)==0)
            PackImpact(ref hit);
        if(forceHit)type=D.Force;
        bool ordinary=MagicalDamage.Nonmagical(Caster,hit,type,out var material);
        float factor=Protection(nonmagical:ordinary,material:material).Factor(type);
        if(factor>0 && hit.Instigator is Pawn attacker && attacker.GetComp<OriginComp>() is OriginComp source)
            source.FeatTyped(ref hit,type,ref factor);
        if(factor<1f)hit.SetAmount(hit.Amount*factor);
        if(factor==0f)absorbed=true;
        return type;
    }
}
