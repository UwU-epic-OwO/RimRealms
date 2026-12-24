# Hostile adventurer field tests

> **Historical results.** These runs predate the 0.4.x changes to hostile builds, spell damage and health. For the current settings see [raid difficulty](../Guides/Combat.md#adjusting-raid-difficulty) and [balance calculations](BalanceChanges.md).

RimWorld 1.7.5041, Harmony and Vanilla Expanded Framework. These are short encounters on a disposable save. The [combat log](AdventurerFights.csv) records each fight, its finishing state and the spells that reached release. An exclamation mark in the spell list means release failed.

## What the fights measure

Four drafted colonists fight in the open, with melee and shooting set to 12, a flak vest each, one steel longsword and three assault rifles. The two front fighters start 14 cells apart. The colonists get normal attack orders, all eligible autocasts on Eager, and their full class spellbooks. Pirates use RimWorld’s assault AI with kidnapping, opportunistic weapon pickup, theft and timeout disabled. Combat uses real ticks, weapon recovery, line of sight, saving throws, charge balances and injuries. No manual spell casts or forced hits.

A fight ends when one side has nobody standing or after 2,400 ticks (40 seconds at normal speed). The latter is recorded as unresolved if both sides have someone up. Counts of casts include successful releases of healing and utility spells. A release does not guarantee a hit or a failed save. The samples include levels 5, 11 and 17, with starting sides reversed between sets. Pawn traits, attribute rolls, movement and the state of the map vary. Rounds share the same map, and surviving combatants are removed after each round.

## Four adventurers per side

| Party classes on both teams | Colony wins | Raider wins | Unresolved |
| --- | ---: | ---: | ---: |
| Fighter, Wizard, Cleric, Ranger | 11 | 0 | 1 |
| Paladin, Warlock, Bard, Rogue | 4 | 0 | 2 |
| Monk, Sorcerer, Druid, Fighter | 3 | 0 | 3 |
| Total | 18 | 0 | 6 |

Colonists had a clear advantage. They completed 411 spells to the raiders’ 198. They cast Hold Person 56 times and Healing Word 47 times. The median first casualty came at 5.7 seconds. The median observation lasted 27.7 seconds including the time limit. One colonist died across 96 starts. The first lineup received twice as many runs to cover additional subclass combinations.

In a preliminary 12-fight test, a shared six-second casting delay left the raiders with only 47 completed spells. Reducing the delay between different spells to 1.5 seconds yielded 97 in a second run. Each spell still observes its own cooldown. In that test Shatter and Ice Storm left a six-second recovery. The tested version also let a raider challenge a visible enemy holding an ally by dealing damage that prompts the normal concentration save.

## Four colonists against ten pirates

The same Fighter, Wizard, Cleric and Ranger lineup faced ten pirates, four with swords and six with rifles. Each level was tested from both sides of the field. The first six runs used ordinary pirates. The next six reused the generation seeds and promoted two pirates using the party planner. The specialists had the same level as the colonists. This holds headcount constant and grants enough points for the upgrades. In a campaign the storyteller deducts the cost before generating the group, so a mixed raid could bring fewer attackers.

| Pirate lineup | Colony wins | Raider wins | Unresolved | Colonists still standing across six runs |
| --- | ---: | ---: | ---: | ---: |
| Ten ordinary pirates | 4 | 0 | 2 | 22 of 24 |
| Eight ordinary pirates and two specialists | 3 | 1 | 2 | 17 of 24 |

The most dangerous pair was a level 5 Divination Wizard and Trickery Cleric. The Wizard cast Ray of Enfeeblement, Acid Arrow, Magic Missile and Mind Whip. The Cleric used Mass Healing Word and Mirror Image. They finished with five attackers standing after about 21 seconds. In the other level 5 mixed fight, only one colonist remained standing at the time limit.

Keep the one-in-five default for now. Bigger samples at equal storyteller points, different starting distances and prepared defenses would help distinguish the impact of party composition from numbers. These results do not establish campaign win rates.

## Post-v0.4.4 adjustments

These early tests predate the current balance pass. Hostile adventurers now spend every ASI (primary toward 18, next two priorities toward 12, then remaining points), prepare more impactful spells and attempt damage options without the former conservation gates. World settings separately choose adventure target level (75/100/125/150% before budget), hostile activity (Measured/Standard/Aggressive) and highest hostile spell rank (cantrips, 1–3, 1–6, all). Defaults are 100%, Standard and all ranks. Friendly class levels now raise market value and therefore colony wealth. See [BalanceChanges.md](BalanceChanges.md) for formulas and audit limits. Re-run the fights below before treating the old win rates as current.

## Repeating the test

Build the smoke assembly with `Build.ps1 -Smoke` and use an isolated quicktest profile with a loaded map, free colonists and a clear outdoor field. The `-rimdndclass -rrpartyfight` arguments run the 24 party fights. Add `-rroutnumbered` for the 12 larger fights. The [test harness](../Tests/PartyFight.cs) writes to `classes.txt` in the test profile. Use a disposable map because the probe clears vegetation, spawns combatants, and runs real game ticks.
