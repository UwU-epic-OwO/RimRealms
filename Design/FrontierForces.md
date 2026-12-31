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

## F4-D diagnostics

All formation and ban experiments run only in the smoke assembly. Production pricing, formation and offensive spell damage remain unchanged. The separate Silence correction affects both sides. Use a fresh copy of the same disposable colony per run with `-rrfrontier -rrforces -rrtrace -rrcult`. Put the seed, optionally followed by space-separated enemy spell IDs, in `trial.txt` under the save-data root. Use directories named `D4base705`, `D4fireball705` etc. Run `python Tests/ForceReport.py Tests/Profile/Frontier` to check the pairs and write Trials, Effects and Roles CSVs.

Use seeds 705–710 and the same party and field as above. The five single-spell exclusions apply **after** issuing equipment. Matching UNIT and ROSTER records check that each exclusion retains the same unit types, roles, levels, xenotypes, primary weapons and points. Check the observed releases for forbidden spells. Other choices and the random stream can diverge after the intervention. The enemy can substitute another attack. The one-wizard variant (`-rronewizard`) keeps the opening three specialists, fills later wizard slots with fighters and runs the regular planner again.

Count positive damage results from original enemies to original heroes. This measures damage dealt before subtracting any later healing. It excludes friendly fire and unassigned sources. Track direct spell effects inside ApplySpellDamage. Keep other hits under their damage type, including projectiles and continuing flame damage that cannot reliably be linked to a single spell. Successful ResolveSpell calls include releases that miss, meet protection or lose to a save. Individual projectiles and multiple targets can yield several hits per release. A DOWN followed by UP records a recovery. The 20-second column uses the final count if combat ended early.

### Six baseline fights

| Effect | Releases | Damage | First 10 seconds |
| --- | ---: | ---: | ---: |
| Magic Missile | 36 | 834.3 | 588.6 |
| Eldritch Blast | 93 | 700.3 | 183.0 |
| Ray of Frost | 62 | 672.3 | 110.0 |
| Fireball | 11 | 644.9 | 552.4 |
| Acid Arrow | 18 | 356.6 | 232.8 |

Three wizards account for 3,134.9 of 5,030.3 attributed damage, including 1,620.3 of 2,191.3 in the opening ten seconds. The two junior wizards contribute 591.5 of the 834.3 Magic Missile damage. The senior wizard alone casts Fireball. Wizard training already costs 1.6 times the normal rate. The additional 15% premium for overlapping Fireball-capable casters does not apply when only one wizard qualifies. Adjusting that premium alone would leave these six forces unchanged.


### Player counterplay

Prepare Silence on both clerics before drafting with `-rrsilence`. Test Delegate alone, then add `-rropening` for one manual ground order and `-rrboth` for two. Both clerics stay delegated after the opening and may cast again. The party pays slots and uses normal range, warmup and reactions. Aim at (6, −3) and (6, 4) relative to the field center. These reachable, fixed points do not guarantee coverage of every wizard.

The old spell applied a personal 720-tick timer only to targets at release. Reproduce that control only on the old build. The current spell anchors the sphere at impact, includes friends, requires concentration and grants thunder immunity to occupants. The cap stays at 720 ticks to isolate the change in mechanics. The trace counts occupants at each release and immediate interrupted casts. It does not count subsequent entries as new applications.

| Scenario | Party wins / losses / timeouts | Mean size | Mean issued | Seconds | Party up at 20s | Incoming by 10s | Party up at end |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Base | 0 / 6 / 0 | 15.7 | 2353.7 | 31.5 | 4.2 | 365.2 | 0.0 |
| No Fireball | 1 / 5 / 0 | 15.7 | 2353.7 | 50.8 | 5.2 | 318.1 | 0.3 |
| No Magic Missile | 1 / 5 / 0 | 15.7 | 2353.7 | 32.4 | 4.7 | 314.3 | 1.2 |
| No Ray of Frost | 1 / 5 / 0 | 15.7 | 2353.7 | 37.7 | 4.7 | 359.7 | 1.0 |
| No Eldritch Blast | 0 / 6 / 0 | 15.7 | 2353.7 | 38.5 | 4.8 | 352.4 | 0.0 |
| No Hold Person | 0 / 6 / 0 | 15.7 | 2353.7 | 27.8 | 3.3 | 385.0 | 0.0 |
| One wizard | 2 / 4 / 0 | 16.2 | 2357.3 | 44.8 | 5.5 | 260.3 | 1.8 |
| Old delegated | 0 / 6 / 0 | 15.7 | 2353.7 | 32.8 | 4.7 | 365.2 | 0.0 |
| Old single opener | 5 / 1 / 0 | 15.7 | 2353.7 | 44.5 | 8.0 | 212.7 | 5.7 |
| Old two openers | 6 / 0 / 0 | 15.7 | 2353.7 | 34.3 | 7.8 | 157.8 | 6.7 |
| Sphere delegated | 0 / 6 / 0 | 15.7 | 2353.7 | 30.9 | 4.7 | 365.2 | 0.0 |
| Sphere single opener | 2 / 4 / 0 | 15.7 | 2353.7 | 49.2 | 6.7 | 213.9 | 1.7 |
| Sphere two openers | 0 / 5 / 1 | 15.7 | 2353.7 | 49.4 | 6.0 | 231.9 | 0.3 |
| Council guards | 0 / 2 / 1 | 23.7 | 4037.3 | 51.0 | 1.7 | 338.8 | 0.3 |
| Dragon guards | 3 / 0 / 0 | 12.3 | 2292.9 | 55.1 | 6.7 | 110.4 | 6.0 |
| Hunters at cover | 1 / 0 / 2 | 9.3 | 2317.6 | 96.7 | 8.0 | 41.4 | 5.0 |
| Mercenaries at cover | 2 / 0 / 1 | 8.7 | 2337.2 | 93.2 | 8.0 | 11.5 | 7.0 |

