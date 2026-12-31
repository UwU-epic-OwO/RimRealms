# Phase C · Combat trials

See [C3 longer battles and equipment delivery](RaidC3.md) for the current tests. In particular, a reserved gear allowance does not prove that the outfitter ran. See [the fix and counterspell measurements](RaidC3.md#follow-up).

Rounds one through four describe the previous planner and AI. For current behavior see round five. For party tests the requested level now sets all eight defenders' levels in both fixed and automatic modes. Automatic uses the live colony ceiling. Keep guardLevel identical across controls.

## What one row means

One row is one real immediate pirate attack, or the specified supplier's attack, on a fresh copy of a colony. The ordinary control uses the same loaded mods and disables extra classes. It keeps RimRealms combat rules. Changing a faction, load order, save, lineage setting, weapon system or seed defines a separate comparison. Use the same seed and defender setup within a comparison.

1. Start with a disposable local game copy containing the smoke DLL from `./Build.ps1 -Smoke`. Use a template profile with Config/ModsConfig.xml, Config/Prefs.xml and Saves/autostart.rws. Its saved map must have room for a clear 31 × 15 range. Use a colony without active incidents. Campaign saves and the normal installation should stay outside the test copy.
2. Run the PowerShell 7 script below. Each job gets its own savedata folder. Keep Parallel at 1 for timing. Parallel jobs are useful for functional checks but contend for CPU, memory and graphics resources.
3. Require PASS in frontier.txt and verify the participants and actual classes in each row. Compare the status file with the requested cases. An empty incident is missing combat data, never a defender win. If an ordinary control succeeded but another mode produced an empty group, investigate generation before comparing performance.

```powershell
./Tests/RaidTrials.ps1 -Game $gameCopy -Profile $template -Points 1500 -Levels 10 -Seeds 79,82
./Tests/RaidTrials.ps1 -Game $gameCopy -Profile $template -Points 6000 -Levels 20 -Seeds 79 -Modes ordinary,full,wizards
```

The runner crosses budgets, levels, seeds, modes and formations. Use `-Formation line,spread` to compare a three-cell line against a staggered deployment. The stagger also changes individual engagement distances. For a specific tech level, use `-Faction` and an existing faction def in the template. A neutral supplier is made hostile only in the disposable copy. Use `-Population native` for the supplier's original pool or `-Population fantasy` for Biotech with the external conversion slider at 100%. Authored organizations keep their own weights. Check actual xenotypes in the log. Native on a Biotech profile does not force baseliners.

## Eight defenders

Use the following cases with the base game, Harmony and Core on the same template. All use an eight-person stagger, alternating between 7 and 12 cells west of center at two-cell intervals from south to north. Each covered position starts with a sandbag immediately east. There are no turrets, walls or traps.

- `open` and `cover` use normal flak vests and assault rifles without and with sandbags respectively.
- `bows` uses greatbows and plate armor behind sandbags. `marine` uses excellent charge rifles and excellent marine armor there. Both change the whole loadout, so these rows cannot isolate quality from technology.
- `party` uses the covered rifle setup with two fighters wielding longswords in place of rifles, two rangers, two clerics and two wizards. All eight use the highest resource setting. Movement is a separate control and remained at its default of holding position. Only the non-party fixtures receive scripted attack orders. Check defender spell releases separately from raider spells.

```powershell
./Tests/RaidTrials.ps1 -Game $gameCopy -Profile $template -Ticks 3600 -Formation cover,party -Modes ordinary,mixed,full,casters -Seeds 79,82
./Tests/RaidTrials.ps1 -Game $gameCopy -Profile $template -Ticks 3600 -Formation bows,open,marine -Modes ordinary,casters -Seeds 79
./Tests/RaidTrials.ps1 -Game $gameCopy -Profile $template -Ticks 3600 -Formation party -Modes full,casters -Levels 5,15 -Seeds 79,82
./Tests/RaidTrials.ps1 -Game $gameCopy -Profile $template -Ticks 3600 -Formation party -Points 3000 -Levels 15 -Modes ordinary,mixed,full,casters -Seeds 79,82
```

`defense` means no standing raider remains on the map and at least one defender stands. Retreat off the map counts. `raid` is the converse. A simultaneous loss is a draw. Do not count timeouts as victories even when a survivor may be fleeing. For defense wins only, compare the market value of surviving tracked drops, items still held by downed attackers and items on corpses on the map separately. These are gross snapshots. Stripping, path access, sale discounts, deterioration and player losses affect actual proceeds.

## Method and limits

The incident uses its native group maker, immediate strategy, edge arrival and faction equipment. After generation the trial moves the group onto a prepared field. In the initial line and spread tests they face four drafted colonists holding assault rifles and wearing flak vests. Defenders have shooting and melee 12. The nearest standing target is reconsidered every 60 ticks when no valid attack is in progress. In the default line the defenders start three cells apart. Larger groups spread into several ranks. This deliberately exposes clustered targets to area attacks. A new game process isolates each fight from previous injuries, deaths, spells, dropped items and world pawn reuse.

- Ordinary, mixed and full request 0%, 20% and 100% classes. Casters and wizards request 100% from a restricted pool. Leaders and returning pawns can remain ordinary. Class cost is 100%. Level is a target. The levels column sums actual delivered class levels.
- Ticks run until one side has no standing members or the time limit is reached. First loss is the first non-standing participant on either side. Standing counts exclude dead, downed, captured and departed pawns. Only the dead columns confirm deaths. A time limit with both sides up is unresolved.
- Casts count successful hostile spell releases. Net slots are the change in remaining slots, including any recovery. See frontier.txt for spell IDs. Defensive powers, consumables and cantrips can change the result without spending slots.
- Initial kit measures equipment, worn apparel and inventory immediately before the equipment pass for upgraded pawns. Others use their arrival gear. Issued kit measures those items at staging. Loose gear counts surviving tracked items lying on the map at the cutoff. It omits gear on bodies, destroyed items and split or merged stacks that lost their identity. A low figure alone cannot establish a safe loot economy.
- Time per tick includes the test driver and game simulation. Rendering, startup and group generation are outside the timer. Simultaneous test processes make those numbers unsuitable for a performance guarantee.
- CE defenders start with a loaded magazine. They have no guaranteed resupply. Compare within the same mod and ammunition settings.

## Initial observations

See [accepted pilot rows](RaidTrialResults.csv). Only complete engine-clean fights are included. The initial controls and spread tests run on Core and Harmony. CE and CE with Medieval Overhaul use separate all-DLC templates. The Medieval Overhaul only pair uses the base game. Results from different templates do not measure an isolated mod effect.

| Points | Level target | Seed | Formation | Ordinary attackers | Ordinary ticks | Casters | Caster ticks |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1,500 | 10 | 79 | Line | 15 | 822 | 3 | 196 |
| 1,500 | 10 | 79 | Spread | 15 | 746 | 3 | 623 |
| 1,500 | 10 | 82 | Line | 13 | 1,651 | 3 | 278 |

All six rows ended with no standing defenders. The share and cost sliders remained independent. The default mixed group on seed 79 had one ranger among eight attackers and finished in 1,213 ticks. The classed party and the caster-only party had the same headcount but differed considerably in time to incapacitate the defenders.

At 1,500 points and level 10, seed 79 produced 15 ordinary attackers, eight mixed attackers including one ranger, three classed attackers in the balanced pool, and three full casters. The balanced trio took 1,358 ticks to remove the four defenders from combat. The caster trio took 196 ticks with Hypnotic Pattern, Synaptic Static and two Fireballs. At 6,000 points the wizard pool brought four level-20 wizards and a protected leader. Its two recorded releases were both Fireball. These runs measure the entire party in one formation. They do not isolate a wizard's fair point value or the impact of ninth-rank spells.

With the same seed and the spread option the bard and two wizards retained the same weapon types but released 15 spells over 623 ticks, including two Holds and three Magic Missiles. The issued kit total also varied slightly between starts. A seed controls the incident draw, not every aspect of the simulation. Do not attribute the entire difference to spacing.

At 500 points, seed 75 generated no group in the ordinary, mixed or full cases. Retain this as a matched empty control outside the combat results. Seed 79 produced all three fights. The first CE runs logged missing material on the test vest and were rejected. The probe now supplies the active definition's default material.

The 3,000-point mixed and ordinary pair with both CE and Medieval Overhaul finished in 531 and 536 ticks. A CE-only ordinary control logged a destroyed triple rocket launcher being dropped on incapacitation and a hunkering error. This occurred with the raid class share at zero. Reject that run. Its stack trace goes through the equipment tracker during the downing event. A repeat at the same budget and seed ran cleanly in 651 ticks, compared with 745 ticks for the mixed group. The responsible mod or engine path is unconfirmed.

At 10,000 points, 104 ordinary pirates cleared the line in 436 ticks. Eight level-20 wizards plus a leader did it in 426. The wizards used Time Stop once. At those budgets four unclassed shooters are a stress fixture, not an adequate balance test.

The Biotech supplier checks use an independently saved world with the four organizations. The Verdant Compact sent eleven fighters including a bard and a fighter. Iron Tusk sent eight including a level-8 cleric and a non-classed Neanderthal. The native xenotype is expected to survive the population draw. These checks verify delivery and do not rank the factions.

Before adjusting the premiums, compare additional seeds at the same budget and vary cover, spacing and defender strength. A four-person line that loses every fight cannot measure the difference in win probability. Validate separately how much wealth is recoverable after victory. Keep technology and mod comparisons paired by template.

## Second round · Covered positions and delegation

[RaidDefenseResults.csv](RaidDefenseResults.csv) contains 38 clean trials from the four commands above (18 defense, 4 raid, 16 timeout). These unequal groups of scenarios do not estimate a campaign win rate. The incident seed changes the pawn pool and combat rolls. Class draws also depend on the faction and game tick, so the two seeds often exercise the same composition. This round used Core and Harmony without expansions, CE or Medieval Overhaul.

At 1,500 points and target level 10, the delegated party finished with eight standing in both seeds against ordinary pirates (15 or 13), mixed pirates (eight including one ranger) and the full party (druid, ranger and rogue). Both wizard pairs with a bard left one defender standing against three attackers at timeout. Each pair released five Fireballs. Against covered rifles the same two caster teams left one and zero standing. In seed 79 alone, ordinary pirates overwhelmed the open rifles but six covered rifle users remained at timeout. Excellent marine gear left eight up against ordinary attackers and three against casters.

On those six delegated defense wins, average loose value was 4,232 ordinary, 4,042 mixed and 1,896 full. Including downed and corpse holdings raises the figures to 7,781, 5,097 and 2,090. Avoid extrapolating this to lower-tech suppliers, modded markets or settings with the premium disabled.

At 1,500 points the restricted caster draw went from five at level 5 to three at 10 and a lone bard at 15. Both lone bards lost in under 210 ticks. At 3,000 points the level-15 wizard pair and bard left six and eight defenders standing. Level, kit, initiative, control and the number of actions all matter. A flat increase to all caster costs risks more solitary attackers.

### Pricing experiment for review only

Keep base costs, equipment, ancestry and the two player controls unchanged. Compare current prices with a 10% and 20% surcharge on the training component of each additional Fireball-capable enemy after the first. Use the same legal raid kit, spell restrictions and rank for reservation and final pricing. Scale the surcharge with the existing class cost slider. No extra charge at zero or when the spell is unavailable. This isolates a testable hypothesis about overlapping bursts. Other spells and the bard may explain some of the observed effect.

Track when a small change drops an entire attacker. Compare retaining the roster by reducing the extra caster's rank in adaptive mode against simply losing a seat. Respect fixed level and forced class-share settings. Vary game tick, incident seed, supplier and defender placement, and include a Fireball ban control. Record the first 600 ticks of casualties and actual retreats alongside the final result. No live balance changes in this round.

## Third round · Burst pricing and numbers

[RaidPricingResults.csv](RaidPricingResults.csv) contains the composition tests and matched skirmishes. Use the same template as the second round. Parallel runs are suitable for checking the actual roster and point limits. Small differences in generated kit and timing remained between fresh processes even with the same incident seed. Compare delivered levels and budget first. A change in casualties without a change in roster does not establish a causal effect of the price.

```powershell
$common = @{Game=$gameCopy; Profile=$template; Ticks=3600}
./Tests/RaidTrials.ps1 @common -Formation party -Modes casters -Seeds 79,82 -Policy auto -Rates 0,10,15,20
./Tests/RaidTrials.ps1 @common -Formation party -Modes casters -Seeds 82 -Points 1450 -Policy auto -Rates 0,10,15,20
./Tests/RaidTrials.ps1 @common -Formation party -Modes casters -Seeds 82 -Points 1450 -Policy fixed,auto-ban
./Tests/RaidTrials.ps1 @common -Formation party -Modes casters -Seeds 79 -Delays 37 -Policy auto,auto-ban
./Tests/RaidTrials.ps1 @common -Formation many,few -Modes rifles,melee,wizards -Seeds 79,82,93 -Levels 15,17
```

For incidents, `rate` varies only the additional Fireball training charge. The slider for the whole class package stays at 100%. Auto derives its target from the eight level-10 defenders. Fixed requests level 10 without a downgrade. The price preview and final ledger both exempt the most expensive qualifying attacker. Class, level, spell access and the raid kit establish eligibility before combat. A character can be priced for a spell without getting a turn to cast it. No surcharge applies to the weapon, armor, body or ancestry. `earlyA` and `earlyD` report standing attackers and defenders after 600 ticks or at an earlier cutoff. Blank retreat counts predate instrumentation. A retreat count records standing attackers in exit or flee behavior at cutoff.

At 1,500 points both draws retained a bard and two level-10 wizards at all four rates. At 15%, prices moved from 1,265 to 1,302.2 and from 1,426 to 1,478.8. Delaying seed 79 by 37 ticks changed the draw to sorcerer, druid and warlock. Both the allowed and banned versions cost 1,269. They released one and zero Fireballs respectively.

The 1,450-point seed 82 case sits between price bands. With the surcharge off the three level-10 attackers cost 1,426. At 10%, 15% and 20% the automatic allocator retained two tens and one eight for 1,339.6, 1,352.4 and 1,365.2 points. Rank 9 costs as much as rank 10 for this member. Fixed 10 at 15% instead sent two attackers for 936 points. Banning Fireball restored all three tens at 1,426 and no hostile Fireball was released. Other spells still threatened the line. The observations support the budget behavior but cannot distinguish an optimal rate among 10%, 15% and 20%. Keep the provisional 15% for further tests.

### Matched skirmishes

These are constructed fights outside the incident generator. The large side has six level-5 fighters with rifles, six level-5 barbarians with swords or seven level-5 wizards with rifles. The small side has two of the same class at the requested elite level. Both start in lines 18 cells apart with normal equipment, flak vests and combat skills of 12. The weapons are held constant by class. Pawn traits, class resources and generated spells can differ. The large side attacks in `many` and defends in `few`. The raider uses the hostile controller, the colonist uses the highest delegation resource setting with the default hold order. Each seed is played both ways. The roles rotate across newly generated groups, not cloned individuals.

For this comparison normalize the body to 100 points, disable the equipment upgrade and include the same training and combination prices on both sides. Ignore the incident budget in duel mode. The first series against level 15 costs 1,320 vs 1,120 for martials and 2,216.8 vs 1,782.4 for wizards. The larger side won 15/18 but also had more points. The second series uses level 17 for equal martial costs and a 4.25% advantage for the larger wizard team (2,216.8 vs 2,126.4).

| Larger team against level 17 | Attacking W/L/unresolved | Defending W/L/unresolved |
| --- | --- | --- |
| Fighters with rifles | 3/0/0 | 2/1/0 |
| Barbarians with swords | 2/0/1 | 1/2/0 |
| Wizards with rifles | 3/0/0 | 0/3/0 |

The attackers won every wizard battle in the second series. For martial classes combined, the larger side won eight of twelve, lost three and had one timeout. Keep linear body cost for now. Three mirrored seeds are too few to estimate a universal headcount multiplier. Test a small increase to ranged martial training separately from existing Fireball pricing, varying distance, cover and target selection before changing live costs. No CE or Medieval Overhaul in these 52 battles.

## Fourth round · Wizard openings

[Opening data](WizardOpenings.csv) uses the level-17 duel setup above. The role, budget and equipment are held constant within each seed and direction. Compare seven level-5 wizards attacking two level-17 wizards and the reverse. The hostile NPCs always attack. The player side always defends on maximum spending. The test isolates decisions in this lane. It does not separate faction, spawn order, unit generation, movement AI and deployment geometry completely.

```powershell
./Tests/RaidTrials.ps1 -Game $gameCopy -Profile $template -Levels 17 -Modes wizards -Formation few,many -Seeds 79,82,93 -Ticks 3600 -Opening hold,move,armor,both,offense
```

- Hold uses the default movement policy. Move permits unrestricted pursuit. Armor prepares the same paid Mage Armor as a raider before tick one and checks expenditure of a level-one slot. Both combines pursuit with paid preparation.
- Offense starts without a defender ward, holds position and lets the normal delegated offensive pass act on its existing threat before the normal defensive pass for the first 180 ticks. The smoke-only hook leaves counterspells, triage, spell availability, collateral and spending checks in place. There is no new player setting.
- PreA and preD count active Mage Armor effects at staging. FirstA and firstD list each caster's first successful release and its elapsed tick. Omit casters who never completed a release. MovedD counts distinct defenders observed away from their starting cell, including involuntary movement. It cannot identify who ordered a move. A timeout leaves both sides standing.

All attackers in the four control arms entered with paid Mage Armor. The hostile controller can search multiple enemy positions for a safe area spell. Player automation checks the current enemy position and additionally protects items, construction, stockpiles and home cells where relevant. It normally runs defense before offense. In these short-range fights, all 54 defenders without a prior ward first released Mage Armor. All 54 with a prior ward opened with Haste instead. Raiders won 6/6 in each control. Enabling movement or equalizing the initial ward alone did not eliminate the disparity.

In the six offense-first tests, the seven level-5 wizards won in both directions on all three seeds. As defenders they released 4, 4 and 3 opening Fireballs. In the reverse fights only one of the two level-17 defenders finished an opening spell in each run, always Ice Storm. All six fights ended by tick 200. This suggests a decision-order problem in the original tests and a separate opening burst problem when both sides attack immediately. The seven wizards also have a 4.25% cost advantage. Do not fit a universal headcount multiplier from these fights. Check a shared threat-aware opening against dispersed and mixed targets before pricing the [proposed level distribution](RaidLevelProposal.md). No production decision logic changed.

## Fifth round · Delegate and individual raid levels

[Fourteen live runs](CombatAndRaidResults.csv) with personal Auto paused, aggressive delegation and default hold. The staged wizard fights bypass incident generation, so use spent and guardCost instead of the nominal points field. Repeat the fourth-round hold control at seeds 79, 82 and 93. For the native pirate raids use the following settings.

```powershell
./Tests/RaidTrials.ps1 -Game $gameCopy -Profile $template -Ticks 2400 -Formation party -Modes mixed,full -Levels 20 -Points 6000 -Policy auto,fixed -Seeds 79,82
```

**C1.** Seven level-5 wizards beat two level-17 wizards in both directions on all three seeds. Attackers won three of six, down from six of six under the original hold control. Defenders opened with Fireball or Ice Storm even with personal Auto paused. The larger team paid 4.25% more. These packed formations favor early area damage. The result cannot establish a general price per extra fighter.

**C2.** Against eight level-20 defenders the automatic mixed raids sent 50 and 45 attackers with 10 and 9 specialists. Fixed 20 sent 24 and 23 with four specialists each. Full share sent 21 and 17 automatically versus seven and six fixed. Seed 79 retained a protected pirate boss outside the share. All eight bills fit. Among 56 automatic specialists there were 26 at ranks 1–4, 19 at 5–10, 11 at 11–16 and none above. The mean was 6.18. The sampling weights apply before matching and budget reductions.

Only one fight finished within 2,400 ticks (a defense against fixed full share on seed 79). Do not score timeouts as wins. Higher headcount and dropped gear warrant longer trials over more seeds and varied terrain before tuning prices or introducing a numbers multiplier. These runs used neither CE nor Medieval Overhaul.
