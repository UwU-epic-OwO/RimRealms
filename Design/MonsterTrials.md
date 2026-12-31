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

## F6-B1 and B2 · Paired fighter trials

F6-A above describes the historical build only. Use revision 1c8bb51 as the control. In its smoke harness copy only the four-line rrfighters override immediately after the stats array from Tests/MonsterTrials.cs. Build each version separately and use the same game, seed, no-DLC profile and kit as above. Use python Tests/MonsterComparison.py --plan to write eight manifests under Tests/Profile/F6BReport. Each F6oldF manifest runs on the control and each F6newF manifest runs on the candidate. Copy each to trial.txt in its own profile under Tests/Profile/Frontier named after the manifest stem. Add -rrfighters to the F6-A launch flags. Run python Tests/MonsterComparison.py to validate the roster, manifest and seed pairs and write HTML and CSV. Do not pool these trials with the earlier mixed classes.

Four identical fighters are the main comparison. Solo and duo trials only locate the lower end. Eight seeds per species per condition give 1,152 fights per build plus 256 additional ranked dragon fights on the candidate. The damage record can miss indirect damage. The first two columns below count battles out of 96. The last is the median time to resolution across all outcomes.

| Fighters | Monster wins, before → after | At least one fighter down | Mean damage recorded | Seconds |
|---|---:|---:|---:|---:|
| 4 × L1 | 0 → 39 | 6 → 50 | 33.3 → 179.3 | 5.99 → 7.72 |
| 4 × L3 | 0 → 11 | 1 → 33 | 14.0 → 121.8 | 4.38 → 5.58 |
| 4 × L5 | 0 → 1 | 0 → 15 | 10.4 → 58.4 | 3.24 → 3.74 |
| 4 × L10 | 0 → 0 | 0 → 0 | 6.1 → 30.0 | 3.00 → 3.12 |
| 4 × L15 | 0 → 0 | 0 → 0 | 4.4 → 19.6 | 2.62 → 2.88 |
| 4 × L20 | 0 → 0 | 0 → 0 | 2.6 → 12.9 | 2.42 → 2.46 |

The hydra scored the only L5 sweep. Four dragon elements together defeated 31/32 L1 parties, 7/32 L3 and no L5 parties. At L10, ordinary, elite and boss dragons breathed twice in 0, 1 and 10 of 32 battles. Against L20 just one boss reached its second breath. Markers and size are visual. Dragon rank also changes action cooldowns. The 24-tick warning precedes a 4-cell wing strike or 3-cell sweep. Preserve the option to leave the circle or disable the relevant body part.

### B3 proposal, pending review

Test dragon survival first. Record the downing cause, destroyed organs, time to contact and time to second breath. Compare current dragons against a stronger torso and vital organs, then test a short wing disengagement against concentrated melee. Keep the first breath and shared stat rules fixed. Target ordinary, elite and boss dragons at four L10, L15 and L20 fighters respectively. Check for excessive low-level encounters before changing quest costs or spawn bands. Keep hydras separate and use packs or ambush tests for smaller threats.

## F6-B3 · Adult skywyrms

Replay a candidate with -rrfrontier -rrforces -rrmonsters -rrfighters -rrdragon using the F6-B fighter setup. The cap is 5,400 ticks. For each seed iterate stock 10, elite 15 and boss 20. Within each tier use WildSkywyrm, FrostSkywyrm, StormSkywyrm and VenomSkywyrm in order. Each trial.txt line contains species, seed, level, 4 and tier separated by spaces. In Tests/Profile/Frontier the B3PickA and B3PickB profiles use seeds 801–804 and 805–808. B3Extra0 through B3Extra3 each take two fresh seeds starting at 901, 903, 905 and 907. Tests/DragonReport.py checks these and the archived experiments, then emits summary and per-fight CSVs in Tests/Profile/F6B3. Films use -rrfrontier -rrfilm -rrfighters -rrdragon with a single line, a live game random stream after generation and three ticks per captured frame. Exclude films from the paired results.

B3Before captured the state immediately before death. 49/96 fell from pain and survived, 44 were in pain shock at the kill call, two lost breathing and one lost three paws. No lethal damage threshold or zero trunk health explained the early collapse. B3Cause was an earlier postmortem diagnostic on the same seeds, excluded from comparisons.

