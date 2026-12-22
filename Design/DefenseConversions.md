# Defense conversion review

## Player feedback

The review covered 37 visible Bilibili comments and replies, including the author's own replies. These are three individual comment sections, not a survey of unique subscribers.

- [Introduction](https://www.bilibili.com/video/BV1qYUfzvEex) had 24 entries. Four questions raised CE, RPG成长系统, medieval content and a collection of large mod families. No reproduction steps for a conflict were posted.
- [Time Stop](https://www.bilibili.com/video/BV1qTSTzsEAd) had 11 entries. Viewers asked about modded dragon forms, spell DCs and saving throws. One had trouble finding the download. Keep a direct Workshop link visible. The dragon around 0:03 was hard to recognize.
- [Wish](https://www.bilibili.com/video/BV1efUZzZEaP) had two positive entries.

The [bilingual FAQ](../Guides/Compatibility.md#compatibility-faq) distinguishes integrations, partial coverage, experimental CE and unverified combinations. Follow up with package IDs before promising support for a named collection. Prioritize a stacking test with RPG成长系统 and an eligibility check for 天慧龙. No public replies or description changes were posted.

## What AC currently represents

There is no numeric AC and no second d20 attack roll. RimWorld handles aim, cover, melee dodge and the body part struck. CE has its own melee critical roll and ballistic collision system. A CE projectile tests several collision candidates and may query the same pawn twice. The evasion decision uses the projectile and pawn IDs, leaving the flight path and other candidates to the engine.

| Source | Current behavior | Design direction |
| --- | --- | --- |
| Gear, Mage Armor | Native armor, coverage and penetration. Compare steel plate with apparel per part and damage type. | Keep. Test mixed layers under CE whenever its armor API changes. |
| Dexterity, Haste, Bladesong | Melee dodge rating and direct projectile evasion. Haste adds 5 rating, Bladesong uses INT. | Keep avoidance on the target. No extra roll against spells that use saves. |
| Defense fighting style | Requires torso armor and mitigates direct physical hits by 5%. | Requires worn gear and leaves apparel definitions intact. Armor penetration remains native. |
| Barbarian and Monk Unarmored Defense | No torso armor. CON drives Barbarian physical mitigation. WIS drives Monk dodge. | Use Monk when its modifier is higher, Barbarian on ties. DEX contributes once. |
| Physical shields, Protection, Interception, Defensive Duelist | Shield availability and guard reactions, strongest eligible adjacent guard only. Defensive Duelist blocks 20 on a qualifying melee hit. | Keep physical checks separate from magical barriers. Shield Master currently halves explosions. |
| Shield, Arcane Ward, temporary HP | Separate magical block, wizard ward and one temporary HP pool. | Keep distinct. Avoid counting the same ward as armor too. |
| Blur, Foresight | 25 and 35 points of avoidance before weapon riders. | Share the 60% projectile cap, then subtract up to 10 points for Shooting. Criticals bypass avoidance. |
| Shield of Faith, Barkskin, Blade Ward | Refreshing block, gland-based armor and 15% general mitigation respectively. | Revisit Blade Ward for direct weapons. |
| Monk and Rogue Evasion | Level 7. Dexterity saves for half damage give zero on success and half on failure while able to act. Trap bonuses remain. | Only use the helper for save-for-half effects. Keep secondary effects and hazards separate. |
| Level health, Constitution, typed resistance | Default class protection, CON and type-specific multipliers resolve separately. | Experimental health moves the class component alone into native health. CON and typed effects stay independent. |

## Ability scaling and ancestry

See [combat rules](../Guides/Combat.md#where-is-armor-class) for formulas. The following features use the pawn’s current modifier. Values are RimWorld conversions.

| Ability | Features reviewed |
| --- | --- |
| Constitution | Barbarian protection, Stone’s Endurance and the save DC for native Dragonborn breath. Breath damage still advances by level. |
| Intelligence | Arcane Ward capacity, Empowered Evocation and Bladesong. Ward recharge remains tied to the spell rank. |
| Wisdom | Monk dodge, Improved Warding Flare, Wrath of the Sea, Archer damage and Chalice healing. |
| Charisma | Sacred Weapon accuracy and damage, Glorious Defense, Celestial Resilience, Draconic Resilience and the existing Necrotic Shroud DC. |

Barkskin and Draconic Resilience share one natural armor floor per damage channel. Temporary scales never add an extra armor roll. Shield of Faith uses the caster's spellcasting modifier and has its own six-second recharge.

Hybrid characters select one tradition. Breath and elemental defenses still depend on active genes. Native Red Fire Spew and external breath abilities keep their provider rules. Leave Joe’s armor and melee stats to the provider, including Tordune’s unusually large melee offsets. Do not copy these into ranged evasion. Dwarven Toughness retains 10% mitigation until ancestry HP can remain stable during transformations. Test any future change on injured dwarves in both health modes.

## Remaining broad damage modifiers

The three feature tables in Martial.cs, MagicClasses.cs and ClassDecisions.cs had 24 entries specifying IncomingDamageFactor at the start of the review. After converting the two Evasion entries and Defense, 21 remain. This counts definitions, including choice parents and alternatives. The entries vary in how they stack. Some already have additional active mechanics.

| Entries | First follow-up |
| --- | --- |
| Hunter Defensive Tactics, Multiattack Defense, Superior Hunter's Defense (3) | The chosen feature replaces its parent in ClassCatalog.Decision. Track successive attacks by the same attacker. |
| Monk Deflect Energy, Superior Defense, Cloak of Shadows, Elemental Epitome (4) | Redirect a qualifying hit, spend Focus for a timed defense, check darkness, or use elemental typing. |
| Rogue Elusive, Bard Leading Evasion and Unbreakable Majesty (3) | Test critical protection, nearby ally saves and whether Majesty's existing reaction still needs flat mitigation. |
| Fighter Unbroken Guard, Improved Superiority and Bulwark of Force (3) | Separate endurance from maneuver dice and temporary party cover. |
| Protector, Warden and Eldritch Armor (3) | Tie armor benefits to actual equipment or a spell-backed armor floor. |
| Warlock Protective Invocations, Cleric Corona of Light, Druid Archdruid, Nature's Sanctuary and Stormborn (5) | Invocation choice replaces its parent. Check aura range, shapeshift state, terrain and elemental exposure. |

## Verification scope

The test colony exercised native and CE collision methods with fixed paths and varying shot IDs. These are collision checks, not estimates of accuracy in a live firefight. CE melee tests covered comparative rolls and Champion momentum. A new body-health colony and an older resistance colony both reloaded with the opposite global preference. Tests did not cover every third-party healing mod, injury after an in-place respec, or every possible projectile subclass.
