# Frontier regression runs

Use a smoke assembly in a disposable installation and a fresh copy of a surface colony for each branch. Run the game with Harmony and Core. The checks use `frontier.txt` in the test save folder. Keep the text manifest beside the corresponding save across relaunches. A pending release should also pass the existing Guild checks in [GuildQuests](GuildQuests.md).

## Equipment

Run `-rrfrontier` with Core, Combat Extended, Medieval Overhaul and both. Reload Gear with `-rrfrontier -rimdndreload` and the saved `kit.txt`. Check the retained thing IDs, quality and materials. Run `-rimdndclass -rrraids` on an adult colony, then run with `-rrraidseeds` and again with `-rrraidseeds -rrraidbaseline` to compare small and disabled raids. Use a CE-native raid fixture for CE.

Core smoke observations across 13 pirate builds per row, one per class. Values sum the equipped primary and worn clothing before and after fitting. The threat column sums the incremental class and equipment charges. Real raids retain their native base cost and only buy as many upgrades as their reserve permits. Reusing the random seed still gives different thing IDs. These are potential recoverable market values before damage, taint or trading penalties.

| Seed | Level | Original | Fitted | Added threat |
| --- | ---: | ---: | ---: | ---: |
| 3102 | 1 | 9,895 | 11,074 | 296.5 |
| 3102 | 20 | 9,777 | 65,346 | 9,238.5 |
| 3103 | 1 | 10,577 | 11,719 | 296.5 |
| 3103 | 20 | 10,444 | 65,493 | 9,238.5 |
| 3104 | 1 | 9,882 | 11,276 | 296.5 |
| 3104 | 20 | 9,820 | 67,494 | 9,238.5 |

The small-raid sweep returned 52 groups and four matched native rejections in both branches. A separate large raid yielded 11 specialists among 55 arrivals in Core and 9 among 44 with CE. Keep watching the sale value of intact high-end textiles.

## Combat automation