Adult scales use a masterwork steel plate StatRequest as a floor for natural armor. Ordinary unmodified plate gave 117.45% sharp, 58.725% blunt and 78.30% heat. CE uses its own units. Young dragons retain half damage. At maturity native dragons gain immunity to their own element. Fire dragons cannot ignite and venom dragons gain toxic resistance. This does not confer universal environmental temperature immunity. The summoned form retains separate defenses.

| Experiment | Health multipliers | Wing escape | Wins vs L10 / L15 / L20 |
|---|---|---|---|
| B3Before | 1 / 1 / 1 | none | 0 / 0 / 0 of 32 |
| B3Plate | 2.5 / 4 / 6 | none | 4 / 0 / 0 of 16 |
| B3Moves | 2.5 / 7 / 12 | after qualifying wing impacts | 9 / 16 / 15 of 16, one boss timeout |
| B3Cool | 2.5 / 5 / 8 | 8 seconds | 10 / 14 / 12 of 16 |
| B3Final | 2.5 / 4 / 6 | 8 seconds | 22 / 17 / 11 of 32 |
| B3Pick | 2.25 / 4 / 6.75 | 8 seconds | 12 / 17 / 15 of 32 |

The multipliers apply to the native adult health scale of 3.8, including pain scaling. The sweep remains independent of ordinary attacks. At 45% pain a boss refreshes the special action once. During a wing escape the dragon needs two functioning wings, open sky and a clear landing in breath range. A roof can substantially change this matchup. The combat comparison does not cover a roofed mine, ranged parties, spellcasters or geared endgame parties.

The fresh B3Extra profiles produced 13, 19 and 18 wins out of 32 each. Boss venom won 15 of the combined 16 trials, compared with 5–7 per other element. Keep the ordinary six-second cooldown on venom even at higher ranks because toxic buildup persists. B3Venom0 through B3Venom3 rerun only VenomSkywyrm elite and boss rows for seeds 801–804, 805–808, 901–904 and 905–908. Replace only those 32 results for final comparisons. The archived report counts 560 fights across iterations and excludes recordings and the duplicate postmortem diagnostic.

| Final dragon vs four fighters | Wins / 64 | Median seconds | Fire / frost / storm / venom wins out of 16 |
|---|---:|---:|---|
| Ordinary vs L10 | 25 | 20.6 | 10 / 5 / 5 / 5 |
| Elite vs L15 | 34 | 29.6 | 9 / 6 / 8 / 11 |
| Boss vs L20 | 25 | 39.5 | 5 / 7 / 6 / 7 |

All final fights resolved within 90 seconds. Treat these as estimates for this specific melee kit. Both book profiles passed, including native lineages enabled and disabled. The isolated Chinese no-DLC film emitted a translation count warning also present in the earlier film setup. The complete Chinese guide profile and static localization checks passed. Direct play from a 0.6.2 save, sustained indoor dragon combat, mounted interactions and CE balance remain untested here.

## F6-B3 animation and trial audit

Treat the preceding numbers as historical. The opening of the original save had mild cold in every cell and delegation rejected all steps until the outdoor temperature crossed 5°C. This affected the first fights, including the films. The paused recorder also reset tween positions and skipped the ordinary visual update. The recordings and original win rates cannot establish normal play balance.

Use the same four-fighter loadout and dragon levels as above. For each seed in order generate twelve rows in tier order then fire, frost, storm, venom order. Use -rrfrontier -rrforces -rrmonsters -rrfighters -rrdragon for the accelerated screen. V3Auto and V3Order cover 801–802 and the B suffix covers 803–808. Add -rrcharge to the Order pair to issue direct melee orders with automation off and renew after flights. V3Pursue adds -rrpursue for all eight seeds. V3Real uses the 801 rows with -rrfrontier -rrfilm -rrdragon -rrfighters -rrlive, which yields to the game loop at the game's accelerated speed instead of directly calling DoSingleTick. Leave out -rrlive to capture a normal-speed film, one row per profile. Add -rrdecisions to trace the terrain and command checks. Run python Tests/DragonAudit.py to verify rows and save the combined CSV.

