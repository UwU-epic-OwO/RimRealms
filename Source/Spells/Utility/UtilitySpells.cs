using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;
namespace RimDND;

public sealed partial class OriginComp
{
    internal static string ExtraClasses(string id)=>CallSpell(id)?CallClasses(id):CraftSpell(id)?CraftClasses(id):SoulSpell(id)?SoulClasses(id):AnimalSpell(id)?AnimalClasses(id):DivinationSpell(id)?DivinationClasses(id):WaySpell(id)?WayClasses(id):StructureSpell(id)?StructureClasses(id):ZoneSpell(id)?ZoneClasses(id):StrikeSpell(id)?StrikeClasses(id):ControlSpell(id)?ControlClasses(id):
        BoonSpell(id)?BoonClasses(id):UtilitySpell(id)?UtilityData.Book[id].classes:null;
    void ChooseStrike(string id){
        var choices=new List<FloatMenuOption>();
        for(int i=Pages[DivineIndex(id)].rank;i<=9;i++){
            int rank=i;
            if(!OfferRank(id,rank))continue;
            string reason=CastProblem(id,rank);
            choices.Add(new FloatMenuOption(DisplayText.Get(RankLabel(id,rank)+"   ·   "+(reason??CastCost(id,rank))),reason==null?()=>AimPrayer(id,rank):null));
        }
        if(choices.Count>0)Find.WindowStack.Add(ChoiceMenu.Create(choices,Pages[DivineIndex(id)].name));
    }

