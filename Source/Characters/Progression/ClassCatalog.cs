using System;
using System.Collections.Generic;
using System.Linq;
using static RimDND.PathClass;

namespace RimDND;

public static partial class ClassCatalog
{
    public sealed class Feature
    {
        public int Rank;
        public string Name, Description, Subclass;
        public bool Reserved;
        internal int MeleeFlat;
        internal void SetChanges(object[] changes){
            for(int i=0;i<changes.Length;i+=2){
                string key=(string)changes[i];
                int value=(int)changes[i+1];
                if(key=="MeleeFlat")MeleeFlat=value;
                else Changes.Add(key,value);
            }
        }
        public readonly Dictionary<string,int> Changes=new();
    }
    static readonly Dictionary<PathClass,string[]> options=new();
    static readonly Dictionary<PathClass,List<Feature>> features=new();
    static ClassCatalog()
    {
        Martial(); MagicClasses(); ExpansionWizard(); ExpansionDivine(); ExpansionMartial(); ExpansionOccult(); ArtificerFeatures(); Decisions(); RegisterFeats();
    }
    public const string Improvement="Ability improvement";
    public static readonly List<string> Feats=new(), Boons=new();
    public static readonly string[] Origins={"Alert","Crafter","Healer","Lucky","Magic Initiate","Musician","Savage Attacker","Skilled","Tavern Brawler","Tough"};
    public static int PointsFor(string name)=>name switch {
        Improvement=>2, "" or "Fighting Initiate"=>0, _=>Origins.Contains(name)?0:1
    };
    public static bool Revisit(string name)=>name is
        "Actor" or "Chef" or "Skulker" or "Telepathic" or
        "Dual Wielder" or "Crossbow Expert" or
        "Grappler" or "Polearm Master" or "Sentinel" or "Boon of Combat Prowess" or
        "Boon of Truesight" or "Boon of the Night Spirit" or "Blind Fighting" or "Two-Weapon Fighting" or
        "Thrown Weapon Fighting" or "Lightly Armored" or "Moderately Armored" or "Heavily Armored" or
        "Medium Armor Master" or "Heavy Armor Master" or "Shield Master" or "Weapon Master";
    static void RegisterFeats()
    {
        void Grant(string name,string text,params object[] changes)
        {
            (name.StartsWith("Boon of ")?Boons:Feats).Add(name);
            Option(name,text+(PointsFor(name)==1?"\n+1 to a related ability":""),changes);
        }
        Grant(Improvement,"Spend two points on your attributes, up to 20 in each score.");
        Grant("Alert","Ready your weapon in a heartbeat.","AimingDelayFactor",-35);
        Grant("Athlete","Carry heavier loads and recover your footing.","CarryingCapacity",45,"StaggerDurationFactor",-40);
        Grant("Crafter","Work faster at the bench and on the building site.","GeneralLaborSpeed",25,"ConstructionSpeed",30);
        Grant("Dungeon Delver","Spot traps before you spring them.","PawnTrapSpringChance",-75,"MiningSpeed",30);
        Grant("Durable","Recover from injury and illness more quickly through natural healing.","InjuryHealingFactor",60,"ImmunityGainSpeed",25);
        Grant("Great Weapon Master","Once every 6s an equipped melee weapon adds 4–12 damage with level. Down or kill a foe in melee to refresh the strike.");
        Grant("Healer","Battle Medic tends a fresh injury on yourself or an adjacent ally every 6 seconds. Spend one carried medicine permitted by their care policy. Add 5 percentage points of tend quality per proficiency bonus, up to the medicine’s cap.");
        Grant("Keen Mind","Absorb new knowledge at an extraordinary pace.","ResearchSpeed",35,"GlobalLearningFactor",25);
        Grant("Lucky","Reroll a failed save automatically. Three uses, each returning after 24 hours.");
        Grant("Observant","Anticipate incoming blows and avoid hidden traps.","MeleeDodgeChance",30,"PawnTrapSpringChance",-50);
        Grant("Resilient","Choose an untrained saving throw and gain proficiency in it.");
        Grant("Sharpshooter","Every 6s, a ranged weapon hit from at least 12 cells away deals 35% more damage and bypasses armor.");
        Grant("Skilled","Choose three distinct new proficiencies. Their benefits grow with your level.");
        Grant("Speedy","Move 25% faster. After landing a melee hit, move another 50% faster for 3s. Recharges in 6s.","MoveSpeed",25);
        Grant("Tough",$"Gain {Progression.ToughPerLevel} base vitality per character level, including levels already earned.");
        Grant("War Caster","Roll twice to maintain concentration and keep the higher result. With this reaction enabled, a departing foe provokes an instant single-target cantrip instead of a melee attack. Enable autocasting on the cantrips you want to use. Melee is the fallback.");
        Grant("Magic Initiate","Choose a Cleric, Druid or Wizard list, two cantrips and a rank 1 spell. Choose INT, WIS or CHA. Cast the spell once for free every 24 hours or use slots. Repeat with a different list.");
        Grant("Musician","Play a refrain that strengthens nearby classed allies against mental breaks for 60 seconds. Recharges in six colony hours.","SocialImpact",20);
        Grant("Savage Attacker","Every 6 seconds, a melee hit deals an extra 25–75% damage.");
        Grant("Tavern Brawler","Unarmed melee hits deal 8 extra damage and can push a foe away every 6 seconds.");
        Grant("Actor","Win others over through practiced impersonation.","SocialImpact",40,"NegotiationAbility",25);
        Grant("Charger","Move at least three cells in two seconds to add 12 damage and a shove to a melee hit. Recharges in 6 seconds.");
        Grant("Chef","Stretch provisions on caravans and reduce the risk of food poisoning in the kitchen.","FoodPoisonChance",-75,"ForagedNutritionPerDay",50);
        Grant("Crossbow Expert","Aim and reload ranged weapons faster. Use any ranged weapon at close range for 25% more damage within five cells.","AimingDelayFactor",-15,"RangedCooldownFactor",-20);
        Grant("Crusher","A blunt melee hit can push an enemy back every 6 seconds.");
        Grant("Defensive Duelist","With a melee weapon in hand, use your reaction to deflect up to 20 damage from a melee hit of at least 10.");
        Grant("Dual Wielder","Chain follow-up attacks faster while wielding a melee weapon. A second weapon is unnecessary.","MeleeHitChance",10);
        Grant("Elemental Adept","Choose acid, cold, fire, lightning or thunder. Your hits ignore resistance to that element. Immunity still applies.");
        Grant("Fey Touched","Learn Misty Step and one rank 1 Divination or Enchantment spell. Each is always prepared and can be cast once for free every 24 hours. Use the ability you increase for both spells.");
        Grant("Fighting Initiate","Choose one fighting style you do not already know.");
        Grant("Grappler","Unarmed hits stop a foe from moving for 3 seconds while you remain adjacent, conscious and empty-handed. Recharges in 6 seconds.");
        Grant("Heavily Armored","Reduce physical attack damage by 15% in heavy torso armor weighing at least 8 kg.");
        Grant("Heavy Armor Master","Gain resistance to bludgeoning, piercing and slashing in heavy torso armor weighing at least 8 kg.");
        Grant("Inspiring Leader","Grant yourself and classed allies within 10 cells temporary HP equal to your level plus your higher Charisma or Wisdom modifier (minimum 1) for 30 seconds. Recharges in six colony hours.");
        Grant("Lightly Armored","Move 20% faster in light torso armor weighing less than 4 kg.");
        Grant("Mage Slayer","When you hit a concentrating caster in melee, deal an extra 12 damage and stagger them. Recharges in 6 seconds.");
        Grant("Martial Weapon Training","Handle manufactured weapons with greater accuracy.","MeleeHitChance",25,"ShootingAccuracyPawn",25);
        Grant("Medium Armor Master","Dodge and move with ease in torso armor weighing 4 to less than 8 kg. Gain 30% melee dodge and 15% movement speed.");
        Grant("Moderately Armored","Reduce physical attack damage by 12% in torso armor weighing 4 to less than 8 kg.");
        Grant("Mounted Combatant","Train mounts more easily. While riding, deal 25% more weapon damage and reduce combat damage to your mount by 25%. Without riding support, an allied animal within 3 cells grants the weapon bonus.","TrainAnimalChance",40,"TameAnimalChance",15);
        Grant("Piercer","Every 6 seconds, a piercing hit bypasses armor and deals 25% more damage.");
        Grant("Poisoner","Every 6 seconds, a weapon hit inflicts 12% toxic buildup before resistance.","DrugSynthesisSpeed",40);
        Grant("Polearm Master","With a melee weapon, you can also make an opportunity attack when a foe enters your reach.");
        Grant("Ritual Caster","Learn rank 1 rituals equal to your proficiency bonus. Use the ability you increase. Rituals cost no slot. Once every 24 hours, cast one at normal speed for free.");
        Grant("Sentinel","Your opportunity attacks ignore Withdraw and Step of the Wind. A damaging hit stops movement for 2 seconds.");
        Grant("Shadow Touched","Learn Invisibility and one rank 1 Illusion or Necromancy spell. Each is always prepared and can be cast once for free every 24 hours. Use the ability you increase for both spells.");
        Grant("Shield Master","With a usable physical shield in your off hand, halve direct explosive damage and stagger enemies on melee hits every 6 seconds.");
        Grant("Skill Expert","Learn one new proficiency and upgrade a trained proficiency to expertise.");
        Grant("Skulker","Move quietly through the wilds and evade traps.","HuntingStealth",60,"PawnTrapSpringChance",-65);
        Grant("Slasher","A slashing hit can halve movement for 4 seconds. Recharges in 6 seconds.");
        Grant("Spell Sniper","Your ranged single-target spell attacks reach 50% farther. Your direct spell damage bypasses armor and increases by 30%.");
        Grant("Telekinetic","Push a visible foe within 10 cells up to three cells away every 6 seconds.");
        Grant("Telepathic","Sense intentions and remain composed during negotiations.","NegotiationAbility",30,"TradePriceImprovement",15,"MentalBreakThreshold",-15);
        Grant("Weapon Master","Choose a Weapon Mastery effect in Martial with any weapon. Your direct weapon hits deal 4 extra damage.");
        Grant("Boon of Dimensional Travel","Teleport to an open cell in sight up to 12 cells away every 6 seconds.");
        Grant("Boon of Energy Resistance","Choose two elements from acid, cold, fire, lightning and thunder. Take half damage from both.");
        Grant("Boon of Irresistible Offense","Your weapon hits ignore armor and overcome physical resistance. Immunity still applies.");
        Grant("Boon of Skill","Gain the benefits of every proficiency, scaling with your character level.");
        Grant("Boon of Spell Recall","Restore a spent shared spell slot of rank 1–4 every minute, highest rank first. Pact slots recharge separately.");
        Grant("Boon of Truesight","Every 6 seconds, reveal invisible pawns, transformed creatures and hidden metalhorrors within 16 visible cells.");
        Grant("Boon of Fortitude",$"Gain {Progression.FortitudeBonus} base vitality and endure greater pain.","PainShockThreshold",35);
        Grant("Boon of Speed","Move twice as fast.","MoveSpeed",100);
        Grant("Boon of Recovery","Recover Vitality grants ten d10s for self-healing. Last Stand mends fresh wounds when downed, up to half your class hit points. Each die and Last Stand recover in 24 hours.","InjuryHealingFactor",300,"ImmunityGainSpeed",75);
        Grant("Boon of Fate","Once a minute, turn a failed saving throw into a success when it falls short by 10 or less.");
        Grant("Boon of Combat Prowess","Every 6 seconds, double a weapon hit and bypass armor.");
        Grant("Boon of the Night Spirit","In darkness, halve incoming weapon damage. Evade melee blows and slip past traps.","MeleeDodgeChance",80,"PawnTrapSpringChance",-95);
    }
    public sealed class DecisionDef
    {
        public string Title,Subclass;
        public string[] Options;
        public bool Expertise;
    }
    static readonly Dictionary<(PathClass,int),DecisionDef> decisions=new();
    static readonly Dictionary<string,Feature> choices=new();
    static void Expertise(PathClass c,int rank,string title="Expertise")
    {
        Decision(c,rank,"",title,title);
        decisions[(c,rank)].Expertise=true;
    }
    static void Decision(PathClass c,int rank,string sub,string replaces,string title,params string[] names)
    {
        if(replaces!="")features[c].RemoveAll(f=>f.Rank==rank && f.Subclass==sub && f.Name==replaces);
        decisions.Add((c,rank),new DecisionDef{Title=title,Subclass=sub,Options=names});
    }
    static void Option(string name,string text,params object[] changes)
    {
        var f=new Feature{Name=name,Description=text};
        f.SetChanges(changes);
        choices.Add(name,f);
    }
    public static DecisionDef PickAt(PathClass c,int rank,string sub)=>
        decisions.TryGetValue((c,rank),out var d)&&(d.Subclass==""||d.Subclass==sub)?d:null;
    public static Feature Choice(string name)=>choices[name];
    static void Subclasses(PathClass c,params string[] names)
    {
        options.Add(c,names);
        features.Add(c,new List<Feature>());
    }
    static void Add(PathClass c,int rank,string name,string text,params object[] changes)
        =>Sub(c,"",rank,name,text,changes);
    static void Sub(PathClass c,string sub,int rank,string name,string text,params object[] changes)
    {
        var f=new Feature{Rank=rank,Subclass=sub,Name=name,Description=text,Reserved=changes.Length==0};
        f.SetChanges(changes);
        features[c].Add(f);
    }
    static void TypedSub(PathClass c,string sub,int rank,string name,string text)
    {
        Sub(c,sub,rank,name,text);
        features[c].Last().Reserved=false;
    }
    static void Hold(PathClass c,int rank,string name,string text)=>Add(c,rank,name,text);
    static void HoldSub(PathClass c,string sub,int rank,string name,string text)=>Sub(c,sub,rank,name,text);
    internal static bool BiotechAvailable=true;
    internal static string[] PreviewOptions(PathClass c)=>options[c].ToArray();
    public static string[] Options(PathClass c)=>c==Artificer && !BiotechAvailable?options[c].Take(3).ToArray():options[c];
    internal static bool Allows(PathClass c,string name,bool restoring)=>(restoring?options[c]:Options(c)).Contains(name);
    public static IEnumerable<Feature> For(PathClass c,string sub)=>features[c].Where(f=>f.Subclass==""||f.Subclass==sub);
    public static int ExtraAt(PathClass c,string sub)=>c switch{
        Artificer when sub is "Armorer" or "Battle Smith"=>5,
        Fighter or Monk or Barbarian or Paladin or Ranger=>5,
        Bard when sub=="Valor"=>6,
        Wizard when sub=="Bladesinger"=>6,
        _=>99
    };
}
