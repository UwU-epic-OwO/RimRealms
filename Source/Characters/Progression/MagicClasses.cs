using static RimDND.PathClass;

namespace RimDND;

public static partial class ClassCatalog
{
    static void ArtificerFeatures()
    {
        Subclasses(Artificer,"Alchemist","Armorer","Artillerist","Battle Smith");
        TypedSub(Artificer,"",1,"Practical Magic","Mending is always available. Choose another cantrip and prepare Artificer spells using Intelligence.");
        TypedSub(Artificer,"",2,"Efficient Work","Select a production bench and choose Tune. One recipe gains +25% work speed for six completions. Requires Crafting 4, 5 steel and 500 work.");
        TypedSub(Artificer,"",3,"Ingenuity","Spend charges on field actions. Each charge returns after 6 hours. Gain one more charge at levels 7, 11, 15 and 19.");
        TypedSub(Artificer,"Alchemist",3,"Specialist Spells","Always prepare 10 spells as you advance, including Healing Word, Ray of Sickness, Flaming Sphere. See the class timeline for each unlock.");
        TypedSub(Artificer,"Armorer",3,"Specialist Spells","Always prepare 10 spells as you advance, including Magic Missile, Thunderwave, Mirror Image. See the class timeline for each unlock.");
        TypedSub(Artificer,"Artillerist",3,"Specialist Spells","Always prepare 10 spells as you advance, including Shield, Thunderwave, Scorching Ray. See the class timeline for each unlock.");
        TypedSub(Artificer,"Battle Smith",3,"Specialist Spells","Always prepare 8 spells as you advance, including Heroism, Shield, Shining Smite. See the class timeline for each unlock.");
        TypedSub(Artificer,"Alchemist",3,"Local Extraction","Tune a drug lab to save one herbal medicine on each of six local medicine bills. Restorative Mist heals a nearby ally.");
        TypedSub(Artificer,"Armorer",3,"Thermal Fit","Tune apparel for +25% heat or cold insulation, up to 6 °C. Brace grants temporary hit points to an ally.");
        TypedSub(Artificer,"Artillerist",3,"Reinforced Housing","Tune a turret to take 20% less damage. Use a force blast to strike an enemy.");
        TypedSub(Artificer,"Battle Smith",3,"Endurance","Tune a controlled mech to reduce energy use while working by 15%. Arc Jolt can shield an ally.");
        TypedSub(Artificer,"Alchemist",5,"Field Pharmacist","Tend speed +33.3% when using medicine. Alchemical Savant adds your INT modifier to the first healing, acid or fire target of an Artificer spell.");
        TypedSub(Artificer,"Armorer",5,"In-place Repair","Select a wearer to repair a garment up to 80% durability for 3 cloth or steel. Tune sharp or blunt protection. Gain Extra Attack.");
        TypedSub(Artificer,"Artillerist",5,"Quick Service","Turret repair and barrel service speed +42.9%. Arcane Firearm adds 2 + INT modifier to the first direct Artificer spell hit. Anomaly unlocks Field Deployment after Turret pack research.");
        TypedSub(Artificer,"Battle Smith",5,"Repair Preparation","Prepare a controlled mech for its next authorized repair, granting +25% repair speed. Tune hauling capacity or combat protection. Gain Extra Attack.");
        TypedSub(Artificer,"Armorer",9,"Reinforced Seams","Tune routine wear or ease an armor movement penalty. Brace also grants you half the protection when used on another ally.");
        TypedSub(Artificer,"Artillerist",9,"Standby","Tune idle power consumption or burst cooldown. Focused Discharge targets one enemy within 12 cells.");
        TypedSub(Artificer,"Battle Smith",9,"Overdrive","Tune a work mech for +25% work speed and +40% working energy use, or accelerate charging. Relay Arc Jolt through a controlled combat mech within 8 cells.");
        TypedSub(Artificer,"Alchemist",15,"Hospital Priority","Set one tuned medicine bill to renew below its stock target. Restorative Mist also tends one bleeding wound on the primary patient.");
        TypedSub(Artificer,"Armorer",15,"Fit the Crew","Select a tailoring bench to queue fittings by garment type. Brace can protect up to three allies.");
        TypedSub(Artificer,"Artillerist",15,"Battery Service","Select installed turrets to queue individual adjustments. A discharge grants the nearest active tuned turret within 8 cells −25% cooldown for one burst.");
        TypedSub(Artificer,"Battle Smith",15,"Service at Recharge","Enable paid renewals on a recharger. Arc Jolt grants 10 + INT modifier temporary HP and deals the same lightning damage with one charge.");
        TypedSub(Artificer,"",6,"Teach the Shift","A crafter with Crafting 4 can renew each of your new adjustments once at full cost.");
        TypedSub(Artificer,"Alchemist",9,"Continuous Run","Tune one drug lab recipe for +42.9% work speed after the first consecutive batch, for up to 12 completions.");
        TypedSub(Artificer,"",10,"Lasting Work","New adjustments last 50% longer.");
        TypedSub(Artificer,"",7,"Flash of Genius","Enable the reaction to help a nearby ally pass a hostile spell save at the cost of one Ingenuity.");
        TypedSub(Artificer,"Artillerist",5,"Overpressure","Tune a compatible turret for +15% direct projectile damage for 120 launches.");
        TypedSub(Artificer,"",11,"Spell-Storing Item","Store one prepared spell in a weapon or garment for 24 hours. The wearer can release it once. At level 18 keep two items charged.");
        TypedSub(Artificer,"",20,"Last Reserve","Sacrifice a stored spell as a reaction to block up to 20 damage from a direct hostile hit of at least 15.");
        TypedSub(Artificer,"",14,"Refit","Change a compatible adjustment for 250 work. Keep the same proportion of service.");
        TypedSub(Artificer,"",20,"Masterwork","Designate one new adjustment for repeated renewal at full cost.");
        TypedSub(Artificer,"",18,"Enduring Work","New adjustments last twice as long as the basic setup.");
    }
    static void MagicClasses()
    {
        Subclasses(Wizard, "Abjuration", "Divination", "Evocation", "Illusion", "Conjurer", "Enchanter", "Necromancer", "Transmuter", "Bladesinger");
        Add(Wizard, 1, "Ritual Adept", "Unseen Servant hauls and cleans indefinitely. Cast rituals without a spell slot.");
        features[Wizard][^1].Reserved=false;
        Add(Wizard, 2, "Scholar", "Extract more research from each session.", "ResearchSpeed", 15);
        TypedSub(Wizard, "", 5, "Memorize Spell", "While undrafted, learn every new spell shown by the current filters. Preparing them still uses your class allowance.");
        TypedSub(Wizard, "", 18, "Spell Mastery", "Choose a rank 1 and a rank 2 Wizard spell. Both are always prepared and cost no slots at their base ranks.");
        TypedSub(Wizard, "", 20, "Signature Spells", "Choose two rank 3 Wizard spells. Both are always prepared. Each has one free casting that returns after six hours.");

        TypedSub(Wizard, "Abjuration", 3, "Abjuration Savant", "Abjuration spells take 25% less time to cast. At level 3, copy two rank 1–2 spells of this school for free. Copy one more at each odd Wizard level from 5 to 17. Prepare them normally.");
        TypedSub(Wizard, "Abjuration", 3, "Arcane Ward", "Each rank of an Abjuration spell adds 12 points to your ward against direct hits. The ward holds up to four times your Wizard level plus twice your Intelligence modifier (minimum modifier +1).");
        TypedSub(Wizard, "Abjuration", 6, "Projected Ward", "Your ward also shields members of your faction within four cells. Pause automation to keep it for yourself.");
        TypedSub(Wizard, "Abjuration", 10, "Spell Breaker", "You can cast Shield while silenced. It clears personal silence but leaves silence spheres intact.");
        TypedSub(Wizard, "Abjuration", 14, "Spell Resistance", "Halve spell damage. Roll twice on saving throws against spells and use the higher die.");

        TypedSub(Wizard, "Divination", 3, "Divination Savant", "Divination spells and spells that require a saving throw take 25% less time to cast. This reduction applies only once. At level 3, copy two rank 1–2 spells of this school for free. Copy one more at each odd Wizard level from 5 to 17. Prepare them normally.");
        TypedSub(Wizard, "Divination", 3, "Portent", "Automatically reroll a failed saving throw. Each of your two uses returns after 24 hours.");
        TypedSub(Wizard, "Divination", 6, "Expert Divination", "Foresee the moment to bind your opponent. Cast Hold Person without a slot once every six hours.");
        TypedSub(Wizard, "Divination", 10, "Third Eye", "For 60 seconds, see through disguises and reveal hidden creatures in sight within 16 cells every 6 seconds. Once per day.");
        TypedSub(Wizard, "Divination", 14, "Greater Portent", "Gain a third use of Portent.");

        TypedSub(Wizard, "Evocation", 3, "Evocation Savant", "Evocation spells take 25% less time to cast. At level 3, copy two rank 1–2 spells of this school for free. Copy one more at each odd Wizard level from 5 to 17. Prepare them normally.");
        TypedSub(Wizard, "Evocation", 3, "Potent Cantrip", "Each Fire Bolt and each beam of Scorching Ray deals 2 extra damage.");
        TypedSub(Wizard, "Evocation", 6, "Sculpt Spells", "Fire Bolt, Scorching Ray and area evocations spare pawns of your faction on direct impact. Fires can still spread.");
        TypedSub(Wizard, "Evocation", 10, "Empowered Evocation", "Fire Bolt and each beam of Scorching Ray gain your Intelligence modifier as bonus damage (minimum +2). This replaces Potent Cantrip’s +2. Fire Bolt keeps its usual casting modifier.");
        TypedSub(Wizard, "Evocation", 14, "Overchannel", "For 12 seconds, your fire projectiles deal 12 extra damage each. The first use each day is safe. Further uses inflict 8 more injury points each time. Enable risky uses to continue.");

        TypedSub(Wizard, "Illusion", 3, "Illusion Savant", "Illusion spells take 25% less time to cast. At level 3, copy two rank 1–2 spells of this school for free. Copy one more at each odd Wizard level from 5 to 17. Prepare them normally.");
        TypedSub(Wizard, "Illusion", 3, "Improved Illusions", "Mirror Image lasts 40 seconds instead of 20.");
        TypedSub(Wizard, "Illusion", 6, "Phantasmal Creatures", "Summoning a fey also creates two illusory doubles for 20 seconds.");
        TypedSub(Wizard, "Illusion", 10, "Illusory Double", "When no images remain, automatically negate a direct hit of at least 15 damage once per day.");
        TypedSub(Wizard, "Illusion", 14, "Illusory Reality", "Once a day, conjure a destructible barricade within 12 cells for 30 seconds.");

        Subclasses(Warlock, "Archfey", "Celestial", "Fiend", "Great Old One", "Undead", "Vestige");
        TypedSub(Warlock, "", 1, "Pact Magic", "Cast Warlock spells with separate Pact slots. Each slot returns after six colony hours once rested.");
        Add(Warlock, 1, "Eldritch Invocations", "Read faster and exert more social influence.", "ReadingSpeed", 15, "SocialImpact", 10);
        Add(Warlock, 2, "Field Invocations", "Stalk prey more quietly and spring fewer traps.", "HuntingStealth", 15, "PawnTrapSpringChance", -10);
        TypedSub(Warlock, "", 2, "Magical Cunning", "Restore half your Pact capacity, rounded up, once per 24 colony hours.");
        Add(Warlock, 5, "Further Invocations", "Carry heavier loads and strike harder.", "CarryingCapacity", 15, "MeleeFlat", 4);
        Add(Warlock, 7, "Eldritch Insight", "Learn faster from experience.", "GlobalLearningFactor", 12);
        Add(Warlock, 9, "Invocations of Insight", "Gain insight at the bench and bargaining table.", "ResearchSpeed", 18, "NegotiationAbility", 15);
        TypedSub(Warlock, "", 9, "Contact Patron", "Raise your spell save DC by 2 for 30 seconds once per day.");
        TypedSub(Warlock, "", 11, "Mystic Arcanum VI", "Choose one rank 6 Warlock spell. Cast it once every 24 colony hours using its own Arcanum.");
        Add(Warlock, 12, "Deepened Invocations", "Recover faster between attacks.", "MeleeCooldownFactor", -10, "RangedCooldownFactor", -10);
        TypedSub(Warlock, "", 13, "Mystic Arcanum VII", "Choose one rank 7 Warlock spell. Cast it once every 24 colony hours using its own Arcanum.");
        TypedSub(Warlock, "", 15, "Mystic Arcanum VIII", "Choose one rank 8 Warlock spell. Cast it once every 24 colony hours using its own Arcanum.");
        Add(Warlock, 15, "Protective Invocations", "Choose Eldritch Armor or Deathless Flesh.");
        TypedSub(Warlock, "", 17, "Mystic Arcanum IX", "Choose one rank 9 Warlock spell. Cast it once every 24 colony hours using its own Arcanum.");
        Add(Warlock, 18, "Final Invocation", "Shrug off pain and recover quickly from stagger.", "PainShockThreshold", 18, "StaggerDurationFactor", -30);
        TypedSub(Warlock, "", 20, "Eldritch Master", "Magical Cunning restores every spent Pact slot.");

        TypedSub(Warlock, "Archfey", 3, "Archfey Spells", "Always prepare 11 spells as you advance, including Calm Emotions, Faerie Fire, Misty Step. See the class timeline for each unlock.");
        TypedSub(Warlock, "Archfey", 3, "Steps of the Fey", "Cast Misty Step free once per positive Charisma modifier point each day, minimum one. Gain 8 temporary HP for 30 seconds after each step.");
        TypedSub(Warlock, "Archfey", 6, "Misty Escape", "A direct hit opens a 10-second window for one free Misty Step.");
        TypedSub(Warlock, "Archfey", 10, "Beguiling Defenses", "Once a day, halve a heavy hostile blow, reflect the prevented damage as psychic harm and blink up to 8 cells away.");
        TypedSub(Warlock, "Archfey", 14, "Bewitching Magic", "Hold Person or Mirror Image grants one free Misty Step within 10 seconds.");

        TypedSub(Warlock, "Celestial", 3, "Celestial Spells", "Always prepare 12 spells as you advance, including Aid, Cure Wounds, Guiding Bolt. See the class timeline for each unlock.");
        TypedSub(Warlock, "Celestial", 6, "Radiant Soul", "Halve radiant damage. Add your positive Charisma modifier to each fire or radiant spell hit, including every ray and ongoing damage pulse.");
        Sub(Warlock, "Celestial", 10, "Celestial Resilience", "When you cast a ranked Warlock spell, gain temporary HP equal to your Warlock level plus your Charisma modifier (minimum 1) for 30 seconds. Heal faster and withstand more pain.", "InjuryHealingFactor", 30, "PainShockThreshold", 12);
        TypedSub(Warlock, "Celestial", 14, "Searing Vengeance", "Once per day, heal up to 40 injury points when you or an ally within 12 cells falls in battle.");

        TypedSub(Warlock, "Fiend", 3, "Fiend Spells", "Always prepare 10 spells as you advance, including Burning Hands, Command, Scorching Ray. See the class timeline for each unlock.");
        TypedSub(Warlock, "Fiend", 3, "Dark One's Blessing", "When you defeat a foe or an enemy falls within 12 cells, gain temporary HP equal to your Warlock level plus your Charisma modifier (minimum +1) for 30 seconds.");
        TypedSub(Warlock, "Fiend", 6, "Dark One's Own Luck", "Automatically add 1d10 to a failed save once per Charisma modifier point per day, minimum one.");
        TypedSub(Warlock, "Fiend", 10, "Fiendish Resilience", "Halve piercing damage, including bullets.");
        TypedSub(Warlock, "Fiend", 14, "Hurl Through Hell", "Once daily, deal 30 psychic damage and stun a foe for 3 seconds.");

        TypedSub(Warlock, "Great Old One", 3, "Great Old One Spells", "Always prepare 9 spells as you advance, including Detect Thoughts, Dissonant Whispers, Phantasmal Force. See the class timeline for each unlock.");
        TypedSub(Warlock, "Great Old One", 3, "Awakened Mind", "Once per day, deal 10 psychic damage and link your mind to the target for 30 seconds.");
        TypedSub(Warlock, "Great Old One", 3, "Psychic Spells", "Cast Hold Person and Mirror Image mentally. Chill Touch, Vampiric Touch and Blight deal psychic damage.");
        TypedSub(Warlock, "Great Old One", 6, "Clairvoyant Combatant", "Take 25% less direct damage from the foe linked by Awakened Mind.");
        Sub(Warlock, "Great Old One", 10, "Thought Shield", "Halve psychic damage, lower the break threshold and tolerate more pain.", "MentalBreakThreshold", -22, "PainShockThreshold", 10);
        TypedSub(Warlock, "Great Old One", 10, "Eldritch Hex", "Increase the initial save DC against your spells by 2 for the linked foe.");
        TypedSub(Warlock, "Great Old One", 14, "Create Thrall", "When your summoned Aberration is on the map, Awakened Mind heals it for 20 injury points and deals 24 psychic damage instead of 10.");

        Subclasses(Sorcerer, "Aberrant", "Clockwork", "Draconic", "Wild Magic", "Spellfire", "Shadow");
        TypedSub(Sorcerer, "", 1, "Innate Sorcery", "For 30 seconds, raise spell save DCs by 2 and fire projectile damage by 4. Two uses per day.");
        TypedSub(Sorcerer, "", 2, "Font of Magic", "Gain one sorcery point per Sorcerer level. Spend rank + 1 points to recover the highest affordable spent slot up to rank 5.");
        TypedSub(Sorcerer, "", 2, "Metamagic", "Right-click a spell to quicken it, raise its save DC or target a second foe. Each modifier costs 2 sorcery points on release.");
        TypedSub(Sorcerer, "", 5, "Sorcerous Restoration", "Each used sorcery point now returns after six hours.");
        TypedSub(Sorcerer, "", 10, "Expanded Metamagic", "Learn your remaining Metamagic option. Right-click a spell to choose modifiers.");
        TypedSub(Sorcerer, "", 7, "Sorcery Incarnate", "Combine two different Metamagic options on one spell.");
        TypedSub(Sorcerer, "", 10, "Quickened Mastery", "Quickened Spell now triples casting speed.");
        TypedSub(Sorcerer, "", 17, "Heightened Mastery", "Heightened Spell now adds 4 to spell save DCs.");
        TypedSub(Sorcerer, "", 20, "Arcane Apotheosis", "During Innate Sorcery, both Metamagic abilities cost no points.");

        TypedSub(Sorcerer, "Aberrant", 3, "Aberrant Spells", "Always prepare 9 spells as you advance, including Calm Emotions, Detect Thoughts, Dissonant Whispers. See the class timeline for each unlock.");
        TypedSub(Sorcerer, "Aberrant", 3, "Telepathic Speech", "Share a moment of joy with an ally within 12 cells. The less happy of you gains 6 mood for 30 seconds. Recharges in 30 seconds.");
        TypedSub(Sorcerer, "Aberrant", 6, "Psionic Sorcery", "When out of slots of the required rank, cast a ranked Aberrant gift at base rank for one sorcery point per spell rank.");
        Sub(Sorcerer, "Aberrant", 6, "Psychic Defenses", "Halve psychic damage, lower the break threshold and raise pain tolerance.", "MentalBreakThreshold", -18, "PainShockThreshold", 10);
        TypedSub(Sorcerer, "Aberrant", 14, "Revelation in Flesh", "Spend one sorcery point to double movement speed and halve stagger duration for 30 seconds.");
        TypedSub(Sorcerer, "Aberrant", 18, "Warping Implosion", "Blast visible enemies within seven cells for 45 blunt damage once per day. A Strength save halves damage.");

        TypedSub(Sorcerer, "Clockwork", 3, "Clockwork Spells", "Always prepare 10 spells as you advance, including Aid, Alarm, Lesser Restoration. See the class timeline for each unlock.");
        TypedSub(Sorcerer, "Clockwork", 3, "Restore Balance", "Use your reaction to raise a failed saving die to 10 if that saves you or a visible ally within 10 cells. Gain one use per proficiency bonus point every 24 hours.");
        TypedSub(Sorcerer, "Clockwork", 6, "Bastion of Law", "Spend two sorcery points to ward yourself against 50 direct damage.");
        TypedSub(Sorcerer, "Clockwork", 14, "Trance of Order", "Once per day, treat saving throw rolls below 10 as 10 for 30 seconds.");
        TypedSub(Sorcerer, "Clockwork", 18, "Clockwork Cavalcade", "Once per day, mend up to 40 injury points on each visible friendly colonist within five cells or repair 100 HP on nearby equipment and buildings.");

        TypedSub(Sorcerer, "Draconic", 3, "Draconic Spells", "Always prepare 10 spells as you advance, including Alter Self, Chromatic Orb, Command. See the class timeline for each unlock.");
        TypedSub(Sorcerer, "Draconic", 6, "Elemental Affinity", "Halve damage of your ancestral type. Add your positive Charisma modifier to each spell hit of that type, including every ray and ongoing damage pulse.");
        TypedSub(Sorcerer, "Draconic", 14, "Dragon Wings", "While drafted, fly up to 18 cells across open ground. Roofs and walls block flight. Shares a 6-second cooldown with other leaps.");
        TypedSub(Sorcerer, "Draconic", 18, "Dragon Companion", "Summon Dragon also grants a draconic ward that absorbs 70 damage from direct hits.");

        TypedSub(Sorcerer, "Wild Magic", 3, "Tides of Chaos", "Once per day, reroll a failed save and keep the higher die.");
        TypedSub(Sorcerer, "Wild Magic", 3, "Wild Magic Surge", "Each ranked nonritual spell has a 20% chance to conjure two illusory doubles for 12 seconds, restore a sorcery point or erupt in flame that can harm allies.");
        TypedSub(Sorcerer, "Wild Magic", 6, "Bend Luck", "Enable this reaction to spend 1 Sorcery Point and add 1d4 when a visible ally within 10 cells fails a save by 4 or less.");
        TypedSub(Sorcerer, "Wild Magic", 14, "Controlled Chaos", "When you have spent sorcery points, a surge always restores one.");
        TypedSub(Sorcerer, "Wild Magic", 18, "Tamed Surge", "Wild Magic now surges on half your ranked nonritual casts.");

        Subclasses(Bard, "Dance", "Glamour", "Lore", "Valor", "College of the Moon", "College of Spirits");
        Add(Bard, 2, "Expertise", "Increase negotiation and social impact.", "NegotiationAbility", 12, "SocialImpact", 12);
        Add(Bard, 2, "Jack of All Trades", "Work faster across tasks.", "WorkSpeedGlobal", 5);
        TypedSub(Bard, "", 5, "Font of Inspiration", "Each use of Bardic Inspiration returns after 6 hours instead of 24.");
        Add(Bard, 7, "Countercharm", "Use your voice and reaction to reroll a failed Wisdom save for yourself or a visible ally within 10 cells. Keep the higher die. Lower your mental break threshold.", "MentalBreakThreshold", -15);
        Add(Bard, 9, "Expertise", "Improve negotiation and arrest success.", "NegotiationAbility", 15, "ArrestSuccessChance", 20);
        TypedSub(Bard, "", 10, "Magical Secrets", "Prepare eligible Wizard, Cleric and Druid spells at the appropriate Bard level.");
        Add(Bard, 18, "Superior Inspiration", "When you enter combat after 60 quiet seconds, recover enough Bardic Inspiration to reach two uses, up to capacity. Learn faster and recover rest faster.", "GlobalLearningFactor", 20, "RestRateMultiplier", 20);
        TypedSub(Bard, "", 20, "Words of Creation", "Heal each visible friendly colonist within 5 cells for up to 40 injury points once per 24 hours.");

        Sub(Bard, "Dance", 3, "Dazzling Footwork", "Move faster and shorten melee cooldown.", "MoveSpeed", 10, "MeleeCooldownFactor", -8);
        TypedSub(Bard, "Dance", 6, "Inspiring Movement", "On entering combat after a quiet minute, grant allies within 10 cells 40% extra movement speed for 6 seconds.");
        TypedSub(Bard, "Dance", 6, "Tandem Footwork", "When you grant Bardic Inspiration, you and your partner take 12% less time to aim for its duration.");
        Sub(Bard, "Dance", 14, "Leading Evasion", "You and allies in sight within 2 cells gain Evasion while able to act. On a Dexterity save for half damage, take none on success or half on failure.", "MoveSpeed", 12);

        TypedSub(Bard, "Glamour", 3, "Beguiling Magic", "While enabled, Hold Person and Mirror Image let you charm one engaged humanlike for 2 seconds. Wisdom negates.");
        TypedSub(Bard, "Glamour", 3, "Mantle of Inspiration", "Spend 1 Inspiration to grant nearby classed colonists temporary HP equal to twice your Inspiration die size and 40% more movement speed for 6 seconds.");
        TypedSub(Bard, "Glamour", 6, "Mantle of Majesty", "Charm a hostile humanlike into standing still for 2 seconds every 6 seconds for 20 seconds. Wisdom negates.");
        Sub(Bard, "Glamour", 14, "Unbreakable Majesty", "React to a direct hit of at least 12 damage from a visible foe within 12 cells. If it fails a Charisma save, the hit does no damage.", "MentalBreakThreshold", -20);

        TypedSub(Bard, "Lore", 3, "Cutting Words", "Use a reaction and 1 Inspiration to reduce a direct hostile hit against you or a visible ally within 12 cells by up to 12 damage.");
        TypedSub(Bard, "Lore", 3, "Bonus Proficiencies", "Choose an extra proficiency in the training ledger. Its benefits grow with your character level.");
        TypedSub(Bard, "Lore", 6, "Magical Discoveries", "Choose two different Cleric, Druid or Wizard spells up to your Bard spell rank, including cantrips. Both are always prepared as Bard spells.");
        TypedSub(Bard, "Lore", 14, "Peerless Skill", "Spend a reaction and a Bardic Inspiration die to improve your own failed save if the die could cover the difference.");

        TypedSub(Bard, "Valor", 3, "Combat Inspiration", "Your Bardic Inspiration adds 1d6 damage to each weapon hit before it expires. The die grows to d8 at Bard 5, d10 at 10 and d12 at 15.");
        Sub(Bard, "Valor", 3, "Martial Training", "Increase melee damage and shorten aim time.", "MeleeFlat", 4, "AimingDelayFactor", -10);
        TypedSub(Bard, "Valor", 14, "Battle Magic", "While enabled, make one extra melee attack against an engaged foe within 6 seconds of casting a ranked spell.");

        Subclasses(Cleric, "Life", "Light", "Trickery", "War", "Knowledge", "Grave", "Arcana");
        Add(Cleric, 1, "Divine Order", "Improve tend quality and social impact.", "MedicalTendQuality", 12, "SocialImpact", 10);
        MartialFeature(Cleric, 2, "Divine Spark", "Spend Channel Divinity to mend an ally or sear a foe within 12 cells. The effect grows at levels 7, 13 and 18.");
        MartialFeature(Cleric, 2, "Turn Undead", "Spend Channel Divinity to stun hostile shamblers, ghouls and bound dead within 8 cells for 6 seconds. Wisdom negates.");
        MartialFeature(Cleric, 5, "Sear Undead", "Turn Undead also deals 10 plus your Cleric level in radiant damage on a failed save.");
        MartialFeature(Cleric, 7, "Blessed Strikes", "Every 6 seconds, a weapon hit deals 8 extra radiant damage.");
        TypedSub(Cleric, "", 10, "Divine Intervention", "Invoke divine aid to cast your next Cleric spell up to rank 5 without a slot. Materials still apply. One use per day.");
        MartialFeature(Cleric, 14, "Improved Blessed Strikes", "Blessed Strikes now deals 16 extra radiant damage.");
        TypedSub(Cleric, "", 20, "Greater Divine Intervention", "Divine Intervention now covers every Cleric spell through rank 9.");

        TypedSub(Cleric, "Life", 3, "Life Domain Spells", "Always prepare 10 spells as you advance, including Aid, Bless, Cure Wounds. See the class timeline for each unlock.");
        features[Cleric][^1].Reserved=false;
        TypedSub(Cleric, "Life", 3, "Preserve Life", "Distribute 5 points of wound healing per Cleric level among allies within 8 cells, up to half health. Downed and bleeding allies come first.");
        Sub(Cleric, "Life", 3, "Disciple of Life", "Improve tend quality and surgery success.", "MedicalTendQuality", 15, "MedicalSurgerySuccessChance", 8);
        TypedSub(Cleric, "Life", 6, "Blessed Healer", "When a ranked healing spell closes another creature’s wounds, heal your own injuries by 2 plus the spell’s base rank, once per cast.");
        TypedSub(Cleric, "Life", 17, "Supreme Healing", "Direct healing spells restore 2 additional injury points per base spell rank to each target.");

        TypedSub(Cleric, "Light", 3, "Light Domain Spells", "Always prepare 10 spells as you advance, including Burning Hands, Faerie Fire, Scorching Ray. See the class timeline for each unlock.");
        features[Cleric][^1].Reserved=false;
        TypedSub(Cleric, "Light", 3, "Warding Flare", "Halve a visible hostile hit against you or an ally within 9 cells. Uses per day equal your Wisdom modifier, minimum one.");
        TypedSub(Cleric, "Light", 3, "Radiance of the Dawn", "Spend Channel Divinity to deal 12 plus your Cleric level in radiant damage to visible foes within 8 cells. Constitution halves.");
        TypedSub(Cleric, "Light", 6, "Improved Warding Flare", "Warding Flare also shields the target for 6 seconds. The ward absorbs 9 + your Wisdom modifier damage, minimum 1.");
        TypedSub(Cleric, "Light", 17, "Corona of Light", "Foes within 8 cells have disadvantage on saves against your fire and radiant spells.");

        TypedSub(Cleric, "Trickery", 3, "Trickery Domain Spells", "Always prepare 10 spells as you advance, including Charm Person, Disguise Self, Invisibility. See the class timeline for each unlock.");
        features[Cleric][^1].Reserved=false;
        TypedSub(Cleric, "Trickery", 3, "Blessing of the Trickster", "Bless yourself or one ally in sight within 10 cells for one colony hour. The blessing grants 20% more hunting stealth and 20% less chance to spring traps. Choosing a new target ends the previous blessing.");
        TypedSub(Cleric, "Trickery", 3, "Invoke Duplicity", "Send forth an attacking double for 30 seconds. Allies within 4 cells of it gain 20% melee and shooting accuracy.");
        TypedSub(Cleric, "Trickery", 6, "Trickster's Transposition", "Trade places with your illusory double.");
        TypedSub(Cleric, "Trickery", 17, "Perfected Duplicity", "Your double deals twice as much damage and grants 40% accuracy.");

        TypedSub(Cleric, "War", 3, "War Domain Spells", "Always prepare 10 spells as you advance, including Guiding Bolt, Magic Weapon, Shield of Faith. See the class timeline for each unlock.");
        features[Cleric][^1].Reserved=false;
        TypedSub(Cleric, "War", 3, "War Priest", "Make a bonus melee or ranged attack. Recover one use per Wisdom modifier point, minimum one, every 6 hours.");
        features[Cleric][^1].Reserved=false;
        Sub(Cleric, "War", 3, "Guided Strike", "Spend Channel Divinity for a 10-second aura. Allies in sight within 9 cells gain +4 melee and shooting ratings.");
        features[Cleric][^1].Reserved=false;
        TypedSub(Cleric, "War", 6, "War God's Blessing", "Use Channel Divinity in place of a spell slot for Bless or Spiritual Weapon at its base rank.");
        Sub(Cleric, "War", 17, "Avatar of Battle", "Halve physical damage and raise pain tolerance.", "PainShockThreshold", 15);

        Subclasses(Druid, "Land", "Moon", "Sea", "Stars");
        Add(Druid, 1, "Druidic", "Improve taming and the chance of bonding with animals.", "TameAnimalChance", 12, "BondAnimalChanceFactor", 20);
        Add(Druid, 1, "Primal Order", "Work plants and train animals more effectively.", "PlantWorkSpeed", 15, "TrainAnimalChance", 15);
        TypedSub(Druid, "", 2, "Wild Companion", "Spend 1 Wild Shape to summon a spirit cat. Gain 10% Sight within 5 cells.");
        TypedSub(Druid, "", 5, "Wild Resurgence", "When out of Wild Shape, spend a rank 1 slot to regain a use. Once per day, convert a use into a spent rank 1 slot.");
        MartialFeature(Druid, 7, "Elemental Fury", "Every 6 seconds, a weapon hit deals 8 extra fire damage.");
        MartialFeature(Druid, 15, "Improved Elemental Fury", "Elemental Fury now deals 16 extra damage of the chosen type.");
        TypedSub(Druid, "", 18, "Beast Spells", "Cast spells during Wild Shape.");
        TypedSub(Druid, "", 20, "Archdruid", "When combat starts after 60 seconds out of combat, regain 1 Wild Shape if empty.");

        TypedSub(Druid, "Land", 3, "Land Spells", "Choose Arid, Polar, Temperate or Tropical. Its six spells become always prepared at Druid levels 3, 5, 7 and 9. Change terrain in Martial once every 24 hours while undrafted.");
        TypedSub(Druid, "Land", 3, "Land's Aid", "Spend 1 Wild Shape to heal visible friendly colonists within 5 cells for 4 plus half your Druid rank.");
        TypedSub(Druid, "Land", 6, "Natural Recovery", "Recover a spent slot up to half your Druid level rounded up, maximum rank 5. Also cast one Land spell at base rank for free. Each benefit recharges in 24 hours.");
        Sub(Druid, "Land", 10, "Nature's Ward", "Ignore poison and Cloudkill. Resist cold on ice, tundra and boreal maps, fire in deserts and arid regions, acid in swamps and tropical regions, or lightning elsewhere. Improve immunity gain.", "ImmunityGainSpeed", 25);
        TypedSub(Druid, "Land", 14, "Nature's Sanctuary", "Spend 1 Wild Shape to shelter a visible area within 12 cells for 30s. Allies within 4 cells of its center take half piercing damage and share Nature's Ward biome resistance. Autocast centers on you.");

        TypedSub(Druid, "Moon", 3, "Moon Spells", "Always prepare 5 spells as you advance, including Cure Wounds, Moonbeam, Starry Wisp. See the class timeline for each unlock.");
        TypedSub(Druid, "Moon", 3, "Lunar Hide", "In Wild Shape, take 8% less damage and tolerate 8% more pain.");
        TypedSub(Druid, "Moon", 6, "Improved Lunar Hide", "In Wild Shape, heal injuries 20% faster and deal 15% more melee damage.");
        TypedSub(Druid, "Moon", 10, "Moonlight Step", "In Wild Shape, move 14% faster and spring traps 20% less often.");
        TypedSub(Druid, "Moon", 14, "Lunar Form", "In Wild Shape, your melee damage bonus rises to 37% and your melee cooldown falls by 16%.");

        TypedSub(Druid, "Sea", 3, "Sea Spells", "Always prepare 11 spells as you advance, including Fog Cloud, Gust of Wind, Ray of Frost. See the class timeline for each unlock.");
        TypedSub(Druid, "Sea", 3, "Wrath of the Sea", "Spend Wild Shape to lash one foe within 3 cells every 3 seconds for 30 seconds while drafted. Deal cold damage equal to four times your Wisdom modifier, minimum 4. A Constitution save halves the damage and prevents the push.");
        TypedSub(Druid, "Sea", 6, "Aquatic Affinity", "Wrath of the Sea now reaches 5 cells.");
        TypedSub(Druid, "Sea", 10, "Stormborn", "During Wrath of the Sea, take half cold, lightning and thunder damage.");
        TypedSub(Druid, "Sea", 14, "Oceanic Gift", "Wrath of the Sea now lashes two foes at once.");

        TypedSub(Druid, "Stars", 3, "Star Map", "Always prepare Guidance and Guiding Bolt. Cast rank 1 Guiding Bolt without a slot a number of times equal to your Wisdom modifier (minimum 1). Each use returns after 24 hours.");
        TypedSub(Druid, "Stars", 3, "Starry Form", "Spend Wild Shape to channel one constellation for 30 seconds. Archer deals 5 + your Wisdom modifier radiant damage. Chalice heals 1 + your Wisdom modifier injury points. Both have a minimum of 1. Dragon steadies concentration. Taking another form ends the effect.");
        TypedSub(Druid, "Stars", 6, "Cosmic Omen", "Use a reaction to add 1d6 when you or a visible ally within 10 cells fail a save by 6 or less. Daily uses equal your proficiency bonus.");
        TypedSub(Druid, "Stars", 10, "Twinkling Constellations", "Archer now deals 13 + your Wisdom modifier radiant damage. Chalice heals 5 + your Wisdom modifier injury points.");
        TypedSub(Druid, "Stars", 14, "Full of Stars", "During Starry Form, halve sharp and blunt damage from foes.");
    }
}
