# Guild persistence and regression checks

[Core architecture](CoreArchitecture.md) · [Magic item jobs](MagicItems.md) · [Study and supply](IndustryChecks.md)

## F3 contract rules

A posting freezes its objective version. Released 0.6.2 saves have no rrFieldOrders flag. Keep their original names, choices, stations, conditions, rewards and claims until the board posts again. New boards have three choices per reward group. Food delivery, sheep and mule escort are absent. Two recommendations rotate with one unused choice per row. Do not change job numbers or the old group history.

The nine revised jobs use [GuildTargets.cs](../Source/Guild/GuildTargets.cs). Scouts and couriers are single targets. Guard pairs must both fall. Either rockfall, both bolt throwers or one altar must be destroyed by damage. A destroyed object is credited only on KillFinalize. Losing a reference cannot grant a win. Optional prisoners can be freed through the return phase before the first qualifying participant gets home. Peaceful frontier rescue still requires the scout. New sites stay loaded during retreat until victory, expiry or failure.

Use `-rimdndclass -rrcontracts -rrfields` for all nine objectives, including withdrawal and payout. Run `-rrcontracts -rrsiege` with and without `-rrcaravan`, then reload Halfway and Owed with `-rimdndreload`. Test released saves by generating Halfway with 0.6.2 at 8c25d3a using siege or rescue and continuing under the new DLL. The original tasks below with stations, delivery or escorts apply to released saves only. To exercise those handlers in a disposable fixture add `-rrlegacyterms` when generating the original posting.

## Contracts

- [GuildLedger.cs](../Source/Guild/GuildLedger.cs) owns the colony charter, active party, deadline, XP, rewards and settlement. Preserve enum values, job bits and the saved reward version. A new board must expose the same contract and independent dungeon lead. Existing offers, generated floors and unpaid claims keep their original terms.
- Check the board, native quest, letter and waygate against the same accepted job. Keep the acceptance deadline through combat and return. Preserve each target’s identity and objective progress on reload. A vanished target cannot stand in for a completed order. Generate defenders and start timed attacks once.
- The first eligible return triggers XP. The released Under the ice contract requires the freed scout and a participant to return alive. Optional rescues use the native Free prisoner action. Test the rescue before and after victory, on approach alone, after the party returns and after a missed deadline.
- Validate the whole claim before changing stacks, standing, unique flags or the next offer date. Block placement beside a partial stack, reload and retry. Check that XP, silver, items and reputation each settle once. A cancelled or blocked claim stays due.
- [GuildRepeatables.cs](../Source/Guild/GuildRepeatables.cs) owns payment groups and suggestion history. A change of board, target, route or language must preserve the wait and suggestions. Keep loot from an independent lead separate from any simultaneous contract. The party must extract physical finds. Lost cargo grants no replacement.

## Persistence and verification

Build with `Build.ps1 -Smoke`. In an isolated profile with Harmony and Core, use `-rimdndclass -rrguild` and a fresh copy of a vanilla colony. Run again with each output copied to `autostart.rws` in sequence — Offer, Travel, Battle, Claim, Paid. Inspect `classes.txt` and the complete game log. Use separate copies for each additional switch below.

| Input | Additional switch | Check |
| --- | --- | --- |
| Offer | `-rrbench` | Research gate and both pigment outcomes on the vanilla fabrication bench |
| Offer | `-rrtools`, `-rrjobs` | Installation, daily bill priority, item preservation, stockpile repair, roof prediction and collapse, work giver and pawn job execution |
| Offer, then Waygate | `-rrgate` | Gate without world travel, closure guard, save with explorer inside, return and retire |
| Offer | `-rrmission` or `-rrsoul` | Native quest, armed skeletons, provisions, drafted return order, XP, payment command, stacked silver and one packed reward |
| Fresh colony | `-items` | Wish, recipes, attunement, seal consumption, armor and fire injury |
| Offer or Claim | `-board` or `-rrchinese` | Set the matching language in Prefs first. Check the heading, three board styles, list and details, reward catalogue and native countdown. |
| Travel | `-expiry` | Unvisited site removed |
| Battle | `-retreat`, `-rrlate` or `-loss` | Withdraw before victory, exceed the deadline in combat or lose the last survivor afterwards |
| Paid | `-catalogue` | Rank, Greymaw and Archivist encounters, stun, unique rewards |
| Fresh colony | `-rrdiplomacy` | Hidden faction, hostility, fully equipped parties, allied aid with random adventurers disabled |
| Fresh colony, then Buried | `-rrcrypt` | Independent site, linked pocket map, reachable chests, one payout, exit after reload |
| Fresh colony, then SoulVault | `-rrlich` | Native quest, timer across reload, same pawn rises, destroyed body, vessel and final death |
| Fresh colony, then Runed | `-rrgear`, then `-rrbound` | Bag capacity, CE wearer stats if enabled, one rune, steel mace after reload |
| Fresh colony with Medieval Overhaul | `-rrmedieval` | Apply the rune to a provider weapon and retain material and identity |

Add one of `-rrcloister`, `-rrfoundry`, `-rrice`, `-rrtoxic` or `-rrvolcanic` to the crypt or lich check to force the layout. Run `-rrdispatch` with the Guild probe for equipment jobs, the portal and allied aid. Add `-rrmimic` with Bestiary encounters enabled to exercise the disguised chest.

