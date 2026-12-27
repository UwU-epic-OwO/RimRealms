# Phase 3 development plan

**Planning draft for review, before implementation** · [Roadmap](Compatibility.md#core-roadmap) · [Colony magic](ColonyMagic.md) · [Equipment and tools](MagicItems.md)

## The colony test

The caravan is late. The hospital has plenty of cloth and herbal medicine, but the drug lab is out of neutroamine. Can the colony afford the extra crops and work to make its usual medicine locally? Should the Alchemist spend the afternoon saving herbs or helping the night shift finish before a raid?

The player should be able to point to an existing part of the colony that works better because an Artificer has been there. Measure the difference over a 15-day quadrum, including labor, hauling, interruptions and player orders.

[Industry](#what-the-player-builds) · [Class progression](#base-class-progression) · [Specialists](#four-artificer-specializations) · [Build order](#build-order-and-exit-tests) · [Balance](#balance-trials) · [Engineering](#engineering-and-verification)

### Scope and ownership

- **Phase 3** owns colony research, production, magical equipment, infrastructure, trade, the Artificer base class and its specializations. It also includes the optional ancestry and legendary creature work carried over from Phase 4.
- **Core maintenance** owns additions to the [existing classes](SubclassBacklog.md#legacy-candidates). Coordinate changes to shared class tables, save formats and generated inventories. Their release schedule is independent.
- **Core alone** supports the complete shared industry loop and three specializations with Harmony, no DLC, no optional providers and violent quests disabled. Repeat all industry tests in an unclassed colony. Battle Smith improves Biotech's existing mech system and is offered only with that expansion active. No change to Core dependencies.
- Specific effects, costs, levels and tuning values are prototype proposals. Protect existing equipment, class choices, saves and Guild rewards.

## What the player builds

Follow the [Alchemy Jug](MagicItems.md#current-field-tools). Its bills produce chemfuel, neutroamine, beer and psychite tea. Players already know where to store, use and sell them. Apply that principle to every Artificer feature.

| Specialist | Existing target | Colony decision | What stays under RimWorld's control |
| --- | --- | --- | --- |
| Alchemist | Drug lab and ordinary medicine bills | Save farm space or finish a hospital order sooner | Ingredients, work skills, medical policies, stockpiles and trade |
| Armorer | Tailoring benches, existing clothing and armor | Prepare the outdoor crew for heat or preserve scarce gear | Quality, material, condition, outfit policy and the actual garment |
| Artillerist | Installed colony turrets | Save steel on the busy approach or save power on a quiet flank | Construction, targeting, ammunition, firing, repairs and actual hits |
| Battle Smith · Biotech | Colony mechs and compatible rechargers | Give the lifter a longer shift or get the damaged work crew back on duty sooner | Mechanitor control, work assignments, bandwidth, energy and waste |

### When to add content

1. Try a different use of an existing item, recipe, job, stat or building first. Store tuning on the thing it improves. Use ordinary materials directly. The four specialist prototypes need **zero new physical items, buildings, races or workbenches**. A new recipe or job may be appropriate.
2. For each proposed new object, describe the player decision it supports, why existing things cannot express it and who would still want it in an unclassed colony. Count extra storage filters, hauling, menu entries and orders. Drop one-purpose intermediates.
3. Keep shared magic industry independently useful. Start with one optional drug lab recipe using existing supplies. Prototype inscriptions and gear work on compatible existing benches. Try a cold inscription on an existing passive cooler and a weapon before designing another appliance. Use existing research prerequisites and an ordinary research route for any new method.
4. Keep potion and scroll production, wards, discoveries and trade in the broader industry review. First test a potion effect against existing drugs and medicine, and scroll production against the existing disenchantment scroll and its Guild scarcity. Introduce a distinct magical product only if its use justifies its own place in the stockpile. Never turn a rare Guild reward into a cheap commodity by accident.
5. Preserve ordinary storage, hauling, medical care, outfits, caravan mass, traders and wealth. No industrial currency or universal consumable. Research teaches the colony a method. Character levels teach the pawn. Never spend a prepared spell or slot on a standing bill.

## The Artificer's working day

### Make a lasting improvement

**Tuning** is a paid adjustment to one existing object. The specialist does the setup. Other workers can benefit on later shifts. An ordinary drug lab still runs its original bills and a turret can still defend the colony without a classed pawn.

1. Select an eligible object and choose **Tune**. Preview the effect, costs, work, eligible specialists, useful life and ordinary fallback. If the target is unsupported, leave its normal controls untouched.
2. Assign an eligible Artificer through existing work priorities or choose a worker directly. Respect disabled work, reachability, reservations, allowed areas and forbidden supplies. Recheck the specialist, owner, exact target and cost at completion. Pay once. An interruption preserves the old setting and releases unspent materials.
3. Keep one adjustment per target. Use the normal inspector and stat explanations. Show the remaining benefit and what ends it. For a lab, try “Local distillation · 4 batches left · next batch saves 1 herbal medicine”. Replacement requires an explicit order. No stacking or extracting the adjustment as a rune.
4. Spend uses on successful work. Use the relevant unit for each object, such as completed medicine, real barrel wear or active mech work. Empty bills, idle mechs and target searches consume no production benefit. When service ends, restore ordinary behavior. Keep manual renewal available and try opt-in maintenance with an ordinary supply floor. No daily click or repeated failed jobs.
5. Retain paid service when the maker sleeps, leaves, dies or changes class. Track the object through minification, equipping, storage, caravan travel and reload. Clear work orders and suspend owner-sensitive effects on faction or control loss. Transfer, sale and reinstall cannot refresh remaining uses. Never alter a shared definition and accidentally improve every copy.

**Protect the last use.** For a discounted bill reserve the benefit together with the ingredients, including any unfinished product. Other workers see only available uses. Finish or release that reservation before replacing the setting. Keep the selected bill through interruption. If safe ingredient selection cannot be demonstrated, prototype only the work-time benefit. Never spawn a refund, change global recipe costs or demand extra materials halfway through.

**Avoid daily upkeep.** Prototype the lab on a short six-batch run so exhaustion is easy to reproduce. Tune lasting effects against a quadrum of normal work. If upkeep becomes another job the player has to remember every day, lengthen service or attach renewal to ordinary maintenance.

### Base class progression

Use the existing 20-level framework. Propose an Intelligence-based prepared half-caster, d8 vitality and a choice from Arcana, Field Engineering, Medicine and Scholarship. Test Intelligence and Constitution saves against the current class model. Apply class features by Artificer rank. Keep total-level proficiency, work XP limits, ordinary skill gains, feat choices, epic boon and both vitality settings.

| Artificer level | Proposed decision or benefit | Proof in play |
| --- | --- | --- |
| 1 | **Practical magic.** Two utility cantrips and a prepared list. Use cloth or steel directly to mend a damaged carried or loose item. | A new arrival can help before research. Repair stays below a temporary field ceiling and never improves quality or removes taint. |
| 2 | **Workshop tuning.** Reduce actual processing work on an eligible repeated bill. | Another worker can finish it. Other recipes keep their normal costs. |
| 3 | **Specialization.** Choose an available discipline. Show its targets and prerequisites in advance. | Preview even before a suitable target exists. Avoid directing a new player to an unavailable DLC. |
| 4, 8, 12, 16, 19 | Existing improvements, feats and epic progression. | Manual and saved builds give identical choices and point totals. |
| 5 | **Field service.** Apply a discipline benefit on site using existing supplies. | No separate field equipment or companion inventory. |
| 6–8 | At 6 teach a qualified coworker to renew a current adjustment once with ordinary materials. At 7 test a protective reaction using the existing reaction system. | A regular worker cannot change modes or recursively teach another renewal. |
| 9–11 | Add an alternative tuning mode at 9. Extend service at 10. At 11 test storing one paid utility effect on eligible existing gear. | Show the cost of changing modes. Any stored effect must expire or discharge once and obey existing equipment rules. |
| 13–15 | Rank 4 spells at 13. Refit in place at 14. Add the discipline's advanced work order at 15. | Refit preserves condition, contents and prior costs. Group orders still pay for individual jobs. |
| 17–20 | Rank 5 spells at 17. Longer service at 18. At 20 prototype one master adjustment that ordinary workers can maintain with standard materials. | Track the chosen target by stable identity. Changing it ends future renewals on the old target while honoring paid service. Selling or rebuilding cannot duplicate the entitlement. |

Use the current half-caster preparation and rounded-up shared slot contribution as the first comparison. Test ranks 1–5 at class levels 1, 5, 9, 13 and 17. Start the spell review with utility, repair, protection and control, including Light, Grease, Cure Wounds, Aid, Glyph of Warding, Fabricate and Creation. Check actual catalog access and avoid duplicating benefits of the same name. Use the existing targeting, warmup, payment, concentration and recovery paths. Keep combat viable through equipment, control, rescue and prepared tools. Measure a real raid and a remote expedition before deciding about Extra Attack or damage bonuses.

Class XP comes from the existing work and adventure systems. Check that actual tuning and production jobs qualify. A running machine, a subordinate using the setup, a traded item or a cancelled job grants the maker no extra XP.

## Four Artificer specializations

### Alchemist · Can the hospital survive a trade interruption?

- **Ordinary route.** Keep the vanilla drug lab, its medicine recipe, existing drugs and the Alchemy Jug. Test one additional high-labor recipe for ordinary medicine, open to every qualified worker after Medicine Production. A local supply line costs extra herbal medicine in place of imported neutroamine. Both methods produce exactly the same item.
- **Level 3.** Tune the lab for local extraction. An ordinary worker needs less herbal medicine on the local bill. A general Artificer's processing adjustment is the alternative when labor is scarce. Never change the original vanilla ingredients.
- **Level 5.** While personally tending, prepare an allowed medicine more quickly on site. Preserve the doctor's skill, eligibility, quality cap, medicine consumption and patient policy. Compare with the Healer feat.
- **Levels 9 and 15.** Try a short production run that saves active work on repeated batches of the same eligible drug. Later, let a qualified shift worker maintain the chosen lab setting through ordinary production. Respect actual batch counts and bill limits. No auto-switch to a different drug or ingredient.
- **Prove it.** Compare the [ten-medicine order](#first-playable-review), real treatment after a raid and a caravan cut off from trade. Include a bulk bill, a competing hauler, restricted care, the Jug's shared cooldown and the price of selling inputs directly.

### Armorer · Which crew gets the good clothes?

- **Ordinary route.** Tailors produce standard clothing and armor. The player assigns outfits and uses existing repair, cleansing and enchantment options. A duster remains the same duster.
- **Level 3.** Tune one garment for heat or cold by adjusting its existing insulation. Show the change on the apparel and the wearer's comfortable temperature range. Spend cloth or a suitable existing material. Give lightweight, poor garments a modest ceiling. No separate lining item.
- **Level 5.** Repair an eligible worn piece in the field with actual supplies. Reserve the wearer and the item, cancel on a swap, and cap the repair below a full workshop restoration. Keep quality, taint, creator, dye and both rune slots.
- **Levels 9 and 15.** Offer durability tuning against ordinary wear as an alternative to climate protection. Then let the Armorer apply one chosen adjustment to a filtered set of stored apparel at an existing tailoring bench. Respect outfit restrictions and skip ineligible, equipped or reserved gear.
- **Prove it.** Compare work hours during a heat wave, replacement material and time spent changing outfits. Change wearers, equip overlapping layers, test a modded coat and Combat Extended armor. Insulation affects temperature comfort. It cannot grant fire damage immunity or bypass armor rules.

### Artillerist · Which turret is costing us the most to keep online?

- **Ordinary route.** Build and run a vanilla mini-turret. Inspect the selected turret's existing barrel durability, power demand and service cost. Start with that turret alone. Extend by verified capability to other guns.
- **Level 3.** Tune the barrel to slow wear during actual fire. Test a 20% reduction to native barrel wear on an eligible turret. Carry fractional wear accurately across shots and saves. Measure steel and worker trips per hundred shots. Never discount shells, cartridges or Combat Extended ammunition.
- **Level 5.** Let the Artillerist shorten personal field servicing on an existing turret. Use the normal repair or barrel replacement job, with its actual costs and safety conditions. A portable mini-turret keeps its paid tuning when reinstalled on an expedition.
- **Levels 9 and 15.** Offer lower standby power draw as an alternative to slower barrel wear. Restore normal draw when engaging and on expiry. Later allow one selection of several turrets to queue individual paid adjustments. A quiet flank can conserve power while the main approach saves steel.
- **Prove it.** Compare equal firing runs, an idle night, power failure, EMP, a damaged barrel, moving the turret and a mid-burst reload. Keep vanilla targeting, friendly fire, range, warmup, cooldown, line of sight, explosion risk and projectile ownership. If a provider replaces barrel wear with ammunition, skip barrel tuning there. No new turret, autonomous shooter or projectile.

### Battle Smith · Can we finish the harvest before the mechs need charging?

- **Availability.** Recommend requiring active Biotech for this specialization alone. A Battle Smith can service a colony mech controlled by another pawn. Becoming a Battle Smith grants no mechlink, control, bandwidth or new mech. If the colony has no mechanitor or eligible mech yet, show that in the preview. Keep general Artificer abilities usable.
- **Ordinary route.** The mechanitor obtains, assigns, controls, repairs and recharges mechs through Biotech. Use an existing lifter or constructoid for the first test. A mechanitor can continue doing all of this without an Artificer.
- **Level 3.** Tune one controlled mech for endurance. Trial a 15% reduction in operating energy use during eligible work through the existing energy usage factor. Spend service only during active work. Preserve energy capacity, dormant behavior, damage costs, charging thresholds and waste per charge.
- **Level 5.** Prepare a damaged colony mech for faster repair by its authorized mechanitor. Test both roles on one pawn and on two different pawns. Measure real repair time. Never grant the Battle Smith permission to perform a restricted mechanitor job.
- **Levels 9 and 15.** Offer a short production push on eligible work mechs in exchange for higher operating energy. Later let an existing compatible recharger queue a paid tune-up at a normal charging visit. The Battle Smith still has to do the work. A missing worker or material must never block charging or the mech's release.
- **Prove it.** Count delivered loads, completed construction, operating hours, electricity, repair time and wastepacks over the same work shift. Test a combat mech, full charger, EMP, control transfer, loss of bandwidth, hostile or wild mechs, death and reload. Suspend tuning when control is lost. No synthetic companion, substitute mechanitor or custom mech AI.

### Optional Biotech behavior

Keep [Core dependencies](../About/About.xml) unchanged. Use the existing [conditional Biotech folder](../LoadFolders.xml) for any DLC-only definitions and guard runtime access with `ModsConfig.BiotechActive`. No unconditional references to missing definitions.

| Situation | Required behavior |
| --- | --- |
| Harmony and Core only | Offer Alchemist, Armorer and Artillerist. All shared research, recipes, tuning and non-mech classes work. No missing definitions, blank subclass choices or unavailable automatic picks. |
| Biotech active | Also offer Battle Smith. Use native mechanitor and mech checks for each job. No Ancestries, Bestiary or other optional mod required. |
| Saved plan refers to Battle Smith without Biotech | Preserve the stable specialization ID. Explain the missing expansion and pause before spending XP. Allow editing future choices. Never silently substitute another specialization. |
| Existing Battle Smith record read without Biotech | Keep the level history and base features. Suspend DLC-dependent effects and jobs. Recheck eligibility if Biotech returns. Test progression records on disposable fixtures. Removing Biotech from a live colony containing DLC objects is outside the save guarantee. |

Keep the saved class catalog separate from the list offered to new characters. Apply one availability check to the planner, level-up, presets, auto-level, random generation and guide. Test each language with the expansion both on and off.

## Build order and exit tests

Work through small playable changes. Each milestone ends with a save that can start the next one, an ordinary-worker comparison, screenshots of the changed controls in both languages and a note of any remaining gaps. A milestone can be split across development commits. It does not imply a Workshop release.

| Order | Deliverable | Ready to move on when |
| --- | --- | --- |
| 0 · Establish the baseline | Copy an untouched v0.5.0 colony, an early settlement and a populated workshop into isolated profiles. Record the current medicine chain, class packet, Guild settlement, item and build plan. | Caravan and portal returns pay XP and the selected reward once through reload. Recover a rune, check both slots and keep a loaded modded weapon intact. Reproduce and escalate any existing loss before extending that path. |
| 1 · Supply the hospital | Reproduce the vanilla drug lab bill first. Prototype one optional local recipe with the same output. | A classless worker makes ordinary medicine and another pawn stores, uses, trades and packs it through standard controls. Verify no new item or bench. |
| 2 · Make room for a thirteenth class | Extend save storage, availability, planner, slots and tests. Add a base class and an Alchemist test path. | Old versions load twice without character loss. A new character can work, earn levels, multiclass and follow a preset. A missing DLC never invalidates a class packet. |
| 3 · Run a second shift | Compare general tuning and Alchemist extraction at one drug lab. | Another pawn finishes the same order after the maker leaves. Account for the final use, interrupted job, cancellation, actual inventory and fallback. Review before widening the scope. |
| 4 · Outfit a crew | Test Armorer on a real duster and existing tailoring bench. Review equipment bills and the cold inscription separately. | A heat wave demonstrates the benefit. Outfit changes, modded gear, enchantment and reload preserve the item. |
| 5 · Service the perimeter | Tune a mini-turret and test native wear and standby power separately. | Verify actual fire, steel consumption, power, barrel work, CE ammunition, EMP and reinstallation. No custom gun required. |
| 6 · Support Biotech mechs | Add Battle Smith through optional availability. Test one lifter, constructoid, combat mech and recharger. | Compare shifts and native repair with the same mechanitor. Repeat Core-only class creation, presets, save and guide checks with Biotech absent. |
| 7 · Complete industry and progression | Review shared enchanting, potions, scrolls, wards, discovery and trade against the content test. Finish class levels, spell access, feedback and economic balance. | Each addition has a use in a classless colony. Each specialist passes an early, mature and late settlement trial and a field test. No unfinished selectable options. |
| 8 · Candidate | Integrate optional content that passed its own review. Run upgrade, localization, guide, performance and compatibility checks together. | Document actual results and gaps. Follow [release checks](CoreReleaseChecks.md) and [project workflow](../AGENTS.md) when Workshop-ready. |

### First playable review

**One order for ten units of ordinary medicine.** The installed RimWorld 1.7 definition for `MedicineIndustrial` specifies a drug lab, Medicine Production, Crafting 4, Intellectual 4, 700 base work and a bulk recipe. Check the resolved definitions with the actual mod list. Use the vanilla single recipe for the control. The proposed local alternative keeps the same bench, skill and research requirements. Start at double base work and measure the result.

| Route for ten units | Herbal medicine | Neutroamine | Cloth | Work before pawn modifiers |
| --- | ---: | ---: | ---: | ---: |
| Vanilla single bill repeated ten times | 10 | 10 | 30 | 7,000 |
| Local recipe, ordinary worker | 30 | 0 | 30 | 14,000 |
| Local recipe, general tuning | 30 | 0 | 30 | 12,320 plus setup |
| Local recipe, Alchemist extraction | 24 | 0 | 30 | 14,000 plus setup |

For the trial, setup costs 5 steel and 500 ticks. On six one-unit batches general tuning removes 20% of active processing work. Extraction instead saves one herbal medicine per batch. The final four run at full cost. With 24 herbal medicine the tuned colony can fill ten orders while the ordinary local route can fill eight. Keep vanilla medicine production preferable when trading is reliable. If local production undermines neutroamine scarcity or the Jug, adjust the cost or cut that recipe and test tuning on the standard bill.

Use the same worker for all local runs. Record work, trips and materials separately. Interrupt batch six and try a second lab. Verify that two herbal medicine cannot start the seventh batch. Test the native bulk bill separately and count benefit by actual products. Unsupported recipes remain unchanged.

Suspend replenishment, treat one patient, pack two units and sell seven. Resume and check the target count against the actual storage filters. Compare market value, medical selection, surgery, stacking and caravan use with vanilla output. All ten units must be interchangeable with ordinary medicine.

### Second playable review

**One heat wave.** Compare an existing duster before and after Armorer tuning on the same worker. Record safe hours outside, condition and the price of an alternative garment. Check removal, outfit switching and a second wearer. Repeat in an unclassed colony with ordinary apparel.

Separately test the [cold inscription proposal](ColonyMagic.md#proposed-playable-experiments) using an existing passive cooler, ordinary fuel and an existing compatible weapon. Prove a useful shared enchantment before creating any new placeable item. Keep the Guild's Frost Brand distinct. Check native temperature behavior, the existing equipment slots, temporary Magic Weapon, projectile ownership, rune extraction and conservation of remaining service.

### Optional roster work

Run this work alongside milestones 4–7 after checking the maintainer's current provider changes. Pick one ancestry with a distinctive daily-life trait and one legendary encounter with an observable countermeasure. Screen for duplication against [Ancestries](../Guides/Ancestries.md), [Bestiary](../Guides/Bestiary.md) and [external providers](../Guides/Compatibility.md) before naming them. For example, a heat-adapted worker could reduce demand for heat tuning, and a creature with a recognizable elemental warning could reward a prepared crew.

Keep creation, inheritance, equipment fit and faction tests in the ancestry review. Test body coverage, habitat, encounter cost, taming where applicable, loot and duplicate spawns in the creature review. Core owns shared compatibility and type rules. Optional packs own content. A rare drop may substitute for a local input. No recipe, Artificer feature or base test depends on either module. Plan add-on updates independently if their content is not ready.

## Balance trials

- **Match the colonies.** Replay one save with a skilled ordinary crew, the same crew with a general Artificer and the same crew with a specialist. Keep headcount, skill, passions, materials, distance, season and research equal. Include one run where the specialist sets up and leaves. Track work hours by role, setup, waiting, fuel, material costs, delivered output, incidents and player orders. Compare a Crafter with Arcana or Field Engineering to expose double counting.
- **Look for a changed decision.** A specialist should eliminate a real shortage, allow another assignment or save an otherwise risky trip. Start by looking for roughly one saved shift across a busy quadrum or a clear emergency outcome. Reject a setup that only looks good before including its upkeep. Keep a viable reason to choose the ordinary recipe even with a specialist available.
- **Test extremes.** Compare one bench with ten, several specialists on one target, short multiclass investments, level 20, high skill, injuries, work restrictions, power loss, missing materials, no haulers and an idle crowded map. Check that ordinary work remains competitive. Idle equipment should generate no repeated path searches.
- **Follow the money.** Compare the sale price with purchasing inputs and with selling them directly under the same trader and negotiator. Track silver per worker-hour, wealth before and after, raid impact, repair value and stockpiling. Include a caravan and a long no-trader stretch. Tune scarcity, time and use before adding hard caps.
- **Try to duplicate value.** Chain Creation, Fabricate, Wish, study, salvage, selling, repurchase, repair, disenchantment and dismantling. Include the Alchemy Jug, oil, pigments and both stones. Preserve normal paid spell benefits. Reject cost-free repeatable cycles, extra products, reset charges, repeated XP or bulk production of named rewards.

## Engineering and verification

| Area | Existing owner and first check |
| --- | --- |
| Save migration | [Progression.cs](../Source/Characters/Progression/Progression.cs) persists numeric class IDs. Append Artificer after Warlock. Current rank, training and specialization arrays, eligibility and the nonlegacy packet check assume twelve classes. Version the expanded writer, accept valid older shapes explicitly and validate against the source version before extending them. Test versions 1–5, malformed data, grants, mixed classes and two reloads. An old pawn must never silently return to level zero. |
| Class integration | Audit [ClassPaths](../Source/Characters/Progression/ClassPaths.cs) icon tables, [BuildPlanWindow](../Source/UI/BuildPlanWindow.cs) rank storage, [preset replay](../Source/Characters/Progression/BuildPlans.cs), class decisions, masks, art, training, vitality, wealth and class assignment. Test first class, later entry, partial preset, rebuild, XP pause and all level choices. No new hostile selection until an encounter review checks gear and ability use. |
| Casting | Review [preparation](../Source/Spells/Resources/SpellPreparation.cs), [slot contribution](../Source/Spells/Resources/SpellSlots.cs), catalog, ability score, spellbook, class timeline and existing spell routes. Verify rank boundaries, preparation overlap, Intelligence, recovery and a multiclass pawn with slots above its Artificer access. |
| Industry | Start with ordinary definitions and recipes. Use [Guild workshops](../Source/Guild/GuildWorkshops.cs) for item-preserving jobs and [Fabricate](../Source/Spells/Utility/IndustryMagic.cs) for normal bill ownership. Keep reusable industry rules independent of the Guild ledger. Agree a shared industry folder in [Core architecture](CoreArchitecture.md) before adding standalone systems. Leave reward eligibility, equipment storage and hit resolution with their existing owners. |
| Job safety | Run actual pawn work. Test forbidden, reserved, unreachable, stolen or destroyed ingredients, competing jobs, two workers, bills suspended or deleted, a full stockpile, one interrupted last use and reload before and after commitment. Check object identity, stack conservation, bill counters, XP and the entire game log. |
| Interface | Show the ordinary result, specialist difference, costs and next fallback on the selected object and relevant bill. Use the same values in the command, preview, job report, stats, class sheet, planner, active effects, settings and item catalog. Design distinct icons for normal, tuned, exhausted and waiting. Pair visible work with one appropriate cue. Avoid sound spam and status text over every batch. |
| Language and guides | Deliver English and Simplified Chinese together. Test placeholders, names, units and plural cases on both screens. Review both Guide.xml files and [chapter order](../Source/UI/Guide.cs). Flag the drug lab, tuning, outfitting, turret, mech and caravan steps to the guide owner. Leave public guides and publishing copy with their owners. |

### Completion checks for each change

1. Read [Core architecture](CoreArchitecture.md) and [recurring failures](GameplayReview.md). Add focused job, migration and specialization probes. Update affected generated inventories. Replace current twelve-class assertions with explicit old-save and expanded-roster expectations. Keep all prior behavioral checks.
2. Run player and smoke builds, then applicable [assembly checks](../Tests/Check.ps1), [progression](../Tests/Progression.ps1), [preparation](../Tests/Preparation.ps1) and [localization](../Tests/Localization.ps1) in fresh processes. Exercise real work, group presets, Guild jobs, settlement and reload on copies. The industry and tuning probes are new work to build.
3. Run the guide smoke test with `-rrguide` on an isolated autostart colony, then with Simplified Chinese preferences and `-rrchinese`. Inspect the screenshots, loaded-language sentinel and `guide.txt`. Repeat Core alone and with the optional chapters. Inspect real bills, medicine selection, research, class pages and gear in both languages at small resolution.
4. Test Core and Harmony alone, then relevant DLC, each optional module, both together, Biotech with Core alone, representative modded gear and Combat Extended on a compatible fixture. Compare simulation, allocation, retained memory and rendered frame time independently. Keep work on active objects and jobs. Record any untested path and a reproducible check for each new failure pattern.
5. For the first review, bring the ten-unit medicine ledger, the interrupted last batch, before-and-after screenshots and the no-Artificer result. Decide whether to keep the tuning design before expanding to the remaining branches.
