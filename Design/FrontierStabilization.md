# Milestone 1.5 · Stabilization for 0.7.0

**Phase A proposal for review.** The milestone is on the [roadmap](Frontier.md). No gameplay, settings, saves or release numbers change with this document. Numerical limits below are initial tuning proposals unless marked as existing behavior.

## Why this belongs in 0.7

Core needs to own faction identity, lineage providers and creature encounters together for later diplomacy, recurring enemies and campaigns. Bringing Ancestries and Bestiary back includes their outstanding migration, compatibility and balancing work. The Frontier framework and maintenance prompted by 0.6.2 feedback share that release. Keep this scope. Separate the rules that need to agree before adding more consumers.

| Phase | Result required to move on |
| --- | --- |
| A · Rules | Review this proposal, including the examples and open choices. Record decisions before implementation. |
| B · Generation | Reproduce failures independently. Establish one source of truth for identity, eligibility, group composition and charges. Demonstrate safe fallback without replaying an incident. |
| C · Equipment and balance | Calibrate costs against delivered kits, casualties, resources and recoverable loot across factions and tech levels. |
| D · Combat decisions | Restore signature choices, rank tactics by context, vary within a priority and declare hostile and delegated permissions separately. |
| E · Release checks | Run the compatibility, migration and combat matrix below. Reconcile settings, both in-game guides and release inventories with the accepted rules. Hand publishing copy to its owner. |

## A1. Who owns a pawn?

Precedence, highest first: existing identity and explicit quest constraints, game and provider legality, colony switches, encounter requirements, faction preferences, individual preferences. A requirement that conflicts with a higher rule needs another legal option or a declined encounter. A preference can always be dropped.

Keep four facts separate. The actual faction owns diplomacy. The encounter defines objectives and mandatory roles. The equipment supplier defines the technology and item pool. The pawn owns its body, genes, learned class and existing property. A Guild contract alone grants no Guild technology or allegiance.

| Source | Identity and equipment | Numbers, class and cost |
| --- | --- | --- |
| Ordinary enemy raid | Actual faction, original strategy and pawn kinds. Protect mandatory breachers, leaders, loadouts and arrival constraints. | Use the ordinary raid rules below. No change to storyteller frequency. |
| Scripted raid, fixed quest pawn, children-only raid or explicit roster | Honor the author’s faction, body, role and equipment. | No general reshuffle, extra class roll or automatic equipment pass. Only explicitly authored features apply. |
| Visitor, caravan, ally, settlement defender | Respect host faction, trade stock and special jobs. Preserve returning world pawns. | No new class roll from the raid slider. Eligible newly generated pawns already given a class may receive a legal kit once within their source allowance. No allowance means keep existing gear. |
| Bestiary outlaw camp | Use the actual outlaws and site conditions. Keep creature encounters on their own species roster. | Price real classes, lineage and kit against the site budget before advertising opposition. Remove unlimited class planning. Turning off raider classes blocks new classed camps, preserving existing contracts. |
| Frontier site | A real hostile partner supplies its own troops. Otherwise use a local band with the site culture and tech, distinct from its technical hostility proxy. | Keep advertised level range, objective roles, reinforcement limit and deadlines. Freeze the plan on acceptance. No ordinary raid slider or second upgrade pass. |
| Guild aid or retaliation | Guild supplies its own members. Preserve signature relics and their ammo. | Keep the authored three roles. Use the same valuation to tune power within the mission. No extra raider seats. |
| Existing pawn, recruit, return visit, resurrection, level-up or reload | Keep faction changes made through gameplay, genes, injuries, issued gear, class, spell resources and inventory. | No new roll, charge or refill. Keep accepted sites and saved rosters. Migrate legacy pack flags once. |

Frontier pressure continues to use the home map at acceptance. Explain this on the board. Count living, standing, non-summoned adult free colonists present, their worn gear and primary weapons, and the strongest three active class levels. Show threat, objectives and maximum additional enemies. Snapshot the actual partner reference, local culture, provider, costs, roles, count and rewards. Re-entry must not reroll or rescale. If a provider disappears, preserve existing pawns and use a compatible local fallback only for ungenerated roles. No diplomatic reward without a real partner. Respect peaceful settings.

## A2. Factions choose preferences

