# F6-A · Adult monsters against classed parties

Smoke only. No production stat or equipment changes. The matrix covers eight Bestiary encounters and four adult wild skywyrms. The hellhound, briar fox and earth elemental are player summons. Spawning them as unbound hostile animals makes them vanish, so they cannot stand in for independent monsters. The mimic starts revealed and receives no opening ambush. Use the actual chest separately when evaluating that quest.

## Reproduce

1. Build with `./Build.ps1 -Smoke`. Use the isolated game, Harmony and Core, no DLC or CE, the same disposable autostart colony, Living mode and default stat settings. Keep smoke assemblies out of the player package.
2. Run `python Tests/MonsterReport.py --plan Tests/Profile/F6plan`. For each manifest use a fresh copy of the same profile, place its contents in `trial.txt` in the save data root and launch with `-rrfrontier -rrforces -rrmonsters`. Name the output folders after the manifests. All twelve logs must pass. The test runs on a cleared section of the home map and removes actors. Never use a live colony.
3. In PowerShell use `$dirs=Get-ChildItem Tests/Profile/Frontier -Directory | Where-Object Name -match '^F6[mbc]80[1-4]$' | ForEach-Object FullName`, then `python Tests/MonsterReport.py Tests/Profile/F6Report @dirs`. Compare `duels.csv`, `summary.csv` and the interactive `index.html`. Do not include pilot runs.

Use seeds 801–808. Per species run a fighter at 1, 3, 4, 5, 9, 13 and 20, fighter plus cleric at 1, 3, 5 and 9, then add wizard and warlock at 1, 3, 5 and 9. All members share the listed level. Rebuild level-appropriate abilities, prepared spells and resources before every round. Every pawn starts with the same normal steel longsword, normal flak vest and melee/shooting 10. The front rank starts 12 cells from the monster. The monster uses an assault lord, heroes use delegated combat. Stop after 1,800 ticks or the first side unable to fight. Timeouts stay in the denominator. Out includes deaths. Damage uses the monster's game record and can omit indirect effects.

- `stock` fixes adult scores to the current species template. This removes random individual variation. It does not replace the template with tens.
- `ten` retains those scores but changes all six baseline entries to 10 inside the smoke trial. This affects several stat paths together, including accuracy, evasion and flat damage. The level 4 bracket is only in stock.
- `cloth` removes the only apparel item, the vest, with the ordinary species baseline. No substitute apparel is worn. Compare single fighters at 1, 3, 5 and 9, pairs at 1 and 3, and four at 1.

Use these as screening runs. A shared seed controls the starting rolls, not all later events. The clock advances between bouts, the order is shuffled, generated pawn IDs change and both AI decisions and hits can diverge. A cleared range does not model quest terrain, a raid, mixed forces, trained companions or an optimized party. Use a fresh run if a species has no profile, an unbound summon disappears, the equipment or score checks fail, or an engine error is reported.


## F6-A observations, 0.7 development build 07ae3cd

The 12 smoke shards completed 3,456 fights. Each cell below contains the number of monster wins out of 96 encounters (12 species × 8 trials). Timeouts count as neither side winning.

| Team | Current | Without vest | Baseline 10 |
| --- | ---: | ---: | ---: |
| One level 1 | 51 | 67 | 89 |
| One level 3 | 29 | 27 | 61 |
| One level 4 | 12 | — | — |
| One level 5 | 0 | 0 | 13 |
| One level 9 | 1 | 0 | 1 |
| Two level 1 | 21 | 31 | 50 |
| Two level 3 | 0 | 1 | 21 |
| Four level 1 | 0 | 0 | 5 |

The median duration of a current solo fight fell from 11.4 seconds at level 4 to 6.2 at 5. In the current four-person level-one bracket, the four wyrms and hydra accounted for all 26 incapacitated party members, including two deaths. Against four level-nine characters the troll lasted a median 2.49 seconds. Full tens shifted early threats substantially while leaving most high-level gaps intact. Revisit roles, attack opportunities and encounter composition before changing shared stat math. No F6-B rule changes are approved by this test run.
