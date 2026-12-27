# Getting a missed Guild reward

**Phase 3 design proposal · no gameplay changes yet** · [Current Guild](GuildQuests.md#contracts) · [Proposed rewards](MagicIndustry.md#proposed-contracts) · [Research and bills](MagicIndustry.md#discovery-projects)

**I took the +2 rune from The Ash Archivist. Where do I get Flame Tongue?** Keep the +2. Open **Dungeon maps → Choose a find → Flame Tongue rune**. The board marks the west chest of a volcanic cavern. Bring its rune home and choose **Study**. If the party would rather leave the hauling to the Guild, accept **The missing dispatch** for Flame Tongue at 10 reputation. A peaceful colony can instead **Order supplies** for 1,875 silver at the trial price. None of these routes reopens the Archivist.

For a second Flame Tongue, study one arcane component, finish Rune binding and Arcane assembly, then Lasting runes and Flame binding with their normal prerequisites. Study leaves both examples intact. At a smithy a Crafting 10 worker spends **two** components in total, 25 plasteel, 40 chemfuel, 15 gold, 90 silver and 8,000 work. One successful salvage job supplies both components, including the one studied. The first rune can already be on a sword.

## What the player can target

Today the [ledger](../Source/Guild/GuildLedger.cs) closes nine named contracts on success or failure. Road patrol repeats for silver. The [dungeon](../Source/Creatures/GuildCrypt.cs) draws two side prizes and a rune, with a possible mimic in the east. There is no study system yet. The following choices apply to **new Phase 3 offers and leads**. Existing promises stand.

Show all seven rows in the board's **Magic items** catalog and link to them from locked research. Give each row its effect, study status, other prerequisites, recipe cost and next available sources. Show closed named jobs as history. A source button opens the matching preview without accepting anything. A lost, sold, spent or traded example can be sought again immediately subject to the ordinary source timers. Finding, claiming or owning one never marks it studied.

| Study one | Project | Named opportunities under the new payouts | Repeatable contract payout | Chosen dungeon find and layout |
| --- | --- | --- | --- | --- |
| Arcane component | Arcane assembly | Hollow howl, Greymaw, forge, spore ledger | Patrol ×1 or salvage ×2 | 2 components · Foundry |
| Bag of Holding | Expanded storage | Fallen Champion, Under the ice | Dispatch ×1 | 1 bag · Gatehouse |
| Cold Resistance rune | Protective weaving | Under the ice | Dispatch ×1 | 1 loose rune · Ice cave |
| Alchemy Jug | Everlasting alchemy | Fallen Champion, second funeral | Dispatch ×1 | 1 packed Jug · Toxic grotto |
| Flame Tongue rune | Flame binding | Ash Archivist | Dispatch ×1 | 1 loose rune · Volcanic cavern |
| Frost Brand rune | Frost binding | Under the ice | Dispatch ×1 | 1 loose rune · Ice cave |
| +2 rune | Greater enhancement | Ash Archivist | Dispatch ×1 | 1 loose rune · Cloister |

The six finished examples remain selectable after study. Use the actual finished reward, including both the normal equipment slots and the Jug's normal daily limit. The defensive sample is specifically Cold Resistance. It opens all three resistance bills. A +1 rune cannot stand in for a +2. Allow [study on the original host](MagicIndustry.md#studying-recovered-items) without stripping an enchantment. If the example disappears during study, interrupt the order and show the routes again. Loss after study never resets discovery.

## Repeatable contracts

Keep the existing Contracts list. Show all eligible repeatables alongside named jobs every posting cycle, including when no named job remains. Keep locked rows inspectable with the exact reputation or next date required. One colony, one contract at a time through payment, and one independent dungeon lead. No class, DLC, magic item, study, spell or new currency required.

| Job | Reputation and minimum level | What to do | Payment beyond XP and standing | Next run after payment |
| --- | --- | --- | --- | --- |
| Road patrol | 0 · level 3 | Down or kill the Rogue leader guarded by a Fighter. Return with a survivor. | Existing scaled silver, base 150, plus 1 arcane component | 1 day |
| Foundry salvage | 5 · level 5 | Mark both salvage piles in opposite wings of a foundry. A Fighter and Ranger hold the approaches. | 2 arcane components, no silver | 3 days |
| The missing dispatch | 10 · level 7 | Copy the route from a guarded desk in the north gallery, then signal the courier from the entrance hall. | 1 finished example selected before acceptance, no silver | 7 days across all six choices |

**Foundry salvage.** Right-click either pile and choose **Mark for collection**. Use an adjacent colonist capable of manipulation for 180 uninterrupted ticks per pile. Two workers can split up. Each mark survives departure from that room and a reload. Destroying an unmarked pile fails the job. The Guild collects the marked scrap. Neither pile drops components. No guard kill required.

**The missing dispatch.** Use a cloister with a Rogue guarding a route book in the north. Right-click **Copy route** for 180 uninterrupted ticks. Losing the book before the copy finishes fails the job. A successful copy alerts a Fighter and a Wizard on the side approaches. Get any awake, standing party member within four cells of the marked entrance beacon for ten cumulative seconds. The timer pauses outside the ring and never runs faster with extra defenders. Losing the beacon before transmission fails the job. Returning through the exit before transmission with the whole party counts as retreat. The courier brings the chosen item to the board. There is no second copy in the desk or on a pawn.

Use the normal portal or caravan journey, 18-day acceptance-to-return deadline and existing level scaling. Both new jobs use stairs for caravan arrivals. Repeatables each pay patrol XP to eligible survivors on return and grant 5 reputation and 5 goodwill on payment. Classless parties receive the same loot and standing. No optional sword, named closure bit, bonus standing or additional item roll. Keep the [named payouts](MagicIndustry.md#proposed-contracts) richer, with scaled silver, full standing and their original unique choices.

**When to try again.** Keep the current seven-day posting window and one-day wait after collection, failure or offer expiry. Count the individual three- and seven-day waits from successful payment, concurrent with that first day. A failed run costs only the one-day wait. Declining an entire posting cycle never spends a job's longer cooldown. Recheck dates within an open cycle so a due job becomes selectable that day. Changing board, home, target or travel mode never advances a timer. A blocked claim stays due until collected.

With zero reputation and all nine jobs failed, complete two patrols. If the first pays on day 0 and the second pays on day 1, dispatch is available on day 2 with 10 standing and two components already in storage. Travel and recovery can extend that schedule. For three components, combine salvage with a patrol. Two salvage runs supply four components for two Flame Tongues. A colony can continue patrols while the other jobs cool down.

## Dungeon maps

**Explore** keeps today's full random draws and nine layouts. **Choose a find** uses the same lead and substitutes the selected reward for the west draw. Show the exact quantity, layout, dangerous features, likely guards, travel method, next request date and the words “Bring the loot home yourself” before confirmation. Name the west chamber in the arrival letter. Keep fog, traps, paths and normal defenses. Never designate the target as a mimic.

| Location | Explore | Choose a find |
| --- | --- | --- |
| West chest | One drawn side prize | Exactly the selected stack or finished item |
| East chest | Another side prize | One ordinary side prize |
| North sealed crate | One random rune | One random rune |

Keep the [six tools](../Source/Guild/GuildWorkshops.cs), bag and Ember rune in the side pool. Keep the optional Bestiary mimic check on **east only** and the existing dedicated rune pool in the north. Exclude the selected item from both remaining draws for that lead. Keep Warning, Marvelous Pigments, Fire Resistance and Glamoured obtainable. No fourth container, extra payment, quest XP or standing. Lich vaults and contract maps cannot consume or inherit an independent selection.

Use [the existing lead clock](../Source/Guild/GuildDepths.cs). No reputation floor. Violent quests must be enabled and the Guild nonhostile for leads and contracts. Request again once the previous lead closes **and** seven days have passed since its creation. An unvisited lead expires after 18 days. A visited gate stays open for extraction. Display both the date and any outstanding closure step. Failed site or gate creation spends nothing.

Open the west chest or break it in combat to release its contents once. Carry the real item through the stairs and portal transfer or pack it in the caravan. Leaving it behind, burning it or losing the caravan earns no replacement at home. Select the same find next time or switch sources. Map retirement never drops a second stack.

## Peaceful acquisition

Keep ordinary silver and the vanilla trade screen. Seed eligible friendly settlements at restock and visiting exotic goods traders on arrival with 1–2 components and one finished, unstudied example. Rotate through missing examples before repeating, using a stable order per settlement and a shared visitor sequence. Preserve stock until the next real refresh. When all six are studied replace that slot with one extra component. Never populate the rest of the reward catalog through generic trader filters.

**Order supplies** is the guaranteed fallback on the notice board, including with violent quests off, no friendly settlement and no visiting trader. Use an independent merchant, separate from Guild relations, quest availability and research. One order per colony. Reserve one of the six finished examples or two components. Quote 150% of the normal base market value for the lot, rounded up, with no negotiation. Two components cost 750 silver. Show the price, quantity and date before confirming. Other merchants keep their ordinary prices.

After seven days a letter offers pickup at any home board. Pay on collection. Use the [board tribute](../Source/Guild/GuildCompany.cs) search for visible, unforbidden silver within five cells and additionally require reachable, unreserved stacks. No deposit. If short of silver or space, keep the quote ready. Cancel at no cost, losing elapsed time. Start another seven-day wait after collection or cancellation by placing a new order. No accumulating stock, extra trade XP, goodwill or automatic delivery. A rebuilt board sees the same order. A settlement without a single merchant visit can collect all seven lots in **49 days** if it pays and reorders on time. This route needs silver and time, never a fight.

## Promises and saves

- **Separate named and repeatable work.** Append new job IDs. Replace the ledger's special cases for Road patrol with explicit rules for eligibility, rotation, closure, XP, payment and repeat dates. Keep existing job numbers, named cursor meaning and the three earned bits. Restrict direct selection to the seven rows above. Cinderbrand, Stoneheart and Dawn Oath remain subject to the existing claim limits and replacements even after sale or destruction. Neither study, trade, crafting nor a dungeon touches those bits.
- **Freeze each offer.** Store the reward version and allowed targets on generation. At acceptance lock target ID, quantity, payout, level, travel method and deadline. Match the board, Quests tab, arrival and return letters, claim and waygate to those terms. Show zero silver honestly and omit the native silver preview when absent. Preview data must never spawn real goods. Use **Collect payment** for every fixed payout. Keep a separate saved order ID, quote and ready tick for the merchant.
- **Persist each objective.** Save marked piles, copied route, wave triggered, beacon ticks and objective references. Distinguish a completed interaction from a missing object. Bind a lead's target, quantity, layout and release state to its exact site or gate before entry. Save chest contents and stack count on generation. Changing language, visiting another map or opening the concurrent contract first cannot swap or reroll them.
- **Migrate conservatively.** An older offered cycle, accepted job, returning party or outstanding claim keeps its prior terms, including silver-only patrol and existing conditional rewards. Start new contracts next cycle. Old leads retain random loot even if unvisited. Preserve generated maps, spent chests, gates and deadlines. Default legacy chest quantities to one. New repeat timers start ready. A pre-update item can teach through normal study. Never infer study from a quest flag.
- **Settle once.** Validate the stored choice, available inputs and placement of the full payout before committing. On failure leave no partial stacks, debit, standings change, cooldown or settlement. Protect retries against simultaneous boards and waygates. Keep return XP separate. Merchant payment and placement succeed together. A paid claim, collected order or released chest stays spent through reload.

## Acceptance checks for implementation

1. Copy a save with all named jobs closed, zero reputation and no examples. In Core with Harmony only, recover all seven rows by contract and separately by chosen lead. Use both travel methods. Take +2 from Ash on another copy, lose the first Flame Tongue before analysis, reacquire it, study the bound rune and craft another. Verify no unique flags or named closures changed.
2. Fail each new objective one tick before success. Save between piles, after copying and halfway through the signal. Check withdrawal, deadline, destruction, lost survivor, two workers and a single wave. Verify one-day retries, independent cooldowns and a job becoming available mid-posting. Test the real patrol plus salvage supply for a three-component Jug.
3. Run a selected lead alongside a different contract in both entry orders. Reload before generation, before opening, after lethal damage and after transfer. Confirm exactly one selected lot, an intact rune draw, a reachable west chest, optional east mimic and no reward on retirement. Repeat a random lead and a lich vault.
4. With violent quests disabled, no visiting traders, no classes or DLC, order each lot, study it and replenish components. Test ordinary trade separately with one partner. Reload pending and ready orders, cancel, rebuild the board, block placement and attempt two collections. Compare silver, stacks, XP and standing before and after.
5. Compare old and new postings, claims and leads in English and Simplified Chinese. Review catalog links, dates, named replacements, native quest previews, pickup, study and the guide. Flag the new board choices, right-click orders, extraction and merchant payment for the guide maintainer before implementation ships.
6. Over a 15-day quadrum compare silver, loot value, injuries and worker time across patrols, salvage, dispatch, targeted and random leads, normal trade, orders and manufacturing. Include repeated high-value Frost Brands and Jug output. Trial variables are dispatch frequency, the value of a guaranteed west draw and the merchant premium. If a route dominates, adjust its price or cadence while keeping a guaranteed path to every example.
