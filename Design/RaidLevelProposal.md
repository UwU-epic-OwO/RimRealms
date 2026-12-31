# Rising Pyramid

The ordinary incident has a single distribution. Level zero represents an eligible fighter without training. Draw the number of positive ranks by randomized rounding with a single offset for the entire incident. This avoids high variance in the class count of small groups. Give each positive rank its own percentile within the unlocked levels. The same percentile cannot fall to a lower target when the ceiling rises. A smaller budget can still lower the delivered rank.

- Height uses the strongest eligible classed adult on the target map. Growth uses the rounded mean of the three strongest present, or all if fewer. The enemy level multiplier applies to each. Empty groups use level one before scaling. A fixed rank changes only height.
- At scaled party level L the standard share is the configured limit times (0.1 + 0.9 × (L − 1) / 19). A level 20, 6, 4 team at default settings unlocks level 20 with level 10 growth. Membership counts living, standing, non-summoned adult free colonists with active classes on that map.
- Reserve at standard width. On delivery multiply the share by 1/2 for zero or one classed defender, 2/3 for two, 5/6 for three and 1 for four or more. Use the same offset. The army keeps its body count. No extra shooters are bought with the relief. Returning characters and other protected bodies cannot receive a new class.
- Rising Pyramid always governs participating ordinary raids. Quick Start can leave all vanilla and third-party raids unchanged. This option is off by default and independent of difficulty presets. Check the actual faction definition owner during generation, before ancestry pricing and before reserving training. Visitors, caravans and separate guild assistance remain independent. This scope and both sliders affect future raids. Story limits the share to 50%. Standard and hard allow 100%.
- Guild jobs, authored expeditions and outlaws keep their own rules. No save conversion is needed for the released 0.6.2 format.

## Historical C2 fixed-share reference

Previously used for ordinary [Milestone 1.5](FrontierStabilization.md) raids. The arithmetic below models draws before actual body matching. See [live trials](RaidTrials.md) for observed ranks and limits.

### Rules for the fixed-share reference

1. Use the highest eligible defending class level on the target map as the automatic ceiling, falling back to 1. Apply the existing level percentage only to that ceiling and clamp to 1–20. At the 100% default, a team at 20, 6 and 4 unlocks levels through 20. It sets neither a level-10 target nor a guaranteed level-20 leader. Check separately whether temporary absences should influence this ceiling.
2. Keep the requested class share, class price, restricted roster handling, xenotype protections and spell rules. A deliberate fixed level still overrides automatic generation. A 100% share, fixed 20 and zero class premium still permits a full-strength crowd.
3. For ordinary automatic raids draw ranks from a world-wide distribution. Use the weights below. Discard ranks above the ceiling and normalize the remaining weights. Never clamp a rejected draw to the maximum. That piles probability onto the strongest eligible rank.
4. Give each candidate a stable roll independent of list length. Try smaller legal rosters against the same rolls. Price actual body, class, rank, repeat spells and kit through the same ledger at reservation and final validation. Avoid selecting the cheapest subset of ranks, which would quietly remove veteran encounters. Allow the existing small near-miss adjustment only downward from sampled ranks. Do not spend spare points by promoting to the ceiling. Use another affordable legal member where the selected class share permits.
5. Start without special leader promotion or faction level bonuses. Distinguish leadership roles from class level. Ordinary troops, specialist encounters and authored bosses can later use different distributions if field data justifies it.

| Rank | Weight per rank | Share at cap 20 |
| --- | ---: | ---: |
| 1–4 | 75 | 50% |
| 5–10 | 35 | 35% |
| 11–16 | 13 | 13% |
| 17–20 | 3 | 2% |

At cap 20 the mean draw is 6. Level 20 has weight 3 of 600, or 0.5% per classed draw before budgeting. A higher ceiling only opens the tail. A small raid may contain no veteran or several. Compare expected and realized distributions across many raids rather than rounding each band independently in each raid.

### Budget sensitivity for fixed shares

