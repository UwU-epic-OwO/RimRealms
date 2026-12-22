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
| Barbarian and Monk Unarmored Defense | No torso armor. Best of DEX + CON or DEX + WIS. 10–45% mitigation. | Split agile avoidance from durability in a later pass. Remove the corresponding mitigation when adding dodge. Preserve the better-of rule. |
| Physical shields, Protection, Interception, Defensive Duelist | Shield availability and guard reactions, strongest eligible adjacent guard only. Defensive Duelist blocks 20 on a qualifying melee hit. | Keep physical checks separate from magical barriers. Shield Master currently halves explosions. |
| Shield, Arcane Ward, temporary HP | Separate magical block, wizard ward and one temporary HP pool. | Keep distinct. Avoid counting the same ward as armor too. |
| Blur, Foresight | Blur rolls a 25% direct miss. Foresight halves incoming damage plus accuracy, saves and forecasting. | Move Blur earlier than hit-triggered riders. Consider converting part of Foresight to avoidance with a shared cap. |
| Shield of Faith, Barkskin, Blade Ward | Broad 30%, 20%, 15% reductions respectively. | Try a finite ward, a natural armor floor, and direct weapon mitigation respectively. |
| Monk and Rogue Evasion | Level 7. Dexterity saves for half damage give zero on success and half on failure while able to act. Trap bonuses remain. | Only use the helper for save-for-half effects. Keep secondary effects and hazards separate. |
| Level health, Constitution, typed resistance | Default class protection, CON and type-specific multipliers resolve separately. | Experimental health moves the class component alone into native health. CON and typed effects stay independent. |

## Remaining broad damage modifiers

The three feature tables in Martial.cs, MagicClasses.cs and ClassDecisions.cs had 24 entries specifying IncomingDamageFactor at the start of the review. After converting the two Evasion entries and Defense, 21 remain. This counts definitions, including choice parents and alternatives. The entries vary in how they stack. Some already have additional active mechanics.

| Entries | First follow-up |
| --- | --- |
| Hunter Defensive Tactics, Multiattack Defense, Superior Hunter's Defense (3) | Check the parent and selected choice for duplicate mitigation. Track successive attacks by the same attacker. |
| Monk Deflect Energy, Superior Defense, Cloak of Shadows, Elemental Epitome (4) | Redirect a qualifying hit, spend Focus for a timed defense, check darkness, or use elemental typing. |
| Rogue Elusive, Bard Leading Evasion and Unbreakable Majesty (3) | Test critical protection, nearby ally saves and whether Majesty's existing reaction still needs flat mitigation. |
| Fighter Unbroken Guard, Improved Superiority and Bulwark of Force (3) | Separate endurance from maneuver dice and temporary party cover. |
| Protector, Warden and Eldritch Armor (3) | Tie armor benefits to actual equipment or a spell-backed armor floor. |
| Warlock Protective Invocations, Cleric Corona of Light, Druid Archdruid, Nature's Sanctuary and Stormborn (5) | Check invocation choice stacking, aura range, shapeshift state, terrain and elemental exposure. |

## Verification scope

The test colony exercised native and CE collision methods with fixed paths and varying shot IDs. These are collision checks, not estimates of accuracy in a live firefight. CE melee tests covered comparative rolls and Champion momentum. A new body-health colony and an older resistance colony both reloaded with the opposite global preference. Tests did not cover every third-party healing mod, injury after an in-place respec, or every possible projectile subclass.
