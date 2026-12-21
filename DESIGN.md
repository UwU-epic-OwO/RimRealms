# RimRealms · Character progression

Proposed design for RimWorld 1.7.5041. All balance numbers are starting points for playtesting.

## Current playtest

The [live rules](Guides/Characters.md#class-progression) and [class guide](CLASS_GUIDE.md) cover the twelve classes and 48 subclasses. The first level is free. The shared cap is 20. Existing abilities, skills and passions stay intact. The following notes record earlier design proposals and future plans. Where they differ, the live guide takes precedence.

## Combat XP and Cassandra Classic

The [RimWorld raid budget](https://rimworldwiki.com/wiki/Raid_points) depends on colony wealth, pawns, difficulty, time and adaptation. Enemy composition, raid type and faction can change the result. Pay for each hostile pawn defeated, once on downing or death. Use its pawn kind combat power even outside raids. An enemy that escapes before being downed gives no defeat award. Turrets and traps alone generate no recipient. Recent direct combatants share equally, with any remainder distributed one point at a time. The participation window is 2,500 ticks. This first version does not track support actions.

[Experience.cs](Source/Experience.cs) maps combat power to a custom CR band and uses the [2024 monster XP table](https://www.dndbeyond.com/sources/dnd/br-2024/how-to-use-a-monster). For example, 30–39 is CR 1/2, 40–59 is CR 1, 60–79 is CR 2, 80–99 is CR 3 and 100–139 is CR 4. Each pair of class levels, rounded up, adds one band up to CR 30. This is a tuning assumption. The future raid generator can call RaidCost to budget at least the adjusted band minimum. No enemy classes are assigned and no storyteller budgets are modified in this build.

Core 1.7 Storytellers.xml schedules Cassandra home ThreatBig events after day 11 in 4.6 days on and 6 off, with 1–2 incidents and 1.9 days minimum spacing. The intro, quests and small threats are excluded from this estimate. Assume 1.5 major threats per 10.6 days, 70% leading to a fight for this pawn. Illustrative constant encounters spend 1,950 points on thirty 65-power pirates. Twenty defeated yield 9,000 XP. With three participants sharing each defeat, plus ten combat checks, that gives 3,500 XP per fighter. At 90 work checks a day, 1,800 daily work XP plus combat reaches 355,000 in about 167 days. Work alone at the daily maximum takes 178 days. The standard curve makes early levels fast, with level 3 reachable on the first day.

Run ./Tests/Pacing.ps1 for this estimate or vary -RaidPoints, -Power, -EnemyLevel, -Defeated, -Party, -CombatFraction, -CombatChecks and -WorkChecks. These are model inputs. Actual raid sizes evolve during a run and participation varies per enemy.

## First playable story

Inspect a visiting doctor, a raider and a wild bear before any has a class. Recruit the doctor. Their Wisdom and Medicine skill explain why Cleric looks promising. Choose Cleric at level 1, rescue a wounded shooter with Healing Word, then finish treating the wound with medicine. Take Fighter next for a fighting style. Preview what delaying Cleric 3 costs. Save during a raid, reload and finish the fight with the same injuries, spell slots and build.

## Every pawn has a history

Attributes describe the pawn before any class choice. Show a compact six-score panel on inspection, including for animals and visitors. Hover a score for its origin and current effects. Keep class selection and the level planner separate. Classless is a valid lifelong state.

| World setting | Classless pawns | Classed pawns |
|---|---|---|
| Living world (default) | Generated scores | Keep the same scores |
| Neutral base | Six 10s | Six 10s plus earned advancements |
| Classes only | No block, UI, stat effects or required skill integration | Use the same deterministic origin rules as Living world |

Neutral base keeps attribute effects at vanilla baseline before earned bonuses. Classes only is the compatibility exception to visible attributes from birth. In that mode, derive the origin on first class from the original background and stable identity, independent of class choice. Use a neutral modifier if a spell targets a pawn with no block. Changing settings must never reroll a stored origin or erase advancement. Preview the impact of a setting change.

### Generating scores

- Give humanlikes a stable, pawn-specific spread centered near 10. Prototype 8–12 per score before background bonuses. Use an isolated deterministic seed combining world identity, permanent pawn ID and a generation version. Never consume the simulation's global random stream. The class, faction and player control have no influence.
- Use childhood and adulthood backstories as backgrounds. Each can contribute +2 to one attribute or +1 to two. Prefer authored mappings by BackstoryDef name. For unknown stories, infer from positive skillGains, breaking ties deterministically. Cap the total from both stories at +3 per attribute. Missing stories give no bonus. Apply a newly acquired adulthood story once without rerolling childhood. Do not infer from current skill levels, health or equipment.
- Separate origin, earned improvements and temporary modifiers. Example in STR/DEX/CON/INT/WIS/CHA order: 10/11/9/12/12/8 rolled, +1 DEX and +1 WIS from childhood, +2 WIS from adulthood yields 10/12/9/12/15/8. Taking Fighter, Cleric or neither gives the same starting scores.
- For animals, use species profiles with small individual variation. Example grizzly template 19/10/16/2/13/6. Use full scores for magical contests. For existing animals, subtract the species template's U from the individual's U and use the difference in M for physical bonuses to avoid doubling built-in strength. Give purpose-built fantasy creatures the full curve from 10 by default. A dragon designed for STR 24 starts from its authored base attack and gets the full ×2.68 damage and ×2.96 recovery. Allow a per-species choice. Neutral mode always uses a baseline of 10. Keep needs, intelligence categories, trainability and job eligibility intact. Never require human backstories or skill trackers.
- Infer unlisted animal templates from loaded race properties. Use neutral six-score fallback profiles for mechs and other unmapped non-animal races. Support opt-outs and optional normalization against the human curve. Use shared immutable templates and lazy evaluation for world pawns. No per-tick scan. For existing saves initialize once on first use and persist generated values and their provenance. No new class assignment on migration.

## Skills are what pawns do

Keep the twelve vanilla skills, their XP, passions, restrictions and job outcomes on the vanilla Bio tab. RimRealms's sheet shows the stats that abilities change and their current values. Passions continue to affect vanilla learning and grant no extra RimRealms bonus. Class features can improve a named outcome directly without changing the flame. An accomplished doctor with no passion retains their skill.

Use the pawn info card as the design checklist. Start with an outcome the game already resolves, identify the attributes that matter, and preserve existing skill contributions. A single attribute can feed many outcomes. A single job can use several attributes. There is no list of extra RPG skills to train or roll.

| Tabletop idea | Where the player sees it |
|---|---|
| Medicine, Animal Handling, Persuasion | Medicine, Animals and Social already cover these. WIS helps tend quality, WIS and CHA help taming, CHA helps negotiation. |
| Athletics and Acrobatics | Carrying, mining, movement and melee dodge. No Athletics XP. |
| Perception, Stealth, Sleight of Hand | Spotting and avoiding a trap share one chance. Hunting stealth already uses Shooting and Animals. Precise hands also help surgery and manufacturing. |
| Nature and Survival | Plants, Animals and existing foraging, growing and hunting stats. |
| Arcana, Investigation and technical knowledge | Intellectual covers study. INT helps research, reading and hacking. For a future magical trap, use the same trap resolution with INT contributing once if the trap can identify itself as magical. Ordinary traps already benefit from awareness and dexterity. |
| Insight and Performance | Fold into existing negotiations, animal handling, artistic work or social effects where relevant. Keep vanilla art quality. |
| History, Religion, Deception and other unused distinctions | Omit as independent mechanics. No new jobs solely to justify a skill. |

## Class training

Keep signature combat features on the class track. Let players choose how that training helps between fights. Training is a passive feature that modifies existing pawn stats directly. It grants no skill levels, passions, attribute changes, extra rolls or separate XP. Backgrounds and practice still matter. A Fighter can haul more and mine faster without gaining Mining yield or bypassing a work restriction.

At character level 1 choose one training option from the starting class alongside its usual features. A later class offers its own choice at class level 3 to discourage collecting bonuses from single-level dips. Each choice advances automatically at levels 5, 9, 13 and 17 in the granting class. Use the current tier only. Keep the character-level proficiency number for magic separate. These timings and values are playtest proposals.

### Fighter example

Choose one independently of Fighting Style. Each entry is a relative change to the named vanilla stat per tier.

| Training | Effects per tier | Colony role |
|---|---|---|
| Athletics | CarryingCapacity +5%, MiningSpeed +3%, DeepDrillingSpeed +3% | Hauler and miner |
| Field Engineering | ConstructionSpeed +4%, SmoothingSpeed +4% | Fortifications and rebuilding |
| Scouting | HuntingStealth +5%, PawnTrapSpringChance −5% | Hunter and scout |
| Animal Handling | TameAnimalChance +3%, TrainAnimalChance +3% | Animal handler |

| Fighter level | 1–4 | 5–8 | 9–12 | 13–16 | 17–20 |
|---|---:|---:|---:|---:|---:|
| Athletics · carrying capacity | +5% | +10% | +15% | +20% | +25% |
| Athletics · mining and drilling speed | +3% | +6% | +9% | +12% | +15% |

Show the current and next effects in the planner, including actual before/after pawn stats, disabled jobs and capped benefits. In the level table, put the choice and its upgrades on the granting class row. A Fighter 4 / Wizard 5 who started as Fighter still has tier 1 Athletics. Previewing Fighter 5 shows tier 2. Choosing Wizard 6 leaves Athletics unchanged.

Store a training identifier and its granting class. Derive bonuses from committed class levels. Prevent duplicate selections across classes and offer alternatives. Add overlapping training adjustments on the same stat before multiplying once, separately from the attribute factor. Apply ordinary vanilla bounds. For example, STR 16 and Fighter 5 Athletics give 1.576 × 1.10 = 1.7336 times baseline carrying capacity before rounding and limits. Check actual hauling with heavy and light stacks since stack size can limit a trip. Test that preview, cancellation and reload never apply a bonus twice.

## Pawn info card balance sheet

Each vanilla stat belongs to exactly one attribute schedule, even when several abilities contribute. Minor means every point. Major means a distinct benefit unlocked or improved at even scores. A +1 from 15 to 16 moves both schedules, but each stat changes only once. Class training and spells remain independent.

### Minor bonuses · every point

Let P = score − 10. Use U = P + P²/10 for positive P, otherwise U = P/4. At 10, 11, 12, 16, 20 and 24 the weights are 0, 1.1, 2.4, 9.6, 20 and 33.6. This keeps ordinary variation small and makes exceptional ability increasingly valuable. Use full precision until display.

Multiply each coefficient by its own ability's U. Sum contributions to a stat before applying one change. Percentages are relative, pp means percentage points, rating means an offset before the vanilla probability curve. Every stat on this track changes at odd scores too. Training multiplies separately.

| Vanilla StatDef | Change per U |
|---|---|
| CarryingCapacity | STR +6% |
| AimingDelayFactor | DEX −1%, WIS −1% |
| StaggerDurationFactor | CON −1%, STR −1% |
| MiningSpeed, DeepDrillingSpeed | STR +4%, CON +1% |
| ConstructionSpeed | DEX +1.5%, STR +2% |
| GeneralLaborSpeed | DEX +2.5%, INT +1.5% |
| PawnTrapSpringChance | DEX −2%, WIS −2% |
| HuntingStealth | DEX +2%, WIS +2% |
| FilthRate | DEX −1.5%, WIS −1.5% |
| CleaningSpeed | DEX +2% |
| ImmunityGainSpeed, InjuryHealingFactor | CON +2.5% |
| RestFallRateFactor | CON −1.5% |
| ReadingSpeed | INT +5% |
| HackingSpeed, DrugSynthesisSpeed | DEX +1%, INT +3% |
| MedicalTendQuality | INT +1%, WIS +2% |
| MedicalOperationSpeed | DEX +2%, INT +1% |
| PlantWorkSpeed | DEX +1%, WIS +2% |
| FoodPoisonChance | WIS −2.5%, INT −1.5% |
| TameAnimalChance, TrainAnimalChance | WIS +1.5%, CHA +1.5% |
| ArrestSuccessChance | CHA +4% |

Remove the old 1.50 ceiling for increasing multipliers. For reductions through 60% use the table directly. Beyond 60% use remaining factor 0.40 / (1 + (reduction − 0.60) / 0.40), with reduction expressed as a fraction. This keeps gains meaningful above 20 without negative damage or zero delays. Apply the game's own bounds, including the 1% minimum mental break threshold.

The following utility stats scale linearly per point above or below baseline, with a minimum factor of 0.25. CON grants 7.5% sleep recovery, WIS grants 2.5% surgery success and 10% foraging, CHA grants 15% animal bonding.

### Major bonuses · every modifier

The signature effects below use U at the last even score. Round each contributing ability and its species baseline down separately before computing the difference. This retains the original even-score power curve. STR 14 and 15 both grant +28% melee damage. STR 16 grants +48%. Each source advances independently, so DEX 15 to 16 improves melee hit even if STR stays at 15.

| Vanilla StatDef | Change per even-score weight |
|---|---|
| MeleeDamageFactor | STR +5% |
| MeleeHitChance | STR +0.6 rating, DEX +0.25 rating |
| ShootingAccuracyPawn | WIS +0.2 rating, DEX +0.6 rating |
| IncomingDamageFactor | CON −2.5% |
| MoveSpeed | DEX +1.5% |
| MentalBreakThreshold | WIS −0.75 pp |
| NegotiationAbility | CHA +3.5%, WIS +1% |
| TradePriceImprovement | CHA +0.4 pp |
| ResearchSpeed | INT +5% |
| SocialImpact | CHA +4% |

These remaining major effects scale directly with the D&D modifier.

M = floor((score − 10) / 2), so 9 gives −1. For the positive side use the table. At zero use baseline. Below zero retain the previous penalties of 1 dodge rating and 2 pp pain threshold per missing modifier. For other major effects use the signed coefficient times M except for the recovery rules below. These modifiers never write to a minor stat.

| Source | Vanilla StatDef | Positive modifier effect | At 20 |
|---|---|---|---|
| STR | MeleeCooldownFactor | Divide recovery time by (1 + 0.04 × M²) | Half cooldown |
| DEX | MeleeDodgeChance | +2 rating × M | +10 rating |
| DEX | RangedCooldownFactor | Divide between-burst recovery time by (1 + 0.15 × M) | 1.75× recovery rate |
| CON | PainShockThreshold | +3 pp × M | 80% to 95% on a standard pawn |
| INT | GlobalLearningFactor | +20% × M | +100% learning rate |

For negative M, use recovery divisors 1 + 0.04 × M for STR and 1 + 0.05 × M for DEX. Floor the multipliers and divisors in the modifier table at 0.25. Keep spell difficulty on the normal INT, WIS or CHA modifier. Recompute from scores on change without accumulating bonuses.

### Combat examples

| STR | Melee damage | Recovery rate | Ideal melee throughput |
|---|---:|---:|---:|
| 10 | ×1.000 | ×1.00 | ×1.00 |
| 11 | ×1.000 | ×1.00 | ×1.00 |
| 12 | ×1.120 | ×1.04 | ×1.16 |
| 15 | ×1.280 | ×1.16 | ×1.48 |
| 16 | ×1.480 | ×1.36 | ×2.01 |
| 20 | ×2.000 | ×2.00 | ×4.00 |
| 24 | ×2.680 | ×2.96 | ×7.93 |
| 30 | ×4.000 | ×5.00 | ×20.00 |

- Throughput assumes uninterrupted cooldown-limited attacks at equal hit rate before armor, animation, tick rounding and game limits. Preserve weapon damage types and penetration. Firearms gain accuracy and faster handling, with damage per projectile set by the weapon.
- Feed offsets into vanilla hit and dodge curves. In Core 1.7, moving melee hit rating from 10 to 13 takes the curve from 80% to 83% before dodge. Shooting rating 10 to 13 takes per-cell accuracy from 97% to 97.75%. Check actual target previews at multiple distances with cover and injuries. No second hit roll, skill XP or flat bonus to final probability.
- CON 20 halves incoming damage and raises a standard pain shock threshold to 95%. CON 24 leaves 25% incoming damage and hits the vanilla 99% pain threshold cap. Test noncombat hazards, existing damage reduction, bleeding and vital organ loss. No separate HP pool.
- Preview both schedules for each +1 choice. Test 9 to 10, 10 to 11, 15 to 16, 20 to 24, gear removal, expiring buffs and save/load. Include classed pawns, an ordinary animal and a full-power creature. Compare Haste and high-level attack timing against vanilla cooldown floors.

### Stacking, visibility and tests

- Keep WorkSpeedGlobal available for broad effects like Haste. It already feeds GeneralLaborSpeed, MiningSpeed, ResearchSpeed and many other stats. Apply permanent bonuses at the specific stat only. Never add another DEX or INT factor at the crafting recipe. Do not change Manipulation or Sight to grant work bonuses.
- In the info card, show a single source line with the contributing attributes and units. The character sheet can link back to affected stats. Handle normally hidden stats such as PawnTrapSpringChance when modified. Preserve zero values for multiplicative changes, eligibility, vanilla caps, trait effects and other mods' adjustments.
- Example human with DEX 16, INT 14 and WIS 16 has +32.4% general labor speed, +28% research speed, −28.8% filth rate and a 27.8% break threshold from a 35% base. The pawn trap factor becomes 0.616 from 1.00. This scales the applicable chance, never subtracts 24 percentage points from the final probability. No new detection roll or disarm command.
- In the installed 1.7 build, Building_Trap.SpringChance references both the pawn and trap stats. Pawn_FilthTracker.Notify_EnteredNewCell reads FilthRate. Test unaware and known traps separately, with and without Nimble. Check filth across human and animal movement. Do not promise effects on every trap subclass, carried dirt, blood or floor type.
- Compare the same pawn at all 10s against a vanilla control. Test low scores, mixed scores, work restrictions, species baselines, traits and injuries. Check general labor under Haste (1.324 × 2 = 2.648 before other factors), research at equal Intellectual, and mood at 33% with and without WIS 16. Validate changed job times as well as displayed values. No extra skill XP, job rolls or repeated bonuses from passions.

## Power curve

Ordinary people remain close to vanilla. High-level classes deliberately outgrow ordinary raids. Balance endgame magic by spell availability, preparation, casting time and consequences. Preserve extreme outcomes. A prepared level 20 Wizard should be able to rout a conventional raid alone. Test a rank 9 area spell that devastates multiple enemy groups, destroys cover and leaves fires, alongside a powerful defensive or mobility option. Check the result on an actual raid map, including friendly fire and frame time. Give martial heroes similarly decisive turns in real time through sustained attacks, mobility and reactions. Enemy classes and custom raids come later as separate options.

## Character rules

- Choose a first class for eligible colonists using their existing attributes. Keep builds through recruitment changes and caravans. No DLC required as a design goal.
- Modifier = floor((score − 10) / 2). Normal advancement cap 20. Show before/after values in the builder.
- Work, combat participation and shared defeat credit follow the current [experience rules](CLASS_GUIDE.md#experience).
- Level cap 20 across classes. Each level advances one class. Start with unrestricted multiclassing. A class gains its subclass at class level 3 and feat or ability improvement at class level 4. Grant duplicate features only once unless explicitly stackable.
- Total level sets proficiency (+2/3/4/5/6 at 1/5/9/13/17). Reserve numerical proficiency for spell difficulty and trained magical saves. Use d20 only for magical saves without a suitable vanilla resolution. Ordinary shooting, melee and labor retain their own resolution. Roll once per hostile effect when needed, e.g. d20 + relevant defense modifier against 8 + casting modifier + proficiency. Show the result in the combat log. Avoid a second accuracy check for a projectile that already had to hit.

## Level planner

Use an original RimWorld window with a fixed name column, 20 character-level columns, horizontal scrolling when necessary and a detail pane. A cell shows the class level gained and its feature icons. Empty cells mean that class did not advance. Highlight the current column, outline the pending one, dim future choices. Always show the forecast assumption. Allow a player to change individual future columns without committing them.

| Character level | 1 | 2 | 3 | 4 | 5 | 6 | 7 |
|---|---|---|---|---|---|---|---|
| Magic proficiency | +2 | +2 | +2 | +2 | +3 | +3 | +3 |
| Fighter | F1 Style + training | F2 Surge | | | | | F3 Champion |
| Wizard | | | W1 Spellbook | W2 Recovery | W3 School + training | W4 Feat | |
| Highest spell rank | — | — | 1 | 1 | 2 | 2 | 2 |

Hover a feature to see its requirements, effects in RimWorld units, and source. Selecting a class shows the next unlock and what the other path delays. Confirm commits one earned level atomically. Cancel discards edits. Future plans never grant abilities. Use the same progression calculation for previews and actual grants.

## Combat and magic

Use 60 simulation ticks per normal-speed second. Pause freezes effects and faster play speeds advance them proportionally. Show combat durations in seconds and long effects in colony hours. One ordinary colony hour is 2,500 ticks.

- Fighter gets a style, Action Surge (a short burst of attack and recovery speed), Champion and an improvement. Rogue gets a conditional Sneak Attack against an engaged target, a dash, Thief and an improvement. Limit Sneak Attack by time and weapon eligibility to avoid multiplying every bullet in a burst.
- Wizard gets a spellbook, Arcane Recovery, Evocation and an improvement. Cleric gets prepared divine spells, Channel Divinity, Life and an improvement. Keep the first subclass per class fixed for testing. Test a small shared feat pool alongside +2 or split +1/+1.
- Shared spell slots use summed Wizard and Cleric levels. Spell access and casting attribute belong to each class. Wizard 2 / Cleric 1 has rank 2 slots but only rank 1 spells. Allow upcasting where defined. Cantrips cost no slots and have cast time or cooldown. Allow unlimited spell preparation while undrafted and between casts. Track a separate 24-hour deadline for each spent slot and Arcane Recovery. Mature slots wait for an awake, non-downed caster with at least 50% Consciousness and a Rested rating. Ignore fatigue when no Rest need exists. No resets on map travel.
- Use manual casting through pawn commands. Validate range, sight, target, resources and friendly fire before casting. Spend on successful release. One concentration effect per caster. Replace on another concentration cast, end on incapacitation or death, check on injury. No full-map polling.

| Spell | First experiment |
|---|---|
| Fire Bolt | Aimed projectile with vanilla burn damage and ignition risk. |
| Mage Armor | Use normal steel plate coverage and ratings for six colony hours. Compare each hit against worn armor and apply only the better protection. Shields remain independent. |
| Magic Missile | Small guaranteed hits against a visible enemy, still resolved against armor. |
| Healing Word | Heal natural injury damage at range. Spare the Dying handles emergency tending. Scars and missing parts remain. |
| Bless | Brief concentration buff to melee and shooting accuracy. |
| Sacred Flame | Targeted burn with a Dexterity save. |
| Haste | Wizard 5 test case. For 20 seconds (1,200 ticks), multiply movement and global work speed by 2 and melee cooldown and aiming delay by 0.5. Require concentration. Keep weapon reloads and burst timing intact. Measure actual throughput. |

## Delivery and checks

1. Build and test world generation, background mapping, pawn stat effects, inspection and all three settings before classes. Then add the planner, Fighter and Wizard through 3, manual level grants, Fire Bolt and Mage Armor. Check first class choice, cancellation, multiclassing and reloading before expanding.
2. Reach 5 in all four classes. Add the remaining spells, XP, feats, concentration, rest and shared slots. Compare Haste against identical injured, healthy and equipped controls. Test a working doctor, a melee pawn and a rifle user at multiple game speeds.
3. Fill 6–20 in tested bands, add subclass choices and expand toward the 12 core classes. Test a martial, a full caster and a mixed build at each milestone. Leave unfinished levels visibly unavailable. Defer monsters, dimensions and enemy progression.

Use XML definitions for content and C# for state and rule evaluation. Prefer native abilities, temporary health effects and stat factors. Isolate any necessary patches, especially damage interception. Validate on clean Core first, then separately with combat overhauls. Keep third-party implementation code out of the project.

Regression checks include level 21 rejection, returning to a class after a gap, shared slots independent of class order, no duplicate unlocks on reload, mid-cast cancellation, save during concentration, barrier depletion, caravan travel and simultaneous casters. Compare identical pawns before and after recruitment, taming, first class, adulthood, settings changes and save migration. Check neutral controls against vanilla and classless compatibility controls for absent blocks. Benchmark a large raid and animal herd.
