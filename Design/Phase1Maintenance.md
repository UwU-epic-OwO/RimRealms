# Phase 1 maintenance and ancestry design

Keep fixes and improvements to released systems on main. Phase 2 starts on phase-2 at v0.3.2. Merge maintenance forward before testing new content. Keep shared integration rules in Core so players can use other providers independently.

## Ancestries first

Proposal for playtesting, not current gene effects. Starting metabolic efficiency sums use the RimWorld 1.7 Biotech definitions and the default native gene lists. Other mods, implanted genes and hybrids can change these totals. These are inherited endogenes, so an unrelated xenogerm should not erase ancestry.

| Ancestry | Current sum | Proposed adult lifespan relative to a Baseliner | Colony identity to test |
|---|---:|---:|---|
| Dragonborn | −2 | 1× | Element-sensitive heat or cold tolerance. Keep breath and resistance from stacking with provider powers. |
| Tiefling | −3 | 1.25× | Low-light work, tail dexterity and lineage-specific resistance. Avoid a second charge for the same resistance. |
| Elf | −2 | 6× | Short, efficient sleep and sustained precision work. Reconsider Delicate for martial elves. |
| Dwarf | −3 | 3.5× | Dust and toxin tolerance, underground comfort and resistance to stagger. |
| Halfling | −2 | 1.75× | Efficient meals and food safety, lower carrying capacity from small stature. |
| Gnome | −1 | 4× | Fine manipulation and precision assembly. Review Psychic Dull in light of innate magic. |
| Orc | −3 | 1× | Carrying and recovery after exertion, distinct from the Adrenaline Rush ability. |
| Aasimar | −3 | 1.75× | Controllable light and protection against radiant and necrotic damage. Avoid permanently revealing a hidden pawn. |
| Goliath | −2 | 1× | Cold-adapted heavy labor with heat sensitivity. Allow a small food premium only if it buys real physical power. |

### Balancing rules

- Aim for zero metabolic efficiency on the default roster, with −1 as a possible exception for unusually powerful bodies. Prefer rebalancing the individual traits to a generic positive metabolism gene that could be extracted and stacked. Never change the vanilla genes globally.
- Test the vanilla LifespanFactor first. Check birthday conditions, frailty, fertility, age-related disease and compatibility with age mods separately. Keep childhood, growth moments and adult milestones on the RimWorld clock. Avoid multiplying lifespan and slowing the same biological clock a second time.
- Keep genetics and learned lineage choices separate. Use one expressed lifespan profile per pawn, including hybrids. Do not apply the native profile on top of external lifespan genes. Preserve existing pawns, implants and gene records. Test with gene extraction, xenogerms, birth, vats, resurrection, transformation and loading older saves.
- Measure actual daily nutrition at rest and doing work. Compare against a Baseliner and vanilla Biotech xenotypes with the same body size, age, activity and difficulty. Check mixed children for extreme metabolism and keep the stat explanation visible.

## Pack boundaries

Ancestries and Bestiary are released packs. Improve both before expanding the catalog. Bestiary priorities include habitats, life stages, taming, animal jobs, distinct encounter behavior and duplicate handling with other providers.

Candidate content packs below group existing roadmap ideas. Names and packaging remain open.

- **Relics and workshops** could add recipes, special materials and artifacts using Phase 2 crafting and research rules.
- **Factions** could add settlements, equipment and party rosters using Core's hostile adventurers.
- **Adventures** could add quest chains, dungeon layouts and encounters built on existing site tools.
- **Planes** could add destinations, creatures and planar hazards once travel and save transitions are reliable.

Keep additional ancestries and monsters in the existing packs unless their requirements differ. Class options, compatibility, storyteller logic and crisis mechanics belong in Core by default. Treat turn-based combat as a future optional integration.

## Verification backlog

- Reproduce missing inspect tabs with the reporting players' UI stacks. Verify the alternate sheet command at small resolutions and both one-point and two-point awards. Check neutrality, transformation and max-score restrictions.
- Verify rendered inventory percentages with ArmorCapBreaker and the CE-specific inventory UI. Test natural armor, helmets, stronger torso layers, expiry and recasting. The RPG readout patch currently skips CE.
- Extend active effects to remaining individual timers and conditions. Keep the effect view independent of VEF.