For [contract objectives](../Tests/GuildContractChecks.cs), run `-rimdndclass -rrcontracts` on a fresh colony. Use no extra switch for the foundry or one of `-rrwarg`, `-rrrescue`, `-rrarchive`, `-rrsignal`. Repeat with `-rrcaravan`. Reload Halfway and Owed with the same flags plus `-rimdndreload`. On separate Halfway copies test failure with `-rrlostdepot`, `-rrlostrescue`, `-rrlostarchive` or `-rrlostsignal` for the matching objective.

## Repeatable contracts and loot

### Silver and vanilla quest rewards

New postings pay the patrol rate on all three rows. The minimum levels are 3, 5 and 7 respectively, paying 150, 225 and 300 silver. At level 20 each pays 787 silver. Adding one or two components worth 250 each brings the first two rows to 1,037 or 1,287 in base value. Choosing a Frost Brand rune on the seven-day row brings the total to 2,587. This lets a crafter take materials without giving up the silver needed for bills.

For comparison, in RimWorld 1.7.5041 under `Data/Core/Defs/QuestScriptDefs`, the default item budgets in `Scripts_Utility_RewardsCore.xml` at 400 and 800 points are 1,100 and 1,600. `Script_ItemStash.xml` sets its budget before reducing points for travel. `Script_BanditCamp.xml` uses the generated site threat and multiplies its budget by 1.75, giving 1,925 and 2,800 at those site points. Treat these as budgets before reward selection. A Guild level has no direct vanilla point equivalent. A survey has one ranger and can avoid a fight. A patrol has two opponents and requires defeating the leader. The board allows repeated selection, short routes and portal travel.

### Checking the board

Build with `Build.ps1 -Smoke` and use a separate disposable profile for each launch. Start with `-rimdndclass -rrcontracts`. Keep an untouched copy of each checkpoint and add `-rimdndreload` when reloading it.

- Add `-rrrepeats`, then reload Repeats. Check the route and days in [GuildRepeatChecks.cs](../Tests/GuildRepeatChecks.cs), a blocked claim, the pinned item, all six equipment payouts and the saved suggestions.
- When reloading a Repeats checkpoint from before the silver change, add `-rrlegacyboard`. The salvage offer must remain goods-only until a fresh posting. With `-rrsalvage`, verify the quest shows both rewards and the reloaded claim pays once without extra XP.
- Add one of `-rrbounty`, `-rrsurvey`, `-rrroadblock`, `-rrwatch`, `-rrsalvage`, `-rrrescueporters`, `-rrstores`, `-rrfold`, `-rrdispatch`, `-rrsiege`, `-rrcrossing` or `-rrseal`. Reload Halfway and Owed with the same selection. Add `-rrloss` to another copy of Halfway for the eleven objectives other than Road patrol. Add `-rrcaravan` from the start for surface travel.
- Add `-rrloot -rrlootmatrix` for nine layouts with eight selections. Repeat with `-rrcaravan`. For individual trips use `-rrloot` for Flame Tongue, adding `-rrexplore` or `-rrparts` instead for treasure choices or components. Reload ChestBefore, ChestOrder and ChestPaid in sequence. Repeat ChestOrder with `-rrbreakchest` to test destruction during an order.

The following checks include longer trials beyond the automated runs. The probes advance time, move pawns and sometimes remove enemies to isolate objective logic. Combat difficulty, a forced Bestiary mimic encounter and the full economy trial remain open.

1. **Field actions.** Check the adjacent extinguish order on the away map. Interrupt delivery, passage, porter rescue and seal reading. Test the flock and pack mule with a change of handler. The mule uses the vanilla donkey.
2. **Rotation.** From all named jobs closed and zero reputation, follow the route in GuildRepeatChecks through day 9. Compare three successive accepted objectives per group. Change boards, languages, route and desired reward mid-cycle. Test a failure, manual retry, expiry, a group becoming due mid-posting and a blocked claim. Check all six finished choices on all four jobs. No reward requires completing a particular previous job.
3. **Objective boundaries.** Save one tick before each handoff, ambush, breach, last fire, volley and victory. Test two workers, reserved stacks, missing meal cargo, carrier downed, returning too early, destroyed targets and deadline. Verify each clue pair against each possible answer. Confirm no double extraction, custody rewards, duplicated waves or extra XP.
4. **Loot coverage.** Generate every lot on all nine layouts in both travel modes. Check the alternate rotation with the same target eight times, then deliberately repeat the usual layout. Verify clues, two distinct approaches where promised, extraction, a concurrent mission, no repeated alternatives, full inventory, optional mimic, chest destruction, cancellation and reload before and after choice. Verify the legacy random map and lich vault separately.
5. **Recovery.** Take +2 at Ash, lose the first Flame Tongue before study, recover and study a bound one and make another. Test all seven examples after nine failures on copies of legacy and industry saves. Repeat with violent quests disabled, no visiting traders and no classes or DLC. Exercise old silver-only patrol, new material patrol, all named replacements, unique flags and pending orders. Review actual previews and controls in English and Simplified Chinese.
6. **Balance over 15 days.** From a fully ready board over days 0–14, at most 15 repeatable claims fit, including at most five double-component jobs and three finished items. The cap from contracts alone is 20 components if all other claims are singles. Count independent finds, guard gear, supplies, trade and orders separately. At level 20 the silver ceiling is 11,805 over 15 claims. Measure net silver per worker-hour, injuries, travel, resale, quest selection and actual crafting use. Compare the fastest job with each alternative, heavy bundles with finished tools and repeated Frost Brands with bills. If one route dominates, adjust exposure, timing or prices while preserving choice and access to every study example.