    static class UtilityData{
        internal static readonly Dictionary<string,(string name,int rank,string school,string classes,int radius,string detail)> Book=new(){
            ["wish"]=("Wish",9,"Conjuration","Sorcerer Wizard",0,"Wish for a stack of goods, the completion of current research or up to twenty years of youth for a colonist, down to age 25. Wish for a legendary weapon and its hostile owner appears wielding it. You may instead heal fresh wounds and blood loss across the colony, grant 100 temporary HP for one day or recover your spent shared slots below rank 9. Held slots stay bound."),
            ["stopTime"]=("Time Stop",9,"Transmutation","Sorcerer Wizard",0,"For 12 seconds, time stands still for everything else on your map. You can move, attack and cast spells freely. Melee blows and instant spells take effect at once. Projectiles hang in the air until time resumes. World clocks continue."),
            ["rebuke"]=("Hellish Rebuke",1,"Evocation","Warlock",0,"Within 3 seconds of taking damage, wreathe the last attacker in flames for 62 fire damage. Pact ranks 2–5 deal 84, 106, 129 or 151 damage respectively."),
            ["reincarnate"]=("Reincarnate",5,"Necromancy","Druid",0,"Return an ally who died within ten colony days to life. Rebuild missing natural parts around existing implants. Memories and relationships remain. With Biotech and RimRealms lineages enabled, an unmodified Baseliner or native lineage may take a random new ancestry. Other bodies retain their genes."),
            ["createUndead"]=("Create Undead",6,"Necromancy","Cleric Warlock Wizard",0,"Bind a humanoid corpse to a stronger servant for three colony days. It begins with 60 temporary HP. Gentle Repose prevents the binding."),
            ["mending"]=("Mending",0,"Transmutation","Bard Cleric Druid Sorcerer Wizard",1,"Choose a damaged item or structure. You mend the most damaged object in reach of the chosen point, restoring 20 durability."),
            ["prestidigitation"]=("Prestidigitation",0,"Transmutation","Bard Sorcerer Warlock Wizard",2,"A flourish sweeps away ordinary dirt, blood and other filth. Toxic pollution is unaffected."),
            ["druidcraft"]=("Druidcraft",0,"Transmutation","Druid",1,"Encourage one healthy plant to grow by 5 percentage points. The youngest plant receives the magic."),
            ["water"]=("Create or Destroy Water",1,"Transmutation","Cleric Druid",4,"Rain drenches the area and puts out exposed fires."),
            ["goodberry"]=("Goodberry",1,"Conjuration","Druid Ranger",0,"Conjure 10 goodberries at the chosen point. Eat one raw for 0.8 nutrition and up to 1 point of healing. They spoil in a day at room temperature."),
            ["growth"]=("Plant Growth",3,"Transmutation","Bard Druid Ranger",6,"Living plants in the area advance 30 percentage points toward maturity. Blighted plants cannot benefit."),
            ["stoneShape"]=("Stone Shape",4,"Transmutation","Cleric Druid Wizard",3,"Repair up to 250 durability on nearby colony stonework, or carve an opening in a single stone wall or barren rock. Removing a roof support can cause a collapse."),
            ["knock"]=("Knock",2,"Transmutation","Bard Sorcerer Wizard",1,"Break Arcane Lock and open a nearby door, even one belonging to another faction. The door can close again normally."),
            ["findTraps"]=("Find Traps",2,"Divination","Cleric Druid Ranger",12,"Highlight every visible trap in the area for 30 seconds. You learn its location without disturbing it."),
            ["weather"]=("Control Weather",8,"Transmutation","Cleric Druid Wizard",0,"Select local weather suited to the biome and temperature, then choose open sky. Your choice prevails for eight colony hours. Dangerous weather has a separate list. Forced weather returns afterward if its source persists."),
            ["detectMagic"]=("Detect Magic",1,"Divination","Bard Cleric Druid Paladin Ranger Sorcerer Wizard",10,"Read the magical traces around creatures in sight. Reveal transformations, concentration and active enchantments."),
            ["detectPoison"]=("Detect Poison and Disease",1,"Divination","Cleric Druid Paladin Ranger",10,"Reveal nearby creatures suffering from toxic buildup, food poisoning or an immunizable illness."),
            ["detectEvil"]=("Detect Evil and Good",1,"Divination","Cleric Paladin",10,"Sense nearby summons, Aberrations, Celestials, Elementals, Fey, Fiends and Undead. The spell identifies their nature regardless of allegiance."),
            ["detectThoughts"]=("Detect Thoughts",2,"Divination","Bard Sorcerer Wizard",0,"Read a creature’s mood and strongest unwelcome memory. Probe prisoners for identity, useful skills, wounds and possible site leads. Expose any hidden metalhorror."),
            ["darkvision"]=("Darkvision",2,"Transmutation","Druid Ranger Sorcerer Wizard",0,"For 8 colony hours, darkness no longer imposes personal light penalties on the creature."),
            ["trueSeeing"]=("True Seeing",6,"Divination","Bard Cleric Sorcerer Warlock Wizard",0,"For 1 colony hour, the creature sees through disguises and scans for invisible or transformed creatures every 6 seconds."),
            ["seeInvisible"]=("See Invisibility",2,"Divination","Bard Sorcerer Wizard",0,"For 1 colony hour, you see through psychic veils and disguises when choosing a target."),
            ["animals"]=("Speak with Animals",1,"Divination","Bard Druid Ranger Warlock",0,"For 1 colony hour, your taming and training chances increase by 50%. Use Ask an animal to hear about nearby threats or food from a visible animal within 12 cells."),
            ["plants"]=("Speak with Plants",3,"Transmutation","Bard Druid Ranger",0,"For 1 colony hour, the plants guide your hands. Plant work speed doubles."),
            ["tongues"]=("Tongues",3,"Divination","Bard Cleric Sorcerer Warlock Wizard",0,"For 1 colony hour, a creature understands unfamiliar customs and speech. Negotiation and social impact improve by 40%."),
            ["languages"]=("Comprehend Languages",1,"Divination","Bard Sorcerer Warlock Wizard",0,"For 1 colony hour, you read twice as fast and research 30% faster."),
            ["calm"]=("Calm Emotions",2,"Enchantment","Bard Cleric",6,"End magical fear and charm on nearby allies. For 30 seconds, their mental break thresholds fall by 30%."),
            ["curseRemoval"]=("Remove Curse",3,"Abjuration","Cleric Paladin Warlock Wizard",0,"Lift Geas, Hex, Bane and Bestow Curse. Break hostile control spells maintained on the chosen creature and end magical fear or charm."),
            ["dispel"]=("Dispel Magic",3,"Abjuration","Bard Cleric Druid Paladin Ranger Sorcerer Warlock Wizard",0,"Lift Geas, Hex, Bane and Bestow Curse. Break the target’s concentration and end control spells currently maintained on it. This does not remove implants or ordinary illnesses."),
            ["magicalSilence"]=("Counterspell",3,"Abjuration","Sorcerer Warlock Wizard",0,"Interrupt a visible caster as a reaction. A Constitution save lets the spell continue. An interrupted spell keeps its slot. Enemies and delegated casters can counter during their own cast with a spare use.")
        };
    }
    static (string id,string name,int rank,int icon,string school,string detail)[] UtilityPages=>UtilityData.Book.Select((e,i)=>
        (e.Key,e.Value.name,e.Value.rank,i<5?660+i:515+i,e.Value.school,e.Value.detail)).ToArray();
    static bool UtilitySpell(string id)=>id!=null && UtilityData.Book.ContainsKey(id);
    static bool UtilityGround(string id)=>id is "mending" or "prestidigitation" or "druidcraft" or "water" or "goodberry" or "growth" or "stoneShape" or "knock" or "findTraps" or "weather";
    static bool UtilitySelf(string id)=>id is "wish" or "stopTime" or "animals" or "plants" or "languages" or "detectMagic" or "detectPoison" or "detectEvil" or "seeInvisible";
    static int UtilityRange(string id)=>ReturnSpell(id)?1:UtilitySelf(id)?0:id=="darkvision" || id=="trueSeeing" || id=="tongues"?2:18;
    static bool UtilityRitual(string id)=>id is "animals" or "languages" or "detectMagic" or "detectEvil" or "detectPoison";
    static int UtilityTime(string id)=>id switch{
        "animals" or "plants" or "tongues" or "languages" or "trueSeeing" or "seeInvisible"=>2500,
        "darkvision"=>20000,"calm"=>1800,_=>0
    };
    Dictionary<string,int> utilityEffects;
    int sightPulse;
    bool UtilityActive(string id)=>utilityEffects!=null && utilityEffects.TryGetValue(id,out int end) && end>PowerTick;
    void UtilityBuff(string id){
        (utilityEffects??=new())[id]=PowerTick+UtilityTime(id);
        Invalidate();
    }
    void TickUtility(){
        if(utilityEffects==null)return;
        if(UtilityActive("trueSeeing") && Caster.Spawned && PowerTick>=sightPulse){
            sightPulse=PowerTick+360;
            RevealHidden(false);
        }
        if(utilityEffects.Values.Any(t=>t<=PowerTick)){
            foreach(string id in utilityEffects.Keys.Where(k=>!UtilityActive(k)).ToArray())utilityEffects.Remove(id);
            if(utilityEffects.Count==0)utilityEffects=null;
            Invalidate();
        }
    }
    internal double UtilityFactor(string stat)=>utilityEffects==null?1:stat switch{
        "TrainAnimalChance" or "TameAnimalChance" when UtilityActive("animals")=>1.5,
        "PlantWorkSpeed" when UtilityActive("plants")=>2,

        "NegotiationAbility" or "SocialImpact" when UtilityActive("tongues")=>1.4,
        "ReadingSpeed" when UtilityActive("languages")=>2,
        "ResearchSpeed" when UtilityActive("languages")=>1.3,
        "MentalBreakThreshold" when UtilityActive("calm")=>.7,_=>1
    };
    bool UtilityTarget(string id,Pawn p){
        if(p==null)return false;
        if(id=="rebuke")return p==rebukeTarget && RebukeReady;
        if(UtilitySelf(id))return p==Caster;
        var c=p.GetComp<OriginComp>();
        if(c==null)return false;
        if(id=="magicalSilence")return OffensiveCandidate(p) && c.CastingSpell;
        if(id=="detectThoughts")return !OracleBlocked(p) && (p.needs?.mood!=null || p.IsPrisoner);
        if(id is "dispel" or "curseRemoval")return c.Cursable || (id=="dispel" && !c.FocusFree) || p.MentalState is CombatMind ||
            Caster.Map.mapPawns.AllPawnsSpawned.Any(q=>q.GetComp<OriginComp>()?.IsControlling(p)==true);
        return Friendly(p) && !c.UtilityActive(id);
    }
    void CastUtility(string id,Pawn p,int rank){
        if(id is "wish" or "stopTime" or "rebuke"){HighMagic(id,p,rank);return;}
        var c=p.GetComp<OriginComp>();
        var signs=Caster.Map.GetComponent<SpellBursts>();
        if(id=="magicalSilence"){
            bool saved=SpellSaved(id,p);
            if(!saved)c.CancelCast();
            if(c.ShowMotion)signs.Reveal(saved?"resistVision":id,p.DrawPos);
            return;
        }
        if(id is "dispel" or "curseRemoval"){
            c.BreakCurses();
            if(id=="dispel")c.EndConcentration();
            foreach(var q in Caster.Map.mapPawns.AllPawnsSpawned.ToArray()){
                var origin=q.GetComp<OriginComp>();
                if(origin?.IsControlling(p)==true)origin.DispelControlled(p);
            }
            if(p.MentalState is CombatMind m)m.RecoverFromState();
            if(c.ShowMotion)signs.Reveal(id,p.DrawPos);
            return;
        }
        if(id=="detectThoughts"){
            if(c.ShowMotion)signs.Reveal(id,p.DrawPos);
            ReadThoughts(p);
            return;
        }
        int radius=UtilityData.Book[id].radius;
        if(c.ShowMotion)signs.Reveal(id,p.DrawPos,radius);
        if(radius==0){c.UtilityBuff(id);return;}
        int found=0;
        foreach(var q in Caster.Map.mapPawns.AllPawnsSpawned.ToArray()){
            if(!VisiblePawn(q) || !InSight(p,q,radius))continue;
            var other=q.GetComp<OriginComp>();
            if(other==null || id.StartsWith("detect") && OracleBlocked(q))continue;
            string label=null;
            if(id=="calm" && Friendly(q)){
                if(q.MentalState is CombatMind mind)mind.RecoverFromState();
                other.UtilityBuff(id);
                label="Calmed";
            }
            if(id=="detectEvil")label=DetectNature(q);
            if(id=="detectMagic")label=other.HasForm?"Transformed":!other.FocusFree?"Concentrating":
                other.BoonSummary().Any() || other.utilityEffects?.Count>0?"Enchanted":null;
            if(id=="detectPoison")label=q.health.hediffSet.hediffs.FirstOrDefault(h=>
                h.def.defName is "ToxicBuildup" or "FoodPoisoning" || h.TryGetComp<HediffComp_Immunizable>()!=null)?.LabelCap;
            if(!string.IsNullOrEmpty(label)){
                if(other.ShowMotion)signs.Reveal(id,q.DrawPos,found:true);
                MoteMaker.ThrowText(q.DrawPos,q.Map,DisplayText.Get(label));
                found++;
            }
        }
        if(found==0)MoteMaker.ThrowText(Caster.DrawPos,Caster.Map,DisplayText.Get("Nothing detected"));
    }
}