The last four scenarios use seeds 705–707 with individual defense lords (`-rrguard`). Council uses `-rrcouncil` to select an orc commander and ceiling 18 at 4,200 points. The other three use 2,400 points. Hunters and mercenaries also use `-rrfar -rrcover` for an eight-cell setback and steel barricades. These scenarios group deployment changes, so they cannot isolate the effect of cover. The commander stayed up in all three council trials. The skywyrm fell at 69.15, 22.22 and 55.45 seconds. These are flat-field trials without manual focus fire or terrain from the actual sites. One additional unmodified seed 705 replay confirmed the party setup after adding spell preparation controls and is excluded from the table.
### Interpretation

Removing Fireball or Magic Missile reduced opening damage in all six pairs. Both interventions won only seed 706. Six observations per arm cannot separate a general balance issue from this party's particular weaknesses. The single-wizard formation reduced opening damage by 29% while preserving a similar total bill. Keep that as a candidate for a local roster change. Do not infer a global spell multiplier from this sample.

With the corrected field, a single ordered opener reduced mean incoming damage through ten seconds by 41%. In two of the four losses only one opponent remained standing. Delegation alone released Silence in five runs, first at 12.63–22.88 seconds, and missed the opening in every run. Dual simultaneous orders did not improve the outcome in this formation. Try an earlier safe ground aim against clustered casters and a staggered follow-up before increasing the budget or reducing spell power. Check allied coverage and preserve existing concentration. No automatic opening rule is enabled by this experiment.

## F4-D deployment and F4-E intelligence

The board and Quest use a single briefing derived from the committed members. Counts describe the opening roster. Specialist casters are wizards, sorcerers, warlocks, clerics, druids and bards. The report shows the highest trained member in each of those classes. Ranks are character levels, never inferred spell access. Skeletons and creatures have dedicated counts. Ordinary humanoids without a selected xenotype do not get a fabricated ancestry. See [FrontierRun](../Source/Guild/FrontierRun.cs) and [deployment](../Source/Creatures/FrontierObjectives.cs).

For reproducible captures use a fresh autostart colony, `-rrfrontier -rrexpedition -rrdeploy -rrenablelineages` and one row below. The probe sets the posting only in the disposable colony. It records the current language, checks the offered and accepted briefing and committed kinds, checks reachability and duties, and unmasks the floor for layout.png and formation.png. board.png is the unaccepted offer. These headcounts are samples under 100% threat. A different world or supplier can produce different numbers.

| Flags | Group | Enemies | Formation |
| --- | --- | ---: | --- |
| -rrmine | Cave | 6 | Central and side chokepoints, overseer at vault |
| -rrwarrensrace | Greenskins | 15 | Dispersed rooms, shared alarm on nearby line of sight |
| -rrstronghold | Mercenaries | 5 | Sandbags facing entrance, steel barricades before second line |
| -rrstronghold -rrsecondposting | Hunters | 3 | Flanking timber cover in the two side rooms |
| -rrstronghold -rrthirdposting | Undead | 14 | Central mass and tomb guards |
| -rrminecollapse | Dragon | 13 | Northern skywyrm with close guard, scattered sentries |
| -rrwarcouncil | Adventurers | 4 | One group centered on the commander |
| -rrwarcouncil -rrsecondposting | Cult | 23 | Central screen, northern ritual table and side casters |

Run without `-rrdeploy` for completion and withdrawal. Include `-rrcomplete` for settlement or save Expedition and then reload it with `-rimdndreload -rrcomplete`. Use `-rrquiet -rrmine` to check the unguarded survey. This is an initial deployment check. The vanilla lords may leave their stations in combat. Tactical positions are not a guarantee of sustained cover use, and no automatic balancing changes depend on these samples.
