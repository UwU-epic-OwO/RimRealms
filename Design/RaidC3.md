# Phase C3 · Numbers and battlefield equipment

The [original battles](RaidC3.csv) used the C1/C2 rules. For the implemented C3-A/B changes and the C3-C decision see [the follow-up](#follow-up). Historical refit controls require the smoke build at a2e8988.

## Method

Run the disposable profile described in [RaidTrials](RaidTrials.md) with Harmony, Core and no DLC. Colonists use aggressive Delegate with personal Auto paused. End when one side has nobody standing on the field or at 12,000 ticks. A successful defense includes withdrawal. Count remaining defenders, deaths and time separately. Extra time can reflect retreat or an unreachable target. Compare groups within each fixture. The same seed reproduces the planned roster better than individual fight outcomes.

```powershell
$common = @{ Game=$gameCopy; Profile=$template; Ticks=12000 }
$party = @{ Formation='party'; Seeds=79,82,93,107,119 }
./Tests/RaidTrials.ps1 @common @party -Points 6000 -Levels 20 -Modes mixed,full -Policy auto,fixed
./Tests/RaidTrials.ps1 @common @party -Points 6000 -Levels 20 -Modes ordinary -Policy auto
./Tests/RaidTrials.ps1 @common @party -Points 3000 -Levels 10 -Modes ordinary,mixed,full -Policy auto
./Tests/RaidTrials.ps1 @common -Formation many,few -Modes melee,rifles,wizards -Levels 17 -Seeds 79,82,93 -Opening hold,stagger
./Tests/RaidTrials.ps1 @common -Formation party -Modes full -Points 6000 -Levels 20 -Policy auto,fixed -Seeds 79,82,93 -Opening hold,stock,refit
```

## Numbers at controlled prices

The larger team attacks in many and defends in few. Both teams start 18 cells apart in hold. Stagger shifts alternating members three cells forward or back on both sides, changing engagement distances as well as spacing. Each layout includes three seeds in both directions. Combatants have normal weapons, flak vests and skill 12. Use spent and guardCost for these staged teams. The nominal incident points do not apply.

| Larger team vs two level-17 opponents | Prices, larger / smaller | Wins in line | Wins staggered | Larger side attacking / defending |
| --- | ---: | ---: | ---: | ---: |
| Six level-5 barbarians | 1320 / 1320 | 4/6 | 3/6 | 6/6 · 1/6 |
| Six level-5 rifle fighters | 1320 / 1320 | 5/6 | 4/6 | 6/6 · 3/6 |
| Seven level-5 wizards | 2216.8 / 2126.4 | 6/6 | 6/6 | 6/6 · 6/6 |

The larger martial side did much better on attack than defending with a hold order. The wizards won in both directions with a 4.25% price advantage. Staggering increased median wizard fight length from 115 to 2,878 ticks. Longer fights also allowed single-target spells and weapon attacks. A Fireball-specific explanation alone would overstate the evidence.

## Equipment delivery

Ordinary pirates can spawn before raid specialization. In Forms.cs, PostSpawnSetup calls FitOnArrival. This consumes initialKit even on a pawn with no class yet. AdventurerRaid.Finish subsequently assigns a class and calls FitNewAdventurer, which returns immediately because the flag is already clear. The rank band was charged even though the outfitter did not run. Earlier equipment observations for immediate raids should be treated as observations of arrival gear.

The instrumented hold runs use current behavior. Stock skips the first-fit method while retaining the same price. Refit reopens the first fit only in the test harness for newly classed attackers in this isolated fight. This invokes the normal kit checks and can also issue a potion. It does not isolate weapon damage. The replaced column counts pawns with a new wearable or weapon by object identity. It cannot prove better protection or accuracy. The tests omit market-value columns from the report. Dropped items may impose hauling, disposal and wealth costs with little combat use.

Six normal instrumented runs charged 2,567 points for 74 specialists, all spawned and already closed, with zero calls to the outfitter. The three automatic teams paid 364, 336 and 337. Fixed 20 paid 540, 540 and 450. This is specific to the immediate-arrival sequence tested. Do not extrapolate the fault to every raid strategy or Guild/site arrivals.

The six stock controls and six current-policy equipment checks delivered the same planned counts and ranks. Even with zero outfit calls in both arms, some outcomes varied widely. With seed 82 fixed, eight guards remained standing in hold against three in stock. A small difference from refit cannot justify a gear price by itself.

## Native raids

Eight defenders under cover, two of each class (fighter, ranger, cleric, wizard). Each row uses five pirate incidents. Full share applies to eligible bodies only. Means count all attackers including protected leaders. Standing includes wounded defenders who can still stand. Fatalities exclude living downed pawns.

| Points / guard level | Class share and rank rule | Attackers | Specialists | Guards standing | Guards dead | Median ticks |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 6000 / 20 | Ordinary | 60.8 | 0 | 8 | 0 | 4442 |
| 6000 / 20 | 20% automatic | 50.8 | 9.8 | 8 | 0 | 4050 |
| 6000 / 20 | 20% fixed 20 | 24.2 | 4.2 | 7.4 | 0.4 | 3403 |
| 6000 / 20 | Full automatic | 20.4 | 19.6 | 5.8 | 0.4 | 3911 |
| 6000 / 20 | Full fixed 20 | 6.6 | 5.8 | 5.6 | 1.4 | 2997 |
| 3000 / 10 | Ordinary | 30.6 | 0 | 8 | 0 | 4483 |
| 3000 / 10 | 20% automatic | 25.2 | 4.6 | 6.8 | 0.6 | 5091 |
| 3000 / 10 | Full automatic | 15.2 | 14.6 | 5.4 | 0.6 | 3652 |

All 40 incident controls ended in defense. This covered, aggressive party is too successful to calibrate a target win rate. Rank, massed fire, range and retreat all affect attrition. Ordinary and mixed groups with more bodies did little against level-20 guards. Fixed full teams caused more fatalities despite similar standing counts. The five seeds are paired cases, not independent samples of every class mix.

## Matched kit experiment

Across 18 additional instrumented runs, every group retained the planned ranks, counts and bill. Comparing normal and refit logs also verified the same kinds and base classes in order. All six refits reached the outfitter for all 74 specialists and changed worn items or weapons for 72. All 18 battles ended in defense.

| Full share at 6000 | Current | Suppressed | Test refit |
| --- | ---: | ---: | ---: |
| Automatic, guards standing by seed 79 / 82 / 93 | 5 / 7 / 4 | 4 / 7 / 4 | 7 / 8 / 7 |
| Fixed 20, same seeds | 8 / 8 / 7 | 3 / 3 / 7 | 8 / 6 / 4 |

The effect changed direction between automatic and fixed. The stock controls also show how widely results vary without an actual change in outfit. A refit is no guarantee of a combat upgrade. Item identities, ongoing AI and individual rolls can differ. Check protection, movement, usable weapon range and actual readiness before drawing pricing conclusions.

## Original recommendation for review

1. Fix the arrival order first. Let the raid generation scope own one explicit fitting opportunity for its newly generated eligible classed members. Preserve the ordinary one-time spawn path for other contexts, including delayed arrivals. Never reset a general world or loaded pawn's flag. Keep protections, tech and mod legality. Check both spawn orders, returners, disabled gear, save loads and consumables.
2. Keep current bands as provisional reservations. Set the final equipment charge to zero for no usable improvement. During initial calibration test half a band for a modest improvement and a full band for a clear weapon or protection upgrade. The current bands are 4 / 12 / 28 / 55 / 90. Never count market price, loot or a sidegrade as combat power. Record unused reservation separately. Do not raise ranks above their draws to spend it.
3. Keep linear headcount and the C2 pyramid. Keep melee unchanged. Test repeated ranged units separately with pursuit and open terrain before repricing. Preserve the player's class share, level override and free-class extreme.
4. Keep the current 15% repeat Fireball charge for the first control. At a 2,126.4 budget only six of the seven low wizards already fit. Test five and six against two, with and without Fireball, before changing the curve. If six still dominate across both layouts with burst available, compare a targeted extra 20% of training on the third and subsequent eligible casters. For six level-5 wizards the current 1,896 becomes 2,049.6, still below the same budget. Also test 35% (2,164.8) to cross the actual headcount threshold. Use a stable price order. Keep caps and bans effective.
5. Repeat with an exposed or moving defense and lower defender strength, plus CE and Medieval Overhaul. These tests do not cover long campaign economics, pathfinding around a base or cross-mod performance.

## Data quality

The 94 rows comprise 40 incident controls, 36 staged duels and 18 equipment checks. Blank gear counters mean uninstrumented. Ignore four startup failures with a missing data junction and use the completed reruns. The first 3,000-point full seed 93 fight logged a destroyed Gun_TripleRocket being spawned during a pawn death. It failed engine validation and is excluded. The same-seed rerun passed. The cause remains open. No combat timing benchmarks from parallel runs.

## Follow-up

### C3-A and C3-B implemented

The active incident defers first fit only for its own fresh, unclassed arrivals. The specialist assignment then uses the ordinary one-time fitter. The incident finalizer closes unused opportunities. Existing pawns, disabled upgrades and equipment protected by the original eligibility rules retain their safeguards. The pre-spawn path consumes the same one-time flag. Smoke-only refit was removed.

Reserve the rank band before spawning. The realized bill uses the actual issue. Estimate short and medium range damage per attack cycle with burst spacing and weapon cooldown, and disallow loss of range. Melee uses the weapon DPS stat. Protection compares sharp and half-weighted blunt armor on torso, legs and head with movement offsets. The thresholds are tuning choices, not a calibrated prediction of win probability.

| Estimated improvement | Charge |
| --- | ---: |
| Weapon below 5% and protection below 0.04 | Zero |
| Weapon at least 5% or protection at least 0.04 | Half |
| Weapon at least 20%, protection at least 0.15, or both modest improvements | Full |

The highest matching band applies. Armor uses a weighted score, not percentage points of damage reduction. A better market price never qualifies an item. Stock weapons in CE are unchanged. Charge the training premium separately, including any repeated caster surcharge. Savings may restore later automatic members towards their own draws, without adding extra bodies, changing the share or exceeding an individual roll. Fixed ranks remain fixed. Unused credit can remain.

[Seven fresh incidents](EquipmentTrials.csv) used the same settings as the original full-share controls, 6,000 points with 20th-level defenders at seeds 79, 82 and 93 in both policies, and 3,000 points with level 10 automatic at 93. In the six late-game incidents, 74/74 reached the fitter once and 72 changed wearable or weapon. Equipment charged 2,479 of 2,567. Automatic seeds 79 and 93 each recovered one level. All seven stayed within budget. The seed 93 midgame repeat completed without the launcher error.

The vanilla one-use launcher consumes itself on equipment loss during a partially fired burst. Dropping equipment as part of death tries to place the destroyed launcher. The guard removes only a partially fired primary using the exact vanilla one-use verb. The unfired case still drops. Verify with -rrfrontier -rrlauncher after zero, one and two shots. This does not change the CE firing implementation.

### C3-C measurements only

[48 comparisons and 24 additional counterspell observations](CounterTrials.csv). These staged wizard fights exclude outfit changes. Use the same three seeds, both directions and both formations. Run with the following arguments. For the separate reaction sample, repeat with only fixed. Instrumentation was added for that repeat, so empty reaction fields in the first series represent no measurement.

```powershell
./Tests/RaidTrials.ps1 @common -Formation many,few -Modes wizards -Levels 17 -Seeds 79,82,93 -Opening hold,stagger -Policy fixed,fixed-ban -WizardCount 5,6
```

| Level-5 group vs two level-17 wizards | Line | Staggered | Total wins |
| --- | ---: | ---: | ---: |
| Five, Fireball available | 6/6 | 4/6 | 10/12 |
| Five, banned | 3/6 | 3/6 | 6/12 |
| Six, Fireball available | 6/6 | 4/6 | 10/12 |
| Six, banned | 3/6 | 5/6 | 8/12 |

Both sides prepare from the raid list in this fixture. Neither side released a banned Fireball. In regular play the enemy ban does not restrict the player. Stagger changes starting distances. These are paired trials and three seeds only. They do not demonstrate a general multiplier or that changing the price from six to five solves the burst problem.

All 48 high-level and 132 low-level participants in the extra 24 runs prepared Counterspell. Count a start when the incoming-cast decision begins the spell, a release at utility resolution and an interruption when the target's active cast is canceled. The high pair started 16, resolved 15 and interrupted 14 casts, including five Fireballs. The low group started 15, resolved 14 and interrupted four, including two Fireballs. In the twelve line fights the elite pair started only six reactions and stopped five Fireballs. Counterspell takes a reaction and must land before release. Simultaneous openings leave little opportunity while the countering pawn is casting. A high success rate on resolved spells alone does not establish coverage.

Keep the 15% rule pending a separate counterplay trial. At the two-elite price of 2,126.4 the six-wizard team costs 1,896 now, 2,049.6 under a hypothetical extra 20% of training after the second qualifying caster, or 2,164.8 at 35%. The latter reduces headcount to five, which won just as often here. Compare a short reaction opportunity for one prepared caster against ordinary openings before changing prices. Test both controllers and retain normal saves, slot limits, reaction costs, player resource policy and spell bans.

## Counterspell during warmup

Keep the existing 15% rule. A prepared hostile or delegated caster can now spend a free reaction and a spare use during a primary cast. The primary retains its target, slot and stance. Ordinary personal Auto is unchanged.

See [CastingCounterTrials.csv](CastingCounterTrials.csv). C4Counter repeats the 48 wizard fights above with the same seeds, both orientations and a 12,000 tick limit. A is hostile and D is delegated. Parallel counts Counterspell resolutions during another cast, regardless of the save.

| Larger side | Earlier wins | Current wins |
| --- | ---: | ---: |
| Five, Fireball allowed | 10/12 | 11/12 |
| Six, Fireball allowed | 10/12 | 9/12 |
| Five, banned on both sides | 6/12 | 8/12 |
| Six, banned on both sides | 8/12 | 10/12 |

In the 24 allowed fights the high pair resolved 17 counters and interrupted 15 casts including seven Fireballs. The low group resolved 22 and interrupted seven including five Fireballs. Combined interruptions of Fireball rose from seven in the earlier instrumented runs to twelve. The larger side still won 20/24. Three seeds and fixed lines give little reason to chase equal wins or add a caster surcharge.

Across all 48 fights one hostile and 25 delegated counters resolved during another cast. The 18-cell lines put offset targets outside counter range. C4Near uses 14 cells and seed 79 with five against two. Both mirrors favored numbers with parallel reactions enabled (four delegated) and disabled (nearIdle). Delaying the first delegated check by 36 ticks (C4Late, nearLate) gave the attackers both wins with no counters. Initiative changes exposure. The separate raid magic probe verifies hostile Fireball plus Counterspell with a cap recheck. Shared eligibility does not imply equal frequency. Revisit timing in mixed raids if hostile casters consistently miss valid opportunities.