The film uses a live random stream after seeded generation. Frame logs contain frame index, game tick, cumulative breaths, wings, tails, flights and remaining standing fighters. Render at 60 game ticks per second, using the recorded tick for each sample. Do not assume a fixed number of ticks per rendered frame. A pending melee chain blocks specials. Breath holds its original aim, and a sweep reserves both its warning and impact window. The victim slides through individually checked cells on a busy stance.

| Dragon wins | Ordinary vs L10 | Elite vs L15 | Boss vs L20 |
|---|---:|---:|---:|
| Defend within eight cells | 6/32 | 1/32 | 0/32 |
| Pursuit | 5/32 | 1/32 | 2/32 |
| Direct melee, delegation off | 27/32 | 18/32 | 6/32 |
| Game loop, accelerated speed, defend | 1/4 | 1/4 | 1/4 |

Across these 300 fights the audit counted 1,376 primary attacks and 2,424 follow-ups with 3,800 lunge notifications. It detected no overlap at attack starts or facing changes during active breath at sampled updates. Delegated movement began in 16–30 ticks under manual stepping and 2–3 ticks through the game loop. Direct orders change both movement and ability use. Treat these runs as regression coverage. Estimate balance separately with a larger live sample.

In a separate normal-speed recording (V5Film, WildSkywyrm 801 15 4 elite) all four fighters started moving at tick 3. The dragon downed the last fighter at tick 2155. Across 143 sampled Goto cell changes no fighter moved against its preceding facing. Keep the camera size at least 10 for capture. At size 6 the overhead effects could disappear despite the attack still being active. Verify the warning, impact and recoil in actual frames alongside the log. The isolated Chinese recording profile still reports a translation warning. Both guide profiles passed.

## Attribute penetration and melee approach

Use three builds in order. PenBefore is 876b647. PenAfter adds attribute penetration only. PenWrap retains penetration and enables short detours around allies. All three use the corrected accelerated fighter harness above, same four seeds 801–804, and fresh profiles. For each seed run these blocks in sequence.

* Test one level 1 fighter, one level 3 fighter, four level 1 fighters, then four level 5 fighters. In each block use stock Owlbear, WinterWolf, Basilisk, Troll, Hydra, Mimic, GelatinousCube and DisplacerBeast in that order.
* Follow with all twelve dragon rows in the previous section. Keep the 90 second limit and the same equipment throughout.
* Run python Tests/MonsterPenAudit.py for the three 176-row manifests. Separately run python Tests/MonsterPenAudit.py V3Real PenLive PenWrapLive for the twelve dragon rows at seed 801 per build using the game loop at accelerated speed. The second comparison uses the already recorded V3Real control. The two sets must stay separate.

A physical attack gains 10 percentage points of penetration per positive modifier above its baseline. With vanilla armor, a strength 20 fighter gets 50 points and a strength 22 dragon gets 60. A spell, breath or explosion gets none. Check using the actual melee packet and a launched projectile with -rimdndclass -rradventure (include -rrlegacy on the disposable older colony). Penetration changes the result against armor, not the attack’s damage before armor.

For movement, compare time to first adjacency separately from the first step. The fourth starting position is four cells north of the lead fighter. Dragon wing strikes and takeoff can push that fighter away before contact. Counts of missing contact include early victories, defeats and targets outside the defense radius. A separate blocked-ally check isolates the previous movement failure.

| Accelerated comparison | Before | Penetration | Penetration and detours |
|---|---:|---:|---:|
| Monster wins vs one L1 | 27/32 | 30/32 | 27/32 |
| Monster wins vs one L3 | 19/32 | 18/32 | 21/32 |
| Monster wins vs four L1 | 6/32 | 6/32 | 5/32 |
| Monster wins vs four L5 | 0/32 | 0/32 | 0/32 |
| Dragon wins across target tiers | 1/48 | 0/48 | 0/48 |
| Median dragon fight in seconds | 16.6 | 9.5 | 9.8 |
| All four fighters made contact at some point | 72/112 | 73/112 | 97/112 |

The separate game-loop samples gave 3/12, 0/12 and 0/12 dragon victories, with median durations of 27.2, 11.5 and 10.7 seconds. All four reached adjacency in 11, 7 and 10 fights respectively. No fighter fell in the last twelve. This is one roster per element and tier, with independent live rolls. Use it as a check on direction, not a precise win rate. A single hydra defeated four L1 fighters in all four final accelerated runs. A troll did so once. No other non-dragon won against four. The mimic starts revealed. None of these tests represents a surprise attack, pack, mixed party or CE encounter.

