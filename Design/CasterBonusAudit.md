# Caster bonus audit

This audit separates completed gameplay changes from retained adaptations. A stat-only feature can work exactly as advertised. Names and current bonuses come from `Source/MagicClasses.cs` and the selectable options in `Source/ClassDecisions.cs`.

## Implemented in the saving throw pass

- Stars Druid 6 Cosmic Omen spends a reaction on a nearby failed save within 1d6 of success. It has proficiency bonus uses per day and a Reactions toggle.

## Implemented in the healing pass

Life Cleric 6 Blessed Healer restores 2 plus the base spell rank to the caster once when a ranked healing spell heals another pawn’s fresh injuries. Life 17 Supreme Healing adds twice the base rank to each direct heal. Stabilization, ongoing regeneration and regrowing a missing limb alone do not trigger Blessed Healer.

## Implemented in the pact and scouting pass

- Lore Bard 14 Peerless Skill spends a Bardic Inspiration die and the shared reaction only when its maximum roll could rescue a failed personal save. The Reactions switch and global pause both apply. Dance Bard 6 Tandem Footwork shortens aim time by 12% for both partners until the inspiration expires.
- Pact of the Chain grants the Find Familiar ritual. Pact of the Blade uses the shared weapon bond and ground recall. A damaging melee hit with that weapon can trigger Lifedrinker once per six seconds for 6 necrotic damage and healing of fresh injuries equal to the Charisma modifier, minimum 1.
- Pact of the Tome lets the player select an optional first-rank ritual in the Martial tray while undrafted, initially Detect Magic. Ancient Secrets adds a distinct second choice through rank 3, initially Tiny Hut. Both stay prepared without spending preparation capacity. The spell tray supports quick slot casts and right-click rituals. Changing rituals preserves the underlying stored and unlearned spell IDs.
- Warlock 5 Gaze of Two Minds links to an ally in sight within 10 cells. For 30 seconds, the ally's line of sight reveals hidden creatures within 16 cells every six seconds. Divination Wizard 10 Third Eye uses the same detection logic from the caster for 60 seconds once daily and sees through disguises.
- Draconic Sorcerer 14 Dragon Wings and Warlock 5 Otherworldly Leap use the existing jump flyer with ranges of 18 and 8 cells. They share the six-second leap cooldown, disallow riding and require an open path.
- Trickery Cleric 3 Blessing of the Trickster gives 20% more hunting stealth and 20% less trap risk for one colony hour. It can be reassigned to a single visible ally within 10 cells or the caster. Unclassed recipients retain an active blessing across saves.

## Keep or review for balance

* **Reasonable static adaptations** include Wizard Scholar, Bard Expertise choices, Jack of All Trades, Dazzling Footwork and Martial Training, Druidic, and the Thaumaturge and Magician order options. Warlock Eldritch Might, Lessons of the First Ones, Anatomical Insight, Patron's Counsel, Unceasing Assault, Deathless Flesh, Unyielding Will, Devouring Blade and Eternal Vigil also read as passive specializations.
* **Existing mechanics alongside stats** include Bard Countercharm, Superior Inspiration, Leading Evasion and Unbreakable Majesty, Life Disciple of Life (+3 above), and the Protector and Warden armor choices. Moon Druid bonuses are conditional on Wild Shape. Land Nature’s Sanctuary now shelters a targeted area independently of Land’s Aid.
* **Warlock choices with hooks** include Devil's Sight (`RogueHooks.cs`), Eldritch Mind (`SpellActions.cs`), Fiendish Vigor (`ClassIntegration.cs`), Witch Sight and Eldritch Armor (`ClassPowers.cs`). Check the selected option before judging the base invocation row.
* **Thematic passives retained** include pain tolerance on Avatar of Battle, mental resilience on Psychic Defenses and Thought Shield, recovery on Celestial Resilience and immunity gain on Nature’s Ward. Their typed defenses and temporary HP still use the shared systems.

## Spell damage and saving throws

- Elemental Affinity adds the positive Charisma modifier on every matching spell hit. Radiant Soul does the same for fire or radiant spells. Rays and periodic hits qualify. A mixed fire and radiant hit triggers Radiant Soul once. A multiclass character can trigger both distinct features. Typed immunity still prevents the damage.
- Spell Resistance gives Abjurers advantage against spell saves in addition to half spell damage. Hazard and illness saves are separate. Restore Balance, Tides of Chaos, Bend Luck, Dark One’s Own Luck, Searing Vengeance, Hurl Through Hell, Awakened Mind and Clairvoyant Combatant keep their triggered behavior and lose unrelated flat bonuses.
