# Frontier expansion

Development roadmap. The milestone order is agreed. The detailed 1.5 rules are under review and do not change the running game.

## Milestones

- **I · Frontier** brings Ancestries and Bestiary into Core, builds the faction and expedition framework and addresses feedback from 0.6.2. New-world planning now groups multiple ancestries into political organizations. Preserve the eleven earlier faction types for existing worlds. See [world creation and saves](#world-creation-and-saves).
- **1.5 · Stabilization for 0.7.0** resolves inherited maintenance work from both expansions and aligns the systems that now share one NPC. See the [accepted generation rules](FrontierStabilization.md). Complete integration and balance checks before opening Milestone II.
- **II · Faction conflicts and the dead** combines diplomacy, rival contracts and the necropolis. Test an intelligence network, mercenary company and undead hunters against a recurring lich whose phylactery can survive the expedition.
- **III · Deep expeditions** combines underground societies, illithid colonies, legendary encounters and branching campaigns. An investigation can lead from a familiar frontier site to a colony with psychic relays, captives and an elder brain.

The existing Guild remains a contract broker. A faction's gameplay type is stable and localized. RimWorld generates the proper name of each instance using a faction-specific name maker. Save faction references and stable IDs, never display strings. A type such as a secret society of travelling musicians and informants can have different names and leaders in different worlds.

## Frontier increments

These are the original Milestone I design targets. Use [Frontier checks](FrontierChecks.md) for observed results. Decisions accepted during 1.5 replace the corresponding targets here. Until review, the Phase A draft describes proposed behavior only.

### A. Equipment that reflects the adventurer

Extend the equipment checks in `Source/Guild/GuildOutfit.cs` into a shared selector. The ordinary raid hook in `Source/Combat/Adventurers/AdventurerRaid.cs` currently assigns classes after pawn generation. Fit new adventurers after class assignment and before deployment. Use the same selector for new Guild parties, frontier defenders, eligible visitors, allies and settlement defenders that already have classes. Keep native incident timing. Follow Phase A for proposed composition and cost controls. Never reroll an existing pawn on load, recruitment, level-up or re-entry.

- Build a catalogue from active definitions. Add no ordinary weapon or armor definitions. Filter by pawn kind, faction technology, body parts, clothing layers, age, species, apparel restrictions, climate, material compatibility and actual weapon verbs. Apply exclusions and explicit compatibility overrides before heuristics. Keep required clothing, special roles, unique gear and quest items intact.
- Rank valid combinations by class role, protection, mobility, range, material and quality. Keep existing superior gear. Plan a complete wearable outfit before replacing any piece. Preserve CE weapons and ammunition together unless a complete compatible loadout is available. Check magazine, reserves, bulk, shield usability and movement after fitting. Reuse existing equipment when the catalogue has no safe improvement.
- Target ordinary gear at levels 1–4, good at 5–8, excellent at 9–12, excellent to masterwork at 13–16 and masterwork at 17–20. Reserve legendary rolls for named elites. At level 20 an advanced wizard should have a complete masterwork hyperweave outfit wherever the slots accept it. A medieval wizard gets the best legal textiles available. Fighters prioritize armor, while scouts prioritize mobility. Keep recovered equipment lootable.
- Budget the improvement alongside class levels in `RaidLevels`. Preserve the native group's base cost. Spend the incremental threat once. Let the player choose the classed share and how much upgrades count against the raid. Record raid strength and recoverable wealth across repeated seeds.

Acceptance covers low and high levels of all classes, same-seed comparisons, incompatible bodies, missing materials, CE and Medieval Overhaul alone and together, and a recruited pawn kept through a reload. Verify that ordinary non-classed pawns keep their gear.

### B. Goblin Warrens as the first complete expedition

Start with one playable rescue contract, from accepting it on the Guild board to returning home and collecting one payout. Build the shared systems this encounter needs before generalizing them.

- Generate a connected entrance, guard post, branching tunnels, prison, alarm station, optional cache, leader room and exit. Validate walkability, keys and switches, rescue paths and a retreat route. Provide a known safe layout on generation failure.
- Let players silence the alarm, negotiate a release, steal a key, break the gate or fight. Skills and spells open shortcuts. Every mandatory step has a route available without a particular class, ancestry or DLC.
- Save the layout seed, chosen providers, site and faction references, difficulty, alarm state, objective progress, captives, opened caches and reward manifest. Preserve actual room changes while the site remains active. Test retreat, re-entry, blocked reward placement and save/load using [Guild regression checks](GuildQuests.md).
- Add the goblin ancestry and support a local band or a mixed warband as the site owner. Use existing Bestiary providers for suitable guardians. The entry-level version should be viable for a first adventurer with ordinary colonist support.

### C. Expand the frontier and test high-level play

| Site | Starting level range | Distinct objectives | Veteran variant |
| --- | --- | --- | --- |
| Goblin Warrens | 1–5 | Rescue, theft, disable alarms | Rival adventurers race for captives while scouts signal reinforcements |
| Kobold Mine | 2–6 | Recover a survey, reroute traps, evacuate miners | Saboteurs control parallel routes and a timed cave-in |
| Orc Stronghold | 4–10 | Defend a village, duel a warlord, broker a truce | A level 17–20 war council with guards, healer and caster protects two objectives |

Offer veteran contracts separately, with visible threat and rewards. Snapshot the budget when the expedition is committed, using party count, top levels, equipment and difficulty. Do not rescale enemies when players change gear. Limit reinforcements and telegraph disruption. Test with and without counterspells, flight and area control. Measure completions, withdrawals, casualties, resources spent and loot using comparable parties.

Reuse Core Orc. Add Kobold alongside Goblin using the existing provider and lineage infrastructure. Keep Hobgoblin and Bugbear as later candidates. Drow already belongs to Elf in `Source/Characters/Ancestries/Lineage.cs`. Core currently has only the Dwarf path. Reserve Duergar as a potential Dwarf lineage. Neither gets a separate race, xenotype or world faction on that basis. Preserve third-party choices. Without Biotech keep contracts and local opponents usable through compatible creatures or ordinary humanoid roles. Do not silently add genes or require another mod.

## World creation and saves

- For 0.7.0 offer a small roster of mixed organizations. See [Phase A](FrontierStabilization.md#a2-organizations-and-population) for the Silver Chorus, Verdant Compact, Iron Tusk Warband and Black Ledger. Keep the Guild independent. Ancestry affects personal class preferences across organizations. Technology follows the actual equipment supplier. Support saves from 0.6.2. Discard unpublished single-ancestry definitions. Never replace vanilla factions or populate existing worlds on load.
- A player who omits a faction can still encounter a local band through an enabled expedition. Such a band cannot found settlements, send caravans or trigger independent raids. Contracts that require a diplomatic partner need an actual world faction. Respect disabled content and peaceful storytellers. Provide nonviolent contracts.
- Test zero, one and multiple instances, generated names in both languages, no duplicated faction on reload, and older saves with active Guild quests. Separate class share and class cost from level targets. Offer rank 0–9 and individual enemy spell exclusions.
- Update English and Simplified Chinese in-game guidance, inspect both guide runs and flag public documentation changes for its maintainer.

## Next round art review

Delegate the following read-only assignment to a local review subagent. Keep project assets local. The coordinator reviews the evidence and approves production rules before any redraw.

1. Inventory Core creatures, forms and summons, Bestiary creatures and ancestry overlays, genes, heads and bodies. Link each family to its texture paths, generator or source art and in-game renderer. Separate owned art from external provider assets. Include missing-part variants and life stages where present.
2. Compare original renders against locally installed vanilla references of similar size, anatomy and role at matched camera zoom, facing and lighting. Distinguish map sprites from portraits. Test light ground, forest and dark interiors, all facings, movement and injury states, plus humanlike gear and hair clipping. Check [current design assumptions](CreatureDesign.md#creature-art) against evidence.
3. Deliver contact sheets and a ranked keep, adjust or redraw inventory. For each criticism identify a visible symptom, likely cause and reproduction. Separate sprite problems from scale, shader, tint, draw offset or layer problems. Do not infer a player consensus from the audit.
4. Derive repeatable guidance for silhouette, proportions, outlines relative to body width, palette, value contrast, shadows, detail density, eyes, directional consistency, masks, export and registration. Measure ranges from several comparable references before setting thresholds. Use vanilla assets only as visual references.
5. Propose a production checklist and three small pilots covering a quadruped, an unusual monster and an equipped humanoid ancestry. Specify acceptance screenshots and comparisons at actual play size. Return recommendations only. No edits to production sprites or public guides during review.
