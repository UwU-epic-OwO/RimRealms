# Guild contracts and dungeon finds

**Phase 3 development build · maintenance handoff** · [Development status](Phase3Status.md) · [Phase 2 rules](GuildQuests.md#contracts) · [Study and bills](MagicIndustry.md#discovery-projects)

**Choose the prize, then choose the adventure.** A colony that needs two arcane components can mark scrap, rescue porters, fight a fire or protect livestock. A colony that wants Flame Tongue can decipher a seal, escort a mule, break a siege or recover a dispatch. Each choice in the same group earns the same payment. Players can change jobs without giving up the item they came for.

[Reward sources](#what-the-player-can-target) · [Twelve jobs](#repeatable-contracts) · [Board rotation](#what-the-board-recommends) · [Nine dungeon routes](#dungeon-maps) · [Loot choices](#what-the-party-brings-home) · [Trade](#peaceful-acquisition) · [Checks](#acceptance-checks-for-implementation)

### What exists today

- **Phase 2 saves.** Nine named contracts close on success or failure. Road patrol is the sole repeatable and pays silver. [Legacy terms](GuildQuests.md#contracts) stay with those postings.
- **Development build b267b04.** [New postings](../Source/Guild/GuildLedger.cs) include material payouts. Road patrol adds one arcane component. Seven examples can be studied. The [supplier](../Source/Industry/SupplyOrder.cs) already takes exact orders. [Independent dungeons](../Source/Creatures/GuildCrypt.cs) still draw two side prizes and a rune, with a possible mimic in the east.
- **Current development build.** New postings include Road patrol and eleven other repeatables. The next independent lead offers targeted loot. Older offers and leads finish on their original terms. Travel and combat balance still need review. No new class, DLC, currency or required spell.

## What the player can target

**I took +2 from The Ash Archivist. How do I get Flame Tongue?** Keep the +2. Use **Order supplies** for 1,875 silver at the current base value, or choose **Contracts → Choose a finished item → Reward → Flame Tongue rune** at 10 reputation. Pick any of four jobs. Alternatively, at zero reputation choose **Dungeon maps → Flame Tongue rune**. Compare a volcanic cavern with a different layout and bring the rune home yourself.

For another copy, study the first rune loose or on its weapon and study an arcane component. Finish Arcane assembly, Lasting runes and Flame binding with their normal prerequisites. Study preserves the originals. A Crafting 10 smith spends two components in total, 25 plasteel, 40 chemfuel, 15 gold, 90 silver and 8,000 work. One successful two-component contract supplies both parts, including the one studied.

| Study one | Project | Named opportunities | Repeatable contract payout | Chosen find and usual layout |
| --- | --- | --- | --- | --- |
| Arcane component | Arcane assembly | Hollow howl, Greymaw, forge, spore ledger | 1 or 2 components | 2 components · Foundry |
| Bag of Holding | Expanded storage | Fallen Champion, Under the ice | 1 bag | 1 bag · Gatehouse |
| Cold Resistance rune | Protective weaving | Under the ice | 1 loose rune | 1 loose rune · Ice |
| Alchemy Jug | Everlasting alchemy | Fallen Champion, second funeral | 1 packed Jug | 1 packed Jug · Toxic |
| Flame Tongue rune | Flame binding | Ash Archivist | 1 loose rune | 1 loose rune · Volcanic |
| Frost Brand rune | Frost binding | Under the ice | 1 loose rune | 1 loose rune · Ice |
| +2 rune | Greater runes | Ash Archivist | 1 loose rune | 1 loose rune · Cloister |

Open **Magic items → Study examples** for the seven lots, their study status and links to contracts, dungeon maps and supply orders. Inspect the item for its effects. All seven remain available after study, loss, sale or use. Cold Resistance unlocks the research for all three resistance bills. A +1 rune cannot replace +2. Losing an example during analysis interrupts the order. Losing it afterwards preserves discovery.

## Repeatable contracts

| What the player selects | Reputation | Level floor | Guaranteed pay on claim | Shared wait after payment |
| --- | ---: | ---: | --- | ---: |
| Silver and a component | 0 | 3 | 1 component plus scaled patrol silver, base 150 | 1 day |
| Two components | 5 | 5 | 2 components | 3 days |
| Finished item | 10 | 7 | 1 of the six examples above, selected before acceptance | 7 days |

The wait covers **all four jobs in that row**, including every target, board, settlement and travel mode. One active contract through payment. One independent lead may coexist. Use patrol XP for eligible survivors on return and +5 reputation and +5 goodwill at payment. No extra silver on the last two rows. Keep named rewards, bonuses, standing and unique claims separate. All jobs require violent quests enabled and a nonhostile Guild, even when combat can be avoided. Use the normal party scaling, caravan or portal transfer and 18-day deadline to get a surviving participant home.

### Silver and a component

| Job | What the party does | Pressure and failure |
| --- | --- | --- |
| Road patrol | Down or kill the Rogue leader. A Fighter guards the road. | Keep the development encounter and payout. Defeating the escort alone leaves the job open. |
| Survey the pass | Scout any two of three marked overlooks in Split or Winding. Stand within two cells with sight for three continuous seconds at each. | One overlook is close to a sentry, another requires a detour. Scouting parties can split up and avoid fighting. Completed sightings persist. |
| Clear the road | Break one of two marked rockfalls, then move a party member through that cleared gap to the far marker. | Each lane has a fragile waypost. A blast that destroys one closes that route. Lose both and the job fails. Show both posts before firing. |
| The hungry watch | Bring four packaged survival meals or 40 pemmican and deliver them to either of two isolated watch posts. | The near post is exposed. The far one has a sheltered approach. Show both cargo options before travel. Lose both posts and fail. One complete delivery consumes exactly one listed lot. |

Keep supply delivery optional. Accept the actual player cargo carried or unloaded at the chosen post. Reserve and consume it in one adjacent delivery job. Never count site provisions, conjured substitutes, food on a different map or the same stack twice. Cancellation before handoff spends nothing. Once delivered, the food stays delivered even if nobody makes it home. No taking it back from a container.

### Two components

| Job | What the party does | Pressure and failure |
| --- | --- | --- |
| Foundry salvage | Choose **Mark for collection** on both scrap piles, 180 uninterrupted ticks each. Split the party or clear one wing at a time. | A Fighter and Ranger cover opposite approaches. Destroying an unmarked pile fails the job. Marked scrap supplies no extra loot. |
| Smoke rescue | Carry two downed Guild porters out of the volcanic side chambers into the marked safe area at the stairs. | Vents interrupt covering fire. Each porter must arrive alive. The Guild takes custody individually. Neither becomes a recruit or travels home as cargo. |
| Save the stores | Open the marked storeroom when ready. Put out the fires and keep at least two of three supply crates intact for five fire-free seconds. | The first breach starts two fires once. Stone walls contain the incident. Lose a second crate and fail. Ordinary firefighting must work here without a spell or rain scroll. |
| Wolves at the fold | Move at least three of four penned sheep to safety. Open either stock gate to start the drive. A handler at the exit calls the flock toward the safe pen. | A pair of wolves attacks from the opposite lane at the first crossing. Defend the crossing or divert the hunters. Two lost sheep fail the job. No taming, livestock payout or credit just for killing wolves. |

### Finished item

| Job | What the party does | Pressure and failure |
| --- | --- | --- |
| The missing dispatch | Copy a route for 180 uninterrupted ticks in the north of a cloister. Return to the entrance beacon and hold within four cells for ten cumulative seconds. | A Rogue guards the desk. Copying alerts a Fighter and Wizard once. Lose the book before copying or beacon before transmission and fail. Extra defenders cannot speed the signal. |
| Break the siege | Disable two bolt throwers overlooking a Guild wagon. Destroy each or spend four uninterrupted seconds adjacent to cut its bowstring. | The first entry into the indicated yard starts a visible volley every 15 seconds. Each intact engine removes one of six wagon sections per volley. At zero the wagon is lost. Killing crews alone leaves the engines armed. |
| The last crossing | Choose the short exposed aisle or the longer screened walk. Signal a loaded mule to follow its handler from the north to the stairs. | A midpoint ambush triggers once. The mule waits if its guide is downed or over six cells away. Another colonist can take the lead. Losing the mule fails the job. Extract it locally before leaving. |
| The counterfeit seal | Inspect two of three witness plaques, then stamp the authentic seal among four in the gallery. Each clue identifies one feature shared by two seals. | The player chooses which guarded room to skip. A wrong stamp triggers one ambush and leaves the correct answer available. Destroying the original or making it impossible to obtain two clues fails the job. |

**Fair encounters.** For caravan travel keep Road patrol on the surface and put the other eleven objectives below the site stair. Portal travel leads directly to the encounter. Show the actual required cargo, pawn capabilities, trigger area, survivor threshold and failure condition before accepting. The flock and mule need a capable handler without a minimum Animals level. Mark animals and porters as temporary Guild charges, with no sale, recruitment, training, meat or cargo reward. Support reassignment. Hand charges to the Guild at the exit before leaving to earn credit. Always allow retreat, with a warning if the last participant would abandon the job.

**A solvable seal.** For the designer, encode the four designs as 000, 011, 101 and 110. For the player, draw a round or square rim, a sun or moon, and a tower or wave. Each plaque reveals one of the three features. A round rim and a moon, for instance, identify the seal with a wave. **Any two clues** identify exactly one card. Vary the correct card and its position. Require two recorded clues before stamping. Show discovered evidence in the quest log. Never require color recognition or memorizing a translated phrase.

**Shared actions.** Adjacent work requires manipulation, reservations and access. Interrupted work restarts only that action. Signal and observation checks use awake, standing expedition members. Mark the exact route, pause rule and remaining time. Show counters on the board and Quests tab. A missing object never proves success. Resolve an objective locally before departure, then apply normal retreat, party loss, deadline and return checks. No second payment from props, escorts or the courier.

## What the board recommends

1. **Show three payment rows** after the available named contracts, with the wait or standing needed. Select a row to see four jobs. The two suggestions appear first. Pick a finished reward once, then browse all four briefs with the selection pinned above the list. Selecting a different brief keeps the target. A favorite and an immediate retry remain accessible whenever the row is ready.
2. **Vary suggestions, keep choices.** Within each row recommend the least recently accepted job first. Unplayed jobs come first in that ordering. Break ties by oldest suggestion, then stable ID. Use the second slot for the least recently suggested remaining job. Track this separately for each group. If an entire posting passes with no contract accepted, show the other pair next cycle, still ordering by oldest attempt first. After a failure show **Retry** separately. Choose each new pair once at posting creation. A preview, language switch, second board or reload never rerolls it. On consecutive runs of a ready group, following its least recently attempted job covers all four before a repeat.
3. **Preview the actual field conditions.** Where two routes or guard placements are supported, alternate them on subsequent accepted runs of that job. For example, swap the Ranger's wing in salvage or switch the safe overlook in Survey. Vary the safe approach and cover, keep objective quantities and pay fixed. No hidden modifiers after acceptance. Skip unverified combinations. Always show the normal route if no alternative passes generation checks.
4. **Protect the clock.** Keep seven-day postings and the one-day pause after collection, failure or posting expiry. Count longer waits from successful payment, concurrent with that day. Failure or expiry spends no longer wait. A due group unlocks inside an existing posting. A blocked payout stays due. Track participation on acceptance and money on collection so a failed encounter can change a suggestion without spending its reward.

**Example with all named jobs closed.** These are earliest payment days assuming quick trips and a day 0 start at zero reputation. Longer trips shift future dates.

| Day | Chosen job | What comes home |
| ---: | --- | --- |
| 0 | Survey the pass | 1 component and silver. Standing reaches 5. |
| 1 | Foundry salvage | 2 components. Standing reaches 10. |
| 2 | The counterfeit seal | Flame Tongue. The next finished item is due on day 9. |
| 3 | Clear the road | 1 component and silver. |
| 4 | Smoke rescue | 2 components. Six total before any crafting. |
| 7 | Save the stores | 2 components. |
| 9 | Break the siege | Frost Brand. Switching from Flame Tongue never shortened the wait. |

A player can instead skip every date between days 2 and 9. Nothing requires a filler contract, consecutive logins, a streak or a token. Compare the above with a player who prefers Road patrol every day.

## Dungeon maps

**Choose a find** guarantees the selected lot in a real chest. Show the usual layout from the study table and one different layout at the same price and wait. A Flame Tongue player can take the volcanic path through smoke or an alternate route through a guarded cloister, for example. Both yield one loose Flame Tongue. No extra toll, key, rank check or mandatory secondary objective.

**Explore** offers two different routes with a local treasure hint and a choice of two finished finds inside the primary chest. Show the landscape, hazards and likely guard positions on both previews. The board never reveals discovered cells, exact trap positions, the mimic roll or hidden rewards. The arrival letter names the landmark. Give a direct route back to the stairs in the inspection text once discovered.

Use one saved rotation over the nine [existing layouts](../Source/Creatures/CryptRooms.cs) for the colony. Take the next two distinct layouts for Explore. For a chosen find use the first layout different from its usual one as the alternative. Skip the last selected layout for rotating picks when possible. Keep that usual route available by choice. Freeze previews across boards, target changes and reloads. Draw from a separate saved sequence for loot so map previews cannot reroll a reward. On successful lead creation move the offered rotating layout(s) to the back once. No reshuffling on inspection, failed generation or retirement. A player always picking the alternate for a fixed lot can see all eight other maps before repeating. Past visits to named sites never advance this queue.

### Where to search

Move the primary chest from its usual west socket to the listed landmark. Reserve one reachable adjacent cell and a path back when furnishing the room. Keep the existing east and north locations clear. The side prize and rune columns are preferences for new independent maps. The supply bundle is fixed per layout when the east chest is genuine.

| Layout | Primary landmark and route decision | Local side prize | Favored north rune | Optional supplies instead of the east prize |
| --- | --- | --- | --- | --- |
| Aisles | West sentry post. Cross the firing lane early or sweep back along the north gallery. | Immovable rod | Warning | 50 steel and 4 industrial components |
| Split | Central dead end. Commit to either outer arm and leave a safe way back through the gallery. | Bag of Holding | Cast-Off | 60 cloth and 30 devilstrand |
| Winding | Far barracks door. Cut past the bunks or enter from the other end of the winding passage. | Oil of perfection | Feather Fall | 8 industrial medicine and 12 neutroamine |
| Gatehouse | Rear checkpoint opposite the entrance wing. Dash through the fork or flank via the north. | Bag of Holding | Warning | 12 packaged survival meals and 6 herbal medicine |
| Cloister | Northwest reliquary. Risk the central aisle or take the long screened walk. | Marvelous Pigments | Glamoured | 40 jade and 10 gold |
| Foundry | Slag hall. Choose a kiln, then turn in behind the firing line. | Mending stone | Adamantine | 40 plasteel and 6 industrial components |
| Ice | Northeast ice shelf. Circle the crescent or break cover along the inner fissure. | Cleansing stone | Cold Resistance | 40 plasteel and 35 jade |
| Toxic | Rear archive alcove. Use the western drain or slip between the eastern spore beds. | Alchemy Jug | Freedom of Movement | 20 neutroamine and 6 herbal medicine |
| Volcanic | Northwest bend. Trade smoke on the outer path for crossfire on the central platform. | Ember rune | Fire Resistance | 25 plasteel and 40 chemfuel |

Reserve the landmark separately from guards, camp furniture, both other chests, doors, vents and traps. If the exact alcove fails validation, try another reachable cell in the same room, then the validated west socket. Update the clue to match. Never silently drop the chosen lot or bury it behind impassable terrain. Verify both the approach and extraction path without requiring mining, teleportation or a lethal trap crossing.

## What the party brings home

| Container | Explore | Choose a find |
| --- | --- | --- |
| Primary chest | Inspect two distinct finished side prizes and take one | Exactly the selected lot |
| East chest, if genuine | Choose one finished side prize or the listed supply bundle | Same choice |
| North sealed crate | One rune | One rune |

**A real trade-off.** The smith who came for Flame Tongue can also choose 25 plasteel and 40 chemfuel over the east tool. Those materials cover two inputs of the next copy. Gold, silver, arcane components, research and labor still matter. A caravan short of carrying capacity might prefer a light tool. Show both offers with stack counts, mass, item effects, study state and compatible bills at the container. Cargo consumes normal weight and space. Supply bundles are ordinary stacks, with no new crafting currencies or free arcane parts.

**How to draw.** Freeze a manifest when the lead is created. Use [GuildGoods](../Source/Guild/GuildWorkshops.cs) for the eight side prizes and eligible runes. Reserve any selected target first. In Explore draw the first side option, then its alternative. Draw the east tool from the remaining side pool and the north rune from the full eligible rune pool minus the target. Never repeat an offered item on the same lead. The ordinary workshop runes remain outside these draws. Keep the existing rune-only rare outcomes and keep Cinderbrand, Stoneheart and Dawn Oath out of all three containers.

Give the listed local item weight 3 and every other eligible item weight 1. Apply this after exclusions. For each pool, skip the last two random prizes actually taken on earlier independent leads when alternatives exist. Restore the oldest skipped ID first if needed. History never vetoes an explicit target. Do not change a saved roll when a previous lead's haul is sold or destroyed. Warning, Marvelous Pigments, Fire Resistance and Glamoured all retain a renewable source. Keep the optional 35% Bestiary disguise check on the east slot only, with the existing eligibility and successful-placement checks. A mimic replaces that entire choice. Mark supplies as possible on the preview.

**One choice, one release.** Open by normal adjacent order. Reserve the chest and confirm one option. Cancellation releases it. Recheck the choice against the saved manifest and place the whole lot before marking it spent. A second pawn or a stale choice window cannot also take the other option. Lethal damage before collection releases only the first saved option, including the selected target when applicable. For the east chest this is always the tool. Never release a second lot from damage during an order, despawn or map retirement. If a bundle cannot fit, leave the unopened chest retryable without partial stacks. An unchosen alternative never exists as a tradable object.

**Getting home.** Use [the existing lead clock](../Source/Guild/GuildDepths.cs). No reputation floor. Require violent quests and a nonhostile Guild. Request again once the previous lead closes and seven days have passed since creation. Unvisited leads expire after 18 days. Keep a visited gate open for extraction. Show both the date and any outstanding closure step. Bring the actual loot back by caravan or portal. Losing the caravan, destroying the item or leaving it behind gives no replacement at home. Request it again on the next lead. No contract XP, standing, extra silver or fourth prize. Contract and lich maps keep their own rules.

## Peaceful acquisition

Retain [current supplier behavior](../Source/Industry/SupplyOrder.cs). One order per colony independent of quests, Guild hostility, research, visiting traders and DLC. Pick one of six finished examples or two components at 150% of the lot's base market value rounded up. Two components cost 750 silver. After seven days pay at any usable home board from reachable, visible, unforbidden, unreserved silver within five cells. No deposit. A blocked collection keeps the quote. Cancel and lose elapsed time. Rebuilding the board preserves the order. All seven lots take 49 days if paid and reordered immediately.

Keep ordinary trade alongside this fallback. Eligible settlements and exotic suppliers rotate unstudied finished examples and carry 1–2 components. When all six are studied, substitute one extra component. Preserve the separate settlement and visiting trader rotation state. No contract attempts, dungeon rotations or reputation gains from buying or studying.

## Promises and saves

- **Protect old offers.** The current ledger distinguishes legacy and industry payouts with `industryRewards`. Preserve both through their existing posting, travel, return and claim. Version the expanded terms separately. Append job IDs, leave the nine named closure bits, cursor interpretation and three unique claim flags unchanged. A missed named reward never reopens that posting.
- **One colony record.** Persist group dates, suggestion pairs, attempts, route sequence, loot history and the pending preview. Default new waits to ready after migration. At acceptance freeze objective parameters, targets, real item IDs and counts, active map or gate, reward version, level, travel and deadline. Preserve prior leads even before first entry. Keep every generated floor, chest and spent state. Old single prizes default to count one.
- **Record progress at the action.** Save distinct surveyed posts, lane passage, handoff, marks, custody, started fires, remaining crates, gate choice, herd count, copy and signal progress, engine states, next volley, wagon health, guide, ambush, clues and chosen solution. Bind them to that expedition. Never resolve a missing reference as success or restart a triggered attack on load.
- **Pay once.** Use one stored promise from board to native quest, letter and waygate. Show guaranteed silver only when paid. Keep preview objects out of inventory. Validate the complete payout and placement before changing standing, silver, items, schedule or claim. Preserve return XP separately. Reject concurrent settlement. Bind each loot manifest to its own stair or gate, independent of any simultaneous mission. Save release status and remaining physical stacks.
- **Guide handoff.** The English and Simplified Chinese in-game guide now covers the payment rows, pinned rewards, field orders and chest choices. Public guide owners should cover **Magic items → Study examples**, right-click orders on the expedition map, the need to bring loot home, and the shared wait within each row. Old postings switch over at the next refresh.

## Acceptance checks for implementation

Build with `Build.ps1 -Smoke` and use a separate disposable profile for each launch. Start with `-rimdndclass -rrcontracts`. Keep an untouched copy of each checkpoint and add `-rimdndreload` when reloading it.

- Add `-rrrepeats`, then reload Repeats. Check the example week, a blocked claim, the pinned item, all six equipment payouts and the saved suggestions.
- Add one of `-rrbounty`, `-rrsurvey`, `-rrroadblock`, `-rrwatch`, `-rrsalvage`, `-rrrescueporters`, `-rrstores`, `-rrfold`, `-rrdispatch`, `-rrsiege`, `-rrcrossing` or `-rrseal`. Reload Halfway and Owed with the same selection. Add `-rrloss` to another copy of Halfway for the new objectives. Add `-rrcaravan` from the start for surface travel.
- Add `-rrloot -rrlootmatrix` for nine layouts with eight selections. Repeat with `-rrcaravan`. For individual trips use `-rrloot` for Flame Tongue, adding `-rrexplore` or `-rrparts` instead for treasure choices or components. Reload ChestOrder and ChestPaid. Repeat ChestOrder with `-rrbreakchest` to test destruction during an order.

The following checks include longer trials beyond the automated runs. The probes advance time, move pawns and sometimes remove enemies to isolate objective logic. Combat difficulty, a forced Bestiary mimic encounter and the full economy trial remain open.

1. **Field actions.** Check the adjacent extinguish order on the away map. Interrupt delivery, passage, porter rescue and seal reading. Test the flock and pack mule with a change of handler. The mule uses the vanilla donkey.
2. **Rotation.** From all named jobs closed and zero reputation, run the example week and day 9. Compare four successive accepted objectives per group. Change boards, languages, route and desired reward mid-cycle. Test a failure, manual retry, expiry, a group becoming due mid-posting and a blocked claim. Check all six finished choices on all four jobs. No reward requires completing a particular previous job.
3. **Objective boundaries.** Save one tick before each handoff, ambush, breach, last fire, volley and victory. Test two workers, reserved stacks, missing meal cargo, carrier downed, returning too early, destroyed targets and deadline. Verify each clue pair against each possible answer. Confirm no double extraction, custody rewards, duplicated waves or extra XP.
4. **Loot coverage.** Generate every lot on all nine layouts in both travel modes. Check the alternate rotation with the same target eight times, then deliberately repeat the usual layout. Verify clues, two distinct approaches where promised, extraction, a concurrent mission, no repeated alternatives, full inventory, optional mimic, chest destruction, cancellation and reload before and after choice. Verify the legacy random map and lich vault separately.
5. **Recovery.** Take +2 at Ash, lose the first Flame Tongue before study, recover and study a bound one and make another. Test all seven examples after nine failures on copies of legacy and industry saves. Repeat with violent quests disabled, no visiting traders and no classes or DLC. Exercise old silver-only patrol, new material patrol, all named replacements, unique flags and pending orders. Review actual previews and controls in English and Simplified Chinese.
6. **Balance over 15 days.** From a fully ready board over days 0–14, at most 15 repeatable claims fit, including at most five double-component jobs and three finished items. The cap from contracts alone is 20 components if all other claims are singles. Count independent finds, guard gear, supplies, trade and orders separately. At level 20 patrol pays 787 silver plus a 250-value component against two components worth 500. Measure net silver per worker-hour, injuries, travel, resale, quest selection and actual crafting use. Compare the fastest job with each alternative, heavy bundles with finished tools and repeated Frost Brands with bills. If one route dominates, adjust exposure, timing or prices while preserving choice and access to every study example.
