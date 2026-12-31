# Frontier forces

## Scope

F4-A to F4-C use a single planner for six frontier contracts. The player chooses the challenge. The storyteller threat scale multiplies a fixed base budget. Party size, character progress, gear prices and colony wealth do not enter this calculation. The normal home raid settings and Rising Pyramid still govern home raids. Peaceful survey and rescue stay unguarded. Released 0.6.2 orders keep their original goals and payment.

| Contract | Tier | Base points | Level ceiling | Roster |
| --- | --- | ---: | ---: | --- |
| Goblin nest | Normal | 250 | 3 | Cave tribe with a goblin leader |
| Kobold vault | Hard | 500 | 5 | Cave tribe with a kobold leader |
| Warlord’s fort | Elite | 1100 | 9 | Mercenaries, hunters or undead on rotation under the warlord |
| Greenskin muster | Heroic | 2000 | 12 | Mixed warband with wargs |
| Dragon cult | Heroic | 2400 | 14 | Elemental skywyrm and trained guards |
| War council | Legendary | 4200 | 18 | Adventurers or cult under the commander |

[FrontierRun](../Source/Guild/FrontierRun.cs) draws the partner and group using the home, posting and contract. A hostile partner can supply its technology. Friendly and neutral partners do not field defenders. The board previews the same seed. On acceptance the Guild saves the roster, supplier technology, budget and payment. Retreat never redraws them. The board shows difficulty, total enemies and the group. The public guide should explain that a stronger colony can revisit an easy job and that threat scale still matters.

[EncounterForce](../Source/Guild/EncounterForce.cs) reserves the actual pawn kind's combat power times the chosen xenotype factor. The existing RaidPremium adds role, level, equipment allowance and the stacked caster surcharge. Monsters spend their own combat power with no class. Level zero keeps native equipment. Issue the best legal upgrade only on the first fit. Unused equipment allowance does not purchase replacement enemies. The planner tries cheaper ranks at the tail. At extreme threat reductions the marked target has priority, with a lighter human starting kit before a minimum of one marked opponent. The preview includes this minimum.

Ancestry weights are preferences. Missing or disabled providers fall back to baseliners. The force remains playable without Biotech. Population names do not create world factions. The F3 marked objective remains authoritative even when a stronger escort is present.

## Reproduce

Use a disposable RimWorld 1.7 autostart colony, Harmony, Core, Biotech and the smoke DLL. Use the same colony for all runs.

- Run `-rrfrontier -rrforces -rrmatrix` to price 64 seeds for each of eight templates at all six contract budgets. Check frontier.txt for PLAN rows. Each row contains group, requested budget, seed index, effective budget, reservation and levels. A beast has value -1. An unclassed humanoid has value 0.
- Launch a separate game with `-rrfrontier -rrforces` and one of `-rrgreenskins`, `-rrcave`, `-rrdragon`, `-rrhunters`, `-rrmercenaries`, `-rrcult`, `-rrundead` and `-rradventurers`. Use no extra switch for seed 705, then add `-rrsecond` or `-rrthird` for 706 and 707. Read UNIT, ROSTER and RESULT in frontier.txt. RESULT gives the elapsed ticks, standing party and enemy counts and physical deaths on each side.
- Inspect the actual board and quest with `-rrfrontier -rrexpedition -rrwarcouncil -rrcomplete`. Repeat with `-rrminecollapse` or `-rrwarrensrace` in place of the council. Omit `-rrcomplete` to create Expedition. Reload with `-rimdndreload` and the same expedition.txt. Check guard kinds and issued points, withdrawal, single-objective victory, return and one payment.


## Comparison protocol

Matrix size is 3,072 generated plans across 6 budgets × 8 templates × 64 seeds. Under the test configuration all plans fit their requested cap. The first pass found 13 industrial leaders in the cheapest tier that could not fit. Planning now switches an unaffordable industrial base to lighter equipment before reducing ranks. This only affects a leader whose minimum cost would exceed the entire budget.

The initial dragon formation bought 24.61 units on average at 2,400 points, including one 250-point skywyrm. A stronger inner guard reduced the total to 12.31. Undead reserve ranks for fighters and archers rather than turning every fourth skeleton into a wizard. A preliminary run with six level-eight defenders yielded seven party losses and one timeout. Exclude those runs from the comparison below.

The controlled test uses eight level-ten colonists with Delegate enabled, ordinary flak vests, melee and shooting 12, three longswords and five assault rifles. Their roles are a fighter, a paladin, a rogue, two rangers, two clerics and a wizard. Generate them with seed 731 before spawning enemies. Use Biotech with native ancestry enabled, 2,400 points, a ceiling of 14, and the template's default technology. Place the armies on opposite sides of the same cleared field. The enemies share a vanilla assault lord. The comparison measures a whole-force fight without the marked leader override, escape routes or fortress cover. End when one side cannot fight or at 6,000 ticks. Track the original rosters only. A downed pawn is out of action, not necessarily dead. Report elapsed game seconds including censored runs. Do not infer campaign win rates from three rolls.

| Company | Plan range (64) | Spawned by seed | Mean issued | Creatures / unclassed / L1–4 / L5–9 / L10–14 | Party W–L–timeout | Seconds | Party standing |
| --- | ---: | --- | ---: | --- | ---: | ---: | ---: |
| Adventurers | 3–4 | 3 / 4 / 3 | 2278 | 0.0 / 0.0 / 0.0 / 0.3 / 3.0 | 2–1–0 | 57.6 | 4.3 |
| Cave | 18–23 | 21 / 20 / 21 | 2350 | 0.0 / 6.3 / 5.3 / 8.0 / 1.0 | 2–1–0 | 76.2 | 3.3 |
| Cult | 15–17 | 15 / 15 / 16 | 2365 | 0.0 / 4.3 / 8.0 / 2.0 / 1.0 | 0–3–0 | 32.3 | 0.0 |
| Dragon | 11–14 | 12 / 12 / 13 | 2293 | 1.0 / 2.7 / 0.0 / 5.7 / 3.0 | 0–3–0 | 62.2 | 0.0 |
| Greenskins | 15–19 | 18 / 17 / 17 | 2288 | 2.0 / 6.3 / 4.0 / 4.0 / 1.0 | 3–0–0 | 34.2 | 5.7 |
| Hunters | 7–11 | 9 / 8 / 11 | 2318 | 1.3 / 1.7 / 0.3 / 5.0 / 1.0 | 2–0–1 | 54.0 | 7.7 |
| Mercenaries | 8–10 | 8 / 9 / 9 | 2337 | 0.0 / 2.7 / 0.7 / 4.3 / 1.0 | 3–0–0 | 33.2 | 8.0 |
| Undead | 27–27 | 27 / 27 / 27 | 2243 | 0.0 / 17.0 / 0.0 / 9.0 / 1.0 | 2–1–0 | 48.9 | 5.3 |

The dark cult and dragon cult won all three open-field fights. Mercenaries lost all three without taking a single hero out of action at the end. Test cover, engagement distance, caster concentration and a commander's survival separately before changing general prices. The 250-point fallback was added after the open-field runs and cannot trigger at 2,400 points in these rosters. The final matrix includes that fix.

Actual contract checks included a 4,200 point council with four defenders and unchanged neutral goodwill, a 2,400 point dragon cult without Biotech with fifteen defenders, and a 2,000 point greenskin muster with fifteen defenders and a withdrawal, save and return. The actual mission may force a specific leader or supplier. The comparison uses the unmodified organization templates, so its ranges do not bind every world or technology.
