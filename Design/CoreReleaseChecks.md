# Core release checks

Test target is RimWorld 1.7.5041 on Windows. The shipping build excludes the test components. Keep saves, game logs, mod settings, XML snapshots and test profiles out of version control. Run destructive gameplay probes only in disposable profiles.

## v0.5.0 Health tab compatibility

On RimWorld 1.7, Nice Health Tab (Workshop 3328729902) replaced the medical list and hid the Core panel while the original list-data checks continued to pass. The optional adapter now allocates room inside its medical column. The isolated checks passed on vanilla Health in English and Simplified Chinese and with Nice Health Tab after Core in English and before Core in Chinese. All four profiles ran without VEF.

Use `-rimdndclass -rrsheets -rrhealthlayout` on the sheet fixture, adding `-rrnice` when the provider is enabled. For Chinese set the profile language and add `-rrchinese`. Inspect the default, legacy and vanilla views at 1280×800. Verify the bleeding warning and separate scroll areas, collapse and restoration, and removal of the effects panel on switching to an unaffected pawn. The test sets scroll and collapse state directly. Check manual input and any other health renderer independently.

## v0.5.0 targeting fixture

The isolated `-rrfixes` pass completed 181 checks in English with VEF and 184 in Simplified Chinese without VEF. The extra three check translated labels and descriptions. Use live unarmored targets for the two wound assertions. Separate scripted casts on the same paused tick by restoring a mobile stance, since a native cooldown can survive a normal stance change. For Fireball keep fuel away from the centre, check the centre’s flammability before impact and check the resulting fires independently. These checks do not isolate the reason an earlier randomly equipped target took no wound. Retain armored combat as a separate case.

## v0.4.7 final targeting and ignition pass

The isolated RimWorld game passed 134 checks with `-rimdndclass -rrfixes`. These covered the cast path for downed targets, projectile destinations, object and ground targeting, cone damage, repeated Sunbeam pulses, flammability on wood, duplicate effects and Action Surge. The earlier ignition draft was folded into this release.

## v0.4.7 regression checks

Release scope: Action Surge self haste, duplicate-autocast guards, bilingual Extra Attack coverage, and expanded manual spell targeting. Full details are in [PolishPass.md](PolishPass.md) and [TargetingRules.md](TargetingRules.md).

- Runtime `-rimdndclass -rrfixes` in the English disposable profile passed: duplicate Hold Person/Chill Touch skips; Action Surge usability without drafting, six-second stat profile, expiry, no extra attack and preserved job; downed enemy damage; downed Bless; Haste on downed ally with caster/beneficiary separation and concentration end; Mage Armor on non-classed ally; no Haste stacking; Polymorph on downed willing ally; Shatter/Fireball wall aim; Disintegrate breach site; Fire Bolt/Scorching Ray persistent building target; actual Lightning Bolt structural damage; no friendly-building warning; downed mind control (Command, Charm Person), physical-hold rejection and damaging-control execution; fire/lightning ignition registry.
- The same probe was run earlier in the Simplified Chinese fixture and passed all Extra Attack labels and updated Action Surge description/policy translations while running the feature checks.
- Release build, `Tests/Check.ps1`, `Tests/Localization.ps1` and clean smoke compilation passed after final changes.
- `Tests/Preparation.ps1` had a stale reflection-arity failure earlier in this release cycle and was repaired separately in commit `6cbb157`; final packaging reruns the module validation.
- Known fixture gap: the inherited `ProbeSharedReaction` Counterspell assertion still failed when invoked alone in the old UMDCheck disposable profile. The new duplicate-autocast checks use a standalone probe and do not mask that unrelated fixture failure.

## v0.4.6 regression checks