These are analytic estimates, separate from the game logs. Give each body 100 points, use Fighter training, current gear buckets, 100% price and 6,000 points. Assume the three leading defenders all have the stated level. Compare uniform targets with the proposal. The model omits native option constraints, protected roles, spell premiums, fallback and near-miss reductions.

| Ceiling | Class share | Uniform headcount | Pyramid headcount | Pyramid classed |
| --- | ---: | ---: | ---: | ---: |
| 4 | 20% | 50.8 | 52.7 | 10.5 |
| 10 | 20% | 39.0 | 48.2 | 9.6 |
| 16 | 20% | 29.0 | 45.2 | 9.0 |
| 20 | 20% | 22.6 | 44.5 | 8.8 |
| 20 | 100% | 7.0 | 22.0 | 22.0 |

Reproduce by propagating probability over points spent, starting with mass 1 at zero. At 20% average over the five possible phases of every fifth fighter being classed. At 100% every fighter is classed. Add 100 for an ordinary fighter. For classed fighters, use these total prices in level order.

    144 144 184 184 232 232 282 282 358 358 428 428 535 535 615 615 750 750 850 850

For each state distribute its probability over the next rank at the weights above, or the single ceiling rank for the uniform comparison. Stop a branch when the next price would exceed the budget. Sum accepted probability at every step to obtain expected headcount. At cap 20 and 20% class share the new model buys an expected 0.16 level-17+ characters per raid, including 0.04 level-20 characters. The nominal unclassed baseline is 60 bodies.

### Original C2 test plan

Test the opening AI separately first. Compare the same native incidents at both distributions, retaining the ordinary control. Record headcount, class share, rank histogram, populated spell tiers, first 600 ticks, retreats, recoverable wealth and time per tick. Check 0% and 100% share, zero price, one defender, mixed levels and a full level-20 colony. Include constrained approaches as well as open firing lanes. Establish baseline performance and loot before considering any numerical group modifier. Reprice only if the delivered groups show a persistent advantage across roles and positions.

### Adjacent ceiling check at fixed shares

Using the same prices and probability propagation above, compare each ceiling from 2 through 20 with the preceding ceiling. The table gives the largest percentage decline in expected headcount relative to the preceding mean. Stop at the first purchase that would exceed budget, before any near-miss adjustment.

| Budget | 20% uniform | 20% pyramid | 100% uniform | 100% pyramid |
| --- | ---: | ---: | ---: | ---: |
| 1,500 | 16.67% | 2.02% | 50.00% | 9.38% |
| 3,000 | 14.29% | 2.16% | 28.57% | 7.05% |
| 6,000 | 14.39% | 3.14% | 23.81% | 8.13% |

At 6,000 points and 20% share the means for ceilings 16 through 20 are 45.24, 45.08, 44.91, 44.72 and 44.53. Uniform targets give 29, 26.4, 26.4, 22.6 and 22.6. The pyramid smooths large roster changes. Individual purchases remain discrete and these means cannot establish a monotonic increase in combat strength.

## Rising Pyramid verification before the scope option

The [incident log](RisingPyramidTrials.csv) has 270 live vanilla Pirate raids, immediate edge arrivals. The fixed-share control was recorded at 5bd6ab8. The current harness replaces that control with exempt vanilla raids (scoped). Use a fresh disposable Core and Harmony colony per combination of budget and seed. Run the smoke build with -rrfrontier -rrpyramid. Add -rrsmall for 1,500, no size flag for 3,000 or -rrlarge for 6,000. Seeds 79 (default), -rrseed82 and -rrseed93 vary both incident randomness and incident tick. At every level run four same-level defenders. At levels 1, 5, 10, 15 and 20 also run fixed 20% (mixed) and one defender (solo). All 45 solo pairs retained the standard headcount. The mean number trained is measured after eligibility and budget checks.

