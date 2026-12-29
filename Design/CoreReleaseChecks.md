# Core release checks

Test target is RimWorld 1.7.5041 on Windows. The shipping build excludes the test components. Keep saves, game logs, mod settings, XML snapshots and test profiles out of version control. Run destructive gameplay probes only in disposable profiles.

## Health tab compatibility

Nice Health Tab (Workshop 3328729902) replaces the medical list. Verify that the Core panel remains visible in the medical column. Test vanilla Health and both load orders of Nice Health Tab with Core in English and Simplified Chinese, including profiles without VEF.

Use `-rimdndclass -rrsheets -rrhealthlayout` on the sheet fixture, adding `-rrnice` when the provider is enabled. For Chinese set the profile language and add `-rrchinese`. Inspect the default, legacy and vanilla views at 1280×800. Verify the bleeding warning and separate scroll areas, collapse and restoration, and removal of the effects panel on switching to an unaffected pawn. The test sets scroll and collapse state directly. Check manual input and any other health renderer independently.

## ColonyLab benchmarks and reloads

Build with `./Build.ps1 -Benchmark` to create a standalone local mod in `Tests/Profile/ColonyLab`. Enable the lab last in a separate test profile. It works with or without Core. Copy a save to that profile as `Saves/autostart.rws`, enable development mode there and start RimWorld with `-savedatafolder=<profile> -rrbench`. Leave the original save untouched.

* Run the same save with the original mod list, then with Core and its dependencies. Compare the two `entry.txt` files before comparing timings. The snapshot covers spawned pawn IDs, races, map and position, faction, dead/downed state, health condition count, worn item IDs, primary weapon ID and inventory stack count. It cannot detect all changes to individual injuries, genes, relationships, world pawns or item contents.
* A default run advances eight batches of 180 simulation ticks without rendering between ticks. `./Tests/BenchmarkReport.ps1 -Log <profile>/bench.txt` discards the first batch and reports timing and current-thread managed allocations. Compare like-for-like game versions, power settings and mod settings. Timing includes synchronous work by other mods and excludes frame rendering. A single comparison cannot establish causality or sustained performance.
* Add `-rrsave` on the Core run to save `ColonyRoundTrip` and a pre-save snapshot. Copy the new save over the test profile’s autostart file, keep the same mods and run with `-rrbench -rrverify`. Inspect the lost/changed and new/changed counts and compare `after.txt` against `snapshot.txt`.
* For sustained measurements add `-rrsteady`. Check the 14,400-tick warmup and all eight 3,000-tick batches. Use `-rrnative` for native counters where available. Without `-rrsteady`, this changes the batch length to 1,800 ticks.
* On a player build with Core add `-rrcandidate` to check required definitions and list loaded mods and engine errors. Inspect `bench.txt` even when the timing report succeeds.

## Focused gameplay probes

Use `./Build.ps1 -Smoke` and the assembly in `Tests/Probe` with a disposable colony. Each stage below uses a fresh process with `-rimdndclass` and the listed flags. See `classes.txt` and check the game log separately. Run [industry](IndustryChecks.md) and [guide checks](GameplayReview.md) separately with their own flags.

| Probe | Flags and checks |
| --- | --- |
| Time Stop | Run `-rrclock`, then reload ClockCheck with `-rrclock -rimdndreload`. Check the first cast, a sealed pawn before and after reload and resumed aging after release. |
| Persistent magic | Start with `-rrpersist`, then load RRIntegrityA with `-rrpersist -rimdndreload`, then RRIntegrityB with `-rrpersist -rrfinal`. Keep rrIntegrity.txt between launches. Verify the same pawns, XP, transformations, stored weapon, concentration, sustained fey and exact rolling deadlines. |
| Appearance | `-rrappearance` with Facial Animation and Show Me Your Hands. Check the normal render tree, grizzly, mist and both reversions. Inspect actual gameplay separately for clipping and weapon alignment. |
| Combat Extended | `-rrce` with CE. Use a CE-native test save where possible. Importing old flak equipment from a vanilla fixture can cause CE to assign missing materials. Verify the actual verb, loaded and empty magazines, and CE pilum flight. |
| Content providers | `-rrjoe` with Biotech, Joe’s xenotypes, Medieval Overhaul and dependencies, with both official content modules disabled. Verify the ordinary baseliner, lineage powers, Warforged and undead interactions, and external creature profiles. |

## Save and performance baselines

Keep the game version, hardware, map, mod order, speed, population and measurement window fixed. Compare idle, ordinary combat and class-heavy combat. Separate tick time, rendering, allocations and retained memory after collection. Repeat with CE on its own fixture. Check the saved pawn identities, health, ownership, resources and in-flight effects after a second reload.

Compare long-term post-collection heap growth with a matched Core-disabled workload. Repeat under sustained combat with many classed attackers, large animal populations and multiple maps. Keep official modules optional during every compatibility run.