The [health guide](../Guides/Combat.md#experimental-health) explains how to identify an opted-in save. Preserve the original colony before testing. The revised release checked one damaged arm through these transitions.

| State | Injury / part HP | Fraction injured |
| --- | --- | --- |
| Barbarian 20 | 148.8 / 186 | 80% |
| Rebuilt as Wizard 20 | 73.6 / 92 | 80% |
| Reduced to level 1 | 27.2 / 34 | 80% |
| Class removed | 24 / 30 | 80% |

The archived experimental save retained a level 16 Wizard and its torso injury. A save that lost its opt-in flag during the intervening versions uses default damage reduction. See [body scaling](../Source/Characters/Attributes/BodyHealth.cs) and [health probes](../Tests/ResistanceChecks.cs).

For the next pass, pair a manual neutral-target cast with an automatic cast against the same group. Test a retaliating wild animal during melee recovery, a second neutral inside the area, a cancelled concentration replacement and damage breaking concentration. Check English and Chinese feedback.

## How to reproduce

Build with `./Build.ps1 -Benchmark` to create a standalone local mod in `Tests/Profile/ColonyLab`. Enable the lab last in a separate test profile. It works with or without Core. Copy a save to that profile as `Saves/autostart.rws`, enable development mode there and start RimWorld with `-savedatafolder=<profile> -rrbench`. Leave the original save untouched.

* Run the same save with the original mod list, then with Core and its dependencies. Compare the two `entry.txt` files before comparing timings. The snapshot covers spawned pawn IDs, races, map and position, faction, dead/downed state, health condition count, worn item IDs, primary weapon ID and inventory stack count. It cannot detect all changes to individual injuries, genes, relationships, world pawns or item contents.
* Each run advances eight batches of 180 simulation ticks without rendering between ticks. Discard the first batch. `./Tests/BenchmarkReport.ps1 -Log <profile>/bench.txt` reports timing and current-thread managed allocations. Compare like-for-like game versions, power settings and mod settings. Timing includes synchronous work by other mods and excludes frame rendering. A single comparison cannot establish causality or sustained performance.
* Add `-rrsave` on the Core run to save `ColonyRoundTrip` and a pre-save snapshot. Copy the new save over the test profile’s autostart file, keep the same mods and run with `-rrbench -rrverify`. Inspect the lost/changed and new/changed counts and compare `after.txt` against `snapshot.txt`.
* For the focused probes, use `./Build.ps1 -Smoke` and the assembly in `Tests/Probe` with a disposable colony. Each stage uses a fresh process with `-rimdndclass` and the flags below. See `classes.txt` and check the game log separately.

| Probe | Flags and checks |
| --- | --- |
| Time Stop | Run `-rrclock`, then reload ClockCheck with `-rrclock -rimdndreload`. Check the first cast, a sealed pawn before and after reload and resumed aging after release. |
| Persistent magic | Start with `-rrpersist`, then load RRIntegrityA with `-rrpersist -rimdndreload`, then RRIntegrityB with `-rrpersist -rrfinal`. Keep rrIntegrity.txt between launches. Verify the same pawns, XP, transformations, stored weapon, concentration, sustained fey and exact rolling deadlines. |
| Appearance | `-rrappearance` with Facial Animation and Show Me Your Hands. Check the normal render tree, grizzly, mist and both reversions. Inspect actual gameplay separately for clipping and weapon alignment. |
| Combat Extended | `-rrce` with CE. Use a CE-native test save where possible. Importing old flak equipment from a vanilla fixture can cause CE to assign missing materials. Verify the actual verb, loaded and empty magazines, and CE pilum flight. |
| Content providers | `-rrjoe` with Biotech, Joe’s xenotypes, Medieval Overhaul and dependencies, with both official content modules disabled. Verify the ordinary baseliner, lineage powers, Warforged and undead interactions, and external creature profiles. |

## First pass

* All 20 checks passed across the three persistence stages without game-log errors.
* All 38 checks passed with Joe’s xenotypes and Medieval Overhaul and neither content module. No native encounters were enabled.
* All 18 renderer and CE assertions passed together. The pilum reached its target. Six material corrections were logged while importing existing flak gear from the non-CE test save. Repeat on a new CE colony before declaring general support.
* The original large mod list already produced errors from unrelated armor and graphics patches. Record those separately from new errors. A real campaign benchmark is a stress sample and cannot replace clean-profile testing.

The first cast of Time Stop or a seal, or loading an active effect, installs the tick filter once for that process. It remains installed until exit. Six checks passed across first use and reload.

### Existing colony sample

A 75-mod save with 73 spawned pawns on one map included Combat Extended, Facial Animation and Show Me Your Hands. The initial Core run saved after 1,440 ticks. All 73 tracked records matched after reload. The independent spell-state probes above cover different data and use a smaller test colony.

| Run in order | Median ms/tick | Mean ms/tick | Median main-thread bytes/tick |
| --- | ---: | ---: | ---: |
| Original mod list | 4.246 | 4.074 | 5,998 |
| Core with startup tick filter | 7.328 | 7.383 | 6,315 |
| Core with on-demand tick filter | 3.839 | 4.191 | 7,098 |
| Original mod list repeated | 3.842 | 4.029 | 6,028 |

The starting records matched across runs. The original mod list logged an armor cap patch failure and a graphics configuration error even without Core. The first baseline also logged CE texture processing exceptions. Startup, cache state, dynamic compilation, scheduling and simulation divergence can change these numbers. Treat these runs as a first sample. They do not isolate the cost of a particular method. Repeat at fixed conditions before estimating overhead.

## Combat Extended follow-up

Use a disposable profile with CE, Facial Animation and Show Me Your Hands. For an imported save, add `-rrcefixture` to `-rimdndclass -rrce -rrappearance` once to save the converted colony as CEReady before the tests. Reload that copy without the fixture flag. The original import required six flak material corrections.

The converted save passed all 48 CE and appearance assertions with zero logged errors. With ammunition enabled, the CE pump shotgun spent one shell for nine pellets or one slug. Point-blank buckshot preserved Parry for the next melee attack, which consumed one die. CE melee shields qualified while equipped and stopped qualifying with a two-handed rifle. The ballistic shield absorbed the test pellet before Mage Armor. The probe advances warmups and projectiles on a paused map and tests Parry and shield interception with controlled impacts. CE logged one missing-verb warning during the weaponless damage probe, which includes an untagged control. The shirt test verified 34 heat damage, 17 immediately after a sharp deflection and 34 again on the next hit. A separate framework run without CE passed 2,318 assertions with zero logged errors.

The melee probe checks the comparative roll at Fighter 3 and 15, suppresses the second critical roll and forces one successful critical to verify movement and accuracy. The armor probe sends 24 sharp damage through CE’s armor resolver. Unprotected torso and uncovered head took 24. Virtual steel plate stopped the weak impact and passed 12 at twice its sharp rating. The fixture reported 3 sharp, 4.5 blunt and zero heat protection for normal steel.

## Save integrity and raid stress

* Run `-rimdndclass -rrsoulpersist`, then reload SoulCheck with `-rimdndreload` added. All ten checks passed across two processes. Magic Jar retained its hostile host, order, concentration, trance and retry deadline. Releasing the host restored hostile control. The pending Clone restored one pawn with the original coat and prosthetic arm, regrew a missing natural arm and could not activate again.
* Run `-rimdndclass -rrraidperf` with and without `-rrordinary` from the same fixture. Both fights completed 1,440 ticks without logged errors. Core was loaded in both. Seed 35148, 30 defenders and 100 attackers, eight batches of 180 ticks with the first discarded.

| Scenario | Mean ms/tick | Median ms/tick | Median allocated bytes/tick on simulation thread |
| --- | ---: | ---: | ---: |
| Ordinary | 7.624 | 8.896 | 27,637 |
| 30 level 11 defenders with eager autocast and 20 level 11 specialists among attackers | 7.529 | 9.041 | 140,142 |

### Allocation investigation

The original 5.07× figure compares medians across different fights. All ordinary defenders were down by batch 3. Classed defenders remained standing until batch 6. Over all seven measured batches the means were 50,710 and 110,357 bytes/tick (2.18×). This measures allocation churn. Retained memory requires a separate long-running test.

A CoreCLR GC allocation trace of the classed fight showed 864 of 1,718 sampled tick stacks in friendly-fire cone evaluation. Vanilla repeatedly flattened overlapping rays and built a fresh distinct-cell set while selecting targets. Stance changes, including returning to weapon attacks after casting, triggered another search. Another 339 samples involved grammar generation, including combat logs. The trace samples are approximate.

Core now reuses a bounded scratch buffer for these rays when either participant is classed. The game still selects rays and scores targets. The adapter avoids an existing cone transpiler or patched ray enumerator at startup. Unrelated searches retain their original enumeration. Healing also skips a temporary predicate allocation per injury check.

| Seed 35148 | Median bytes/tick | Mean bytes/tick | Gen 0 collections | Mean ms/tick |
| --- | ---: | ---: | ---: | ---: |
| Original classed | 140,142 | 110,357 | 18 | 7.529 |
| Optimized classed, longer fight | 84,357 | 76,745 | 12 | 8.603 |
| Optimized classed, matching standing counts at all checkpoints | 72,256 | 59,909 | 10 | 7.656 |
| Ordinary repeat | 23,619 | 55,132 | 9 | 6.827 |

For an order and allocation check, add `-rrverifycone` to the classed raid. Do not include this instrumented run in timing comparisons. In 13,823 paired scans, all cell sequences matched. Flattening and deduplication allocated 91,641,760 bytes through the original iterator and 2,669,784 through the pooled path. The comparison excludes constructing the candidate rays and scoring the cells.

These observations show reduced allocations. Tick time varied across runs. The repeated ordinary raid also diverged despite the same seed.

### Caravan round trip

Run `-rimdndclass -rrtravelpersist`, load TravelCheck with `-rimdndreload` added, then load TravelCamp with both `-rimdndreload` and `-rrcamp`. Preserve the profile's travelWitness.txt between runs. All 15 assertions passed across three game processes with no logged errors. The wizard, sustained fey and stack of seven steel kept their identities through a caravan, separate camp and return home. The reserved slot began exactly one 24-hour recovery on dismissal.

### Live Combat Extended firefight

Run `-rimdndclass -rrcefight` on CEReady with ammunition enabled. Eight shielded Wizards with Mage Armor defended against eight pirates while four allied shooters returned fire. After 1,440 game ticks, the twelve shotguns had spent 17 buckshot shells and 23 slugs in total. CE reported shield interception on 56 of 57 ranged armor checks against the guards, across six distinct shield users. All seven checks passed without logged errors. These figures cover one controlled arrangement and do not estimate the general chance of blocking a shot.

### Captured specialists

Run `-rimdndclass -rrrecruitpersist`, then load RecruitCheck with `-rimdndreload` added. Load RecruitBuilt with both `-rimdndreload` and `-rrrebuilt`. All 18 checks passed across three processes with zero logged errors. The probe uses vanilla prisoner status and recruitment with resistance set to zero. A level 8 Battle Master and level 4 Berserker kept their original builds. Both gained 73 XP. An invalid replacement left the Fighter’s rebuild available. Rebuilding as a Wizard preserved level and XP, applied the previewed scores and cleared old maneuvers. Advancing the Berserker to level 5 expired the other rebuild. Both decisions survived a fresh load.

### Colony endurance

Use a disposable Core profile with three starting colonists. These commands require the smoke build. Copy each named save to the profile's autostart slot while the game is closed. Keep `soak-records.txt` in that profile between launches.

| Input | Arguments | Purpose |
| --- | --- | --- |
| Fresh quick-test colony | `-rimdndclass -rrsoak` | Create a level 7 Wizard, level 7 Cleric and sustained Briar. Spend another slot and simulate 120,000 ticks. |
| Soak120000 | `-rimdndclass -rrsoak -rimdndreload -rrextend` | Verify the first checkpoint and continue for 300,000 ticks. |
| Continued300000 | `-rimdndclass -rrsoak -rimdndreload` | Verify the final checkpoint in a new game process. |

The harness advances the normal tick manager in groups of 300, saves every 30,000 ticks and samples the whole managed heap after requesting garbage collection. Keep the initial loading and warmup samples separate from later measurements. These figures exclude native memory, GPU allocations and disk caches. The witness compares the exact game tick and all spawned pawn IDs and positions, plus class ranks, XP, ability scores, fey identity and slot counts for classed pawns.

A first run exposed a recurring skill decay exception on a Briar. The creature has a Plants tracker and no human story traits. Core now excludes only that summon type from the regular skill XP and decay cycle. The harness checks its fixed Plants 12 at every save. An unfed trial later lost a colonist to starvation. The unattended fixture now tops up colonist hunger below 40%. This change is confined to the smoke build.

The corrected test ran 420,000 ticks across two simulation processes and a final verification process, with zero logged errors. The day 2 and day 7 checks matched all 66 and 58 spawned records respectively. The fey retained Plants 12 and its held slot. The Cleric died with blood loss and injuries before day 6. A separate XML check found the deceased pawn’s level 7 class record and 1,584 XP in the final save. The spawned-pawn comparison excludes corpses.

| Colony day | Managed bytes after collection | Save bytes | Approximate serialized Core bytes |
| --- | ---: | ---: | ---: |
| 0 | 545,413,896 | 7,157,000 | 62,721 |
| 2 | 396,528,760 | 7,299,099 | 60,581 |
| 2 after reload | 546,654,496 | 7,302,743 | 60,539 |
| 5 | 394,759,128 | 7,042,387 | 60,156 |
| 7 | 395,406,072 | 6,982,780 | 62,896 |

Core bytes approximate the size of XML subtrees with `rimDnd` or `rr` followed by an uppercase letter, counted once after reserialization. This excludes content stored in standard game fields. The sample shows no large sustained growth. Native allocation warnings appeared at engine shutdown in both the soak and earlier Core-disabled profiles. Their source remains unverified. Longer tests with large colonies and simultaneous maps are still needed.

### Two-year endurance run

Build with `-Smoke` and use a separate RimWorld installation with a dedicated save folder. Start a fresh three-pawn test colony with `-rimdndclass -rryears`, a one-day autosave interval and five rotating slots. The test adds a second settlement, builds a 15-person party on each map, and summons one sustained Briar per team. It runs the ordinary tick manager to 7,200,000 elapsed ticks. It supplies food and disables storyteller incidents, random mental breaks and player damage inside this process. This isolates aging and persistence under a stable population. Test active combat separately.

The game schedules its own saves. A test-only observer writes an adjacent `.rws.witness` and appends to `checkpoints.tsv` after saving. Columns are tick, filename, file bytes, post-collection managed bytes, maps, free colonists and spawned pawns. Run `./Tests/EnduranceReport.ps1 -Profile <save-folder>` to check cadence and population. Copy a completed slot and its witness to a separate profile as `Saves/autostart.rws` and `Saves/autostart.rws.witness`. Verify with `-rimdndclass -rryears -rimdndreload`. The witness checks player pawn identities, maps, positions, ranks, scores, XP and selected spell state. The scheduled test writes YearEnd and quits on reaching its target. A file named `stop-after-batch` in the test profile requests an early checkpoint and exit. To resume, remove that marker, preserve `start.txt`, copy the checkpoint and witness to the autostart names and add `-rrresume` to the verification command.

#### Test conditions

The first run completed 120 days but lost one colonist to flu and 26 to hypothermia. Unattended test settlements have no dedicated heat or medicine. Treat these outcomes separately from missing records on load. All 120 saves arrived on schedule, but 92 of them had fewer than 30 colonists. Three colonists survived. The final save and Autosave-5 were byte-identical, and both reloaded independently at tick 7,200,094 with all surviving player records intact.

For the fixed-population run, the first 14 checkpoints came from the same timeline. The day 14 copy of Autosave-4 loaded at tick 840,094 in a new process. The test resumed with 15 classed colonists per settlement and one sustained fey per settlement. In the smoke build, the harness reduces severe heatstroke, hypothermia, blood loss, toxic buildup and immunizable conditions on free colonists. The vanilla hunger and disease rules in the distributed mod are unchanged. An earlier attempt that disabled all damage was discarded at day 24. It left 5,475 fires on the map and a 6.7 MB battle log.

The report checks intervals, map count, file sizes and matching final sidecars separately from population. `Completed` identifies a full 120-save sequence with matching end files, and `FullCohort` requires 30 colonists at every daily checkpoint. Actual load verification is a separate step.

#### Two-year results

Both timelines reached tick 7,200,094. Each had 120 daily autosaves across five slots, with 60,000 ticks between saves. The second timeline shares the initial 14 days with the first. Its new process ran for 106 more days. The protected run kept all 30 original colonists across two maps. The final rank arrays and six scores matched the day 14 records for each colonist. Both fey were gone before the final saves and neither Wizard retained a reserved slot or a dangling summon reference. The timing and cause of those departures were not recorded.

| Timeline | Final colonists | Last autosave | Save size | Managed memory after collection |
| --- | ---: | --- | ---: | ---: |
| Original | 3 | Autosave-5 | 6.94 MiB | 420.77 MiB |
| Protected | 30 | Autosave-1 | 8.14 MiB | 412.32 MiB |

Each final autosave was byte-identical to its corresponding YearEnd file. All four files loaded in separate processes with zero logged errors, matching the checkpoint tick and player pawn records. These are reload results. Other test processes shared the engine log during the simulation, so there is no uninterrupted two-year warning count.

The protected run's median post-collection heap increased from 391.38 MiB over days 16–30 to 410.56 MiB over days 106–120. Corresponding median save sizes were 7.75 and 8.13 MiB. This is a whole-game trend. Attribution needs a matched long-running comparison without Core. Native allocation warnings at process shutdown remain a separate measurement.

### Possession and recruitment during scheduled saves

Use separate disposable quick-test profiles with a one-day autosave interval and five slots. Keep the text files beside the profile between launches. For each reload, copy the indicated save to the profile's autostart slot while that profile is closed.

* `-rimdndclass -rrsoulauto` lets the vanilla scheduler run a full day and sets up Magic Jar and a pending Clone 12 ticks before the deadline. Reload the slot named in `soul-slot.txt` with `-rimdndreload` added. All 13 checks passed on the corrected build. The caster retained the original host, Hold order, trance, concentration and save deadline. Releasing the spell returned control to the hostile faction. The original pawn returned through Clone with a bionic arm, original coat and restored natural arm. A subsequent death left it dead.
* `-rimdndclass -rrrecruitauto` uses two vanilla autosaves. The probe advances the autosaver counter to 24 ticks before each deadline to isolate recruitment from unrelated XP. Reload RecruitAutoA with `-rimdndreload` added and RecruitAutoB with both `-rimdndreload` and `-rrrebuilt`. Both files are copies of scheduler output. All 24 checks passed, including the exact ticks, unused rebuilds, preserved XP, invalid draft rejection, new class, removed maneuvers and consumed or expired rebuilds.

The initial possession test exposed an idle attack before the save. The adjacent host attacked the caster during Hold and broke concentration. Core now blocks the vanilla wait job’s automatic attack during RimRealms charm and fear states. Explicit attack and hunt jobs remain separate. The probe checks the link and attack target every tick until the save.

### CE follow-up attacks

Run `-rimdndclass -rrcefollow` on CEReady with ammunition enabled. All 15 checks passed without logged errors. Selecting slugs while buckshot was loaded preserved the current round. War Priest fired nine pellets for one shell and one charge. An empty magazine rejected another attack without consuming resources. CE transferred a slug from inventory, conserving the four available rounds. After 361 ordinary ticks the follow-up fired one slug, expended one charge and dealt injury damage. Action Surge spent a single use and preserved the original melee recovery. The probe explicitly completes warmups and advances projectiles to isolate resource accounting.

### Native allocation warnings

Build ColonyLab with `./Build.ps1 -Benchmark`. Compare `-rrbench -rrnative` in separate profiles with Harmony, the base game, VEF and ColonyLab, adding RimRealms Core only to the second profile. Use identical copies of the unclassed quick-test save after removing its old smoke-only GameProbe node from both. The two initial snapshots matched for all 68 spawned pawns. Both clean runs finished without logged errors.

The engine's persistent allocation bucket contained 660 entries totaling 114,066,388 bytes at each of nine samples, from tick 95 through 14,495, in each profile. Shutdown reported exactly that count and size, with identical allocation size distributions across profiles. The warning stack identifies the runtime shutdown reporter. It does not identify the original allocation site. This comparison found no extra persistent native allocations attributable to loading Core. It cannot exclude leaks in other workloads or memory outside that bucket. Keep the warnings visible and compare live counters if the distribution changes.

## Outstanding release checks

Compare long-term post-collection heap growth with a matched Core-disabled workload. Repeat under sustained combat with many classed attackers, large animal populations and multiple maps. Keep official modules optional during every compatibility run.
