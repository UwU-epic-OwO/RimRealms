using System.Collections.Generic;
namespace RimDND;

public sealed partial class OriginComp
{
    internal static (string id,string name,int rank,int icon,string school,string detail)[] ZonePages=>new (string,string,int,int,string,string)[]{
        ("wallFire","Wall of Fire",4,550,"Evocation","You raise a ring of flames. The outermost cell of the circle burns creatures for 25 fire damage every 2 seconds and can kindle fires."),
        ("spikeGrowth","Spike Growth",2,551,"Transmutation","Thorns slow creatures by half. A creature moving among the spikes takes 23 piercing damage every 2 seconds."),
        ("stinkCloud","Stinking Cloud",3,552,"Conjuration","Noxious vapors test living creatures every 2 seconds. Those that fail lose 1 second to retching. Creatures immune to poison are unaffected."),
        ("sleetStorm","Sleet Storm",3,553,"Conjuration","Freezing rain shrouds the area in smoke and tests footing every 2 seconds. A creature that slips falls prone for 1 second."),
        ("flamingSphere","Flaming Sphere",2,554,"Conjuration","A globe of flame deals 28 fire damage every 2 seconds. Between pulses it rolls one cell toward the nearest visible foe within 6 cells."),
        ("darkness","Darkness",2,555,"Evocation","Magical darkness billows as thick smoke. The smoke obscures shooting and disperses naturally after the spell ends."),
        ("insectPlague","Insect Plague",5,556,"Conjuration","A swarm of biting insects deals 30 piercing damage every 2 seconds. A failed save also slows movement for 2 seconds."),
        ("incCloud","Incendiary Cloud",8,557,"Conjuration","A cloud of embers deals 47 fire damage every 2 seconds. It ignites the ground and drifts one cell away from you with each pulse."),
        ("delayedFireball","Delayed Blast Fireball",7,558,"Evocation","A bead of flame detonates after 6 seconds for 140 fire damage and ignites the area. Breaking concentration before detonation quenches the spark."),
        ("guardianFaith","Guardian of Faith",4,559,"Conjuration","A spectral guardian strikes the nearest enemy for 50 radiant damage every 2 seconds. It vanishes after three attacks."),
        ("conjureAnimals","Conjure Animals",3,560,"Conjuration","A spectral pack lashes out at enemies for 26 slashing damage every 2 seconds. These spirits leave no bodies."),
        ("conjureWoodland","Conjure Woodland Beings",4,561,"Conjuration","Forest spirits batter enemies for 29 force damage every 2 seconds. A failed save also briefly roots the victim."),
        ("conjureMinor","Conjure Minor Elementals",4,562,"Conjuration","Frost spirits circle you, following as you move. Once per second, when you hit an enemy within the circle with a weapon, the spirits deal 34 extra cold damage. Every 2 seconds, enemies in the circle must save or move at half speed for 2 seconds."),
        ("faithfulHound","Faithful Hound",4,563,"Conjuration","An unseen watchdog reveals hidden threats and warns you once when an enemy comes within 10 cells. It bites the nearest enemy within reach for 40 piercing damage every 2 seconds."),
        ("wallThorns","Wall of Thorns",6,564,"Conjuration","You call up a ring of thorns. Every 2 seconds, creatures on its outer rim take 36 slashing damage. A failed save also briefly roots them."),
        ("earthquake","Earthquake",8,565,"Transmutation","The ground heaves every 2 seconds for 23 blunt damage. A failed save knocks the creature prone for 1 second. Each tremor also deals 80 damage to structures."),
        ("conjureCelestial","Conjure Celestial",7,566,"Conjuration","Heavenly light deals 42 radiant damage to foes every 2 seconds. Each pulse also heals up to 10 fresh injury points on a wounded ally in the light."),
        ("conjureElemental","Conjure Elemental",5,567,"Conjuration","An elemental of frost seizes the nearest foe every 2 seconds. It deals 36 cold damage and grips the foe for 2 seconds on a failed save."),
        ("conjureFey","Conjure Fey",6,568,"Conjuration","A fey trickster harrows the nearest enemy for 39 psychic damage every 2 seconds. A failed save leaves the victim stunned for 1 second."),
        ("arcaneHand","Arcane Hand",5,569,"Evocation","A great hand of force pounds the nearest enemy for 40 force damage every 2 seconds. On a failed save the hand pushes or restrains the foe. Use Direct hand to move it or block nearby foes without dealing damage."),
        ("arcaneSword","Arcane Sword",7,570,"Evocation","A floating sword strikes the nearest foe for 49 force damage every 2 seconds. Each strike ignores most armor."),
        ("prismWall","Prismatic Wall",9,571,"Abjuration","Raise five solid panels. Adjacent creatures take 73 damage every 2 seconds. Each panel loses one layer per 60 damage, changing from fire to cold, lightning, acid and thunder before breaking."),
        ("reverseGravity","Reverse Gravity",7,572,"Transmutation","Every 2 seconds the air yanks creatures upward and drops them for 28 blunt damage. A failed save knocks them prone for 1.5 seconds."),
        ("faerieFire","Faerie Fire",1,573,"Evocation","Every 2 seconds, a wash of colored light tests each enemy in the area. A failed save strips magical concealment and increases the next direct hit by half for 2 seconds."),
        ("antimagicField","Antimagic Field",8,574,"Abjuration","A sphere of stillness prevents spellcasting inside it. Every 2 seconds it interrupts ongoing casts and ends the concentration of other casters inside the sphere. Existing non-concentration magic persists."),
    };
    static class ZoneData{
        internal static readonly Dictionary<string,(string classes,DamageFamily type,Ability? save,float radius,int damage,int seconds)> Rules=new(){
            ["wallFire"]=("Druid Sorcerer Wizard",DamageFamily.Fire,Ability.DEX,4,14,12),
            ["spikeGrowth"]=("Druid Ranger",DamageFamily.Piercing,null,4,10,16),
            ["stinkCloud"]=("Bard Sorcerer Wizard",DamageFamily.Poison,Ability.CON,3,0,12),
            ["sleetStorm"]=("Druid Sorcerer Wizard",DamageFamily.Cold,Ability.DEX,5,0,14),
            ["flamingSphere"]=("Druid Sorcerer Wizard",DamageFamily.Fire,Ability.DEX,2,12,12),
            ["darkness"]=("Sorcerer Warlock Wizard",DamageFamily.Unknown,null,4,0,18),
            ["insectPlague"]=("Cleric Druid Sorcerer",DamageFamily.Piercing,Ability.CON,4,18,12),
            ["incCloud"]=("Druid Sorcerer Wizard",DamageFamily.Fire,Ability.DEX,5,36,12),
            ["delayedFireball"]=("Sorcerer Wizard",DamageFamily.Fire,Ability.DEX,5,100,6),
            ["guardianFaith"]=("Cleric",DamageFamily.Radiant,Ability.DEX,5,28,24),
            ["conjureAnimals"]=("Druid Ranger",DamageFamily.Slashing,Ability.DEX,4,13,16),
            ["conjureWoodland"]=("Druid Ranger",DamageFamily.Force,Ability.WIS,4,16,16),
            ["conjureMinor"]=("Druid Wizard",DamageFamily.Cold,Ability.DEX,4,19,30),
            ["faithfulHound"]=("Wizard",DamageFamily.Piercing,Ability.DEX,3,22,30),
            ["wallThorns"]=("Druid",DamageFamily.Slashing,Ability.DEX,4,24,16),
            ["earthquake"]=("Cleric Druid Sorcerer",DamageFamily.Bludgeoning,Ability.DEX,7,18,10),
            ["conjureCelestial"]=("Cleric",DamageFamily.Radiant,Ability.DEX,4,30,12),
            ["conjureElemental"]=("Druid Wizard",DamageFamily.Cold,Ability.STR,4,22,16),
            ["conjureFey"]=("Druid Warlock Wizard",DamageFamily.Psychic,Ability.WIS,5,26,16),
            ["arcaneHand"]=("Wizard",DamageFamily.Force,Ability.STR,4,24,16),
            ["arcaneSword"]=("Bard Wizard",DamageFamily.Force,null,5,35,18),
            ["prismWall"]=("Bard Wizard",DamageFamily.Fire,Ability.DEX,5,58,20),
            ["reverseGravity"]=("Druid Sorcerer Wizard",DamageFamily.Bludgeoning,Ability.DEX,5,20,12),
            ["faerieFire"]=("Bard Druid",DamageFamily.Radiant,Ability.DEX,4,0,12),
            ["antimagicField"]=("Cleric Wizard",DamageFamily.Unknown,null,4,0,16),
        };
    }
    internal static bool ZoneSpell(string id)=>id!=null && ZoneData.Rules.ContainsKey(id);
    internal static string ZoneClasses(string id)=>ZoneData.Rules[id].classes;
    internal static DamageFamily ZoneFamily(string id)=>ZoneData.Rules[id].type;
    static int ZoneRange(string id)=>id=="conjureMinor"?0:id=="earthquake"?30:24;
    static float ZoneRadius(string id)=>ZoneData.Rules[id].radius;
    static Ability? ZoneSave(string id)=>ZoneData.Rules[id].save;
    static bool ZoneConcentration(string id)=>ZoneSpell(id);
    static string ZoneDuration(string id)=>ZoneData.Rules[id].seconds+" seconds";
    static string ZoneRule(string id)=>id switch{
        "sleetStorm" or "stinkCloud" or "faerieFire"=>"Negates this pulse",
        "conjureFey" or "conjureElemental" or "arcaneHand" or "reverseGravity"=>"Half damage and no control",
        "conjureMinor"=>"Avoid the slow",
        "conjureWoodland" or "wallThorns" or "earthquake" or "insectPlague"=>"Half damage and no control",
        _=>"Half damage"
    };
}