| Budget | Party levels | Mean bodies | Mean classed | Mean classed solo | Mean bodies fixed 20% |
| --- | --- | --- | --- | --- | --- |
| 1,500 | 1 / 5 / 10 / 15 / 20 | 13.7 / 12.3 / 8.7 / 6.3 / 5.0 | 1.3 / 3.3 / 4.7 / 4.0 / 4.3 | 1.0 / 2.0 / 2.0 / 2.0 / 2.0 | 13.0 / 12.7 / 11.3 / 10.0 / 9.7 |
| 3,000 | 1 / 5 / 10 / 15 / 20 | 27.7 / 25.7 / 20.3 / 14.7 / 12.0 | 3.0 / 7.3 / 9.3 / 10.3 / 9.3 | 1.3 / 3.3 / 5.0 / 4.3 / 4.7 | 27.0 / 26.7 / 24.7 / 22.7 / 22.0 |
| 6,000 | 1 / 5 / 10 / 15 / 20 | 57.0 / 53.3 / 41.0 / 31.0 / 25.0 | 6.0 / 13.3 / 15.3 / 15.3 / 16.7 | 3.0 / 7.0 / 8.7 / 7.0 / 8.0 | 55.3 / 55.0 / 50.7 / 48.0 / 46.3 |

At level 20 the nine standard raids delivered 126 bodies including 91 classed, split 45 / 37 / 8 / 1 across levels 1–4, 5–10, 11–16 and 17–20. Repeated incidents reuse world pawns. These late rows can understate the fresh class count and spend. Add -rrpeak to start at level 20. At 1,500 seed 93 the repeated raid had one returning character and one protected leader, leaving one level 10. The fresh encounter had the same three bodies with levels 10 and 15 plus the leader (1,351 points). At 6,000 seed 79, nine returning characters explained 14 trained instead of 23. Fresh standard and solo both fielded 24, with 23 and 11 trained respectively. Never overwrite returning pawns to fix a benchmark.

The [prefix sweep](RisingPyramidCurve.csv) uses -rrfrontier -rrpyramid -rrcurve, 4,096 paired seeds at each level and budget, equal 100-point bodies and uniformly sampled classes. It exercises the production reservation code before pawn matching. The worst adjacent mean drop was 8 to 9 in all three budgets (7.84%, 7.70%, 7.83%). Of 77,824 adjacent comparisons per budget, 1,208, 52 and 0 respectively lost at least a quarter of the group. Individual small raids can still swing. The older 20% fixed-share calculation above measures a different rule. The higher mean slope here includes growth of the classed share itself.

Two live incident series were repeated after extracting the forward budget scan. The 60 repeated live rows matched earlier headcounts. Do not assume identical returning pawns, equipment or class identities across restarts.

## Combat against the same defense

Use Tests/RaidTrials.ps1 with -Modes rising -Policy auto -Formation benchmark -Ticks 4800 -Seeds 79,82,93. Use levels 1,10,20 at 1,500 and 1,20 at 3,000. Each [battle](RisingPyramidCombat.csv) starts from a clean autostart. Four classed pawns set the raid profile and leave before combat. The same eight rifle defenders in flak vests behind sandbags face each generated team. In the fresh level-20 battles, 14 of 15 raiders at 1,500 and 35 of 36 at 3,000 received classes. Fresh runs better represent a first raid.

| Points | Party | Raider wins | Defense wins | Unfinished | Mean defenders standing |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1,500 | 1 | 1 | 2 | 0 | 4.0 |
| 1,500 | 10 | 0 | 1 | 2 | 4.0 |
| 1,500 | 20 | 0 | 3 | 0 | 3.3 |
| 3,000 | 1 | 0 | 1 | 2 | 2.0 |
| 3,000 | 20 | 3 | 0 | 0 | 0.0 |

At 1,500, seed 93 switched from a 15-body win to a three-body loss. Both other seeds left fewer defenders standing at 20 than at 1. At 3,000 the higher-level groups won in 541–1,238 ticks. Small teams can still lose to concentrated fire. These trials provide no evidence for a global training discount. They also cannot establish monotonic combat strength. Keep party width relief separate from pricing. Check more varied defenses before tuning small budgets. No 6,000-point firefights, CE or Medieval Overhaul runs in this round.