Keep the four defaults and seven opt-ins in [world creation](Frontier.md#world-creation-and-saves). Use stable faction type IDs for preferences and saved instances for goodwill, names, treaties and rivals. Natural enemies can make peace. Do not silently add world factions to old saves. Omitted communities may have local bands without gaining settlements, trade or strategic raids.

| Community | Default | Initial stance | Tech | Preferred roles, subject to legal kinds |
| --- | --- | --- | --- | --- |
| Goblin | Yes | Hostile | Neolithic | Skirmishers, short bows, rogues |
| Orc | Yes | Hostile | Neolithic | Assault infantry, barbarians, fighters |
| Elf | Yes | Neutral | Medieval | Archers, rangers, druids |
| Dwarf | Yes | Neutral | Medieval | Armored infantry, crossbows, defensive support |
| Kobold | No | Neutral | Neolithic | Light ranged troops and ambushers |
| Halfling | No | Neutral | Neolithic | Mobile scouts and support |
| Gnome | No | Neutral | Medieval | Ranged specialists and control |
| Dragonborn | No | Hostile | Medieval | Heavy front line, paladins and sorcerers |
| Tiefling | No | Neutral | Medieval | Warlocks, disruption and flanking |
| Goliath | No | Hostile | Neolithic | Heavy melee and shock troops |
| Aasimar | No | Neutral | Medieval | Protective fighters and healers |

These are preferences within legal options. No free class levels, extra population multiplier or universal conversion of a faction's members. Prefer a suitable role twice as often as an equally suitable ordinary role as a first trial. Keep the current twelve ordinary raid classes. Artificer needs separate AI and equipment validation before admission. A faction without a profile keeps native composition and technology. Respect third-party ownership of race generation.

## A3. Resolve ancestry once

1. With Biotech absent, hide genetic options and fantasy world-faction choices. Keep legacy references loadable, HAR support independent and contracts playable with compatible creatures or human roles. With native lineages or faction generation disabled, skip the corresponding rolls. The class slider never forces genes.
2. Preserve HAR bodies, all existing non-baseliners, hybrids, custom or edited genomes, forced genes and xenotypes, reused world pawns and quest restrictions. Require positive evidence of a fresh eligible human baseliner. An unknown origin stays unchanged. Apply the game's adult growth stage for class access, including nonstandard races. Never use a universal age in years.
3. Dedicated communities prefer their own enabled provider for eligible residents. Respect explicit Off and external-only. If unavailable, leave the original legal body and report the fallback. Do not send that pawn through another family's lottery.
4. In supported ordinary factions, keep the 20% default among eligible baseliners. Draw family first, then a compatible provider. Do not duplicate odds already owned by an external provider, ideology or faction. Preserve other mods' restrictions. Combatants need combat-capable providers.
5. With the extra classed-NPC option enabled, draw once for each remaining eligible new baseliner considered for a class. Give human 5% weight. Keep the proposed result with that candidate through pricing and selection. Only apply it if the candidate actually receives a class. Do not reroll expensive results until a cheaper race appears. If a class package fails, retain the ordinary result. The percentage describes draws, not a quota on arrivals.
6. Record why a candidate was protected or skipped. Verify final body, skills, manipulation, speech or other actual casting requirements and weapons before committing a role. Do not assign based solely on a body about to be replaced. Normal class access never depends on having a fantasy lineage.

## A4. Buy a legal group, then upgrade it

**Ordinary hostile raids only.** Use the final combat group points after vanilla incident adjustments. Do not change the storyteller, repeat an incident, generate a second group of pawns or destroy surplus world pawns to balance a bill.

1. Preserve a legal full-budget native option list before discretionary upgrades. Keep the original random outcome available for fallback. Reprice ordinary lineage changes at the option level. Check remaining points, explicit or computed per-unit maximum, strategy, group limits and required roles again after substitution. Never force a single expensive species to fill an otherwise impossible group. An originally empty group follows native handling.
2. Use the full-budget legal group after ordinary ancestry as the headcount reference. Under 400 points or with class frequency off, stop here. Optional ordinary ancestry remains independent. Keep the existing exemptions for constrained raids.
3. Choose from complete legal alternatives before spawning. Start from the full group. Replace optional seats with paid improvements only when needed. Keep the strategy's minimums, mandatory roles and the proposed headcount floor below. Retain enough resources to deliver the minimum package for each promised class seat. Compute eligible count and class target on each **final** alternative, with one shared rounding draw. Never recalculate the target repeatedly against a shrinking live group.
4. Compare feasible alternatives in this order. Minimize the shortfall from the rounded class target without exceeding it. Prefer more filled class seats, then coverage of the faction's preferred roles. For equally complete teams, raise the weakest specialist toward the ordinary ceiling before buying a stronger leader. Once that floor is tied, retain more bodies, then prefer better role equipment and finally a stronger leader. Use a stable seeded draw only for remaining ties. Never remove a pawn for cosmetics or an upgrade that cannot be delivered. Return unused allowance to legal ordinary options where possible without invalidating the plan. Leave unspendable change unused.
5. Generate the chosen roster once. Validate actual bodies and equipment before applying changes. Reduce an invalid upgrade or keep the original pawn. Record the difference. Never add unpriced extras to compensate. If a strategy or generation mod cannot support safe planning, keep its full native group and use only proven spare points. Phase B must demonstrate the option-level interception is safe before enabling reductions. No early flat deduction as a fallback.

| Player setting | Saved value | Minimum retained headcount | Maximum share of group points for discretionary upgrades |
| --- | ---: | ---: | ---: |
| Off | 0 | 100% | 0% |
| 1 in 10 | 1 | 75% | 30% |
| 1 in 5 | 2 | 65% | 40% |
| 1 in 3 | 4 | 60% | 48% |
| Half | 3 | 55% | 48% |

Round minimum headcount up. Higher native minimums always win. Keep existing saved values and use the same displayed order in both settings screens. The upgrade ceiling is a limit, never a reservation. It covers incremental class, specialist ancestry, equipment and supplies. Voluntary upgrades must also respect the strategy's individual threat ceiling. A hard cap can lower the achieved share. A uniform random rounding draw gives a fractional target its proportional chance of one extra seat. Do not guarantee an elite in a small group.

## A5. Levels and spell access

- Use the same eligible home defenders as A1 on the target map at incident time. Take the highest three positive total class levels. Use their actual mean if fewer than three qualify. With none, both level ceilings are one before scaling. Keep 75%, 100%, 125% and 150% and round halves upward, clamped to 1–20.
- Ordinary ceiling is the scaled mean. At most one leader may reach the lower of the scaled highest and ordinary ceiling plus two. A leader is optional. A lone specialist uses the ordinary ceiling. Whether a level is affordable is a separate question.
- Buy level one for the promised seats first. Raise the lowest viable level first, allowing a leader or role priority to break ties. Keep the strongest within two levels of the weakest classed member, even if a cheaper role could advance further. No level-nine exception. If even level one is impossible, reconsider the seat count before generating pawns. Never raise a character by ignoring cost.
- Limit full casters to one per three specialists, rounded up, including healers. Prefer support before a second offensive caster. For initial trials allow at most one caster with access to ranks 7–9 per ordinary raid. Apply the player's lower spell limit first. Count actual available offensive, recovery and control spells, including subclass access. Respect concentration, reagents, slots and shared reactions. An authored veteran council may exceed this composition only with a visible warning and its own budget.
- Do not use a class's name alone to judge its role. Validate melee reach, ranged equipment and the ability to use the selected powers. A nonviolent or otherwise ineligible pawn cannot fill an assault seat. Keep required siege and breaching jobs intact. Existing player levels, XP and multiclass progression are unaffected.

## A6. One threat estimate per member

| Component | Rule |
| --- | --- |
| Base | Use the native option cost including the ordinary xenotype exactly once. Native weapons, apparel, genes and required supplies are already part of the original kind. |
| Specialist lineage | Charge only a positive difference between the final and ordinary option costs. Use the same valuation for official, Core and external providers. Keep incompatible or unpriced external changes out of automatic substitution. Never claim a discount by stripping an identity. |
| Training | Initially retain the existing combat-power bands in Experience.RaidCost. Use the greater of ten points per level and the band price minus final base cost. Apply the existing class factors to training only. Wizard, Sorcerer and Warlock ×1.60. Cleric, Druid and Bard ×1.40. Ranger and Paladin ×1.15. Others ×1.00. |
| Kit | Charge a positive improvement over the starting kit only. Initial comparison buckets for minor, moderate, major, exceptional and extreme delivered gains are 4, 12, 28, 55 and 90 points. A retained or equivalent kit costs zero. Phase C must calibrate thresholds against actual combat. Reject upgrades outside calibrated coverage instead of treating 90 as unlimited buying power. |
| Extras | Include additional potions, resurrection supplies and encounter-specific powers that the baseline does not provide. Reserve them within the upgrade limit before issue. Price once. If an extra lacks a validated price, omit it from discretionary upgrades during trials and report the missing price. |

Sum member costs and any committed group extras. Total must fit the group points and discretionary spend must fit the setting. Keep fractional costs until comparison. Store the planned and delivered values separately for diagnostics. Validate the native individual cap on the actual option and, for the initial conservative trial, the complete upgraded member. If this prevents high-level units in otherwise suitable raids, review the calibrated ceiling using the strategy data before changing it. Never give additional spending power for lower AI activity, unavailable spells or equipment the pawn already owns.

### Worked checks

- **1,250 points, standard, twelve ordinary units costing 100 each.** Assume each is eligible, the effective individual ceiling is at least 270, defender levels cap both fighters at eight, role coverage is equal and the shared rounding draw is 0.5. Keep at least eight. Upgrades may use at most 500 points, but keeping all twelve leaves only 50. Retaining ten allows two level-six fighters. Each costs 120 extra using the 220 band. The total is 1,240. Retaining nine rounds 1.8 seats up to two. Level eight costs 170 extra per fighter using the 270 band. The total is also 1,240. With no other upgrades, prefer nine with two eights because the weakest specialist reaches the target. Eight bodies would buy no further levels, so keep the ninth. Never force a 750-point native search.
- **A 100-point baseliner becomes an Orc at ×1.65.** The body costs 165. If it was already an Orc in the ordinary roster, the specialist conversion charge is zero. If changed only for a class, charge 65. If the native per-unit cap is 150, reject that substitution even with 1,000 points left. Never change an existing Orc back to human.
- **Home levels 20, 10 and 6 at 100%.** Ordinary ceiling 12, leader ceiling 14. A funded team of 14, 12 and 12 is possible. A team of 14, 12 and 4 is invalid. With a sole level-20 defender the ceilings are both 20, but 20 and 2 remains invalid. If that defender is down and no other classed adults qualify, the unscaled reference falls to one.
- **No eligible seats or no lawful kit.** Keep a viable original group when all improvements fail. A valid class can keep the original weapon and armor for zero kit surcharge. Neither case warrants a second incident.

## A7. Equipment rules

1. Establish supplier and tech first. Enforce the colony's tech limit, official-only option, explicit exclusions, provider rules, pawn kind and material restrictions. An opted-out upgrade system preserves ordinary equipment across all sources, including local bands. Authored required items survive that switch. Disabling the faction tech limit does not waive body, ammo or quest constraints.
2. Check anatomy, life stage, usable hands, layers, shields, temperature, movement and capacity. Preserve required and locked gear, quest items, relics, biocoding, unique effects and superior originals. Recognize explicit integrations before inferring behavior from verbs. When a custom weapon cannot be valued safely, keep it. CE retains the existing weapon, magazine and reserves as a unit until a complete replacement can be validated.
3. Compare whole outfits against the original in the role's intended conditions. For weapons compare expected damage over aim, burst and cooldown, hit probability at relevant ranges, armor penetration, ammo and mobility. For armor compare covered body parts, damage mitigation, movement and insulation. Compare fallback weapons for unarmed combatants only where the kind permits one and the budget pays for it. Keep a legal baseline on ties. Roll back a failed change as a complete kit.
4. Keep the current aspirational quality bands for trials: ordinary 1–4, good 5–8, excellent 9–14, masterwork 15–20. They are targets for new items, independent of price. No ordinary legendary roll. A level-20 advanced wizard prefers hyperweave on compatible slots. A leather-only tailcap remains leather. Medieval suppliers never gain high-tech materials when the tech limit is on.
5. Track potential recoverable equipment and supply wealth separately from combat effectiveness. Report both the original value and the change. Never destroy loot after a fair fight to cover an overpriced spawn. Adjust future issuance instead.

## Acceptance and open decisions

Keep [the existing checks](FrontierChecks.md) and add independent generation, kit and spell probes in later phases. Preserve the original failure assertions where they reflect design.

- Compare identical initial saves, random seeds, faction, strategy and arrival mode. Retain the full native result as control. For immediate edge-walking pirate raids at 1,250 points, inspect seeds 75 and 82 and the 750-point control. A legal control must never become an empty raid because of upgrades. A naturally empty control is recorded separately.
- Exercise 175, 350, 399, 400, 750, 1,250, 3,000 and 6,000 points. Include all frequency settings, no or mixed defenders, a downed leader, specialists with restricted bodies, expensive single units, sieges, drop pods and fixed quest rosters. Check selected and delivered numbers, individual bounds, group totals, resource use and fallback reasons independently of the production cost calculation.
- Check 0%, 20% and 100% ordinary ancestry with and without the extra class draw. Separate new, reused, restricted, unknown, drawn, selected and actually changed pawns. Audit both dedicated and ordinary factions. No duplicate provider odds or conversion on reload.
- Compare base game, Biotech, all DLC, CE, Medieval Overhaul, both together, HAR and overlapping providers. Include the legal leather hat, tech-limited local Orc guards, no gear upgrades, old 0.6.2 saves and development saves with active missions. Check the English and Simplified Chinese settings, board, stat reports and guides.
- Run the Eldritch Knight signature opener independently of raid generation. Keep the expected Magic Missile in its original fixture. Test higher-priority threats separately. Verify displayed Hussar aiming bonuses with automatic and semi-automatic weapon scaling. Repeat the war council with player direction and retreat options. Compare casualties, duration, resource use, loot and performance across seeds. Generation tests alone cannot establish parity.

**Review before Phase B.** Decide whether to keep the proposed headcount floors, the two-level spread and the high-rank caster limit. Confirm home-map snapshots for contracts and supplier-based tech for local forces. Phase C owns the numerical calibration of equipment and consumables. Keep settings internal to tuning unless the player needs a meaningful new choice.