- Guide maintainer handoff for C1–C2. To stop a delegated pawn use Delegate → Off. The personal Auto pause button and per-action settings edit the saved profile and take effect outside delegation. In Quick Start, enemy level scales the maximum automatic draw. In advanced raid settings, a fixed rank bypasses the draw.
- Run `-rrdelegate -rrtactics -rrstep` with the class probe, then reload its save with `-rrdelegate -rrdelegateload -rrstep`. Check that personal pause survives switching delegation on and off, including during movement. See [round five](https://github.com/UwU-epic-OwO/RimRealms/blob/v0.7.1/Design/RaidTrials.md) for paired opening and rank checks.

- Run `-rrfrontier -rrbrains` with Biotech and again with all DLC. Verify 10 or 11 official non-baseliners respectively on both sides. Compare passive factors, tray names, charge use, double activation, rationing, pause, healing and berries. The subclass inventory counts policies for Auto-capable actions. It excludes Beast Master, manual commands and higher-rank rays. It does not demonstrate every cast.
- Run the class probes `-rrraids`, `-rrraidmagic` and `-rrcooldowns` separately. Inspect Delegate and Ancestry with `-rrguide` in both languages and with Biotech disabled. Public guide maintainer should cover the Martial button, daily uses and Delegate item budgets. New hostile specialists with gear enabled can carry one healing potion from level 5 (one in three by pawn ID).

## 0.7 generation checks during stabilization

The released 0.6.2 Core and both-pack fixtures loaded, saved and reloaded with no additional organizations. Verified the rank-5 cap, Meteor Swarm ban, per-faction exclusion, class weight, 97% share, 0% cost and level-20 target after reload. Both fixtures include a test-only ColonyLab component. Enable that component when replaying those particular fixtures.

The immediate pirate seed sweep produced 52 successful incidents and four 175-point native empty controls in 56 trials. An isolated 6,000-point trial with level-20 wizards retained 61 bodies at zero cost, including one protected leader. The same seed yielded nine, five and three bodies at 50%, 100% and 200% cost. Reused pawns and leaders remain outside the class quota. These figures describe one test profile and do not predict every faction or strategy.

The Stronghold truce probe caught a defender still owned by a map Lord after withdrawal. The regression now checks detachment and continues through standard capture, payout and the engine log. The guide maintainer should replace the old single-species faction list and the old hostile rank presets in public instructions.

## Colony rules and ordinary raids

- Guide maintainer handoff for C3. Only combat improvements consume the reserved equipment points. Small gains cost half, clear gains cost the full band. No new player steps. Verify the English and Chinese Raid chapter and gear setting.
- Run the standard Frontier gear probe before and after recruitment. Compare early fits, first spawn fits, disabled equipment, locked clothing, CE weapon retention and the saved inventory on reload. Use the [incident matrix](https://github.com/UwU-epic-OwO/RimRealms/blob/v0.7.1/Design/RaidC3.md#follow-up) to catch late class assignment.

See [Phase C combat trials](https://github.com/UwU-epic-OwO/RimRealms/blob/v0.7.1/Design/RaidTrials.md) for the isolated battle runner, sample findings and limits.

- Load disposable copies of the 0.6.2 Core and both-pack ColonyRoundTrip fixtures with their original test-only ColonyLab component. Run `-rrfrontier -rrbaseline`, then run against Updated with `-rimdndreload`. Verify legacy pack flags, no added factions, new costs, weights, rank and exclusions.
- Run `-rrlanding -rrsetupOnly` in each language. Inspect FirstRules. Check Quick, Team and Bans with `-rrfrontier -rrfolk`. Public guide handoff covers the new opening choices, four organizations, separate camp switch, advanced weight controls and enemy bans.
- Run `-rrfrontier -rrcomposition` for immediate pirates. Compare zero, half, normal and double costs with the original roster at each seed. Count existing world pawns separately. Add `-rrraidseeds` to the class raid probe to check native empty groups and arrivals.

## Guild and community checks

- On Community with Iron Tusk present, run `-rrfrontier -rrexpedition -rrstronghold -rrcomplete` with `-rrneutral` and `-rrally`. Check the initial relation, hostile local defenders, victory on the leader alone and unchanged goodwill after payment.
- Use `-rrfrontier -rrexpedition` for the Warrens. Reload Expedition and Owed with `-rimdndreload` and the matching expedition.txt. Verify withdrawal, re-entry, the marked target, blocked placement, one payout and no forced escort. Repeat with `-rrquiet` for the peaceful escort.
- Test `-rrcomplete` separately with `-rrwarrens`, `-rrwarrensrace`, `-rrmine`, `-rrminecollapse`, `-rrstronghold` and `-rrwarcouncil`. The original probe switches identify the six slots. Only Greenskin muster requires the whole force. The dragon, commander and other leaders must be sufficient on their own. Check the optional cache after victory. Peaceful mine requires only the survey.
- Run `-rrfrontier -rrcommunities` with no frontier factions. Verify two names per community and reload Community with `-rimdndreload` and `kit.txt`. Run the Stronghold against Community to test local defenders and goodwill. Check four configurable organizations, each defaulting to one instance with or without Biotech. Add `-rrenablelineages` for a colony from before the lineage setting. Generate armed parties, check diplomacy, and check the four naming pools in both languages.
- Add `-rrgeneviews` to `-rrfrontier -rrfolk` in English and Chinese with Biotech. Inspect the Elf and Kobold gene windows, the four custom icons, the absence of forced Delicate, and the mining and construction multiplier under thick roof. Run the heritage check for endogene metabolism, edited genomes, inherited powers and mixed children. Existing pawns keep saved genes. Flag the food-cost table in the public Ancestries guide for its maintainer.
- In the community probe compare 12 seeds per themed group with lineage generation off and on at 150, 450, 1450 and 3000 points. Check the actual spawned combatants at 1450 points. Keep the vanilla cost of original xenotypes. A post-arrival specialist upgrade pays only the difference in body cost plus training and gear.
- Run `-rrfrontier -rrfolk` with Biotech and again with Odyssey in Chinese. Inspect Quick, World and Vanilla. Repeat without Biotech in both languages to verify that Quick and World hide ancestry settings. Run the community check with Medieval Overhaul and again with Combat Extended to verify equipped weapons, melee verbs and retained CE loadouts. Compare class access for colonists and NPCs aged 1, 3, 12, 13 and 18 against the child shirt filter. Check ordinary shares at 0, 20, 63 and 100 percent, the separate 5 percent human fallback for remaining baseliners, every official xenotype and preservation of other races.
- Run `-rimdndclass -rrheritage -rrenablelineages` with Biotech and Facial Animation. The new xenotypes use the existing human head, small stature and skin genes. Leave replacement faces and art to the separate art review. Run `-rrguide` in English and in Simplified Chinese with `-rrchinese`, with and without Biotech. Inspect Frontier, Guild, Raid and Ancestry. The public guide maintainer should cover portal-only travel, withdrawal, station orders, the optional truce and eleven native xenotypes.

## Historical combat samples before F3

The following records describe earlier development builds. F3 removes the bell, duel, truce, flag, race and collapse timers. Use the current Guild checks above for objective behavior.

### War council combat sample

Use `-rrfrontier -rrexpedition -rrwarcouncil -rrbattle`. Compare with `-rrmagic` and repeat both with `-rrsecond`. Four level 17 adventurers (Fighter, Cleric and two Wizards) start in the hall. The second loadout prepares Counterspell and opens with Fly and Web. The test verifies the casts. It does not count successful counterspells. Fly grants its normal movement benefits underground while the roof restricts aerial traversal.

| Seed | Extra spell support | Ticks | Defenders standing | Party deaths | Other party members down | Slots spent | Loose item value |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 215 | Off | 1,800 | 4 | 1 | 2 | 5 | 1,651 |
| 215 | On | 847 | 3 | 1 | 3 | 7 | 2,612 |
| 217 | Off | 1,800 | 4 | 0 | 3 | 1 | 1,354 |
| 217 | On | 1,800 | 4 | 1 | 2 | 4 | 1,609 |

No team cleared the hall within 30 seconds. These are short, direct engagements with combat delegation, with no retreat order or attempt to use the truce. Loose item value includes party drops. Repeat with player-directed approaches before tuning the council or estimating a completion rate.

All six objective scenarios reached the return phase in scripted checks. The two deadline failures denied payment. Peaceful rescue and survey runs passed. Both Warrens payment branches survived withdrawal, re-entry and two reloads. An older pre-Frontier bounty save resumed in Assault and paid XP once. The mine evacuation is a timed escape-shaft interaction. The miners do not travel as individual followers. The faction picker UI, extended player-led combat and third-party ancestry combinations still need hands-on coverage.

## Milestone 1.5 D · Attack selection and directed combat

Hostile kits and delegated prepared attacks share threat ranking. Each controller checks its own permissions, resources and target safety. Personal Auto retains its order. The original level 9 Eldritch Knight opener passed before and after. With a reordered hostile kit and a separate delegated caster, both started Magic Missile against an exposed target and switched under Shield without spending a first-level slot. Conservative delegation used a cantrip. Use level 10 for rotation at eight cells. At level 9 one of the two prepared cantrips requires contact. Check both ranged options before advancing 180 ticks.

Raid, raid magic, cooldown and delegation probes passed. Combat brain checks counted 77 player spell policies, 73 hostile and 60 shared. Registry coverage does not imply every action was cast. Potion and goodberry checks passed. Hussar aiming factors matched their stat explanations at both weapon scales (0.8375 and 0.75625, displayed to four decimals). One delegated Sanguophage check failed at 0.667 health. Two all-DLC reruns and one Biotech rerun passed with added diagnostics. Cause unresolved. Checked the delegated chapter in English and Simplified Chinese. CE and Medieval Overhaul were not repeated in this pass.

### War council

Run -rrfrontier -rrexpedition -rrwarcouncil -rrbattle with a level 17 fighter, cleric and two wizards. Add -rrsecond for seed 217. Add -rrmagic for Fly and Web with Counterspell prepared, then -rrwithdraw for movement toward the stairs after 120 ticks.

| Seed | Orders | Ticks | Party dead | Other down | Slots spent | Loose value | ms/tick |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 215 | Direct | 1800 | 1 | 1 | 1 | 1254 | 3.38 |
| 217 | Direct | 1800 | 0 | 2 | 1 | 999 | 3.43 |
| 215 | Magic | 1800 | 0 | 3 | 2 | 1200 | 1.98 |
| 217 | Magic | 744 | 0 | 4 | 2 | 1510 | 2.65 |
| 215 | Magic and withdraw | 1800 | 1 | 1 | 2 | 804 | 2.77 |
| 217 | Magic and withdraw | 1800 | 0 | 2 | 2 | 1044 | 2.95 |

Four defenders remained standing in every run. Both withdrawal runs accepted four orders. Two pawns came within five cells of the stairs during each run and one stood there at the end. This checks movement only. Crossing the map boundary under fire remains untested. Loose items include party drops. Concurrent game processes limit timing comparisons. Keep pricing unchanged pending longer player-directed trials.

### Phase D follow-up · Readiness and real portal orders

The intermittent Blood Mist result reproduced on Biotech sample 24. The pawn was down, undrafted and unable to automate after the cut. The original failing log did not record posture. Keep the 25-point injury, select actors with adequate pain tolerance and assert readiness after injury. With -rrfrontier -rrbrains -rrmist -rrchinese, Biotech and all DLC each passed 40 delegated and 40 hostile triggers plus the downed non-spending control. No trigger threshold changed.

Use the war council command above without -rrmagic. The four generated heroes start at the selected encounter position. A separate scout starts at the entrance. Return orders use the native portal load list and lord. No pawn is teleported home. Seeds 215 and 217 select party generation, not a deterministic replay of combat.

- With -rrvillage -rrtransfer, order departure at tick 120. All five returned at ticks 330 and 338 respectively. Loading cleared and the contract stayed in Assault for re-entry.
- With -rrtransfer alone, start in the hall. At 4,200 ticks on seed 215 only the scout was home. Survivors alternated between fleeing and hauling to the portal. One hero died and another was down. Treat this as an interrupted evacuation.
- With -rrfinish, defend the bell, attempt the standard from tick 3,600 and request departure on Return. Both initial limited-book trials unlocked the standard but neither retrieved it by 9,000 ticks. One hero died and three were down in each. A chief can recover after the objective registers defeat. Clearing every defender is not required.
- Add -rrkit to keep the generated wizard preparations. Confirm the printed list includes Counterspell and offensive options. One base-game party on seed 215 lost two and had two down. Seed 217 secured the flag twice, with different casualties. An early driver selected walkers only and left one casualty behind. The current driver selects all living members through the vanilla dialog.
- On a Biotech map with the Iron Tusk faction, use -rrnegotiate -rrneutral -rrkit for the envoy branch. The scout attempts mediation while the team defends the bell. One run reached Claim with all five home in 4,788 ticks, another failed to retrieve the flag. The first run did not record whether the chief fell before mediation finished. Count only an explicit completed truce as a diplomatic win.

### Exit loading after a casualty

Use -rrvillage -rrtransfer with the battle command. The shared test helper selects all living party members in the native portal dialog, including downed pawns. Add -rrportalloss to kill one selected passenger immediately after acceptance. Before the fix the four survivors were home at tick 600 but loading was still active at 4,200. The existing guild gate check now subtracts only individual dead pawn rows on the way out. In the repeat, four survivors were home and loading cleared at tick 505. With -rrstretcher instead, all five including an anesthetized cleric returned at tick 647. The uninjured seed 217 control took 338 ticks. All three remained in Assault. Timing depends on the 600-tick maintenance cycle. Loose cargo, corpse items and downed pawns are outside the cleanup rule. No separate exploration-gate casualty or mixed cargo test yet.
The base game -rimdndclass -rrguild -rrdispatch regression also passed portal entry, return, single payment and allied backup cooldown checks.

## Milestone 1.5 E · First compatibility pass

Core gameplay baseline 50bf8e7, RimWorld 1.7.5041 rev1065. Changes in this pass concern the probes and records. Use new copies for each branch and carry the saved manifest into the reload process.

| Scenario | Observed result |
| --- | --- |
| Released 0.6.2 colony round trips | Core only, both legacy packs with all DLC, and both packs with all DLC and CE passed -rrfrontier -rrbaseline and Updated reload. Keep the test-only ColonyLab component in all three fixtures. Remove the old gameplay packs. The first Core and CE attempts omitted ColonyLab and logged a missing component. Corrected runs passed the engine error check. |
| Colony policy | Preserved original colony and pack flags. No new organizations appeared. Saved and restored scope, 97% maximum share, free class premium, fixed level 20, spell rank 5, Meteor Swarm ban, Pirate exclusion and zero Cleric weight. |
| Other old saves | The 0.6.2 development IndustryCheckpoint with three level 15 builds restored the Alchemist, discoveries, turret tuning, priority, work index, contract table and pending order. The separate pre-Frontier bounty resumed in Assault and paid XP once. The three release-package fixtures have no active class records. |
| Factions | Core and CE plus Medieval Overhaul with all DLC passed population, names, diplomacy, supplier technology, trade, combat groups and reload of two instances per organization. The population check covers the external slider at 0% and 100% when native lineages are enabled. |
| Species | Without Biotech, four organizations remain selectable and ancestry controls are hidden. Biotech checks covered age 12 versus 13, existing xenotypes, conversion shares and raid specialists. A HAR Cinder retained its race and xenotype after class assignment. |
| Equipment | Core, CE, Medieval Overhaul and CE plus Medieval Overhaul passed generation and reload. The combined save contained multiple level 20 wizards. The corrected round trip identified the exact recruit and retained every item. |
| Raid scope | Base and all DLC passed -rrfrontier -rrpyramid -rrscope. External pirates stayed ordinary with protection enabled. Iron Tusk retained its progression. Disabling protection restored pirate upgrades. |
| Contracts | Warrens retained its manifest across Expedition and Owed reloads and paid once. The mine completed with CE plus Medieval Overhaul. The Chinese neutral Stronghold completed with unchanged goodwill. |
| UI | Checked English and Simplified Chinese screenshots of Quick Start, World, raid composition, bans, point buy, contracts and the raid and expedition guide entries. Guide logs confirmed ancestry hidden without Biotech and 11 families in the enabled all-DLC run. |
| Static checks | Check, Choices, Progression, Preparation, Localization and Modules passed. Localization compared 6,409 Core keys and 36 guide chapters. |
| Enemy spell policy | Checked all 73 registered hostile spells at each cap from 0 through 9. The filter check does not imply 730 actual casts. The raid probe separately exercised a cap change during a cast, a ban without a cap change, a blocked release, signature openers and rescue. |
| Raid composition | -rrfrontier -rrcomposition passed. Seed 79 at 6,000 points with fixed level 20 wizards delivered 61 ordinary bodies and 61, 8, 5 and 3 bodies at 0%, 50%, 100% and 200% training cost respectively. These counts are examples from a controlled test, not expected player outcomes. |
| CE raid checks | The older CE colony had a level 20 defender. A second CE colony had a separate nearby group within spell range. With the revised fixtures both passed the 8,500-point raid check. A random pirate failed the first-decision Rage assertion once. The original trace lacked ancestry and stance data. Baseliners passed, and ancestry spending is checked separately. |

### Population inheritance

With Joe's 5e Xenos enabled, the parent Outlander and Tribe faction tables could select a xenotype before a RimRealms organization rolled for a baseliner. Iron Tusk at 1,450 points, seed 5, selected 12 pawns worth 1,440 points without an orc or goblin. Budget alone could not identify the issue.

The four organizations now opt out of parent xenotype tables. Their population definitions and the existing provider selector supply the choices. This changes future generation for these organizations. No pawn conversion or save migration is involved. The normal protections for restricted requests, other factions and established xenotypes still apply.

Run -rrfrontier -rrcommunities -rrenablelineages with Joe's 5e Xenos and its prerequisites. Repeat with CE plus Medieval Overhaul and all DLC. Verify no inherited entries, 100 evenly spaced draws per organization with the external slider at each extreme, and 12 priced groups per organization at 150, 450, 1,450 and 3,000 points. Validate the cost of actual spawned fighters separately. One post-fix Joe's example had six external orcs, one goblin, two kobolds and three baseliners at 1,393.75 of 1,450 points. The CE and Medieval Overhaul sample used 1,441.25 of 1,450. Real formations vary with legal combat choices and remaining budget.

Both provider combinations passed the new checks and the Community reload without renaming or duplicating factions. Base-game creation, neutral Biotech Stronghold payout and the all-DLC raid-scope check also passed after this change. In the latter run, protection left 19 pirates ordinary and still allowed 17 Iron Tusk specialists.

### Remaining release work

Retest the faction picker, mixed HAR groups with a restricted leader and a human mercenary, live sieges and drop pods, and an extended player-directed council evacuation. Check individual stat-report hovers in both languages and run a clean packaged build before signing off. The guide maintainer should explain that authored communities use one population table, including external variants, while the external ancestry slider affects eligible outsiders. No additional player action is required. No Workshop upload or versioned release in this pass.

## Milestone 1.5 Phase E, second pass

Use a fresh disposable Biotech autostart colony per run with the smoke build and `-rrfrontier`. These switches generate fixtures, never player defaults.

- `-rrpicker` opened the world creation faction picker with four starting organizations. Checked the Simplified Chinese capture. Two `-rrfolk -rrhar` runs formed a single assault group with a Cinder leader, another HAR pawn, a forced baseliner and a dynamically generated human hire. The first hire rolled RR_Dwarf.
- `-rrplayraid` retained CenterDrop and ImmediateAttack. Six pirates emerged including four specialists. Add `-rrsiege` for a 2,400 point EdgeWalkIn siege. With the same seed and 100% requested share, standard pricing produced 15 ordinary pirates. Adding `-rrfree` removed the class surcharge and produced 10 specialists among 15. Both retained the siege lord. This measures a specific siege roster with protected roles and limited spare points. It does not estimate general raid frequency.
- `-rrexpedition -rrwarcouncil -rrbattle -rrvillage -rrkit -rrneutral -rrplay` saves before ordering the bell interaction. Use `-rrexpedition -rrwarrens -rrquiet -rrplay` for a lone scout on a peaceful rescue.
- Add `-rrlong` to a finish trial for an 18,000 tick limit. Seed 215 returned five by tick 7,870 and cleared loading. Seed 217 reached Claim but only one went home. A hauler fled and went down, leaving nobody standing on site and loading still active at timeout. Neither trial completed a truce. The engine checks passed in both runs. Claim alone does not establish successful evacuation.

Use `Tests/ExportPlaySave.ps1 -Source <fixture.rws> -SaveFolder <empty-directory>` on each generated save. It removes six empty smoke components and refuses to overwrite a file. Verified 565 packaged files against the extracted build. Reloaded all five exports with that build and ColonyLab for eight batches of 180 ticks each without engine errors. The separate interactive profile uses Harmony, Core, Biotech and RimRealms alone.

Before release, check the council with manual intervention, a successful truce, evacuation with a conscious carrier, recovery when the last carrier falls, rescue text and stat report hovers in both languages. The Chinese startup log still reports seven translation issues of unconfirmed origin despite the passing localization check. No new player commands or guide steps in this pass.

## 0.7.0 pre-release compatibility pass

RimWorld 1.7.5041. Reloaded copies of released 0.6.2 colonies in Core, all DLC with the two old packs folded into Core, and the equivalent CE setup. All three passed migration and a second load with colony policy intact and no injected factions. HAR, CE plus Medieval Overhaul, and CE natural armor probes passed. English Core and Simplified Chinese with DLC passed -rrguide. Inspected Ability scores and Monster field notes in both languages. The package verifier checked 986 files.

With Giddy-Up 2 Continued, the four trained adults passed eligibility, the juvenile and a colonist in true polymorph failed eligibility as expected. Checked manual and delegated breath, the ordinary mount job, flight interruption, teleport, rider incapacitation and a mounted save taken during frost breath. A separate wild visitor passed taming, training, all four breath impacts and reloading with both cooldowns. Reuse -rimdndclass with -rrfight or -rrsky and reload RideCheck or WildSky with -rimdndreload. Existing stance recovery must finish before evaluating flight readiness.

Manual checks remain for a live 0.6.2 campaign with an open contract, Steam loading, a naturally mounted enemy in a Giddy-Up walk-in raid, delegated pursuit around obstacles and CE ammo changes under fire. Preserve the campaign's CE status. Enabling CE on a non-CE test save caused six missing-material errors on existing flak apparel. A separate lab save requires its ColonyLab component. Stripped-down guide and riding fixtures also logged missing think nodes. Do not use these cross-configuration saves as clean migration evidence.

Publishing handoff. Refresh the old 0.6.2 separate-pack copy, eleven inheritable Biotech xenotypes, Giddy-Up adult training and delegated breath, the transformed-colonist restriction and CE penetration wording. No Workshop upload or release tag during acceptance.

## Bestiary and Core command audit

The eight independent Bestiary species and four native dragon variants use MonsterProfile, attached by Core integration. MonsterCombat owns visible hostile checks, combat target lookup and short defensive responses for idle Attack-trained adults. Special abilities keep their own body, cooldown and target restrictions. Provider creatures, summoned bodies, wild encounters and rider movement do not enter the idle defense job. Movement decisions stay with DelegateTactics and use the usual permitted patrol area, landing rules and Giddy-Up checks. Manual breath previews use the same line or cone geometry as damage and share the spell owner lifecycle. Animal Friendship and Ask an animal accept an eligible pawn or its occupied tile. Do not change creature type to make a dragon count as a Beast.

Run -rimdndclass -rrdragonorders on an outdoor home colony. Use a clear lane and no nearby hostiles. Giddy-Up enables the mounted pursuit branch. Save SkyOrders at the end of the move, then reload its copy with -rimdndreload and the same switches. Check guard training, movement, ability eligibility, cooldown and actual job transitions. Repeat in both languages. The selector check exercises a wild muffalo and its tamed control. The reported Workshop mod list and physical mouse input are separate checks.

Guide handoff. Train Guard for draft control and flight, Attack for breath and local defense. Dismount before drafting the dragon. Allow delegated movement to enable flight. Turn Auto breath off for fully manual aiming. Aiming at empty terrain sets direction.

Observed on RimWorld 1.7.5041. In English and Simplified Chinese the trained dragon accepted the Go here context action and held the destination. Draft survived a Giddy-Up reload. The idle dragon breathed without an existing attack target. A trained winter wolf initiated a melee job. A mounted fighter remained stationary at zero movement and flew during unrestricted delegated pursuit. CE with all DLC passed the unmounted checks. The wild muffalo and its tile passed friendship and conversation selection, and after taming only conversation passed. Both guide runs passed. Physical mouse flicker, other players’ mod lists, long-term ecological behavior and every provider-specific combat AI remain outside these checks.

### Animal spell practice, breath and the character sheet

On RimWorld 1.7.5041 use a disposable Riding colony and the smoke build with -rimdndclass -rranimalplay. The paused AnimalPractice save contains a drafted level 11 druid, wild muffalo, two wild alpacas, tame timber wolf and 200 stored gold. Strip smoke components before giving a copy to a player. Reload with -rimdndreload to check preparation and costs. With CE use a separate armed colony and the reload flag for the ammunition readout.

Both languages passed the practice reload. The Chinese run checked tool labels on 22 animal definitions, including inherited labels. The displayed skywyrm melee average was 83% across four equally weighted strikes (84.5%, 80%, 80%, 87.5%). CE showed 0 mm / 4.95 MPa in melee and 6 mm / 85.2 MPa for the loaded gun. The -rrdragonorders probe checked wild and tame targeting, friendly fire and automatic fire with blocked and clear aim. The -rrguild -board -rrtravel run showed Portal on first open. Reloading CaravanChoice in Chinese with -rrchinese -rimdndreload retained Caravan. Both -rrguide runs passed with and without native lineages.

Guide handoff. Regular contracts start on Portal. The ability sheet shows weighted penetration and individual weapon bonuses. Manual breath can hit allies and neutral creatures. Red marks unsafe aim. Automatic breath avoids those directions. Check the live mouse preview, each lineage and shape, and an actual 0.6.2 active caravan separately. Readiness checks do not complete every spell interaction.

The mounted -rrfight run verified fire damage to the friendly muffalo and pirate while sparing the rider, grounded lightning after wing loss, manual-only control during delegation, delegated automatic venom and mounted frost. The positive controls use fresh lanes to keep previous test subjects outside the footprint.
