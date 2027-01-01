using static RimDND.PathClass;

namespace RimDND;

public static partial class ClassCatalog
{
    static void MartialFeature(PathClass c,int rank,string name,string description,string sub="")=>
        features[c].Add(new Feature{Rank=rank,Name=name,Description=description,Subclass=sub});
    static void Martial()
    {
        Subclasses(Fighter, "Champion", "Battle Master", "Eldritch Knight", "Psi Warrior", "Banneret", "Arcane Archer");
        MartialFeature(Fighter, 1, "Weapon Mastery", "Choose Slow, Topple, Push or Vex in the Martial tray. Any weapon can trigger your chosen effect once every 6 seconds. All classes share this mastery.");
        Add(Fighter, 2, "Tactical Mind", "Learn drills faster and put them to work on the production line.", "GlobalLearningFactor", 10, "GeneralLaborSpeed", 10);
        MartialFeature(Fighter, 5, "Tactical Shift", "Spend 1 Second Wind to move 50% faster and take 15% less attack damage for 3 seconds.");
        MartialFeature(Fighter, 9, "Indomitable", "Arm a retry of a failed save in Reactions. Gain a second use at rank 13 and a third at rank 17.");
        MartialFeature(Fighter, 9, "Tactical Master", "Choose a second, distinct Weapon Mastery effect. Both trigger together every 6 seconds.");
        MartialFeature(Fighter, 13, "Studied Attacks", "After missing a foe, your next weapon hit against that foe within 6 seconds deals 25% more damage.");
        Add(Fighter, 17, "Unbroken Guard", "Tactical Shift reduces attack damage by 35% instead of 15%. Staggers are 20% shorter.", "StaggerDurationFactor", -20);

        MartialFeature(Fighter, 3, "Improved Critical", "Your physical attacks have a 10% chance to deal double damage.", "Champion");
        Sub(Fighter, "Champion", 3, "Remarkable Athlete", "Move 6% faster and carry 15% more. After a critical hit, move another 50% faster for 3 seconds.", "MoveSpeed", 6, "CarryingCapacity", 15);
        MartialFeature(Fighter, 10, "Heroic Warrior", "After a critical hit, gain 30% melee and ranged accuracy for 6 seconds.", "Champion");
        MartialFeature(Fighter, 15, "Superior Critical", "Your critical hit chance increases to 15%.", "Champion");
        MartialFeature(Fighter, 18, "Survivor", "While awake and at half health or below, heal up to 5 + your Constitution modifier in fresh injuries every 6 seconds. Minimum 1.", "Champion");

        Sub(Fighter, "Battle Master", 3, "Combat Superiority", "Learn three maneuvers, rising to four at rank 7. Pin a favorite in Martial. Attack and aim faster.", "MeleeCooldownFactor", -10, "AimingDelayFactor", -8);
        Sub(Fighter, "Battle Master", 3, "Student of War", "Build defenses and finish general labor faster.", "ConstructionSpeed", 15, "GeneralLaborSpeed", 10);
        TypedSub(Fighter, "Battle Master", 7, "Know Your Enemy", "Inspect a visible enemy within 16 cells to learn its health, resistances and immunities. Reveal its subclass, feats and prepared spells in the Attributes tab.");
        Sub(Fighter, "Battle Master", 10, "Improved Superiority", "Your superiority die grows from d8 to d10 for Parry and Precision Attack. Melee recovery is 8% faster.", "MeleeCooldownFactor", -8);
        TypedSub(Fighter, "Battle Master", 15, "Relentless", "When out of Superiority Dice, use a d6 for Parry or Precision Attack once every 30 seconds.");
        Sub(Fighter, "Battle Master", 18, "Master of Maneuvers", "Land heavier blows and shorten the pause between bursts.", "MeleeFlat", 6, "RangedCooldownFactor", -15);

        TypedSub(Fighter, "Eldritch Knight", 3, "Spellcasting", "Use Intelligence to cast Wizard spells up to rank 4.");
        MartialFeature(Fighter, 3, "War Bond", "Bind your equipped weapon. Recall it beside you when dropped on this map and unreserved.", "Eldritch Knight");
        TypedSub(Fighter, "Eldritch Knight", 7, "War Magic", "Fire Bolt takes half the usual casting time during weapon recovery.");
        TypedSub(Fighter, "Eldritch Knight", 10, "Eldritch Strike", "Damage a foe with a weapon to raise the DC of your next spell save against it by 3 for 10 seconds. Only the latest foe is marked.");
        TypedSub(Fighter, "Eldritch Knight", 15, "Arcane Charge", "Within 6 seconds after Action Surge, teleport once to a safe, visible cell within 8 cells.");
        TypedSub(Fighter, "Eldritch Knight", 18, "Improved War Magic", "Extend War Magic to Scorching Ray, including higher ranks.");

        TypedSub(Fighter, "Psi Warrior", 3, "Psionic Power", "Protective Field guards you or a nearby ally. Psionic Strike adds force damage on a hit. Both draw on neural heat with Royalty or shared psionic dice without it.");
        TypedSub(Fighter, "Psi Warrior", 7, "Telekinetic Adept", "Psionic Strike can push its target up to 2 cells away. A Strength save against your Intelligence negates the push.");
        TypedSub(Fighter, "Psi Warrior", 10, "Guarded Mind", "You take half damage from psychic attacks.");
        TypedSub(Fighter, "Psi Warrior", 15, "Bulwark of Force", "Raise a 5-cell shield within 20 cells for 12 seconds. Incoming shots from either side stop at the edge. Shots from inside, overhead fire and melee pass through. Protective Field also reaches 20 cells.");
        TypedSub(Fighter, "Psi Warrior", 18, "Telekinetic Master", "Gain Mage Hand and lift up to 25 kg per cast.");


        Subclasses(Barbarian, "Berserker", "Wild Heart", "World Tree", "Zealot");
        MartialFeature(Barbarian, 1, "Unarmored Defense", "Without torso armor, reduce sharp and blunt physical damage by 10% plus 5 percentage points per positive Constitution modifier, up to 45%. Dexterity improves dodge separately.");
        MartialFeature(Barbarian, 1, "Weapon Mastery", "Choose Slow, Topple, Push or Vex in the Martial tray. Any weapon can trigger your chosen effect once every 6 seconds. All classes share this mastery.");
        Add(Barbarian, 2, "Danger Sense", "While conscious and able to act, roll twice on Dexterity saves and keep the higher roll.", "PawnTrapSpringChance", -20, "StaggerDurationFactor", -10);
        MartialFeature(Barbarian, 2, "Reckless Attack", "While enabled, deal 35% more melee damage and take 20% more attack damage.");
        Add(Barbarian, 3, "Primal Knowledge", "Mine faster and forage more food on the road.", "MiningSpeed", 20, "ForagedNutritionPerDay", 25);
        Add(Barbarian, 5, "Fast Movement", "Cross open ground faster.", "MoveSpeed", 12);
        Add(Barbarian, 7, "Feral Instinct", "Recover from stagger 20% faster. Gain 25% melee accuracy for the first 6 seconds of combat after a minute out of combat.", "StaggerDurationFactor", -20);
        MartialFeature(Barbarian, 7, "Instinctive Pounce", "When you enter Rage, move 75% faster for the first 3 seconds.");
        MartialFeature(Barbarian, 9, "Brutal Strike", "With Reckless Attack enabled, trade 20% accuracy for 12 extra melee damage and a choice of Hamstring or Forceful Blow every 6 seconds.");
        MartialFeature(Barbarian, 11, "Relentless Rage", "When downed during Rage, make a DC 10 Constitution save to heal fresh injuries equal to twice your Barbarian level. Each attempt raises the DC by 5 until rested after 6 hours.");
        MartialFeature(Barbarian, 13, "Improved Brutal Strike", "Choose Stagger to hinder the next save or Sunder to empower another attacker’s next hit.");
        MartialFeature(Barbarian, 15, "Persistent Rage", "Rage lasts 60 seconds without attacking. Enter combat after 60 quiet seconds with no Rage charges to recover all uses once every 24 colony hours.");
        MartialFeature(Barbarian, 17, "Crushing Strike", "Brutal Strike now adds 24 damage and can apply two different effects at once.");
        Add(Barbarian, 18, "Indomitable Might", "Your Strength save total cannot fall below your Strength score.", "CarryingCapacity", 50, "MiningSpeed", 45);
        MartialFeature(Barbarian, 20, "Primal Champion", "Increase Strength and Constitution by 4 each, to a maximum of 25.");

        MartialFeature(Barbarian, 3, "Frenzy", "While raging, add 3 plus one per three Barbarian ranks to a melee hit every 6 seconds.", "Berserker");
        MartialFeature(Barbarian, 6, "Mindless Rage", "While raging, ignore fear and charm, gain +5 to Wisdom saves and reduce stagger duration by 80%.", "Berserker");
        MartialFeature(Barbarian, 10, "Retaliation", "When an adjacent foe wounds you, counter for 18 blunt damage. Once every 6 seconds.", "Berserker");
        MartialFeature(Barbarian, 14, "Intimidating Presence", "When you enter Rage, visible foes within 6 cells must make a Wisdom save or flee from you for 3 seconds.", "Berserker");

        Sub(Barbarian, "Wild Heart", 3, "Animal Speaker", "Taming and training chances improve by 20%. Read the needs, health and current activity of a visible animal within 16 cells.", "TameAnimalChance", 20, "TrainAnimalChance", 20);
        TypedSub(Barbarian, "Wild Heart", 3, "Rage of the Wilds", "Choose a spirit before entering Rage.");
        TypedSub(Barbarian, "Wild Heart", 6, "Aspect of the Wilds", "Choose a lasting gift of the wild.");
        MartialFeature(Barbarian, 10, "Nature Speaker", "When you enter Rage, each allied animal within 12 cells recovers up to 15 points of injury damage.", "Wild Heart");
        TypedSub(Barbarian, "Wild Heart", 14, "Power of the Wilds", "Choose a second spirit to empower your Rage.");

        MartialFeature(Barbarian, 3, "Vitality of the Tree", "When you enter Rage, gain 12 + twice your Barbarian level in temporary HP until Rage ends. Adjacent allies gain half that amount for 6 seconds.", "World Tree");
        MartialFeature(Barbarian, 6, "Branches of the Tree", "While raging, pull a visible foe within 10 cells to your side and restrain it for 1.5 seconds. Strength negates. Recharges in 6 seconds.", "World Tree");
        MartialFeature(Barbarian, 10, "Battering Roots", "While raging, your melee hit can knock a foe prone for 2 seconds. Strength negates. Recharges in 6 seconds.", "World Tree");
        MartialFeature(Barbarian, 14, "Travel Along the Tree", "While raging, teleport to an open space you can see within 12 cells. Recharges in 6 seconds.", "World Tree");

        MartialFeature(Barbarian, 3, "Divine Fury", "While raging, deal 8 + half your Barbarian level in extra radiant damage on a melee hit every 6 seconds.", "Zealot");
        MartialFeature(Barbarian, 3, "Warrior of the Gods", "Heal up to 12 points of fresh injuries. You have four uses, five at Barbarian 6, six at 12 and seven at 17. Each returns after 24 hours.", "Zealot");
        MartialFeature(Barbarian, 6, "Fanatical Focus", "Once per Rage, automatically reroll a failed saving throw.", "Zealot");
        MartialFeature(Barbarian, 10, "Zealous Presence", "Inspire yourself and classed colonists within 8 cells for 12 seconds, improving accuracy and global work speed by 30%. Recharges in 24 hours.", "Zealot");
        MartialFeature(Barbarian, 14, "Rage of the Gods", "While raging, prevent a fatal combat wound. Recharges in 24 hours.", "Zealot");


        Subclasses(Monk, "Warrior of Mercy", "Warrior of Shadow", "Warrior of the Elements", "Warrior of the Open Hand", "Warrior of the Mystic Arts");
        Add(Monk, 1, "Martial Arts", "Strike faster and harder with any melee weapon.", "MeleeCooldownFactor", -8, "MeleeFlat", 2);
        MartialFeature(Monk, 1, "Unarmored Defense", "Without torso armor, add 2 plus your positive Wisdom modifier to melee dodge and twice that many points to ranged evasion. With Barbarian training, use this defense only when Wisdom exceeds Constitution.");
        MartialFeature(Monk, 2, "Patient Defense", "Spend 1 Focus to take 35% less attack damage for 3 seconds.");
        MartialFeature(Monk, 2, "Step of the Wind", "With no torso armor, spend 1 Focus to move 75% faster for 3 seconds.");
        MartialFeature(Monk, 2, "Unarmored Movement", "Move 10% faster without torso armor.");
        MartialFeature(Monk, 2, "Uncanny Metabolism", "Once per day, recover all spent Focus.");
        Add(Monk, 4, "Slow Fall", "Find footing sooner after a staggering hit.", "StaggerDurationFactor", -25);
        TypedSub(Monk, "", 5, "Stunning Strike", "Arm a 6-second window. Spend 1 Focus on the next eligible melee hit to attempt a 2-second stun. A Constitution save negates it.");
        MartialFeature(Monk, 6, "Empowered Strikes", "Your unarmed melee hits can count as force damage for resistances. Armor still applies.");
        Add(Monk, 7, "Evasion", "Spring fewer traps. While able to act, take no damage on a successful Dexterity save for half damage, or half on a failure.", "PawnTrapSpringChance", -25);
        MartialFeature(Monk, 9, "Acrobatic Movement", "Unarmored Movement rises to 22%.");
        MartialFeature(Monk, 10, "Heightened Focus", "Flurry of Blows cuts melee cooldown by 55% instead of 45%. Patient Defense grants 12 temporary HP for 12 seconds. Step of the Wind doubles movement speed.");
        MartialFeature(Monk, 10, "Self-Restoration", "Every 6 seconds, end one magical fear or charm affecting you. Does not end possession or mental breaks.");
        MartialFeature(Monk, 13, "Deflect Energy", "Deflect Attacks can also block energy damage from an attacker, including spells.");
        Add(Monk, 14, "Disciplined Survivor", "You gain proficiency in all saving throws, withstand pain and recover from staggers faster.", "PainShockThreshold", 15, "StaggerDurationFactor", -20);
        MartialFeature(Monk, 15, "Perfect Focus", "When combat resumes after at least 60 seconds away from battle, regain enough Focus to reach 4 points.");
        MartialFeature(Monk, 18, "Superior Defense", "Patient Defense halves all recognized damage types except force. Other attacks still deal 35% less damage.");
        MartialFeature(Monk, 20, "Body and Mind", "Increase Dexterity and Wisdom by 4 each, to a maximum of 25.");

        MartialFeature(Monk, 3, "Hand of Healing", "Spend 1 Focus to heal yourself or an adjacent ally for 8 + your Wisdom modifier in fresh injuries. Recharges in 6 seconds.", "Warrior of Mercy");
        TypedSub(Monk, "Warrior of Mercy", 3, "Hand of Harm", "During Flurry of Blows, deal 8 plus Wisdom modifier in extra necrotic damage on a melee hit every 6 seconds.");
        TypedSub(Monk, "Warrior of Mercy", 6, "Physician's Touch", "Hand of Healing also clears magical blindness, deafness or poison, in that order. Hand of Harm halves the next attack within 6s unless the enemy is immune to poison.");
        TypedSub(Monk, "Warrior of Mercy", 11, "Flurry of Healing and Harm", "Hand of Healing and Hand of Harm now use 16 plus your Wisdom modifier.");
        TypedSub(Monk, "Warrior of Mercy", 17, "Hand of Ultimate Mercy", "Once per day, spend 5 Focus to heal up to 60 fresh injury points on yourself or an adjacent ally.");

        TypedSub(Monk, "Warrior of Shadow", 3, "Shadow Arts", "Spend 1 Focus to fill a 3-cell radius with blinding smoke. Shadow Step treats smoke as darkness. The smoke disperses naturally.");
        MartialFeature(Monk, 6, "Shadow Step", "Step between two dark cells within sight and 12 cells apart. Requires an unarmored torso. Recovers in 6 seconds.", "Warrior of Shadow");
        MartialFeature(Monk, 11, "Improved Shadow Step", "Shadow Step reaches 18 cells and recovers in 3 seconds.", "Warrior of Shadow");
        Sub(Monk, "Warrior of Shadow", 17, "Cloak of Shadows", "Hunt more quietly. Shadow Step hides you from enemy searches for up to 3 seconds, ending when you attack, cast or leave darkness.", "HuntingStealth", 45);

        MartialFeature(Monk, 3, "Elemental Attunement", "Choose fire, cold or acid out of combat. A melee hit adds 6 damage once per second, rising to 12 at rank 17.", "Warrior of the Elements");
        MartialFeature(Monk, 6, "Elemental Burst", "Spend 2 Focus to deal 12 plus Monk rank in elemental damage to enemies within 3 cells of a foe. Dexterity halves.", "Warrior of the Elements");
        Sub(Monk, "Warrior of the Elements", 11, "Stride of the Elements", "Move 20% faster without torso armor and spring fewer traps.", "PawnTrapSpringChance", -20);
        Sub(Monk, "Warrior of the Elements", 17, "Elemental Epitome", "Hit harder and take half damage from your chosen element while Elemental Attunement is on.", "MeleeFlat", 8);

        TypedSub(Monk, "Warrior of the Open Hand", 3, "Open Hand Technique", "Choose a push or stagger on your first melee hit during each Flurry of Blows. A Strength save negates the push.");
        MartialFeature(Monk, 6, "Wholeness of Body", "Heal your own injuries for 8 + your Wisdom modifier. Each use returns in 24 hours. Your Wisdom modifier sets the number of uses, minimum 1.", "Warrior of the Open Hand");
        MartialFeature(Monk, 11, "Fleet Step", "Move 75% faster during Flurry of Blows. Does not stack with Step of the Wind.", "Warrior of the Open Hand");
        MartialFeature(Monk, 17, "Quivering Palm", "Spend 4 Focus on your next melee hit. Three seconds later the mark deals 56 force damage. Constitution halves.", "Warrior of the Open Hand");


        Subclasses(Rogue, "Thief", "Assassin", "Arcane Trickster", "Soulknife", "Scion of the Three", "Phantom");
        Add(Rogue, 1, "Expertise", "Work faster at benches and hack systems sooner.", "GeneralLaborSpeed", 12, "HackingSpeed", 20);
        Add(Rogue, 1, "Thieves' Cant", "Make a stronger impression in conversation.", "SocialImpact", 12);
        MartialFeature(Rogue, 1, "Weapon Mastery", "Choose Slow, Topple, Push or Vex in the Martial tray. Any weapon can trigger your chosen effect once every 6 seconds. All classes share this mastery.");
        MartialFeature(Rogue, 1, "Sneak Attack", "Every 6 seconds, add 3 plus half your Rogue rank rounded up to a melee or ranged weapon hit against a disabled foe, a foe engaged by an adjacent ally, or a foe aiming or attacking elsewhere or idle for 5 seconds.");
        MartialFeature(Rogue, 3, "Steady Aim", "Toggle a drafted stance. Halve movement speed for 35% greater shooting accuracy and 30% less aiming time.");
        MartialFeature(Rogue, 5, "Cunning Strike", "In Martial, trade 2 Sneak Attack damage to trip a foe, slow it with poison or withdraw at speed. Off by default.");
        MartialFeature(Rogue, 5, "Uncanny Dodge", "Once every 6 seconds, use your reaction to halve a visible foe’s physical hit of 10 or more damage.");
        Add(Rogue, 6, "Expanded Expertise", "Stalk prey quietly and spring fewer traps.", "HuntingStealth", 25, "PawnTrapSpringChance", -15);
        Add(Rogue, 7, "Evasion", "Spring fewer traps. While able to act, a Dexterity save that normally halves damage prevents it entirely. A failure halves the damage.", "PawnTrapSpringChance", -20);
        MartialFeature(Rogue, 7, "Reliable Talent", "Your trained proficiencies gain one extra tier of stat bonuses. Expertise doubles this bonus too.");
        MartialFeature(Rogue, 11, "Improved Cunning Strike", "Choose a second, different effect for Cunning Strike. Each costs its own share of Sneak Attack damage.");
        MartialFeature(Rogue, 14, "Devious Strikes", "Add Knock Out to your Cunning Strike options. Trade 6 damage for a 6-second stun. Constitution negates.");
        Add(Rogue, 15, "Slippery Mind", "You gain proficiency in Wisdom and Charisma saves, recover from staggers faster and withstand greater pain.", "StaggerDurationFactor", -25, "PainShockThreshold", 15);
        Add(Rogue, 18, "Elusive", "While able to act, you cannot be critically hit by weapons.", "MoveSpeed", 15);
        MartialFeature(Rogue, 20, "Stroke of Luck", "Once per day, turn your failed saving die into a 20 if that would make the save succeed.");

        Sub(Rogue, "Thief", 3, "Fast Hands", "Halve timed equipment and item handling delays. Hack 50% faster.", "HackingSpeed", 50);
        Sub(Rogue, "Thief", 3, "Second-Story Work", "Move faster across the map.", "MoveSpeed", 8);
        TypedSub(Rogue, "Thief", 9, "Supreme Sneak", "Cunning Action hides you from ordinary targeting until you attack or its effect ends.");
        TypedSub(Rogue, "Thief", 13, "Use Magic Device", "Once per day, fire a worn shock or insanity lance without consuming an item charge. A resisted shot still spends this daily use. You can also borrow biocoded and persona weapons without changing their bonds. Your own existing persona bond still restricts you. You also meet guild relic class requirements. Breaking a seal still consumes it.");
        TypedSub(Rogue, "Thief", 17, "Thief's Reflexes", "Entering combat after a minute of peace resets Cunning Action and Evasive Retreat’s shared cooldown. An active effect must end before you can use it again.");

        MartialFeature(Rogue, 3, "Assassinate", "Sneak Attack deals 4 additional damage against a foe with no recent target.", "Assassin");
        MartialFeature(Rogue, 9, "Infiltration Expertise", "Disguise yourself for up to 60 seconds to avoid hostile target searches. An attack or spell ends the disguise. Recovers in 24 colony hours.", "Assassin");
        MartialFeature(Rogue, 13, "Envenom Weapons", "Cunning Strike’s Poison option adds 8 damage if the target fails its Constitution save.", "Assassin");
        MartialFeature(Rogue, 17, "Death Strike", "When Assassinate triggers its opening damage bonus, the target must make a Constitution save or take double damage.", "Assassin");

        TypedSub(Rogue, "Arcane Trickster", 3, "Spellcasting", "Use Intelligence to cast Wizard spells up to rank 4, including Mage Hand.");
        TypedSub(Rogue, "Arcane Trickster", 3, "Mage Hand Legerdemain", "Mage Hand can carry up to 10 kg, open an accessible colony door or operate a designated power switch.");
        TypedSub(Rogue, "Arcane Trickster", 9, "Magical Ambush", "Your initial spell save DC increases by 2 against foes that have not attacked in the last 5 seconds.");
        TypedSub(Rogue, "Arcane Trickster", 13, "Versatile Trickster", "After retrieving an item with Mage Hand, gain +2 DC on your next initial spell save within 10 seconds.");
        TypedSub(Rogue, "Arcane Trickster", 17, "Spell Thief", "Once per day, automatically intercept a hostile rank 1–4 spell aimed at you. Spend your reaction and regain one spent slot of its rank if available.");

        Sub(Rogue, "Soulknife", 3, "Psionic Power", "Learn faster and make a stronger social impression. You gain a psylink with Royalty if sensitive and unlinked.", "GlobalLearningFactor", 15, "SocialImpact", 15);
        TypedSub(Rogue, "Soulknife", 3, "Psychic Blades", "While empty-handed, deal 8 plus half your Rogue level in extra psychic damage on a melee hit, once per second. Toggle in Martial.");
        TypedSub(Rogue, "Soulknife", 9, "Soul Blades", "Teleport to a safe cell in sight within 12 cells. Costs 8 neural heat or one psionic die. Recovers in 6 seconds.");
        TypedSub(Rogue, "Soulknife", 13, "Psychic Veil", "Once per day, interrupt hostile aim and evade new target searches for 30 seconds or until you attack or cast.");
        TypedSub(Rogue, "Soulknife", 17, "Rend Mind", "A psychic blade can stun a foe for 3 seconds. Intelligence save negates. Costs 12 neural heat or one psionic die on impact. Recovers in 12 seconds.");


        Subclasses(Ranger, "Beast Master", "Fey Wanderer", "Gloom Stalker", "Hunter", "Winter Walker", "Hollow Warden");
        TypedSub(Ranger, "", 1, "Favored Enemy", "Hunter’s Mark deals 4 extra damage once per second for 60 seconds. Transfer it when prey falls. Gain 2 free uses every 24 hours, plus one at ranks 5, 9, 13 and 17. Further casts use a rank 1 slot.");
        MartialFeature(Ranger, 1, "Weapon Mastery", "Choose Slow, Topple, Push or Vex in the Martial tray. Any weapon can trigger your chosen effect once every 6 seconds. All classes share this mastery.");
        Add(Ranger, 2, "Deft Explorer", "Forage more on the road and spring fewer traps.", "ForagedNutritionPerDay", 25, "PawnTrapSpringChance", -12);
        Add(Ranger, 6, "Roving", "Cover more ground on foot.", "MoveSpeed", 15);
        Add(Ranger, 9, "Expertise", "Approach prey quietly and tame animals more readily.", "HuntingStealth", 30, "TameAnimalChance", 20);
        Add(Ranger, 10, "Tireless", "Regain rest faster and shorten staggers.", "RestRateMultiplier", 25, "StaggerDurationFactor", -20);
        TypedSub(Ranger, "", 13, "Relentless Hunter", "Damage can no longer break concentration on Hunter’s Mark.");
        MartialFeature(Ranger, 14, "Nature's Veil", "Interrupt foes aiming at you. For 6 seconds, gain 60% hunting stealth and reduce direct ranged damage from foes by 75%. Wisdom modifier uses per day, minimum one.");
        TypedSub(Ranger, "", 17, "Precise Hunter", "Hunter’s Mark now adds damage every half-second instead of every second.");
        MartialFeature(Ranger, 18, "Feral Senses", "Detect concealed foes within 6 cells through a clear line of sight. Their concealment cannot interrupt your aim.");
        TypedSub(Ranger, "", 20, "Foe Slayer", "Hunter’s Mark adds 6 damage per eligible hit instead of 4.");

        Sub(Ranger, "Beast Master", 3, "Primal Companion", "Choose one colony animal or call a spirit wolf. Your companion gains 3% melee damage per Ranger level and takes 20% less attack damage within 12 cells. Improve taming and training.", "TameAnimalChance", 25, "TrainAnimalChance", 25);
        Sub(Ranger, "Beast Master", 7, "Exceptional Training", "Your companion moves 25% faster. Improve animal training.", "TrainAnimalChance", 30);
        TypedSub(Ranger, "Beast Master", 11, "Bestial Fury", "Your companion recovers from melee attacks in half the usual time.");
        TypedSub(Ranger, "Beast Master", 15, "Share Spells", "Self-cast Cure Wounds, Healing Word, Heal and Death Ward also reach your companion in sight within 12 cells.");

        TypedSub(Ranger, "Fey Wanderer", 3, "Fey Wanderer Spells", "Always prepare 5 spells as you advance, including Charm Person, Misty Step, Summon Fey. See the class timeline for each unlock.");
        TypedSub(Ranger, "Fey Wanderer", 3, "Dreadful Strikes", "Every 6 seconds, add 6 psychic damage to a weapon hit. This rises to 10 at Ranger 11.");
        Sub(Ranger, "Fey Wanderer", 3, "Otherworldly Glamour", "Make a stronger social impression.", "SocialImpact", 20);
        TypedSub(Ranger, "Fey Wanderer", 7, "Beguiling Twist", "When a visible creature within 12 cells saves against fear or charm, spend your reaction to frighten a different foe for 3 seconds. Wisdom negates. Toggle in Martial.");
        TypedSub(Ranger, "Fey Wanderer", 11, "Fey Reinforcements", "Cast a prepared Summon Fey once every 24 colony hours without spending a slot.");
        TypedSub(Ranger, "Fey Wanderer", 15, "Misty Wanderer", "Misty Step can bring one adjacent ally, including a downed ally.");

        TypedSub(Ranger, "Gloom Stalker", 3, "Gloom Stalker Spells", "Always prepare 5 spells as you advance, including Disguise Self, Rope Trick, Fear. See the class timeline for each unlock.");
        TypedSub(Ranger, "Gloom Stalker", 3, "Dread Ambusher", "On your first weapon hit after a minute without striking, deal 10 extra damage if you are in darkness. The bonus rises to 20 at Ranger 11.");
        TypedSub(Ranger, "Gloom Stalker", 3, "Umbral Sight", "Ignore penalties from poor lighting.");
        TypedSub(Ranger, "Gloom Stalker", 7, "Iron Mind", "Gain proficiency in Wisdom saving throws. An existing proficiency applies only once.");
        Sub(Ranger, "Gloom Stalker", 11, "Stalker's Flurry", "Recover sooner between bursts and swings.", "RangedCooldownFactor", -15, "MeleeCooldownFactor", -10);
        TypedSub(Ranger, "Gloom Stalker", 15, "Shadowy Dodge", "Every 6 seconds, halve a hostile attacker’s hit of at least 12 damage.");

        TypedSub(Ranger, "Hunter", 3, "Hunter's Lore", "Inspect the health and known resistances of visible marked prey in the Hunter’s Mark tooltip.");
        TypedSub(Ranger, "Hunter", 3, "Hunter's Prey", "Hunter’s Mark adds another 3 damage against wounded prey.");
        TypedSub(Ranger, "Hunter", 7, "Defensive Tactics", "Choose Multiattack Defense or Escape the Horde.");
        TypedSub(Ranger, "Hunter", 11, "Superior Hunter's Prey", "Increase the bonus damage of either Hunter’s Prey choice from 3 to 6.");
        Sub(Ranger, "Hunter", 15, "Superior Hunter's Defense", "Take half weapon damage from your marked prey. Staggers are 25% shorter.", "StaggerDurationFactor", -25);


        Subclasses(Paladin, "Oath of Devotion", "Oath of Glory", "Oath of the Ancients", "Oath of Vengeance", "Oath of the Noble Genies");
        foreach (string oath in new[] { "Oath of Devotion", "Oath of Glory", "Oath of the Ancients", "Oath of Vengeance" })
            TypedSub(Paladin, oath, 3, "Oath Spells", "Your oath spells are always prepared at the Paladin levels shown in the class timeline. They do not count against your preparation limit.");
        MartialFeature(Paladin, 1, "Weapon Mastery", "Choose Slow, Topple, Push or Vex in the Martial tray. Any weapon can trigger your chosen effect once every 6 seconds. All classes share this mastery.");
        TypedSub(Paladin, "", 2, "Paladin's Smite", "Arm Smite for 30 seconds. Your next damaging melee weapon hit on a foe spends one rank 1 slot to deal 18 extra radiant damage, or 27 against Fiends and Undead.");
        MartialFeature(Paladin, 3, "Channel Divinity", "Spend a use to invoke your oath. Two uses, rising to three at level 11. Each returns after 6 colony hours.");
        TypedSub(Paladin, "", 5, "Faithful Steed", "Always prepare Find Steed. Once per colony day, call a spirit mount for free. With Giddy-Up, summon your Find Steed companion until dismissed or lost. Otherwise gain 35% movement speed and 50% carrying capacity for 24 hours.");
        TypedSub(Paladin, "", 6, "Aura of Protection", "While awake and ready, you and allies within 6 cells gain your Charisma modifier on saves (at least +1) and take 10% less attack damage. Only the strongest copy applies.");
        MartialFeature(Paladin, 9, "Abjure Foes", "Spend Channel Divinity to frighten visible foes within 8 cells for 5 seconds. Affect up to your Charisma modifier, minimum one. Wisdom negates.");
        TypedSub(Paladin, "", 10, "Aura of Courage", "You and allies in your aura resist fear automatically and gain 15% pain shock tolerance.");
        MartialFeature(Paladin, 11, "Radiant Strikes", "While enabled, deal 8 extra radiant damage on damaging melee weapon hits without spending a spell slot.");
        MartialFeature(Paladin, 14, "Restoring Touch", "Spend 5 Lay on Hands points to end one magical condition on yourself or an adjacent ally. Fear or charm takes priority, then blindness, then deafness. Shares the 6s cooldown.");
        TypedSub(Paladin, "", 18, "Aura Expansion", "Extend the reach of your passive auras from 6 to 12 cells.");

        TypedSub(Paladin, "Oath of Devotion", 3, "Sacred Weapon", "Spend Channel Divinity to bless your weapon for 30 seconds. Each point of your Charisma modifier (minimum 1) grants 10% melee and shooting accuracy and adds 2 radiant damage on a hit. Changing weapons ends the effect.");
        TypedSub(Paladin, "Oath of Devotion", 7, "Aura of Devotion", "You and allies in your aura ignore charm, recover from staggers 20% sooner and have a 20% lower mental break threshold.");
        TypedSub(Paladin, "Oath of Devotion", 15, "Smite of Protection", "Smite grants you and allies within 4 cells half damage from external attacks for 6 seconds.");
        TypedSub(Paladin, "Oath of Devotion", 20, "Holy Nimbus", "Once per day, deal 8 radiant damage each second to visible foes within 6 cells for 60 seconds.");

        TypedSub(Paladin, "Oath of Glory", 3, "Peerless Athlete", "Spend Channel Divinity to move 40% faster and carry twice as much for 30 seconds.");
        TypedSub(Paladin, "Oath of Glory", 7, "Aura of Alacrity", "You and allies in your aura move 12% faster.");
        TypedSub(Paladin, "Oath of Glory", 15, "Glorious Defense", "Every 6 seconds, reduce one direct hit against an ally within 6 cells by 35% plus 5 percentage points per Charisma modifier (minimum 40%, maximum 75%). Strike back for 12 radiant damage if adjacent to the attacker.");
        TypedSub(Paladin, "Oath of Glory", 20, "Living Legend", "Once per day for 60 seconds, gain +5 on saves, deal 60% more melee damage and reduce attack recovery time by 40%.");

        TypedSub(Paladin, "Oath of the Ancients", 3, "Nature's Wrath", "Spend Channel Divinity to restrain visible foes within 4 cells for 3 seconds. They cannot move, take −4 accuracy and have disadvantage on Dexterity saves. Strength negates.");
        TypedSub(Paladin, "Oath of the Ancients", 7, "Aura of Warding", "You and allies in your aura take half necrotic, psychic and radiant damage.");
        Sub(Paladin, "Oath of the Ancients", 15, "Undying Sentinel", "Once per day, prevent a fatal combat wound. Mend injuries faster and withstand greater pain.", "InjuryHealingFactor", 50, "PainShockThreshold", 15);
        TypedSub(Paladin, "Oath of the Ancients", 20, "Elder Champion", "Once per day for 60 seconds, heal 4 injury points each second and reduce melee recovery time by 40%.");

        TypedSub(Paladin, "Oath of Vengeance", 3, "Vow of Enmity", "Spend Channel Divinity to single out one foe within 12 cells. For 30 seconds your weapon hits deal 12 extra radiant damage to that foe. When it falls, the vow passes to the closest visible foe within 12 cells for the remaining duration.");
        TypedSub(Paladin, "Oath of Vengeance", 7, "Relentless Avenger", "After a weapon hit on your vowed foe, move 30% faster for 4 seconds while the same vow holds.");
        TypedSub(Paladin, "Oath of Vengeance", 15, "Soul of Vengeance", "While drafted and ready, use a reaction to make a melee attack when your vowed foe attacks within reach. Shares the 6-second reaction cooldown.");
        TypedSub(Paladin, "Oath of Vengeance", 20, "Avenging Angel", "Once per day for 60 seconds, move 80% faster, deal 50% more melee damage and take 35% less damage.");
    }
}
