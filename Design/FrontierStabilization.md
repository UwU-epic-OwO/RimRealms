# Milestone 1.5 · Stabilization for 0.7.0

**Phase A approved. Generation and settings implementation in progress.** See the [roadmap](Frontier.md) and [checks](FrontierChecks.md). Balance targets below are subject to playtesting.

**Save boundary.** Keep 0.6.2 saves usable, including the released expansion flags, vitality and hazard rules. No compatibility work for intermediate development builds. Delete obsolete definitions and temporary formats. Do not populate existing saves with new political groups.

**First launch.** Open Quick Start with the storyteller. Lead with vitality, base rolls, pre-landing editing, global attribute effects and class entry. Vitality and base roll rules lock at landing. Starting badges are issued once. Difficulty, future raid composition and bans remain adjustable per colony. Presets preserve the selected vitality model, ability rolls, world mode, content switches and individual bans.

**Current boundary.** The ordinary direct-assault planner keeps protected entries and chooses an affordable prefix of optional native seats before spawning. Other strategies retain native numbers and may spend spare points. The planner reserves gear bands and charges for delivered combat improvements using [C3-A/B](RaidC3.md#follow-up). Dropped wealth does not count as a benefit. Alternative native rosters, performance and further combat calibration remain Phase C work. The controls and organization changes are development work, not a release.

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
| Bestiary outlaw camp | Use the actual outlaws and site conditions. Keep creature encounters on their own species roster. | Price real classes, lineage and kit against the site budget before advertising opposition. Remove unlimited class planning. Keep new classed camps under an independent encounter setting. Preserve old preferences on migration and retain existing contracts. |
| Frontier site | A real hostile partner supplies its own troops. Otherwise use a local band with the site culture and tech, distinct from its technical hostility proxy. | Keep advertised level range, objective roles, reinforcement limit and deadlines. Freeze the plan on acceptance. No ordinary composition slider or second upgrade pass. Global hostile spell restrictions still apply. |
| Guild aid or retaliation | Guild supplies its own members. Preserve signature relics and their ammo. | Keep the authored three roles. Use the same valuation to tune power within the mission. No extra raider seats. |
| Existing pawn, recruit, return visit, resurrection, level-up or reload | Keep faction changes made through gameplay, genes, injuries, issued gear, class, spell resources and inventory. | No new roll, charge or refill. Keep accepted sites and saved rosters. Migrate legacy pack flags once. |

Frontier pressure continues to use the home map at acceptance. Explain this on the board. Count living, standing, non-summoned adult free colonists present, their worn gear and primary weapons, and the strongest three active class levels. Show threat, objectives and maximum additional enemies. Snapshot the actual partner reference, local culture, provider, costs, roles, count and rewards. Re-entry must not reroll or rescale. If a provider disappears, preserve existing pawns and use a compatible local fallback only for ungenerated roles. No diplomatic reward without a real partner. Respect peaceful settings.

## A2. Organizations and population

Start from what players want to meet in the world. A political organization explains who trades, who wages war and whose interests a contract serves. Its members can be of any ancestry. A Goblin in a trading house and a Goblin in a warband can both favor scouting while using different equipment.

**New-world roster.** Generate individual names and leaders. Keep instance references for diplomacy and contracts. Try one of each where enabled, with the existing Guild as independent broker. Each organization has a distinct purpose even before its longer campaign is built.

| Organization | Purpose and initial relations | Supplier tech | Initial weights per 100 eligible members |
| --- | --- | --- | --- |
| The Silver Chorus | Informants, travelling musicians, investigations and rescues. Approachable, initially neutral. | Industrial | Human 35, Elf 20, Halfling 15, Gnome 10, Tiefling 10, Goblin 5, Orc 5 |
| The Verdant Compact | Wilderness wardens, monster disputes and ecological threats. Neutral. | Medieval | Elf 30, Human 20, Halfling 15, Goliath 10, Orc 10, Goblin 5, Kobold 5, Aasimar 5 |
| The Iron Tusk Warband | A warlord coalition of Orc clans, Goblin bands and recruits. Initially hostile, open to truce. | Industrial, with scavenged equipment and mixed pawn kinds | Orc 45, Goblin 35, Kobold 10, Human 5, Goliath 5 |
| The Black Ledger | Traders, mercenaries and protection contracts. Neutral and willing to change sides. | Industrial | Human 25, Dwarf 20, Tiefling 15, Gnome 10, Dragonborn 10, Orc 10, Goblin 5, Aasimar 5 |

Use the intelligence network and mercenary house as the starting point for Milestone II. Reserve the Radiant Concord and the Hollow Crown for the undead storyline. The Ivory Collegium can remain a contact until it has distinct play. The Silent Communion belongs to III. Avoid adding a world slot just to represent another species.

- Give each organization its own traders, legal combat kinds, source of goods and reasons to negotiate. Its technology determines available tools. No faction-specific class multiplier. Industrial permits guns and modern clothing without guaranteeing them. Higher technology remains available to appropriate future suppliers.
- Replace the eleven single-ancestry entries in new-world defaults and the normal picker. Remove the unpublished definitions. Keep released faction references and goodwill intact.
- Goblin Warrens, Kobold Mine and Orc Stronghold describe places. A warband can own several sites. Other sites can belong to local bands. Bind the real partner, owner and equipment supplier once. Only an already hostile partner may supply enemies. Otherwise use local defenders. Never infer diplomacy from a guard's species.
- Keep these political groups usable with human members without Biotech, hide genetic switches and population editing, and preserve non-genetic missions. Hide genetics controls without Biotech.

## A3. Ancestry and individual preferences

**One decision per eligible identity.** Protect existing people, unique or returning world pawns, non-human bodies including HAR, non-baseliners, hybrids, edited genomes, provider-managed identities, forced genes, locked roles and explicit quest constraints. Every class requires the actual adult growth stage. A newborn, child or unknown existing character cannot become a new raid adventurer. No fresh generation evidence means no rewrite.

| Population source | Decision |
| --- | --- |
| New RimRealms organization | Draw directly from its weight table, including humans. Apply only legal providers for the requested kind. Renormalize available positive weights once. If none remain, preserve the legal native result. Skip both external-faction sliders and the extra classed roll. A 45% Orc weight stays 45% among unrestricted draws. |
| Vanilla or third-party group | Check each candidate independently. Allow ordinary fresh human baseliners even in unfamiliar factions. Respect explicit faction, kind, ideology and provider restrictions. A non-human faction name or a human faction name alone decides nothing. Default ordinary chance 20%, adjustable 0–100%. Draw the family before the provider. |
| Remaining eligible human baseliner in the second row selected for a class | If the existing extra draw is enabled, give humans 5% and compatible D&D families a combined 95%. Apply once, only if assigned. No duplicate weighting of a provider's own rolls. Preserve the distinction between a human explicitly required by the author and a random human option supplied by the group worker. |

Do not use a whitelist of vanilla faction IDs. For a mixed Ratkin warband, preserve every Ratkin, including its leader. Allow an unrestricted, newly generated human mercenary in the same group to participate. A mod adding thousands of ordinary humans needs no manual integration. Provide an advanced per-faction exclusion for ambiguous identity mods. A provider restriction always wins. The external conversion toggle has no effect on authored RimRealms weights. A disabled genetic system or explicit species exclusion still applies everywhere.

Roll once and retain the result, eligibility reason and cost through planning. Check the final body before assigning a role. Never repeatedly draw until an inexpensive species appears. Separate weights at draw time from the realized population after affordability, existing identities and explicit roles. Report both in tests.

**Individual class tendencies, shared across factions.** Start with twice the weight for preferred classes when equally suitable. Apply once, never multiply again by faction. Consider relevant skills, equipment, capabilities and squad needs. All other legal classes keep positive weight. Use a neutral profile for humans and unknown providers unless a compatible profile is supplied. No automatic replacement of HAR bodies to obtain these preferences.

| Ancestry | Preferred classes | Ancestry | Preferred classes |
| --- | --- | --- | --- |
| Goblin | Rogue, Ranger | Orc | Barbarian, Fighter |
| Elf | Ranger, Druid | Dwarf | Fighter, Cleric |
| Kobold | Rogue, Sorcerer | Halfling | Rogue, Bard |
| Gnome | Wizard, Ranger | Dragonborn | Paladin, Sorcerer |
| Tiefling | Warlock, Rogue | Goliath | Barbarian, Fighter |
| Aasimar | Paladin, Cleric | Human | All legal classes equally weighted before individual fit |

Retain the twelve validated ordinary raid classes for the first trial. Artificer still needs its own combat and equipment checks. A role may use melee weapons, bows or firearms as appropriate to supplier and training. Keep the same ancestry preference when a character moves between organizations. Do not reroll an existing class.

## A4. Two independent raid controls

Ask which experience the player wants. A few strong specialists, an entire trained army and an overwhelming magical assault should all be possible without editing definitions. Put Rising Pyramid and the two sliders together in Quick Start and world rules, with a short estimate based on a representative group. Keep the storyteller in charge of incident frequency and the original point budget.

| Slider | Range and trial default | Meaning |
| --- | --- | --- |
| Classed raiders | 0–100%, default 100% | Rising Pyramid uses this limit in all participating raids. Zero adds none. At full growth and width, 100% targets every eligible member. The separate scope checkbox exempts vanilla and third-party raids from composition and ancestry changes. |
| Raid size | Smaller to larger, centered by default | Left charges twice the class premium, center charges it once, and right removes it. Bodies and ancestry still cost points. The slider expresses a tendency, not a guaranteed number of attackers. |

Retain the separate level target and AI activity controls. They affect actual power. Raid size only changes what the director pays. All three presets center this slider at 100% cost. The following pricing examples use internal costs. Story uses a 50% limit. Standard and hard use 100%. Show a custom preset when settings diverge. New settings apply to future groups only.

### Ordinary raids

1. Establish the actual faction, legal native options, final combat points and mandatory strategy roles. Preserve a full native fallback without generating the pawns twice. Apply ordinary population choices with their real base cost. Recheck remaining points and the original explicit or computed individual maximum after every change of body.
2. Determine each alternative's eligible members after protected roles and species resolution. For N eligible seats allocate the requested share of N, rounding once using a shared seeded fractional draw across alternatives. Zero and full are exact. No silent reduction of the requested ratio to spend leftover points. Existing protected characters, animals and scripted roles are outside the denominator. At 100% with full growth and width every eligible ordinary fighter must be classed, including small raids. Remove the universal 400-point exemption. Fixed quest and restricted groups retain A1 protections.
3. Plan legal kinds, roles, individual ancestry, target levels and kits together. Roll one class and rank per seat before comparing roster sizes. Retain the same prefix when shrinking. In automatic mode a roster that exceeds the available points by at most 10% can keep its seats if lowering each draw by up to two levels pays the bill. Restore individual ranks within the actual budget, including steps with no price increase. The 10% window is only a test for trying a cheaper roster. Actual spending never receives that allowance. For positive class cost, otherwise reduce optional headcount to pay for the desired team, recomputing the same share for each candidate count. Preserve strategy minimums. If rounding would eliminate the last requested specialist, reject that smaller roster and try lower levels with more seats. Once a group fits, prefer the largest feasible team at that target. Spend spare points only on legal additions that preserve the target share. No universal headcount floor, flat reservation, percentage ceiling on upgrade spend or guaranteed ordinary troops.
4. In automatic mode, if even the smallest legal team cannot fit, remove optional extras and reduce target levels together, then try again. Fixed levels skip both rank reductions and can leave an unaffordable raid unclassed. Keep paid class slots ahead of luxuries. No free levels at positive cost. When even minimum-level roles cannot fit, preserve the native incident as an explicit last resort and record why the request was infeasible. Distinguish this from ordinary fractional rounding. Never fail a viable native incident or bypass a mandatory role to hit a slider. Show these limits in help and test them.
5. Generate once. Retain chosen identities, validate actual bodies and kits, and use an equivalent legal role before giving up a promised class. Record requested and delivered shares, levels, budget, protections and failure reasons. Never replay a letter, spawn duplicates, destroy surplus world pawns or retry until a cheap lineage appears. For unsupported generation hooks retain native numbers and spend only demonstrably available points. Zero cost needs no reduction.

## A5. Actual level and spell access

Use standing, living, non-summoned adult free colonists on the target map. Scale the highest eligible class level (fallback 1) by the configured percentage, round halves upward and clamp to 1–20. This sets the ceiling. Draw each rank independently using [C2 weights](RaidLevelProposal.md) up through that ceiling. Do not promote a leader or spend spare points above a draw. An advanced fixed target of 1–20 can override colony scaling for deliberate challenges. For Rising Pyramid, scale the rounded mean of up to three strongest eligible classed defenders to set the standard share. Reserve the ordinary roster first, then reduce the share for fewer than four classed defenders. Keep the body count. See [Rising Pyramid](RaidLevelProposal.md).

Prefer balanced roles in standard play. A third of classed members as full casters is a soft guide only. No absolute high-rank caster count limit. For deliberate extremes offer an advanced class pool with relative weights, including a casters-only preset. Disable illegal combinations in the preview. A zero weight excludes the class. An empty pool needs correction before saving. Keep required noncaster workers independent of this preference.

**Enemy spell controls**

- Highest usable rank is an integer slider from 0 to 9 inclusive. Zero allows cantrips only. Keep existing saved ranks exactly. Remove the old 0/3/6/9 normalization at load, copy, Quick Start and advanced settings. Use the actual cast rank, including upcasts.
- Advanced settings list hostile spells with localized search, school and rank filters, explicit bans, a count of exclusions and a clear-bans action. Preserve stable spell IDs across languages and temporarily missing providers. A ban applies to every rank of that spell and overrides level, class, preset, reaction and encounter preference. Lowering the rank ceiling never erases the list.
- Apply to hostile RimRealms casters including hostile expeditions, reactions, pre-buffs, resurrection, item casts of the same spell and special openers. Check preparation, target selection, cost reservation and release. On policy or allegiance changes invalidate stale plans and cancel newly forbidden warmups with normal refunds. Leave resolved effects, player casting, Delegate, friendly Guild aid, unrelated mod powers and nonspell racial actions alone. No required objective may rely on an enemy casting a banned spell.
- Do not key prepared kits solely by highest rank. A ban edit at the same rank must take effect. Avoid handing out reagents exclusively for a banned spell. Give enemies a legal fallback such as normal attacks. A ban removes the matching combination premium at generation. It does not increase the level ceiling or reprice an existing group.

## A6. One price per member

First establish the cost of an ordinary unclassed counterpart with the same body, supplier, required gear and pawn kind. Include its final legal xenotype exactly once. A baseliner priced at 100 becoming an Orc at ×1.65 costs 165 in either class state. A 150-point native individual limit excludes that body. Preserve native constraints even at zero class cost.

**Charged points = ordinary body and loadout + class cost percentage × (training + class equipment improvement + class supplies).**

- Keep the existing training curve for initial comparison. Take the greater of ten points per level and the Experience.RaidCost band price minus final base cost. Apply ×1.60 to Wizard, Sorcerer and Warlock, ×1.40 to Cleric, Druid and Bard, ×1.15 to Ranger and Paladin and ×1.00 to others. No multiplier on equipment or the original body.
- Phase C adds 15% of training after the class multiplier for additional Fireball users. Count a legal raid kit with access to rank three, excluding capped or banned Fireball. Exempt the most expensive qualifying member so that order does not change the bill. Recompute after rank changes. Scale the entire package once. See [matched battles](RaidTrials.md) for the difference between this estimate and actual spell releases.
- Charge only a delivered positive improvement over the original kit. Retained or equivalent gear adds zero. Reserve the 4/12/28/55/90 bands and charge zero, half or full on delivery. Separately value extra class supplies. Restrict unvalidated optional upgrades rather than issue arbitrary equipment. Encounter-specific objectives, beasts and independent reinforcements stay on their own budgets.
- Apply the slider once to the entire class-derived difference. At zero even a fully equipped level-20 specialist has the price of the same unclassed body. Native race, strategy, legal equipment and ammo constraints still apply. Track undiscounted threat and recoverable wealth separately. Warn about dangerous raids, performance and abundant loot at extreme settings. Do not impose a hidden balancing cap.
- Only the native body is subject to the game's option cap. The entire charged group must fit its actual points. No separate cap on how much of the group one elite can consume. Keep fractional costs through the final comparison.

### Worked checks

Assume 6,000 points, all eligible bodies cost 100, level 20 is allowed, no gear or supply change and no strategy minimum. A level-20 wizard has a training increment of (760 − 100) × 1.60 = 1,056.

| Classed share | Class cost | Advanced pool | Example outcome |
| --- | --- | --- | --- |
| 0% | Any | Any | 60 ordinary bodies |
| 20% | 0% | Mixed | 48 ordinary bodies and 12 specialists |
| 100% | 100% | Wizards | 5 wizards at 1,156 each |
| 100% | 50% | Wizards | 9 wizards at 628 each |
| 100% | 0% | Wizards | 60 wizards at 100 each |

These are arithmetic illustrations, not observed battles. In a shared roster a shift to costlier bodies can still reduce numbers. At full growth and width, 100% limit, 0% cost, fixed level 20 and wizards only, preserve all eligible bodies when their identities and required roles are unchanged. With rank 9 allowed and Meteor Swarm banned, no wizard may use it. A rank 5 ceiling permits ranks 0 through 5, subject to individual bans.

## A7. Equipment rules

1. Establish supplier and tech first. Enforce the colony's tech limit, official-only option, explicit exclusions, provider rules, pawn kind and material restrictions. An opted-out upgrade system preserves ordinary equipment across all sources, including local bands. Authored required items survive that switch. Disabling the faction tech limit does not waive body, ammo or quest constraints.
2. Check anatomy, life stage, usable hands, layers, shields, temperature, movement and capacity. Preserve required and locked gear, quest items, relics, biocoding, unique effects and superior originals. Recognize explicit integrations before inferring behavior from verbs. When a custom weapon cannot be valued safely, keep it. CE retains the existing weapon, magazine and reserves as a unit until a complete replacement can be validated.
3. Compare whole outfits against the original in the role's intended conditions. For weapons compare expected damage over aim, burst and cooldown, hit probability at relevant ranges, armor penetration, ammo and mobility. For armor compare covered body parts, damage mitigation, movement and insulation. Compare fallback weapons for unarmed combatants only where the kind permits one and the budget pays for it. Keep a legal baseline on ties. Roll back a failed change as a complete kit.
4. Keep the current aspirational quality bands for trials: ordinary 1–4, good 5–8, excellent 9–14, masterwork 15–20. They are targets for new items, independent of price. No ordinary legendary roll. A level-20 advanced wizard prefers hyperweave on compatible slots. A leather-only tailcap remains leather. Medieval suppliers never gain high-tech materials when the tech limit is on.
5. Track potential recoverable equipment and supply wealth separately from combat effectiveness. Report both the original value and the change. Never destroy loot after a fair fight to cover an overpriced spawn. Adjust future issuance instead.

## Acceptance and open decisions

Keep [the existing checks](FrontierChecks.md) and add independent generation, kit and spell probes in later phases. Preserve the original failure assertions where they reflect design.

- Compare identical initial saves, random seeds, faction, strategy and arrival mode. Retain the full native result as control. For immediate edge-walking pirate raids at 1,250 points, inspect seeds 75 and 82 and the 750-point control. A legal control must never become an empty raid because of upgrades. A naturally empty control is recorded separately.
- Exercise 175, 350, 399, 400, 750, 1,250, 3,000 and 6,000 points. Include class shares 0/1/20/33/50/99/100% crossed with cost 0/50/100/200%, no or mixed defenders, a downed leader, specialists with restricted bodies, expensive single units, sieges, drop pods and fixed quest rosters. Check selected and delivered numbers, individual bounds, group totals, resource use and fallback reasons independently of the production cost calculation.
- Check 0%, 20% and 100% ordinary ancestry with and without the extra class draw. Separate new, reused, restricted, unknown, drawn, selected and actually changed pawns. Audit both authored organizations and mixed mod factions. No duplicate provider odds or conversion on reload.
- Compare base game, Biotech, all DLC, CE, Medieval Overhaul, both together, HAR and overlapping providers. Include the legal leather hat, local guards with and without industrial suppliers, no gear upgrades, old 0.6.2 saves and round trips of current saves with active missions. Check the English and Simplified Chinese settings, board, stat reports and guides.
- Run the Eldritch Knight signature opener independently of raid generation. Keep the expected Magic Missile in its original fixture. Test higher-priority threats separately. Verify displayed Hussar aiming bonuses with automatic and semi-automatic weapon scaling. Repeat the war council with player direction and retreat options. Compare casualties, duration, resource use, loot and performance across seeds. Generation tests alone cannot establish parity.

- Verify that every population table sums to 100. Compare its draws at both extremes of the external-faction slider. Test a Ratkin leader with human mercenaries, mixed world pawns and a locked human quest target. Check that a truce changes only the actual Iron Tusk partner.
- Test all ten rank limits, per-spell bans without changing rank, a reaction, a pre-buff, resurrection, an upcast, an interrupted warmup, allegiance changes and save reload. Compare a paid elite team with the zero-cost all-wizard scenario. Check both real-time performance and loot inflation before tuning presets.

**Phase C** calibrates intermediate prices against delivered equipment, loot and actual fights.

## Phase F — Combat and adventures

**F1.** Show the current wielder's expected sustained physical damage on the character sheet and item card. Use vanilla swing probabilities and actual recovery ticks, separate weapon-only stats from the pawn estimate, and disclose assumptions about range, armor, criticals and triggered effects.

**F2.** Compare ×2, ×3 and ×4 on identical builds and weapons. Award the full modifier on each qualifying primary hit, including Extra Attack. Keep class, spell and enhancement additions in damage units. Distinguish body or equipment multipliers, conditional attacks and post-armor riders. Check both languages, Combat Extended, saves and damage reports.

**F1–F2 decision and evidence (1.7).** Use ×4 per positive modifier gained over baseline for melee, thrown weapons and bows. Finesse and monk fists use the better increase. Crossbows get ×2, guns zero, negative modifiers stay at one per point. Resolve material and quality in weapon base, then add persistent per-hit damage, then apply native damage factors and equipment multipliers. Preserve native attack eligibility. Each extra attack gets its own full addition. One-use damage, criticals, target defenses and secondary effects stay outside sustained DPS. Ranged assumes all projectiles hit and excludes reload. Guide owners should mention the sheet summary and the separate wielder and weapon rows.

The smoke probe uses one age-25 pawn with melee 12 per environment. Only the attribute setting changes (50%, 75%, 100%). Fighter uses Dueling. All other damage sources stay at F2 values, so ×2 does not reproduce the old release. Paired seed 1267, 1,200 primary damage rolls per cell, weighted by native attack selection, with actual recovery and the same hit probability. Chinese Biotech run, expected DPS followed by sample-based DPS in parentheses:

| Build | ×2 | ×3 | ×4 |
| --- | ---: | ---: | ---: |
| Fighter 1, STR 16 longsword | 11.86 (11.72) | 12.97 (12.82) | 14.08 (13.93) |
| Fighter 5, STR 18 longsword | 25.44 (25.15) | 28.43 (28.12) | 31.42 (31.10) |
| Rogue 5, DEX 18 knife | 10.15 (9.96) | 12.08 (11.84) | 14.01 (13.72) |
| Barbarian 9, STR 20 longsword, Rage and Reckless | 48.91 (48.53) | 54.82 (54.41) | 60.73 (60.30) |
| Fighter 14, STR 19 spear | 38.07 (37.67) | 42.43 (42.02) | 46.80 (46.37) |
| Same, +3 spear | 49.52 (48.88) | 53.89 (53.23) | 58.25 (57.59) |

All 54 cells across English Core, Chinese Biotech and CE matched pawn DPS within 0.02. Maximum sample deviation was 2.1% without CE and 4.6% with CE (rounded up). Compare within each environment. These measurements cover pre-armor damage only. Recheck fast weapons against armored targets in F6, especially the knife which gained about 16% over ×3.

**F3.** Return to single-objective contracts. Reuse the cave, mine and fort maps. Defer mandatory rescue and infiltration until stealth can support them. Preserve released 0.6.2 contracts and let parties retreat.

**F3-A through C implemented.** Goblin nest, kobold vault, warlord’s fort and council mark leaders. Dragon cult marks one elemental skywyrm. Greenskin muster marks the whole force. Peaceful play keeps rescue and survey. The six slots share the same announcement, retreat, return and payment flow. See [Guild contracts](GuildQuests.md) for the nine revised legacy themes and the 0.6.2 checks. Guide owners should replace the former bell, flag, race, collapse and wagon walkthroughs. Roster samples are provisional until F4. No new monster or ancestry definition is needed.

**F4.** Share encounter composition across sites. Combine terrain, objective, faction themes, equipment, classes and monster budgets. Give independent hostile bands explicit diplomatic status. Avoid surprise goodwill losses.

**F4-A through C.** [Force planning and trials](FrontierForces.md) replace the adult-count, party-level and market-value pressure formula on the six frontier offers. Keep home raids independent. Legacy Guild contracts keep their encounter logic. The board and the in-game guide now show the tier and group and explain roster locking. F4-D now deploys the eight groups in the six existing sites. F4-E shows opening headcounts, specialist levels by class, ancestry and creature counts where available, tactics and affiliation. The planner and damage rules are unchanged.

**F5.** Review the [24 candidate contracts](FrontierContracts.md) before implementation. Fill the pools with existing ancestries and monsters before adding species. Start with hunts, hostile camps, mixed encounters and home defense. Examples include a troll toll bridge, a kobold dragon cult and a mercenary firing line. Optional loot must never block completion.

**F6.** Recheck campaign balance, 0.6.2 loading, optional providers and release packages. Keep Rising Pyramid unless comparisons identify a concrete regression. No new classes, ancestry packs, monsters or stealth subsystem in this pass.
