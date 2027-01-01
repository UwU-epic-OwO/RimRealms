using C=RimDND.PathClass;
namespace RimDND;

public static partial class ClassCatalog
{
    static void ExpansionWizard(){
        TypedSub(C.Wizard,"Conjurer",3,"Conjuration Savant","Conjuration spells take 25% less time to cast. At level 3, copy two rank 1–2 spells of this school for free. Copy one more at each odd Wizard level from 5 to 17. Prepare them normally.");
        TypedSub(C.Wizard,"Conjurer",3,"Benign Transposition","Teleport to a clear cell or trade places with a willing ally in sight within 12 cells. Two uses per day.");
        TypedSub(C.Wizard,"Conjurer",6,"Distant Transposition","Transposition reaches 24 cells. Summoned beasts, constructs, celestials, fiends and aberrations gain 30 temporary HP.");
        TypedSub(C.Wizard,"Conjurer",10,"Focused Conjuration","Damage cannot break concentration on Conjuration spells.");
        TypedSub(C.Wizard,"Conjurer",14,"Splintered Summons","Once per day, call a second spirit alongside a new beast, construct, celestial, fiend or aberration. The echo lasts one hour and holds no slot.");
        TypedSub(C.Wizard,"Enchanter",3,"Enchantment Savant","Enchantment spells take 25% less time to cast. At level 3, copy two rank 1–2 spells of this school for free. Copy one more at each odd Wizard level from 5 to 17. Prepare them normally.");
        TypedSub(C.Wizard,"Enchanter",3,"Hypnotic Gaze","Charm a hostile creature within 5 cells for 6 seconds on a failed Wisdom save. Two uses per day.");
        TypedSub(C.Wizard,"Enchanter",6,"Split Enchantment","Single-target Enchantment control spells also affect a second eligible enemy within 4 cells of the first. Each saves separately.");
        TypedSub(C.Wizard,"Enchanter",10,"Instinctive Charm","Once per day, try to charm an attacker within 12 cells to foil a hit of 12 or more damage. Casting a ranked Enchantment restores this reaction.");
        TypedSub(C.Wizard,"Enchanter",14,"Lingering Trance","Hypnotic Gaze lasts 12 seconds. Enchantment control spells last 50% longer. Neither changes faction or recruitment status.");
        TypedSub(C.Wizard,"Necromancer",3,"Necromancy Savant","Necromancy spells take 25% less time to cast. At level 3, copy two rank 1–2 spells of this school for free. Copy one more at each odd Wizard level from 5 to 17. Prepare them normally.");
        TypedSub(C.Wizard,"Necromancer",3,"Necromantic Tether","Resist necrotic damage. Casting a ranked Necromancy spell mends 5 injury points per rank on allied undead within 12 cells.");
        TypedSub(C.Wizard,"Necromancer",6,"Undead Thralls","Always prepare Animate Dead. Cast it without a slot once per day unless sustaining it. Your newly raised dead gain 20 temporary HP.");
        TypedSub(C.Wizard,"Necromancer",10,"Harvest Undead","Dismiss one of your own bound dead within 12 cells to heal up to 40 points of fresh injuries. Its gear drops and the corpse remains.");
        TypedSub(C.Wizard,"Necromancer",14,"Death’s Master","Your newly raised dead gain 45 temporary HP instead. When slain, they deal 24 necrotic damage to enemies within 4 cells. Dismissal never triggers this burst.");
        TypedSub(C.Wizard,"Transmuter",3,"Transmutation Savant","Transmutation spells take 25% less time to cast. At level 3, copy two rank 1–2 spells of this school for free. Copy one more at each odd Wizard level from 5 to 17. Prepare them normally. Always prepare Alter Self and cast it without a slot once per day.");
        TypedSub(C.Wizard,"Transmuter",3,"Transmuter’s Stone","Gain Constitution save proficiency. Choose 30% faster movement or one damage resistance. Retune the stone after 6 seconds.");
        TypedSub(C.Wizard,"Transmuter",6,"Mutable Form","Ranked Transmutation spells grant you 12 temporary HP for 30 seconds.");
        TypedSub(C.Wizard,"Transmuter",10,"Shapechanger","Always prepare Polymorph and cast it without a slot once per day. Retuning your stone is now instant.");
        TypedSub(C.Wizard,"Transmuter",14,"Master Transmuter","Once per day, restore up to 80 points of fresh injuries to a living ally within 6 cells. Implants and missing parts are untouched.");
        TypedSub(C.Wizard,"Bladesinger",3,"Bladesong","With a melee weapon, no torso armor and no physical shield, sing for 30 seconds. Gain 35% speed, 25% melee accuracy and your Intelligence modifier on concentration saves. Each point of that modifier (minimum 1) adds 1 melee dodge rating and 2 percentage points of ranged evasion.");
        TypedSub(C.Wizard,"Bladesinger",6,"Spellweaving","During Bladesong, casting a spell empowers your next melee hit within 6 seconds with 10 extra damage.");
        TypedSub(C.Wizard,"Bladesinger",10,"Song of Defense","During Bladesong, spend your lowest available shared spell slot to prevent 10 damage per rank from a hit of 18 or more. Toggle in Reactions. Six-second cooldown.");
        TypedSub(C.Wizard,"Bladesinger",14,"Song of Victory","During Bladesong, melee hits deal twice your Intelligence modifier in extra damage, with a minimum of 2.");
    }
    static void ExpansionDivine(){
        TypedSub(C.Bard, "College of the Moon", 3, "Lunar Repertoire", "Choose one Druid cantrip. At Bard level 6, also gain Moonbeam. Both are always prepared.");
        TypedSub(C.Bard, "College of the Moon", 3, "Moonlit March", "Spend 1 Inspiration. Visible classed allies within 6 cells gain temporary HP equal to your Inspiration die size for 12s and move 40% faster for 6s.");
        TypedSub(C.Bard, "College of the Moon", 6, "Waxing Moon", "Moonlit March heals up to 6 injury points per ally.");
        TypedSub(C.Bard, "College of the Moon", 14, "Moonlit Doubles", "Moonlit March gives allies without Mirror Image one double for 12s to intercept the next direct hit.");
        TypedSub(C.Bard, "College of Spirits", 3, "Guiding Whispers", "Always prepare Guidance. At Bard level 6, always prepare Spirit Guardians and cast it at rank 3 without a slot once every 24 hours.");
        TypedSub(C.Bard, "College of Spirits", 3, "Tale of the Healer", "Spend 1 Inspiration to heal a visible wounded ally within 12 cells for twice your Inspiration die size.");
        TypedSub(C.Bard, "College of Spirits", 3, "Tale of the Avenger", "Spend 1 Inspiration to deal twice your Inspiration die size in radiant damage to a visible enemy within 12 cells. Wisdom halves damage.");
        TypedSub(C.Bard, "College of Spirits", 6, "Spiritual Focus", "Both tales add 6 points to healing or damage before saves.");
        TypedSub(C.Bard, "College of Spirits", 14, "Mystical Connection", "The Healer also grants 12 temporary HP for 30s. The Avenger marks the foe for 10s, increasing the next direct hit by 50%.");
        TypedSub(C.Cleric, "Knowledge", 3, "Knowledge Domain Spells", "Always prepare 15 spells as you advance, including Command, Comprehend Languages, Detect Magic. See the class timeline for each unlock.");
        TypedSub(C.Cleric, "Knowledge", 3, "Knowledge of the Ages", "Spend 1 Channel Divinity to grant Guidance to visible classed allies within 8 cells. Work speed increases by 25% for 1 game hour.");
        TypedSub(C.Cleric, "Knowledge", 6, "Shared Insight", "Knowledge of the Ages also grants Bless for 30s.");
        TypedSub(C.Cleric, "Knowledge", 17, "Visions of the Past", "Knowledge of the Ages reaches 16 cells and its Guidance lasts 4 game hours.");
        TypedSub(C.Cleric, "Grave", 3, "Grave Domain Spells", "Always prepare 11 spells as you advance, including Detect Evil and Good, False Life, Gentle Repose. See the class timeline for each unlock.");
        TypedSub(C.Cleric, "Grave", 3, "Path to the Grave", "Spend 1 Channel Divinity to mark a visible enemy within 12 cells for 10s. The next direct hit deals 50% more damage. Does not stack with Guiding Bolt.");
        TypedSub(C.Cleric, "Grave", 6, "Sentinel at Death’s Door", "Once every 12s, halve a direct hostile hit of at least 16 damage against you.");
        TypedSub(C.Cleric, "Grave", 17, "Keeper of Souls", "Path to the Grave also heals up to 17 injury points on the most severely wounded visible ally within 12 cells.");
        TypedSub(C.Cleric, "Arcana", 3, "Arcana Domain Spells", "Always prepare 10 spells as you advance, including Detect Magic, Magic Missile, Magic Weapon. See the class timeline for each unlock. Also choose two Wizard cantrips to keep prepared.");
        TypedSub(C.Cleric, "Arcana", 3, "Arcane Abjuration", "Spend 1 Channel Divinity to silence a visible enemy within 12 cells for 6s. Summons and otherworldly creatures are also stunned for 3s. Wisdom negates both effects.");
        TypedSub(C.Cleric, "Arcana", 6, "Unbinding Word", "Arcane Abjuration works while silenced. Even on a successful save it clears personal silence from you and visible classed allies within 6 cells. Silence spheres remain.");
        TypedSub(C.Cleric, "Arcana", 17, "Arcane Mastery", "Choose one Wizard spell of each rank from 6 through 9. They are always prepared as Cleric spells. Arcane Abjuration also deals 24 radiant damage, halved on a successful save.");
    }
    static void ExpansionMartial(){
        TypedSub(C.Fighter,"Banneret",3,"Rallying Cry","Second Wind also heals up to three wounded allies in sight within 8 cells for your Fighter level each.");
        Sub(C.Fighter,"Banneret",7,"Royal Envoy","Gain 20% social impact and 10% negotiation ability.","SocialImpact",20,"NegotiationAbility",10);
        TypedSub(C.Fighter,"Banneret",10,"Inspiring Surge","Action Surge also grants up to three visible allies within 8 cells 12 temporary HP for 30 seconds.");
        TypedSub(C.Fighter,"Banneret",15,"United Front","Rallying Cry and Inspiring Surge reach six allies within 12 cells.");
        TypedSub(C.Fighter,"Banneret",18,"Lasting Inspiration","Inspiring Surge grants 24 temporary HP and also protects you.");
        TypedSub(C.Fighter,"Arcane Archer",3,"Arcane Shot","Every 12 seconds, a ranged weapon hit adds 8 force damage and triggers one of six shots. Choose in Martial.");
        TypedSub(C.Fighter,"Arcane Archer",7,"Magic Arrow", "While Arcane Shot is ready and enabled, your direct ranged weapon hit also counts as force damage for resistances. Armor still applies.");
        TypedSub(C.Fighter,"Arcane Archer",10,"Seeking Burst","Bursting Shot can hit four additional foes instead of two.");
        TypedSub(C.Fighter,"Arcane Archer",15,"Ever-Ready Shot","Arcane Shot recharges in 6 seconds.");
        TypedSub(C.Fighter,"Arcane Archer",18,"Perfect Arcane Shot","All shots deal 16 force damage per target instead of 8.");
        TypedSub(C.Monk,"Warrior of the Mystic Arts",3,"Mystic Flurry","During Flurry of Blows, a melee hit adds 8 force damage every 4 seconds.");
        TypedSub(C.Monk,"Warrior of the Mystic Arts",3,"Distant Palm","Spend 2 Focus to strike a visible foe within 10 cells for 12 force damage. Knock it prone for 2 seconds on a failed Dexterity save. Recharges in 8 seconds.");
        TypedSub(C.Monk,"Warrior of the Mystic Arts",6,"Weave Guard","Starting Flurry of Blows grants 10 temporary HP for 12 seconds.");
        TypedSub(C.Monk,"Warrior of the Mystic Arts",11,"Echoing Palm","Mystic Flurry also strikes the nearest other visible enemy within 4 cells of the target.");
        TypedSub(C.Monk,"Warrior of the Mystic Arts",17,"Perfect Resonance","Mystic Flurry deals 16 force damage per target and Weave Guard grants 20 temporary HP.");
        TypedSub(C.Paladin,"Oath of the Noble Genies",3,"Genie Spells","Always prepare nine genie spells as you advance, including Chromatic Orb, Elementalism and Mirror Image.");
        TypedSub(C.Paladin,"Oath of the Noble Genies",3,"Efreeti's Gift","Spend Channel Divinity to add 8 fire damage to weapon hits for 30 seconds, at most once every 3 seconds.");
        TypedSub(C.Paladin,"Oath of the Noble Genies",7,"Aura of the Djinni","You and allies in your aura take half lightning and thunder damage.");
        TypedSub(C.Paladin,"Oath of the Noble Genies",15,"Dao's Shelter","Efreeti's Gift also grants you 20 temporary HP for 30 seconds.");
        TypedSub(C.Paladin,"Oath of the Noble Genies",20,"Marid Ascendant","Once per day for 60 seconds, move 50% faster and heal 3 injury points each second.");
        TypedSub(C.Ranger,"Winter Walker",3,"Winter Spells","Always prepare 5 spells as you advance, including Ice Knife, Hold Person, Remove Curse. See the class timeline for each unlock.");
        TypedSub(C.Ranger,"Winter Walker",3,"Rime Strike","Every 6 seconds, a weapon hit adds 6 cold damage and stops movement for 2 seconds. A Constitution save prevents the stop.");
        TypedSub(C.Ranger,"Winter Walker",7,"Winter Mantle","Take half cold damage.");
        TypedSub(C.Ranger,"Winter Walker",11,"Spreading Frost","Rime Strike deals 10 cold damage and also affects up to two other visible foes within 3 cells of the target.");
        TypedSub(C.Ranger,"Winter Walker",15,"Glacial Shell","Rime Strike grants you 10 temporary HP for 6 seconds.");
        TypedSub(C.Ranger,"Hollow Warden",3,"Hollow Spells","Always prepare 4 spells as you advance, including Alter Self, Phantom Steed, Dominate Beast. See the class timeline for each unlock.");
        TypedSub(C.Ranger,"Hollow Warden",3,"Hollow Hunger","Every 6 seconds, a weapon hit adds 6 necrotic damage and grants you 5 temporary HP for 12 seconds.");
        TypedSub(C.Ranger,"Hollow Warden",7,"Deathless Bark","Take half necrotic damage.");
        TypedSub(C.Ranger,"Hollow Warden",11,"Clutching Roots","Hollow Hunger deals 12 necrotic damage and restrains the target for 2 seconds on a failed Strength save.");
        TypedSub(C.Ranger,"Hollow Warden",15,"Renewing Husk","Hollow Hunger grants 12 temporary HP and heals 4 injury points.");
    }
    static void ExpansionOccult()
    {
        TypedSub(C.Rogue,"Scion of the Three",3,"Threefold Vow","Cycle your Sneak Attack blessing in Martial. Bhaal adds 4 damage, Bane stuns for 1 second on a failed Wisdom save, and Myrkul grants 6 temporary HP for 12 seconds.");
        TypedSub(C.Rogue,"Scion of the Three",9,"Blood Tithe","Sneak Attack against a foe below half health heals up to 4 injury points on you.");
        TypedSub(C.Rogue,"Scion of the Three",13,"Tyrant’s Decree","Double the effect of your chosen blessing.");
        TypedSub(C.Rogue,"Scion of the Three",17,"Unholy Trinity","All three blessings apply at double strength on every Sneak Attack.");
        TypedSub(C.Rogue,"Phantom",3,"Wails from the Grave","Sneak Attack also deals necrotic damage equal to 3 plus half your Rogue level rounded down to the nearest other visible foe within 5 cells of the victim.");
        TypedSub(C.Rogue,"Phantom",9,"Tokens of the Departed","Each wail grants you 8 temporary HP for 12 seconds.");
        TypedSub(C.Rogue,"Phantom",13,"Ghost Walk","Once a day, shake off hostile aim and halve direct attack damage for 20 seconds.");
        TypedSub(C.Rogue,"Phantom",17,"Death’s Friend","Sneak Attack adds 10 damage to the primary target even without another foe nearby.");
        TypedSub(C.Sorcerer,"Spellfire",3,"Spellfire Spells","Always prepare 10 spells as you advance, including Cure Wounds, Guiding Bolt, Lesser Restoration. See the class timeline for each unlock.");
        TypedSub(C.Sorcerer,"Spellfire",3,"Spellfire Flare","Store one spark per rank of a nonritual Sorcerer spell, up to 5. Spend all sparks to deal 6 radiant damage each to a visible foe within 18 cells.");
        TypedSub(C.Sorcerer,"Spellfire",6,"Restoring Flame","Each spark spent also heals up to 2 of your injury points.");
        TypedSub(C.Sorcerer,"Spellfire",14,"Overflowing Fire","You can hold up to 8 sparks.");
        TypedSub(C.Sorcerer,"Spellfire",18,"Crown of Spellfire","A flare also grants you 4 temporary HP per spark for 30 seconds.");
        TypedSub(C.Sorcerer,"Shadow",3,"Eyes of the Dark","Ignore personal darkness penalties. Always prepare 9 spells as you advance, including Bane, Darkness, Inflict Wounds. See the class timeline for each unlock.");
        TypedSub(C.Sorcerer,"Shadow",6,"Hound of Ill Omen","Twice a day, mark a visible foe within 18 cells for 12 seconds. Every 3 seconds it takes 5 necrotic damage, doubled while your summoned wolf is within 6 cells.");
        TypedSub(C.Sorcerer,"Shadow",14,"Cloak of Dusk","In darkness, direct attacks deal 25% less damage to you.");
        TypedSub(C.Sorcerer,"Shadow",18,"Umbral Hunger","Each pulse of the mark heals up to 4 of your injury points.");
        TypedSub(C.Warlock,"Undead",3,"Undead Spells","Always prepare 9 spells as you advance, including Bane, Blindness/Deafness, Phantasmal Force. See the class timeline for each unlock.");
        TypedSub(C.Warlock,"Undead",3,"Form of Dread","Twice a day, gain 10 temporary HP for 30 seconds. During that time an attacker within 18 cells must pass a Wisdom save or be stunned for 2 seconds on a direct hit. Triggers every 6 seconds at most.");
        TypedSub(C.Warlock,"Undead",6,"Grave Touched","Form of Dread grants additional temporary HP equal to your Warlock level.");
        TypedSub(C.Warlock,"Undead",10,"Necrotic Husk","Form of Dread reduces direct attack damage by 30%.");
        TypedSub(C.Warlock,"Undead",14,"Spirit Projection","While in Form of Dread, each nonritual Warlock spell of rank 1 or higher heals up to 10 of your injury points.");
        TypedSub(C.Warlock,"Vestige",3,"Vestige Spells","Choose Life, Light, Trickery or War. Always prepare its ten domain spells as your Warlock level rises. They use Charisma.");
        TypedSub(C.Warlock,"Vestige",3,"Relic Bearer","Twice a day, grant a visible ally within 18 cells 8 temporary HP plus your Warlock level for 30 seconds. You may choose yourself.");
        TypedSub(C.Warlock,"Vestige",6,"Echo of Divinity","Relic Bearer also heals up to 8 injury points on its target.");
        TypedSub(C.Warlock,"Vestige",10,"Shared Sanctuary","Protecting another pawn with Relic Bearer also grants you 15 temporary HP for 30 seconds.");
        TypedSub(C.Warlock,"Vestige",14,"Rekindled Faith","Relic Bearer gains a third daily use and heals up to 20 injury points.");
    }
}
