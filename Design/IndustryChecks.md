# Industry and Artificer checks

[Core ownership](CoreArchitecture.md) · [Guild settlement](GuildQuests.md) · [Equipment checks](MagicItems.md#regression-sequence)

Use the loaded [recipes](../Defs/RimRealms_IndustryBills.xml), [service eligibility](../Source/Industry/ServiceModes.cs) and [tuning rules](../Source/Industry/Tuning.cs) for current costs and effects. Core owns production independently of classes, quests and DLC. Keep optional definitions conditional and use stable IDs for discoveries, classes, specializations and job targets.

## Smoke profiles

- Run `-rrgoodberry` with two awake colonists including a doctor on a pre-Goodberry save. Repeat with Chinese preferences and `-rrchinese`. Inspect `goodberry.txt`, `Drafted.png` and `Items.png`. A rank 1 cast creates ten berries. Right-click pickup at home allows up to 30 combat items combined. Check the drafted counts, one raw berry per use, 0.8 nutrition and one point of healing under the usual body scaling. Check feeding an ally and using a healing potion afterward. Cooking should retain the food value of the ingredient without granting the healing effect.

- Build with `Build.ps1 -Smoke`. Use an isolated copy of the game with a disposable early colony, an empty discovery ledger and at least two available crafters. Run `-rrindustry`. It changes the colony, advances time and writes `industry.txt`, `Research.png`, `spell-inventory.tsv` and `Saves/IndustryCheckpoint.rws`. The fixture also writes Orders.png and Adjustments.png. Run the checkpoint in a fresh process with `-rrindustry -rrindustryload`. The probe manipulates quest stages to isolate claim behavior. It does not complete every quest.
- Repeat with Biotech and Anomaly installed. Run `-rrguide` in both languages, including Chinese preferences with `-rrchinese`, with and without optional providers. Check the chapter search, screenshots, research details and full logs. Use the full-content spell inventory when regenerating the AV ledgers.
- Run Localization, Progression, Preparation, Check and ClassGuide with its VerifyOnly switch. Rebuild the player assembly without smoke switches.
- With Combat Extended (CE), use `-rrindustry -rrreload` on a fresh CE colony. The probe compares the same pawn reloading the same assault rifle twice. A completed, accelerated magazine must consume exactly one use. This is a separate test from the vanilla projectile fixture.

## Colony checks

- **Start without classes.** Enable Harmony and Core alone with violent quests off. Research Medicine production, produce ordinary medicine from herbs, then make and use a potion, a scroll and a workshop rune. Check bill priorities, ingredient filters, quality, skills, hauling, storage, suspension and target counts. Compare ordinary medicine with the vanilla single and bulk recipes through treatment, travel and sale.
- **Recover a recipe.** Study a component stack, worn equipment and a packed Jug. Each discovery must preserve the example and unlock only its own research. Reload, finish the project and fund each copy separately. Repeat for every sample with no visiting traders. Test the seven-day [supply order](../Source/Industry/SupplyOrder.cs) across a board replacement, a blocked pickup and a second collection attempt. Test trader purchases and sales independently.
- **Interrupt work.** Use two workers and two benches. Cancel or reload before and after commitment, interrupt the last service use, remove a reserved ingredient, suspend or delete a bill and fill the stockpile. Check the target ID, product and ingredient counts, XP, service balance and next ordinary job. Try an absent maker, paid coworker renewal, refit, sale, replacement and a reassigned masterwork.
- **Exercise the controls.** Inspect the research tree, study, missing samples, board pickup, carrier orders, wearer commands, tuning comparisons and specialist orders in English and Simplified Chinese. Include short supplies, incompatible objects, cancellation and stale selections. Verify the optional actions disappear without their dependencies.

## Character and equipment checks

1. Compare manual advancement, plans, automatic choices and multiclass entry through level 20. Check a saved Battle Smith plan without Biotech on a disposable fixture. Keep its ID and pause before spending XP on an unavailable choice. Test restoration with Biotech. Avoid removing DLC from a live save containing its objects.
2. Run real work shifts for Alchemist hospital priority, Armorer fitting and repair, Artillerist multi-turret service and Battle Smith servicing a charging mech. Test the Anomaly pack, blocked deployment, dismissal and expiry. Check mech control loss, replacement and a real relay attack. Forced jobs alone cannot establish autonomous work priority.
3. Try the same rescue with each specialist and a classless ally. Compare manual, automated and applicable hostile decisions. Test reaction competition for the last charge, spell storage and release by another wearer, creator death and a reload during a volley. Check one payment and one effect per eligible event.
4. Compare plain, enhanced, special and doubly enchanted weapons with and without tuning. An adjustment consumes neither rune slot and grants no magical status. Swap weapons mid-flight and reload. Include aim cancellation, a final burst, shotgun pellets, a complete deflection, an empty magazine and CE reload. Keep unsupported providers on their native paths.
5. Measure fuel, actual network output and battery dispatch under sustained load. Include multiple connected batteries, disconnection, a short circuit and a saved outage. Check the reserve floor, release and expiry. Run a two-hour hydroponics outage. Track rot, lamp power, growth and remaining service separately.

## Balance trials

Replay one colony for a quadrum with the same headcount, skills, season, distances, bills and materials. Compare an ordinary crew, a general Artificer, a specialist and one who leaves after setup. Start with ten medicine, a heat wave and a powered greenhouse. Record setup, hauling, waiting, worker hours, energy, materials, delivered output, maintenance and player orders. Identify an actual shortage avoided or a worker freed for other work.

Compare production, selling inputs directly, [expedition rewards](GuildQuests.md#repeatable-contracts-and-loot) and buying from the same trader. Track wealth, raid pressure and silver per worker-hour. Try repeated study, crafting, Creation, Fabricate, Wish, repair, disenchantment, sale and salvage. Check for free repeatable value, restored charges, duplicated relics and repeated XP. Record untested combinations and distinguish controlled probe results from observed play.
