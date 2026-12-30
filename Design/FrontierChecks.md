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

## Guild and community checks

- Run `-rrfrontier -rrexpedition` for the Warrens. Repeat with `-rrquiet` in Simplified Chinese. Reload Expedition, then Owed, each with `-rimdndreload`, the same language and the matching `expedition.txt`. The first run withdraws once, opens a single cache and re-enters. The second uses the native prisoner command and checks both travelers. The third blocks all payment positions, retries and checks one payout.
- Add `-rralarm` to breach the gate and verify the warning and single wave. Test `-rrcomplete` with each of `-rrwarrensrace`, `-rrmine`, `-rrminecollapse`, `-rrstronghold` and `-rrwarcouncil`. The objective tests move the scout and remove defenders directly to isolate the interaction jobs. Use `-rrloss` instead of `-rrcomplete` for the two timed failures. For the mine also test `-rrquiet` and a Biotech colony with `-rrenablelineages` to opt into the optional providers.
- Run `-rrfrontier -rrcommunities` with no frontier factions. Verify two names per community and reload Community with `-rimdndreload` and `kit.txt`. Run the Stronghold against Community to test the truce. Verify the three zero defaults in the new-world faction picker before release. These checks call the native faction generator directly.
- Run `-rimdndclass -rrheritage -rrenablelineages` with Biotech and Facial Animation. The new xenotypes use the existing human head, small stature and skin genes. Leave replacement faces and art to the separate art review. Run `-rrguide` in English and in Simplified Chinese with `-rrchinese`, with and without Biotech. Inspect Frontier, Guild, Raid and Ancestry. The public guide maintainer should cover portal-only travel, withdrawal, station orders, the optional truce and eleven native xenotypes.

## War council combat sample

Use `-rrfrontier -rrexpedition -rrwarcouncil -rrbattle`. Compare with `-rrmagic` and repeat both with `-rrsecond`. Four level 17 adventurers (Fighter, Cleric and two Wizards) start in the hall. The second loadout prepares Counterspell and opens with Fly and Web. The test verifies the casts. It does not count successful counterspells. Fly grants its normal movement benefits underground while the roof restricts aerial traversal.

| Seed | Extra spell support | Ticks | Defenders standing | Party deaths | Other party members down | Slots spent | Loose item value |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 215 | Off | 1,800 | 4 | 1 | 2 | 5 | 1,651 |
| 215 | On | 847 | 3 | 1 | 3 | 7 | 2,612 |
| 217 | Off | 1,800 | 4 | 0 | 3 | 1 | 1,354 |
| 217 | On | 1,800 | 4 | 1 | 2 | 4 | 1,609 |

No team cleared the hall within 30 seconds. These are short, direct engagements with combat delegation, with no retreat order or attempt to use the truce. Loose item value includes party drops. Repeat with player-directed approaches before tuning the council or estimating a completion rate.

All six objective scenarios reached the return phase in scripted checks. The two deadline failures denied payment. Peaceful rescue and survey runs passed. Both Warrens payment branches survived withdrawal, re-entry and two reloads. An older pre-Frontier bounty save resumed in Assault and paid XP once. The mine evacuation is a timed escape-shaft interaction. The miners do not travel as individual followers. The faction picker UI, extended player-led combat and third-party ancestry combinations still need hands-on coverage.