## Durability rerun

Keep the attribute penetration and melee approach from dcaff00. Adult skywyrm health uses 5, 9 and 15 times the base 3.8 for ordinary, elite and boss respectively. Armor, attacks and the fighter loadout remain unchanged. Run DurBulk with the dragon rows from the penetration comparison, seeds 801–804. DurLive repeats seed 801 through the accelerated game loop. Run python Tests/MonsterPenAudit.py DurBulk and python Tests/MonsterPenAudit.py PenWrapLive DurLive. All rows resolved before the time limit.

| Tier and four fighters | Bulk wins | Median seconds | Game-loop wins | Median seconds |
|---|---:|---:|---:|---:|
| Ordinary vs L10 | 2/16 | 18.6 | 1/4 | 13.7 |
| Elite vs L15 | 0/16 | 22.2 | 1/4 | 22.1 |
| Boss vs L20 | 0/16 | 28.5 | 0/4 | 27.5 |

All four fighters reached adjacency at least once in 48/48 bulk fights and 10/12 game-loop fights. Overall median duration went from 9.8 to 23.4 seconds in bulk and 10.7 to 20.7 seconds through the game loop. Two live dragon victories were venom at L10 and frost at L15. The four live matches per tier sample different elements. Neither series establishes the exact probability of winning.

For TrollSword2 use the same accelerated harness with -rrfighters -rrdragon. For each seed in 801–804 generate Troll rows at L1 solo, L3 solo, L1 four, L3 four and L5 four, all stock. Keep the field running through the first collapse and stop when the troll either wins, dies, rises or reaches 90 seconds. A rise only establishes recovery, not a monster victory. For TrollFire2 add -rrtrollfire and restrict rows to L3 and L5 groups of four. Two fighters delegate as before. Two wizards start three cells farther back with manual Scorching Ray and Fire Bolt orders. For TrollBolt2 add -rrtrollbolt to restrict orders to Fire Bolt. Wizard orders are scripted and can target the downed troll. Fire hits can include secondary ignition. Check python Tests/RegrowthAudit.py TrollSword2 TrollFire2 TrollBolt2.

| Troll opponent | Troll wins | Down then rose | Confirmed dead | Median seconds to endpoint |
|---|---:|---:|---:|---:|
| One L1 fighter | 4 | 0 | 0 | 3.3 |
| One L3 fighter | 4 | 0 | 0 | 4.4 |
| Four L1 fighters | 4 | 0 | 0 | 12.0 |
| Four L3 fighters | 2 | 2 | 0 | 19.0 |
| Four L5 fighters | 0 | 4 | 0 | 20.5 |
| Two L3 fighters and two L3 wizards, Fire Bolt | 0 | 0 | 4 | 22.4 |
| Two L5 fighters and two L5 wizards, Fire Bolt | 0 | 0 | 4 | 4.7 |
| L3 mixed team, Scorching Ray and Fire Bolt | 0 | 0 | 4 | 1.8 |
| L5 mixed team, Scorching Ray and Fire Bolt | 0 | 0 | 4 | 1.8 |

All six revivals reached full displayed health. Four L1 fighters left victorious trolls with a median health fraction of 0.87. All 16 caster runs had a final Flame wound. A Fire Bolt-only team still has two swords and may set secondary fires. Compare the two caster loadouts with each other rather than attributing all differences from the four fighters to one aspect of the troll.

Separate 1× recordings use seed 801. DurFilm and DurPursuit are four L15 fighters against an elite fire dragon. With an eight-cell defense radius the last slot reached the dragon at tick 976, against 345 with unrestricted pursuit. These are single examples with independent combat rolls. TrollFilm uses four L3 fighters with pursuit. It shows the troll down at tick 460 and up again at full health at tick 1390. BoltFilm uses the L3 mixed Fire Bolt team with default defense. The troll fell at tick 326 and died of Flame at 357. The recordings and group runs predate a recovery predicate fix for temporary magical healing blocks, which none of the teams used.
