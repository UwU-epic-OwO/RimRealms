# Phase 3 scope and verification

Start with [implementation status and remaining work](Phase3Status.md). Use the [industry catalog](MagicIndustry.md), [Artificer progression](Artificer.md) and [tuning tables](ArtificerTuning.md) for design targets. Check live values before balancing.

## Scope and ownership

- **Phase 3** owns colony research, production, magical equipment, infrastructure, trade, the Artificer base class and its specializations. It also includes the optional ancestry and legendary creature work carried over from Phase 4.
- **Core maintenance** owns additions to the [existing classes](SubclassBacklog.md#legacy-candidates). Coordinate changes to shared class tables, save formats and generated inventories. Their release schedule is independent.
- **Core alone** supports the complete shared industry loop and three specializations with Harmony, no DLC, no optional providers and violent quests disabled. Repeat all industry tests in an unclassed colony. Battle Smith improves Biotech's existing mech system and is offered only with that expansion active. No change to Core dependencies.
- Specific effects, costs, levels and tuning values are prototype proposals. Protect existing equipment, class choices, saves and promised rewards. New Guild postings use the [revised payouts](MagicIndustry.md#proposed-contracts).

### Optional Biotech behavior

Keep [Core dependencies](../About/About.xml) unchanged. Use the existing [conditional Biotech folder](../LoadFolders.xml) for any DLC-only definitions and guard runtime access with `ModsConfig.BiotechActive`. No unconditional references to missing definitions.

| Situation | Required behavior |
| --- | --- |
| Harmony and Core only | Offer Alchemist, Armorer and Artillerist. All shared research, recipes, tuning and non-mech classes work. No missing definitions, blank subclass choices or unavailable automatic picks. |
| Biotech active | Also offer Battle Smith. Use native mechanitor and mech checks for each job. No Ancestries, Bestiary or other optional mod required. |
| Saved plan refers to Battle Smith without Biotech | Preserve the stable specialization ID. Explain the missing expansion and pause before spending XP. Allow editing future choices. Never silently substitute another specialization. |
| Existing Battle Smith record read without Biotech | Keep the level history and base features. Suspend DLC-dependent effects and jobs. Recheck eligibility if Biotech returns. Test progression records on disposable fixtures. Removing Biotech from a live colony containing DLC objects is outside the save guarantee. |

Keep the saved class catalog separate from the list offered to new characters. Apply one availability check to the planner, level-up, presets, auto-level, random generation and guide. Test each language with the expansion both on and off.

## Colony trials

### First playable review

**One order for ten units of ordinary medicine.** The installed RimWorld 1.7 definition for `MedicineIndustrial` specifies a drug lab, Medicine Production, Crafting 4, Intellectual 4, 700 base work and a bulk recipe. Check the resolved definitions with the actual mod list. Use the vanilla single recipe for the control. The proposed local alternative keeps the same bench, skill and research requirements. Start at double base work and measure the result.

| Route for ten units | Herbal medicine | Neutroamine | Cloth | Processing ticks at baseline speed |
| --- | ---: | ---: | ---: | ---: |
| Vanilla single bill repeated ten times | 10 | 10 | 30 | 7,000 |
| Local recipe, ordinary worker | 30 | 0 | 30 | 14,000 |
| Local recipe, general tuning | 30 | 0 | 30 | 12,320 plus setup |
| Local recipe, Alchemist extraction | 24 | 0 | 30 | 14,000 plus setup |

For the trial, setup costs 5 steel and 500 base work. Efficient Work gives **Work speed factor +25%** for six one-unit completions. Each still requires 1,400 work. At a baseline of one work per tick, six take 1,120 ticks each and four take 1,400 each, totaling 12,320 processing ticks. Extraction instead saves one herbal medicine per batch. The final four run at full cost. With 24 herbal medicine the tuned colony can fill ten orders while the ordinary local route can fill eight. Keep vanilla medicine production preferable when trading is reliable. If local production undermines neutroamine scarcity or the Jug, adjust the cost or cut that recipe and test tuning on the standard bill.

Use the same worker for all local runs. Record work, trips and materials separately. Interrupt batch six and try a second lab. Verify that two herbal medicine cannot start the seventh batch. Test the native bulk bill separately and count benefit by actual products. Unsupported recipes remain unchanged.

Suspend replenishment, treat one patient, pack two units and sell seven. Resume and check the target count against the actual storage filters. Compare market value, medical selection, surgery, stacking and caravan use with vanilla output. All ten units must be interchangeable with ordinary medicine.

### Second playable review

**One heat wave.** Compare an existing duster before and after Armorer tuning on the same worker. Record safe hours outside, condition and the price of an alternative garment. Check removal, outfit switching and a second wearer. Repeat in an unclassed colony with ordinary apparel.

Separately test the cold inscription using an existing passive cooler, ordinary fuel and an existing compatible weapon. Prove a useful shared enchantment before creating any new placeable item. Keep the Guild's Frost Brand distinct. Check native temperature behavior, the existing equipment slots, temporary Magic Weapon, projectile ownership, rune extraction and conservation of remaining service.

### Optional roster work

Coordinate provider changes first. Pick one ancestry with a distinctive daily-life trait and one legendary encounter with an observable countermeasure. Screen for duplication against [Ancestries](../Guides/Ancestries.md), [Bestiary](../Guides/Bestiary.md) and [external providers](../Guides/Compatibility.md) before naming them. For example, a heat-adapted worker could reduce demand for heat tuning, and a creature with a recognizable elemental warning could reward a prepared crew.

Keep creation, inheritance, equipment fit and faction tests in the ancestry review. Test body coverage, habitat, encounter cost, taming where applicable, loot and duplicate spawns in the creature review. Core owns shared compatibility and type rules. Optional packs own content. A rare drop may substitute for a local input. No recipe, Artificer feature or base test depends on either module. Plan add-on updates independently if their content is not ready.

## Balance trials

After verifying renewal and service accounting, run the [expanded tuning trials](ArtificerTuning.md#playtests). Work through weapons, then generators, batteries and hydroponics together before the economy review. Test the [greenhouse circuit](ArtificerTuning.md#a-greenhouse-on-one-circuit) under actual loads. Treat machining and prosthetic production as later extensions to the bench and hospital tests.

- **Match the colonies.** Replay one save with a skilled ordinary crew, the same crew with a general Artificer and the same crew with a specialist. Keep headcount, skill, passions, materials, distance, season and research equal. Include one run where the specialist sets up and leaves. Track work hours by role, setup, waiting, fuel, material costs, delivered output, incidents and player orders. Compare a Crafter with Arcana or Field Engineering to expose double counting.
- **Look for a changed decision.** A specialist should eliminate a real shortage, allow another assignment or save an otherwise risky trip. Start by looking for roughly one saved shift across a busy quadrum or a clear emergency outcome. Reject a setup that only looks good before including its upkeep. Keep a viable reason to choose the ordinary recipe even with a specialist available.
- **Test extremes.** Compare one bench with ten, several specialists on one target, short multiclass investments, level 20, high skill, injuries, work restrictions, power loss, missing materials, no haulers and an idle crowded map. Check that ordinary work remains competitive. Idle equipment should generate no repeated path searches.
- **Follow the money.** Compare the sale price with purchasing inputs and with selling them directly under the same trader and negotiator. Track silver per worker-hour, wealth before and after, raid impact, repair value and stockpiling. Include a caravan and a long no-trader stretch. Tune scarcity, time and use before adding hard caps.
- **Try to duplicate value.** Chain Creation, Fabricate, Wish, study, salvage, selling, repurchase, repair, disenchantment and dismantling. Include the Alchemy Jug, oil, pigments and both stones. Preserve normal paid spell benefits. Reject cost-free repeatable cycles, extra products, reset charges, repeated XP or copies of unique relics. Verify paid bulk production of the ten listed treasures.

## Engineering and verification

| Area | Existing owner and first check |
| --- | --- |
| Save migration | Preserve numeric class IDs in [progression](../Source/Characters/Progression/Progression.cs). Exercise versions 1–6, malformed packets, grants, multiclass builds and two reloads. Verify that legacy characters keep their levels and choices. |
| Class integration | Audit [ClassPaths](../Source/Characters/Progression/ClassPaths.cs) icon tables, [BuildPlanWindow](../Source/UI/BuildPlanWindow.cs) rank storage, [preset replay](../Source/Characters/Progression/BuildPlans.cs), class decisions, masks, art, training, vitality, wealth and class assignment. Test first class, later entry, partial preset, rebuild, XP pause and all level choices. No new hostile selection until an encounter review checks gear and ability use. |
| Casting | Review [preparation](../Source/Spells/Resources/SpellPreparation.cs), [slot contribution](../Source/Spells/Resources/SpellSlots.cs), catalog, ability score, spellbook, class timeline and existing spell routes. Verify rank boundaries, preparation overlap, Intelligence, recovery and a multiclass pawn with slots above its Artificer access. |
| Industry | Check [ownership](CoreArchitecture.md) before changing bills, jobs or rewards. Test item identity through work, interruption and delivery. |
| Job safety | Run actual pawn work. Test forbidden, reserved, unreachable, stolen or destroyed ingredients, competing jobs, two workers, bills suspended or deleted, a full stockpile, one interrupted last use and reload before and after commitment. Check object identity, stack conservation, bill counters, XP and the entire game log. |
| Interface | Show the ordinary result, specialist difference, costs and next fallback on the selected object and relevant bill. Use the same values in the command, preview, job report, stats, class sheet, planner, active effects, settings and item catalog. Design distinct icons for normal, tuned, exhausted and waiting. Pair visible work with one appropriate cue. Avoid sound spam and status text over every batch. |
| Language and guides | Deliver English and Simplified Chinese together. Test placeholders, names, units and plural cases on both screens. Review both Guide.xml files and [chapter order](../Source/UI/Guide.cs). Flag the drug lab, tuning, outfitting, turret, mech and caravan steps to the guide owner. Leave public guides and publishing copy with their owners. |

### Completion checks for each change

Follow [project instructions](../AGENTS.md) and [recurring checks](GameplayReview.md). Run the [industry probes](Phase3Status.md), [assembly checks](../Tests/Check.ps1), [progression](../Tests/Progression.ps1) and [preparation](../Tests/Preparation.ps1) as applicable. Exercise actual jobs, group presets, settlement and reload on disposable copies. Keep old-save cases separate from current roster assertions.
