# Phase 3 development plan

**Planning draft for review, before implementation** · [Roadmap](Compatibility.md#core-roadmap) · [Colony magic](ColonyMagic.md) · [Equipment and tools](MagicItems.md)

## The colony test

The pharmacist is out of neutroamine. A caravan is three days late. There are herbs in the fields, six wounded people in the barracks and one working drug lab. What would an Alchemist do about it?

Let the Alchemist set up a still that makes better use of local crops. Let the colony's usual drug maker run the next shift. The player can send the Alchemist out with tomorrow's caravan and come home to a stocked hospital. On a different map with reliable imports but almost no farmland the same player might invest in a field dispensary instead.

That is the standard for this class. The player should be able to name a shortage, a job or a hazard the specialist helped solve and point to the thing in the colony that did it. Measure the benefit over a 15-day quadrum, including setup, hauling and interruptions.

[Industry](#what-the-player-builds) · [Class progression](#base-class-progression) · [Specialists](#six-specialist-designs-to-prototype) · [Build order](#build-order-and-exit-tests) · [Balance](#balance-trials) · [Engineering](#engineering-and-verification)

### Scope and ownership

- **Phase 3** owns colony research, production, magical equipment, infrastructure, trade, the Artificer base class and its specializations. It also includes the optional ancestry and legendary creature work carried over from Phase 4.
- **Core maintenance** owns additions to the [existing classes](SubclassBacklog.md#legacy-candidates). Coordinate changes to shared class tables, save formats and generated inventories. Their release schedule is independent.
- **Core alone** must support the full industry loop with every pawn unclassed, violent quests disabled, no DLC and no optional providers. Use RimWorld skills, research, construction, bills, work priorities, medical care, outfits, storage, caravans and trade. A disabled work type stays disabled.
- The player-facing examples below are proposals. Costs, thresholds, spell choices, specialist order and optional content picks are tuning decisions for prototypes. Existing Guild gear, saves, class choices and earned rewards are compatibility obligations.

## What the player builds

| Need | Ordinary colony | What the Artificer changes | What still costs something |
| --- | --- | --- | --- |
| Keep medicine in stock | Research distillation, configure a drug lab bill, haul doses to the infirmary or pack them for travel | Set up a local supply line or stretch a limited batch across a ward | Crops, drug maker time, real medicine and an available doctor |
| Survive a heat wave | Insulate a room, install a cold rune and supply charges | Tune the installation to coast through a delivery gap | Heat leakage, room size, upkeep and the rune committed to the pantry |
| Outfit a work crew | Sew clothing, inscribe runes and repair worn gear | Fit equipment to a job and reduce time workers spend off duty | The actual garment, tailoring skill, repair stock and work time |
| Protect an entrance | Build a warning ward or short-range projector, set its area and replenish it | Let the same installation cover an industrial hazard as well as an approach | Placement, stored charges and a real choice about reserves |
| Supply an expedition | Copy a scroll, pack medicine and plan provisions in the caravan dialog | Prepare equipment and route information that survive separation from their maker | Packing mass, expiry where shown, travel time and destination |
| Make a living | Buy scarce reagents or sell finished goods through ordinary traders | Specialize a workshop for local bottlenecks and reliable deliveries | Trade margins, labor and stockpile wealth |

### Research and material flow

1. **Basic inscriptions.** Start at ordinary research and a low-tech work site. Prototype an unpowered route to a charge, a simple ward and a cooling installation. A tribal colony can make progress before it owns a powered lab. Check the availability of every ingredient at the intended tech stage.
2. **Independent branches.** Distillation uses the drug lab and its normal prerequisites. Runework opens a bench for reusable inscriptions and servicing equipment. Scribing starts with a desk and a small list of explicit single-use effects. Applied wards extend basic inscriptions into refrigeration, crop protection and defense. Unlock each branch by normal research. Show prerequisites in the research tree.
3. **Field discoveries.** A trader, ruin or Guild expedition can supply one set of notes. Select the notes to study them for progress on one eligible project or sell them. Preview the project and progress. Reserve the actual notes and consume once on successful study. Recheck a changed or finished project. Leave named rewards and the one-item claim intact. Start with notes before risking a player's unique relic.
4. **Local inputs.** Start with herbs, cloth, steel, wood, components and existing trade goods. Introduce a shared crafted charge only where two devices use it. Give every recurring input a non-quest source. Put alternate inputs on separate, clearly named bills so the player controls what can be spent.
5. **Distribution.** Use normal stack limits, storage filters, bill counts, allowed areas, carry mass and market value. Let traders buy appropriate stock and sell inputs. Keep common products stackable across makers. Show recipe and source on the info card. Keep creator history on individual equipment. Avoid a new currency, inventory or shop interface.

Research teaches the colony a method. Class levels teach the pawn. A Wizard keeps learned spells when the colony has no bench. A high-level Artificer still needs the researched method, materials and a capable worker. Never consume a prepared spell or a slot in a standing bill.

## The Artificer's working day

### Make a lasting improvement

The main class feature is **tuning a particular piece of equipment or installation**. A good crafter already makes things faster. An Artificer can also change how the next shift works. Anyone qualified can build, operate, refuel, repair, pack and sell the underlying device. Only the extra setup and personal class techniques depend on Artificer training. Each device must justify its cost in a colony that never hires one.

1. The player selects a supported bench, installed device or piece of gear. Its normal functions work immediately. A **Tune** order previews the specialist effect, materials, work, eligible workers, remaining uses and the ordinary fallback. For a bench the player can also reach the order from the relevant bill.
2. Choose an available Artificer or allow the next qualified one under Crafting. Use normal hauling, reservations, pathing and work restrictions. The worker brings supplies and spends time at the target. Recheck class rank, target identity, map, chosen mode and material. Commit once at completion. Cancelling leaves the old setup and all unspent supplies recoverable.
3. The improvement lives on the actual target. A shift worker can benefit without a class. One setup per target, one applicable benefit per operation. Show which one applies. A second specialist can replace it after a cost preview. Never stack a queue of bonuses on a single batch.
4. Spend uses on a **successful relevant operation**. Examples include completing a local distillation, delivering a repair or extinguishing a real fire. Opening a menu, pausing a bill, cancelling a haul and firing at an invalid target cost nothing. A running device measures delivered service in its own units. A dormant device waits.
5. When the improvement runs out, keep ordinary work going at its ordinary cost. Check affordability before starting. Never take extra ingredients from an existing job. A colony can enable **Maintain tuning** once per target, set a reserve floor for its supplies and leave it off by default. A missing specialist creates no repeated failed jobs or alerts.

**First tuning trial.** Spend 5 steel and 500 ticks of skilled setup for six applicable batches. Show “Local distillation · 4 batches left · next batch saves 1 herb” on the lab. These values start the test. Compare the six herbs saved with setup, hauling, extra land and work. If keeping it running takes daily player orders, redesign the maintenance rule.

**A decision for a generalist.** On an ordinary inscription bench, a cutting fixture can reduce active engraving work by a trial 20% on six jobs. It helps a colony that has steel but too few hands. A regulator on a pantry can instead deliver a trial 20% more cooling per charge at the same peak rate, helping a colony short of fuel. Spend the same setup stock on either. Record whether players change their choice when the bottleneck moves. An Alchemist can still choose the ordinary fixture. On a drug lab, compare a time-saving fixture with the specialist's herb-saving still using the same bill.

**Ownership.** Completed work stays useful through sleep, death, a rebuild, caravan travel and map separation. Store the effect and remaining service on the object, with no live dependency on its maker. Packing, transfer or trade preserves remaining service without refreshing it. Clear colony-specific work orders when ownership changes. Destruction ends the benefit. Dismantling cannot yield a second consumable or return spent charges. A temporary adjustment never becomes a recoverable third rune slot. For a masterwork, count the installed fixture against a stable maker record. Retiring or replacing it disables future renewals while preserving paid service. Selling it cannot grant the buyer unlimited refills.

**Worker handoff.** For a discounted recipe, reserve one use when ingredient selection commits to the reduced cost. Bind that reservation to the actual job or unfinished product. Other workers see only unreserved uses. Block changing settings that would invalidate committed work. Resume or cancel cleanly after reload. Prototype this with one bench and no unfinished product first. If native ingredient accounting cannot guarantee the preview, apply the saving as measured processing work on that recipe until the accounting is safe. Never refund ingredients by spawning goods.

### Base class progression

Use the existing 20-level framework. Propose an Intelligence-based prepared half-caster, d8 vitality and a choice from Arcana, Field Engineering, Medicine and Scholarship. Test Intelligence and Constitution saves against the current class model. Apply class features by Artificer rank. Keep total-level proficiency, work XP limits, ordinary skill gains, feat choices, epic boon and both vitality settings.

| Artificer level | Proposed decision or benefit | Proof in play |
| --- | --- | --- |
| 1 | **Practical magic.** Two utility cantrips and a prepared list. A small field patch uses cloth or steel to restore a little durability to one damaged carried or loose item. | A new arrival can help before research. Repair stays below a temporary field ceiling and never improves quality or removes taint. |
| 2 | **Workshop tuning.** First general choices are a fixture that cuts active work on repeated inscription bills or a regulator that stretches one installation's charge. | A different pawn can run the next shift. Neither choice affects unrelated recipes. |
| 3 | **Specialization.** Choose a discipline and its first signature setup. | The first benefit works at a modest colony stage. No late-game material or Guild victory needed. |
| 4, 8, 12, 16, 19 | Existing improvements, feats and epic progression. | Manual and saved builds give identical choices and point totals. |
| 5 | **Field service.** The discipline gains a portable application. Use a carried item or a prepared device. | Packing for a specific threat changes the outcome at a remote site. |
| 6–8 | **Teach the shift.** At 6, allow a qualified ordinary worker to renew an existing setup once from a pre-made service kit. At 7, offer a reactive protective spell or tool for emergencies. | A specialist can go on a long trip. A renewal cannot itself create another kit or new tuning. |
| 9–11 | At 9 add the discipline's second installation or mode. At 10 increase service between visits. At 11 test a single prepared utility effect in a reusable carrier. | The player chooses an investment. The carrier holds one paid effect, discharges once and then needs refilling. |
| 13–15 | At 13 open rank 4 utility magic. At 14 let a specialist locally refit an installed device without scrapping it. At 15 add the discipline's advanced project. | Refit keeps wear and paid charge. The project solves a colony-scale problem at a measurable cost. |
| 17–20 | Rank 5 utility magic at 17. At 18 make long service runs practical on remote maps. At 20 prototype a masterwork fixture that sustains one chosen setup through ordinary paid maintenance. | A late colony can export expertise to one outpost. Keep one fixture per qualifying maker, prevent rebuild duplication and leave existing work safe if the maker disappears. |

Use the current half-caster preparation and rounded-up shared slot contribution as the first comparison. Test ranks 1–5 at class levels 1, 5, 9, 13 and 17. Start the spell review with utility, repair, protection and control, including Light, Grease, Cure Wounds, Aid, Glyph of Warding, Fabricate and Creation. Check actual catalog access and avoid duplicating benefits of the same name. Use the existing targeting, warmup, payment, concentration and recovery paths. Keep combat viable through equipment, control, rescue and prepared tools. Measure a real raid and a remote expedition before deciding about Extra Attack or damage bonuses.

Class XP comes from the existing work and adventure systems. Check that actual tuning and production jobs qualify. A running machine, a subordinate using the setup, a traded item or a cancelled job grants the maker no extra XP.

## Six specialist designs to prototype

Each discipline should answer a different question during a quiet week. The six concepts are a development order for testing. Decide the release roster from the results.

### Alchemist · How long can we keep treating people if trade stops?

- **Ordinary route.** A drug maker brews a medicinal draught at a drug lab. A doctor spends one permitted dose in ordinary tending. A merchant can sell it. A caravan can take it. A local herbal bill and an imported ingredient bill both produce the same item.
- **Level 3.** Fit the still for local distillation. A worker can meet the same target count with fewer herbs. Start with four herbs per dose versus three when tuned. Use a separate pilot bill of one herb and one neutroamine for an import-heavy colony. Keep the ordinary herbal medicine option attractive by measuring actual treatment quality and hours per patient.
- **Level 5.** Pack a field dispensary for a mobile doctor. Spend a real dose to treat a casualty at a remote site with less time exposed. Respect medical care, reservations and tending limits. No unattended spending of a rare vial.
- **Levels 9 and 15.** Try a second still mode for processing a large harvest in one work session. Then test a hospital dispensary that lets a doctor collect supplies for several eligible beds in one trip. Return unused doses when interrupted. Keep the patients, care rules and tending jobs separate. A colony with herbs to spare may prefer to save its only surgeon's walking time.
- **Prove it.** Compare a poor harvest, a raid with six patients and a caravan delayed three days. Count doses, field labor, doctor walking time, unattended bleeding and spoiled or stranded supplies. Check the Alchemy Jug's normal shared cooldown and the Healer feat.

### Armorer · Who can keep working through the heat wave?

- **Ordinary route.** Make a duster, add a heat lining or inscribe a compatible rune, then use outfits and storage to distribute it. A paid workbench repair restores durability. Existing Mending and Cleansing Stones retain their uses.
- **Level 3.** Fit a removable work lining to an existing garment. A tuned lining can vent while the wearer works outdoors and insulate during the cold night. Compare against an ordinary single-climate lining. Change at temperature thresholds with hysteresis. Count a service interval only during actual protection.
- **Level 5.** Carry a patch kit to stabilize a damaged piece on its wearer in the field. Briefly occupy both workers and consume the patch only on success. Preserve drafted state and never force an equipment swap.
- **Levels 9 and 15.** Fit a load-bearing harness that helps hauling while worn. Then test a fitting rack where a crew can service work clothes between shifts under an ordinary bill. Follow outfit rules and individually reserved pieces. Never strip a sleeping pawn.
- **Prove it.** Count safe work hours, hauling trips, replacement cloth and time without protection. Transfer the same coat between two pawns. Test modded armor, Combat Extended weight and a heat rune. Apply each protection once and keep both enchantment slots intact.

### Artillerist · Can a defense installation save the harvest?

- **Ordinary route.** Build a charged projector beside a storehouse. Place a visible cone over the loading bay and choose a suppression pulse for fire or an alarm for intruders. Supply it through normal refueling.
- **Level 3.** Tune a dual-purpose projector. Set a reserve for defense and let spare charge suppress spreading embers over the chosen area. The player decides how much protection a fire may borrow.
- **Level 5.** Pack a short-range projector for a breach or retreat. Choose one directed shove or fire-suppression pulse. Show affected cells, allies and obstructions before committing.
- **Levels 9 and 15.** Add a controlled quarry mode for designated natural rock, with roof and bystander vetoes. Then coordinate overlapping projectors so the nearest eligible unit answers and the next waits for a surviving threat. Never fire automatically at a friendly or through a wall.
- **Prove it.** Start a barn fire immediately before a raid. Count burned tiles, saved labor, charge remaining and duplicate triggers. Compare firefoam and vanilla defenses. Test unsafe mining under a roof and overlapping zones after reload.

### Battle Smith · How do we get a damaged colony working again?

- **Ordinary route.** Build repair stock, stage it near damaged infrastructure and let workers handle repairs. Preserve the existing field repair rules for supported constructs.
- **Level 3.** Tune a workshop helper to ferry the materials a repairer actually needs. Start with a small clockwork porter serving one designated repair area. The colonist still does the skilled work. Use a physical inventory and normal reservations.
- **Level 5.** Bring the helper to a site. Assign it to recover dropped equipment or shield a worker while a repair finishes. It cannot guard and haul simultaneously.
- **Levels 9 and 15.** Add a field repair cradle for damaged constructs. Then prototype an emergency work order that stages supplies for breached doors, cooling and hospital infrastructure in the player's chosen order. Show the next target and materials.
- **Prove it.** Measure hours to restore a workshop after a raid against a good builder with a normal hauler. Draft the owner mid-job, destroy the helper, split a caravan and reload with cargo aboard. Return materials exactly once. Reuse [companion ownership](Companions.md) and [construct repairs](../Guides/Companions.md#field-repairs) where compatible.

### Cartographer · Can the next supply run avoid last week's losses?

- **Ordinary route.** Use the existing route planner, food estimate, caravan packing and Guild map information. A scribe can prepare a chart of a known route using local materials.
- **Level 3.** Survey a route the colony has actually traveled. Annotate a chart with observed delays, forage and a suggested supply margin. Display the estimate beside the ordinary trip information. Let a second caravan leader spend the annotation to avoid part of a known rough stretch. Try it on a short local trade run.
- **Level 5.** Carry a field survey kit. At a visited site, mark a safe staging area and the known exit for the returning party. Respect fog and discovered hazards. Record where the pack animals and supplies were left.
- **Levels 9 and 15.** Add a reusable atlas for two alternate routes, with a weather-sensitive recommendation at departure. Then support a stocked waystation on a player-controlled map. Count actual delivery or retrieval of supplies. Never teleport stock.
- **Prove it.** Run the same caravan twice with matched weather and loads. Compare food packed, hours lost, effective travel and trips saved. Reroute, split the caravan, close a portal and remove a destination. A chart cannot reveal a hidden site, create a second route bonus or change Guild deadlines.

### Reanimator · Can we bring someone home after a disaster?

- **Ordinary route.** Make a preservation wrap for a recovered body and transport it through normal hauling. Slow physical decay for a paid interval. The resurrection clock still runs. Keep a non-corpse use for the same cold supplies.
- **Level 3.** Tune a mortuary cradle to preserve multiple arrivals in sequence, spending coolant only while occupied. Prioritize explicitly selected bodies and show physical decay separately from remaining revival eligibility.
- **Level 5.** Send an articulated rescue litter to recover a downed ally or an explicitly designated body from an exposed area. A real worker must load it. Use ordinary rescue, bed assignment and corpse ownership rules.
- **Levels 9 and 15.** Prototype a short-lived animated laborer for dangerous cleanup, then a recovery station for preserving a body during evacuation. Make corpse use an explicit opt-in order with inspectable consequences. Provide a constructed alternative for colonies that refuse it. No autonomous use of people, graves, quest bodies or reserved remains.
- **Prove it.** Run a recovery on a summer map. Verify identity, implants, decay, medical eligibility, burial, interruption and loss of power. Check [Gentle Repose and revival](../Guides/Healing.md), Animate Dead, the Guild lich and optional ideology reactions. Never reset death time, revive automatically or create a duplicate pawn.

## Build order and exit tests

Work through small playable changes. Each milestone ends with a save that can start the next one, an ordinary-worker comparison, screenshots of the changed controls in both languages and a note of any remaining gaps. A milestone can be split across development commits. It does not imply a Workshop release.

| Order | Deliverable | Ready to move on when |
| --- | --- | --- |
| 0 · Establish the baseline | Copy an untouched v0.5.0 colony, an early settlement and a populated workshop into isolated profiles. Record the current medicine chain, class packet, Guild settlement, item and build plan. | Caravan and portal returns pay XP and the selected reward once through reload. Recover a rune, check both slots and keep a loaded modded weapon intact. Reproduce and escalate any existing loss before extending that path. |
| 1 · Brew and deliver | Build basic research, local and imported recipes and one stackable potion. Use a normal drug lab bill with a target count. Test the whole chain below without classes. | A real worker brews it, a second hauls it, a doctor uses one, a caravan packs another and a trader buys the surplus. Reload mid-job. No notes, Guild access or class required. |
| 2 · Make room for a thirteenth class | Extend the class save contract, planner, slots, UI and tests together. Add the base Artificer and an Alchemist test path. Exercise a complete level plan before committing to higher-tier effects. | Old versions load twice with unchanged characters. A new Artificer can earn levels at work, prepare spells, multiclass, reload and follow a preset. No selectable empty specializations in player builds. |
| 3 · Run a second shift | Add tuning, the first general fixture and Alchemist distillation. Use an ordinary drug maker for every tuned batch. Implement the early portable benefit and first renewal. | A second worker can finish the order after the Alchemist departs. Compare identical production orders. The last use, replacement, cancellation and automatic fallback all conserve inputs. Review this milestone before widening the recipe catalog. |
| 4 · Choose between gear and the pantry | Add basic charge production, one reusable cold inscription, a small cooling installation and a workbench order for compatible gear. Develop Armorer fitting and repair. | A classless colony survives a heat wave with enough insulation and supplies. A worker can recover and reassign the rune without resetting it. A specialist puts more hours of protection into the same supply budget. |
| 5 · Supply the perimeter | Add the first scroll, warning ward and projector. Develop Artillerist. Add a repair depot and Battle Smith only after the ordinary repair job is reliable. | A fire, raid and repair shift can occur back to back. Check real charge payments, overlap, cover, helper loss, hauling conflicts and repair stock. The controls make competing priorities clear. |
| 6 · Bring the workshop into the field | Build ordinary charts and preservation supplies. Prototype Cartographer and Reanimator separately. Finish trader supply, alternate research notes, caravan use and useful field tools. | Repeat a trade route and evacuate a casualty with and without a specialist. Split, merge and return through both travel paths. Preserve world time, ownership, inventory and quest state. |
| 7 · Complete progression and tune the economy | Finish the supported disciplines through level 20, spell access, art, sound, class and item descriptions. Review every recipe against existing spells and Guild rewards. | Each released discipline passes an early, mature and late colony trial plus an expedition. Every selectable level feature has an implemented outcome and test. Compare wealth, labor, combat and trade across a quadrum. |
| 8 · Candidate | Integrate optional content that passed its own review. Run the upgrade, localization, guide, performance and compatibility checks on the combined candidate. | Document actual results, remaining risks and deferred designs. Follow [release checks](CoreReleaseChecks.md) and [project workflow](../AGENTS.md) when Workshop-ready. |

### First playable review

**Start with a hospital order for ten doses.** Give a classless crew a researched drug lab, a drug maker, a stockpile near the beds and enough herbs. For the pilot use a stackable, one-treatment medicinal draught with a clear niche. Test a lower quality cap than industrial medicine in exchange for lower packing mass and faster field tending. Keep it available to any qualified doctor. Verify the live medicine selector, patient policies, surgery eligibility and caravan tending before settling on its medical category. Prevent an undesired automatic choice for surgery. Drop the speed advantage if it requires changing unrelated treatment jobs.

| Same ten doses | Herbs | Neutroamine | Setup | What the test isolates |
| --- | ---: | ---: | --- | --- |
| Local bill | 40 | 0 | None | Can local farming support the ward? |
| Imported bill | 10 | 10 | None | Are the land savings worth the trade cost? |
| Local bill with a general fixture | 40 | 0 | 5 steel and 500 work ticks | Six batches at 80% of the usual processing work, then four at full cost |
| Local bill with one Alchemist visit | 34 | 0 | 5 steel and 500 work ticks | Six improved batches followed by four ordinary batches, with no renewal |

Use one dose per batch. Keep the same worker and recipe for all local runs. The fixture saves 1.2 batches of processing time. At 500 setup ticks it breaks even near 417 ticks of ordinary work per batch before hauling. The still lets a colony with 34 herbs fill all ten orders where an ordinary lab could fill eight. Record the initial stock, each reservation, completed output, remaining ingredients and time to delivery. Interrupt on batch six in a separate run. With exactly three herbs, no service left and no import bill enabled, the order must wait for the fourth herb. Repeat at a second lab with the same worker to prove the improvement belongs to the first lab.

Treat one patient, pack two doses and trade the other seven. Suspend the target-count bill while reconciling those ten. Resume it and verify replenishment according to the actual storage and counting filters. Compare those results with herbal and industrial medicine used on equivalent wounds. If the potion only outsells existing medicine or is always the correct treatment, change its purpose or costs before adding more potions.

### Second playable review

**One inscription, two uses.** Put two equally insulated small rooms in the same heat wave. Compare an unpowered pantry with a charged cold rune, an ordinary cooler under power and a pantry with no cooling. Repeat with an open door and a larger room. Record temperatures, spoilage, charge consumed, worker trips and power. Display the heat removal ceiling and actual charge. No heat removal means no paid cooling. A depleted rune cannot cool indefinitely.

Move that same inscription to a compatible weapon. Use a modest craftable cold effect with the existing special slot and hit pipeline. Preserve the identity and scarcity of the Guild's Frost Brand. Keep physical enhancement separate. Test the temporary Magic Weapon spell, striking in melee, projectile launch before a weapon swap and resistance after armor. Extract through the existing paid scroll path. Check the remaining charge on reinstallation. Installation and extraction must never leave both a loose rune and a live binding. Leave class-specific attunement for a separate decision after the ordinary equipment path works.

**First scroll.** Try a portable light for an expedition. A scribe uses a bill and materials. Any capable pawn can read the scroll on a valid map cell. Preview range and duration. A cancelled or obstructed use keeps the scroll. A committed use pays one item, starts one bounded light and spends no character slot. Compare with a torch and the Light spell. Verify darkness, expiry and cleanup after the map closes. Expand only to effects with explicit safe release and ownership rules.

### Optional roster work

Run this work alongside milestones 4–7 after checking the maintainer's current provider changes. Pick one ancestry with a distinctive daily-life trait and one legendary encounter with an observable countermeasure. Screen for duplication against [Ancestries](../Guides/Ancestries.md), [Bestiary](../Guides/Bestiary.md) and [external providers](../Guides/Compatibility.md) before naming them. For example, a heat-adapted worker could reduce demand for hot-weather fittings, and a creature with a recognizable elemental warning could reward a prepared crew.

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
| Language and guides | Deliver English and Simplified Chinese together. Test placeholders, names, units and plural cases on both screens. Review both Guide.xml files and [chapter order](../Source/UI/Guide.cs). Flag the drug lab, tuning, outfitting, recovery and caravan steps to the guide owner. Leave public guides and publishing copy with their owners. |

### Completion checks for each change

1. Read [Core architecture](CoreArchitecture.md) and [recurring failures](GameplayReview.md). Add focused job, migration and specialization probes. Update affected generated inventories. Replace current twelve-class assertions with explicit old-save and expanded-roster expectations. Keep all prior behavioral checks.
2. Run player and smoke builds, then applicable [assembly checks](../Tests/Check.ps1), [progression](../Tests/Progression.ps1), [preparation](../Tests/Preparation.ps1) and [localization](../Tests/Localization.ps1) in fresh processes. Exercise real work, group presets, Guild jobs, settlement and reload on copies. The industry and tuning probes are new work to build.
3. Run the guide smoke test with `-rrguide` on an isolated autostart colony, then with Simplified Chinese preferences and `-rrchinese`. Inspect the screenshots, loaded-language sentinel and `guide.txt`. Repeat Core alone and with the optional chapters. Inspect real bills, medicine selection, research, class pages and gear in both languages at small resolution.
4. Test Core and Harmony alone, then relevant DLC, each optional module, both together, representative modded gear and Combat Extended on a compatible fixture. Compare simulation, allocation, retained memory and rendered frame time independently. Keep work on active objects and jobs. Record any untested path and a reproducible check for each new failure pattern.
5. For the first review, bring the ten-dose ledger, the interrupted last batch, before-and-after screenshots and the no-Artificer result. Decide whether to keep the tuning design before expanding to the remaining branches.
