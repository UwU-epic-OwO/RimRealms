# Raid level distribution · C2

Implemented for ordinary [Milestone 1.5](FrontierStabilization.md) raids. The arithmetic below models draws before actual body matching. See [live trials](RaidTrials.md) for observed ranks and limits.

## Rules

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

## Budget sensitivity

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

## Follow-up before changing prices

Test the opening AI separately first. Compare the same native incidents at both distributions, retaining the ordinary control. Record headcount, class share, rank histogram, populated spell tiers, first 600 ticks, retreats, recoverable wealth and time per tick. Check 0% and 100% share, zero price, one defender, mixed levels and a full level-20 colony. Include constrained approaches as well as open firing lanes. Establish baseline performance and loot before considering any numerical group modifier. Reprice only if the delivered groups show a persistent advantage across roles and positions.

## Adjacent ceiling check

Using the same prices and probability propagation above, compare each ceiling from 2 through 20 with the preceding ceiling. The table gives the largest percentage decline in expected headcount relative to the preceding mean. Stop at the first purchase that would exceed budget, before any near-miss adjustment.

| Budget | 20% uniform | 20% pyramid | 100% uniform | 100% pyramid |
| --- | ---: | ---: | ---: | ---: |
| 1,500 | 16.67% | 2.02% | 50.00% | 9.38% |
| 3,000 | 14.29% | 2.16% | 28.57% | 7.05% |
| 6,000 | 14.39% | 3.14% | 23.81% | 8.13% |

At 6,000 points and 20% share the means for ceilings 16 through 20 are 45.24, 45.08, 44.91, 44.72 and 44.53. Uniform targets give 29, 26.4, 26.4, 22.6 and 22.6. The pyramid smooths large roster changes. Individual purchases remain discrete and these means cannot establish a monotonic increase in combat strength.
