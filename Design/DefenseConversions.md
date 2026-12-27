# Defense conversion review

## Player feedback

The review covered 37 visible Bilibili comments and replies, including the author's own replies. These are three individual comment sections, not a survey of unique subscribers.

- [Introduction](https://www.bilibili.com/video/BV1qYUfzvEex) had 24 entries. Four questions raised CE, RPG成长系统, medieval content and a collection of large mod families. No reproduction steps for a conflict were posted.
- [Time Stop](https://www.bilibili.com/video/BV1qTSTzsEAd) had 11 entries. Viewers asked about modded dragon forms, spell DCs and saving throws. One had trouble finding the download. Keep a direct Workshop link visible. The dragon around 0:03 was hard to recognize.
- [Wish](https://www.bilibili.com/video/BV1efUZzZEaP) had two positive entries.

The [bilingual FAQ](../Guides/Compatibility.md#compatibility-faq) distinguishes integrations, partial coverage, experimental CE and unverified combinations. The [provider checks](ProviderChecks.md) cover ISEKAI RPG LEVELING and Reeve’s RPG Growth separately for the RPG成长系统 question and Sky Render’s 天彗龙 for the 天慧龙 question. Confirm package IDs before extending results to similarly named mods or collections.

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

## Review of the remaining 21 entries

No entry in the three class tables now grants a blanket IncomingDamageFactor change. Of the 21 definitions, two were headings replaced by the selected choice. Existing active mechanics and intentional non-defense bonuses remain where appropriate. The [class guide](../CLASS_GUIDE.md) lists exact values.

| Entries | Resolution |
| --- | --- |
| Defensive Tactics, Multiattack Defense, Superior Hunter's Defense | The heading gives no stats. Track a three-second window per attacker. Repeat weapon hits from marked prey receive both protections multiplicatively, leaving 30% damage. |
| Deflect Energy, Superior Defense, Cloak of Shadows, Elemental Epitome | Deflect typed attacks with a source. Upgrade Patient Defense through typed resistances. Shadow Step briefly hides the Monk in darkness. Attunement resists the selected element. |
| Elusive, Leading Evasion, Unbreakable Majesty | Elusive suppresses the weapon critical roll while able to act, including CE melee. Dance shares Dexterity Evasion within two cells. Glamour retains its Charisma-save reaction. |
| Unbroken Guard, Improved Superiority, Bulwark of Force | Upgrade Tactical Shift, keep the existing d10 maneuver progression and add a targeted one-way projectile shield alongside extended Protective Field range. |
| Protector, Warden, Eldritch Armor | Torso armor blocks proficiency once per physical attack even if both orders are trained. Eldritch Armor uses the Mage Armor plate comparison continuously. |
| Protective Invocations, Corona of Light, Archdruid, Nature's Sanctuary, Stormborn | The heading gives no stats. Apply nearby fire and radiant spell save disadvantage, recover an empty Wild Shape on combat entry, place a protective grove with a separate Wild Shape use and resist storm damage during Wrath of the Sea. |

See [area protection](../Guides/Combat.md#area-protection) for both targeted abilities and [martial](MartialBonusAudit.md) and [caster](CasterBonusAudit.md) reviews for remaining stat-based class features outside this pass.

## Verification scope

The test colony exercised native and CE collision methods with fixed paths and varying shot IDs. These are collision checks, not estimates of accuracy in a live firefight. CE melee tests covered comparative rolls and Champion momentum. A new body-health colony and an older resistance colony both reloaded with the opposite global preference. Tests did not cover every third-party healing mod, injury after an in-place respec, or every possible projectile subclass.
