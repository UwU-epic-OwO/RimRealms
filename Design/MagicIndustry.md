# Colony magic industry

**Phase 3 proposal for playtesting** · [Development plan](Phase3Plan.md) · [Tuning](ArtificerTuning.md) · [Guild contracts](GuildQuests.md#contracts)

A toxic grotto is on the board. The cook prepares night sight for the scout, the artist makes a trap-finding scroll and the smith binds a rescue rune to the doctor's duster. The party can still lose the ledger if they let the book burn. If they succeed, they can bring home a Freedom of Movement rune that the colony cannot manufacture.

**Industry supplies the expedition. The expedition brings back capabilities the workshop cannot reproduce.** Every recipe below must work with Harmony and Core alone, even with violent quests disabled and no classed pawns. The first review uses just three new products. The full catalog gives us a direction, with recipes and prices to test before adding each group.

[Research](#research) · [Potions](#potions) · [Scrolls](#scrolls) · [Enchantments](#enchantments) · [Guild rewards](#guild-rewards) · [Economy](#economy) · [Playable milestones](#playable-milestones)

## Research

Choose a project in the normal research window. Add a small **Arcane crafts** branch with the following projects and links to their products. Use ordinary research speed and tech-level rules. Costs are base research points. Keep each vanilla prerequisite visible. A colony can pursue any branch independently after the first project.

| Project | Cost | Requires | Unlocks |
| --- | ---: | --- | --- |
| Arcane notation | 300 | Simple research bench or better | Light and Rain scrolls at an art bench |
| Herbal alchemy | 500 | Arcane notation, Brewing | Night Sight and Longstrider at a brewery |
| Field scribing | 700 | Arcane notation, Complex clothing | Find Traps and Feather Fall scrolls |
| Rune binding | 900 | Arcane notation, Smithing | Rime, Lamplight and Lifeline runes |
| Medicinal alchemy | 1,000 | Herbal alchemy, Drug production | Healing and Antitoxin at a drug lab |
| Greater inscriptions | 1,400 | Field scribing, Microelectronics, high-tech bench | Misty Step, Plant Growth and Fireball scrolls |
| Lasting runes | 1,500 | Rune binding, Machining | Quarry, Sure Grip and Snaring runes |
| Greater alchemy | 1,600 | Medicinal alchemy, Medicine production, high-tech bench | Stoneblood and Invisibility at a drug lab |

A colony can start with Herbal alchemy for early personal effects, then research Drug production and Medicinal alchemy for curatives. To make Healing without buying finished medicine, research Medicine production and manufacture its ingredient at the same lab. Each technology can be reached through research and ordinary trade alone.

The [ordinary medicine experiment](Phase3Plan.md#first-playable-review) stays under Medicine production. Its alternate local recipe still produces ordinary medicine. A new magical method never grants a class spell. An existing caster never has to research a spell they know. No Artificer, spell slot, rare drop, DLC, special fuel or faction standing is required to make or use a product.

### Running the workshop

1. Select the existing workbench, open **Bills** and add a learned recipe. Show ingredients, worker skill, product, effect, duration and restrictions before selecting it. Group by the product family where the vanilla menu allows. No new bench, skill, work tab or daily spell menu.
2. Choose a count, **Do until you have X** or a standing order. Use real ingredient filters, search radius, work priorities, permitted workers and output destinations. Count the actual product, including stack splits. Preserve the normal result of an interrupted job and the same unfinished work across reload.
3. Haulers take the product to ordinary storage. Include separate filters for potions, scrolls and workshop runes. A player can keep a reserve at home and put the remainder in an existing caravan, portal transfer or trade window. Give each product a stable definition, icon and translated name.
4. **First suggested bills.** Keep two Healing potions in the hospital, two Rain scrolls by the granary and one Find Traps scroll for the next expedition. Make permanent runes once for a chosen item. Never let a standing bill select a colonist's worn gear for alteration.
5. Each table row produces one finished item. Work is base recipe work before pawn, building and tuning factors. The named skill is the minimum and the skill trained. Verify the loaded work giver accepts the actual bench and recipe. Retain bench fuel, electricity, skill, incapacity and research checks. Use existing vanilla ingredients directly, including cloth for a scroll and silver for its inscription. No empty bottle, parchment, ink, crystal, dust or intermediate reagent to stock.

## Potions

Brewery recipes use Cooking. Drug lab recipes use Intellectual with Crafting 4 as a secondary minimum. The brewery uses ordinary ingredients directly. A finished potion comes off the bill without a second fermentation stage. Start with stacks of 10 at 0.20 kg each and no separate shelf-life timer. Show the duration on the active effect. Use ordinary storage deterioration. Prices are suggested base market values in silver, before trader modifiers.

| Potion | Project and skill | Ingredients | Work | Value | One dose |
| --- | --- | --- | ---: | ---: | --- |
| Night Sight | Herbal, Cooking 4 | 1 herbal medicine, 2 wood, 5 silver | 600 | 22 | Ignore personal darkness penalties for 4 colony hours. A dark mine stays dark for everyone else. |
| Longstrider | Herbal, Cooking 5 | 1 herbal medicine, 1 beer, 8 silver | 750 | 36 | Move speed +30% for 1 colony hour on a local map. Useful for hauling, carrying a patient or retreating. |
| Healing | Medicinal, Intellectual 6 | 1 industrial medicine, 1 neutroamine, 15 silver | 1,200 | 48 | Restore up to 8 fresh injury points, worst eligible wound first. Does not tend remaining wounds. |
| Antitoxin | Medicinal, Intellectual 6 | 2 herbal medicine, 1 neutroamine, 10 silver | 1,000 | 44 | Remove up to 20 percentage points of toxic buildup and halve further buildup for 1 colony hour. Do not cure unrelated disease or infection. |
| Stoneblood | Greater, Intellectual 8 | 1 industrial medicine, 2 neutroamine, 6 plasteel, 15 silver | 2,000 | 120 | Grant 16 temporary HP for 30 seconds using the normal shared pool. A stronger pool wins. |
| Invisibility | Greater, Intellectual 10 | 2 neutroamine, 8 devilstrand, 4 gold, 25 silver | 3,000 | 145 | Conceal the drinker for 15 seconds. Attacking or beginning a cast breaks concealment. Use existing detection and Truesight rules. |

**Using a dose.** Select the item or its carrier and choose **Drink**. Start with a one-second uninterrupted action after fetching the dose. A doctor can **Administer** Healing or Antitoxin to an adjacent eligible patient, including a downed one, in two seconds. Require an actual reachable dose and respect care restrictions and existing patient permissions. Do not permit self-use while unconscious. No automatic use in recreation, scheduled consumption, ordinary tending or surgery. Respect existing drug restrictions and ingredient taboos where applicable. Preview exclusions before commitment. A player may still deliberately carry a reserve into battle. Start with local maps only. Caravan cargo is available on arrival.

**Limit repeated use.** Test a six-colony-hour interval per recipient between Healing doses. A downed patient cannot bypass it with a second doctor. Other potions cannot refresh an equal or stronger matching effect. Use shared effect families for [Darkvision, Longstrider and concealment](Artificer.md#spellbook), poison protection and [temporary HP](../Source/Combat/TemporaryHealth.cs). Do not multiply a spell and a potion of the same kind. Independent effects can coexist. Invisibility is short, personal and consumes the bottle. It grants no attack from permanent concealment. Check the normal detection and break rules even on a classless pawn.

**Why make them?** A doctor can tend with ordinary medicine for far less than the price of Healing. The potion earns its place when the crew needs a few injury points back immediately. Night Sight helps one miner through a dark shift without running wire, but one installed lamp can serve many people. Test Antitoxin in the grotto with precautions, after exposure and alongside native resistance. If it makes terrain or protective gear irrelevant, shorten protection first.

## Scrolls

Use the existing **art bench** and Artistic skill. Cloth is the writing surface. The remaining ingredients are consumed directly by the bill. Start at 0.05 kg each, stacks of 10. A scroll carries one specific effect and its own fixed strength. No blank scroll item, spell-copying menu, known spell, caster class or slot payment.

| Scroll | Project and Artistic | Ingredients | Work | Value | Use |
| --- | --- | --- | ---: | ---: | --- |
| Light | Notation 2 | 2 cloth, 3 silver | 300 | 8 | Place the existing Light within 12 cells. Illuminate an 8-cell radius for 1 colony hour. |
| Rain | Notation 3 | 3 cloth, 1 herbal medicine, 6 silver | 550 | 26 | Douse eligible fires in a radius of 4 within 18 cells. Use the local water effect, leaving global weather alone. |
| Find Traps | Field 5 | 4 cloth, 5 steel, 12 silver | 900 | 34 | Check a visible point within 18 cells. Highlight eligible traps within 12 cells for 30 seconds. No disarming or fog reveal. |
| Feather Fall | Field 6 | 5 cloth, 2 jade, 15 silver | 1,100 | 40 | Protect the reader and up to four eligible nearby allies within 4 cells for 20 seconds. They cannot spring traps and recover from stagger 75% sooner. The existing Feather Fall rune stays a separate reward. |
| Misty Step | Greater 8 | 6 cloth, 6 jade, 2 gold, 25 silver | 1,800 | 100 | Move the reader to a legal visible cell within 12 cells. No second pawn, separate cargo transfer or travel between maps. |
| Plant Growth | Greater 9 | 6 cloth, 4 herbal medicine, 5 jade, 35 silver | 2,200 | 130 | Advance eligible living plants by 30 growth percentage points within radius 6 of a visible point within 18 cells. Cap at maturity. Exclude blight and plants already helped by a scroll this growing cycle. |
| Fireball | Greater 10 | 8 cloth, 20 chemfuel, 6 gold, 60 silver | 3,000 | 210 | A manual rank 3 blast at a visible point within 24 cells, radius 4. Fixed Dexterity DC 13. Use the spell's area, saving throws, ignition, friendly fire and resistance rules. |

**Reading.** Select the carrier or the physical scroll, choose **Read**, preview the actual footprint and issue a normal order. Fetch first if needed. Require a capable, awake reader with sight and manipulation. Respect violence restrictions. Start with 1 second for the first four, 0.5 seconds for Misty Step, 3 seconds for Plant Growth and 1.5 seconds for Fireball. No automatic reading or offensive use by a nonviolent pawn. Show friendly risk and allow cancellation before release. Give Fireball a proposed one-colony-hour reuse interval per reader. Test groups of readers before approving it.

**Resolve the real effect.** Use [structure placement](../Source/Spells/Areas/Structures.cs), [utility targeting](../Source/Spells/Utility/UtilityGround.cs), [movement and geometry](../Source/Spells/Areas/Conjuration.cs) and the [blast resolver](../Source/Spells/Areas/Evocation.cs). Pull shared values from live rules. The 18-cell limits on Rain, Find Traps and Plant Growth are proposed scroll limits. Enforce any shorter native range too. Fireball currently starts at 34 base damage at rank 3. The current [rank conversion](../Source/Spells/Catalog/SpellBalance.cs) yields 68 on a failed save or 34 on an ordinary successful save against a pawn before damage mitigation. Keep the separate building damage path. Never convert that damage twice or apply caster feats, metamagic, higher slots or an Artillerist bonus to the reader. Keep the reader's normal stun, interruption, visibility, recovery and legal destination rules.

**Consume on release.** Reserve exactly one from the real stack. Recheck the target and item immediately before committing. A cancelled order, dead patient, blocked destination, extinguished last fire or newly invalid target releases the reservation. A legal blast that misses, a successful enemy save and a completed search that finds nothing still cost the scroll. Searching cannot leak results through the cursor. Reading from a stack of two must leave one after a successful use, including a save during warmup.

**Scope.** Keep the existing Guild Scroll of Disenchantment separate. Start with the seven named effects only. Exclude Wish, Creation, Fabricate, resurrection, persistent summons, world travel and arbitrary spell transcription. Test Plant Growth with sale crops and repeated overlapping casts. Reset eligibility only on a real harvest or a new planting. If the extra yield can reliably finance the next scroll, reduce the area or withhold the recipe. Recheck native spell behavior separately.

## Enchantments

Use a **fueled or electric smithy**, Crafting and a normal production bill to make a loose rune. No permanent charge, mana tank or item replacement. The first three require Rune binding. The others need Lasting runes. One special rune per item. A weapon or garment can also carry a Guild enhancement and one compatible [tuning](ArtificerTuning.md#enchantment-interactions).

| Rune | Crafting | Ingredients | Work | Value | Binding and effect |
| --- | ---: | --- | ---: | ---: | --- |
| Rime | 5 | 25 steel, 8 jade, 25 silver | 2,400 | 135 | Passive cooler or melee weapon. On a cooler, **Fuel consumption rate −20%** while running. On a weapon, **+1 cold damage** on a qualifying melee wound. |
| Lamplight | 5 | 15 steel, 6 jade, 20 silver | 2,000 | 95 | Headgear. Shine over a 4-cell radius for nearby workers. Toggle on the wearer. No sunlight for plants, fog reveal or benefit through walls. |
| Lifeline | 6 | 20 steel, 12 cloth, 10 jade, 30 silver | 2,800 | 165 | Torso apparel. Move speed factor +15% while physically carrying a downed ally on a rescue job. Ends on set-down or interruption. |
| Quarry | 8 | 30 steel, 10 plasteel, 8 jade, 40 silver | 4,200 | 275 | Melee weapon. Mining speed factor +20% on natural rock while equipped. Briefly illuminate the newly exposed tile after a successful dig. No extra resource yield. |
| Sure Grip | 8 | 30 steel, 10 plasteel, 5 gold, 35 silver | 4,500 | 280 | Melee weapon. Cancel one ordinary impact stagger while held. Recharge in 60 seconds. No immunity to stun, fear, forced movement or equipment loss. |
| Snaring | 9 | 25 steel, 12 devilstrand, 8 jade, 6 gold, 40 silver | 5,000 | 305 | Bow or supported direct-fire gun. The first qualifying wound on a fleeing hostile or hunted animal gives move speed factor −20% for 3 seconds. Recharge in 12 seconds. No extra wound. |

**Binding and recovery.** The player selects **Enchant** on the loose rune or gear, chooses the real item or wearer and sends a pawn to fetch the rune. Use the existing 180-tick gear job and native reservations. No change to quality, maker, material, ammo, condition or identity. An occupied special slot needs an explicit decision. Offer **Erase workshop rune** on a crafted effect only, with a warning that destroys the inscription, returns nothing and preserves everything else. To recover the actual rune intact, spend the existing rare Scroll of Disenchantment. The same paid recovery applies to Guild enchantments. No free erasure of a Guild slot, no replacement of its special effect by a standing job and no way to erase a unique relic.

**Cooler exception.** Select Rime and a compatible installed passive cooler. Reuse the fetch job and installation checks. Store one binding on the cooler and show remaining fuel and actual burn rate. No cooling while unfueled. Packing transfers the binding. Deconstruction or destruction yields no loose rune. Offer a separate removal order before dismantling with the same erase or paid recovery choice. Moving Rime from the pantry to a sword costs one scroll. The player can also leave the pantry running and forge a second Rime. Exclude any future cooler tuning that discounts the same fuel use.

**Stacking and combat.** A workshop weapon inscription occupies the normal special slot and makes the weapon magical under the [existing contract](MagicalDamage.md). A plain tune does not. Rime never grants Frost Brand's ranged bonus or fire protection. Preserve the qualifying damage checks in [GuildWeaponHit](../Source/Guild/GuildWeaponHit.cs). Snapshot Snaring at launch, validate the victim at impact and keep one cooldown on the actual item across swaps, extraction, rebinding and reload. Apply only the strongest movement condition from this family. A burst, simultaneous pellets and a second shooter cannot repeatedly stack the slow. Check ordinary and modded melee, ammo, mounting, fleeing and hunting. Hide incompatible weapons.

**Wearable safety.** One application per effect per wearer. Remove movement and lighting benefits on swap, death and map exit. Never move a corpse, use an unrelated carried pawn, or create an invisible mobile lamp after removal. Test a drafted rescue and an ordinary rescue, two headgear providers, darkness penalties and a second worker actually doing a job in the light. Allow the wearer to choose whether the light is worth revealing their position.

## Guild rewards

### Preserve a reason to take every contract

Do **not** add a bill for any existing Guild reward, including +1, Ember or the Scroll of Disenchantment. The current [Guild ledger](../Source/Guild/GuildLedger.cs) already gives nine named jobs distinct reward choices. Keep that list, its fallbacks and all existing sources, including dungeon finds and loot. The following are examples of rewards that remain outside colony production.

| Contract | What industry can do for the expedition | What still makes the reward valuable |
| --- | --- | --- |
| The Fallen Champion | Pack Healing and put Lifeline on the rescuer. | Cinderbrand, the Bag of Holding or the Alchemy Jug. The Jug supplies real consumables without farming or trade. |
| The toll at Greymaw Pass | Use Longstrider to get into position before the timed fight. | Oathbow's marked prey or Marvelous Pigments that replace real construction materials. |
| The hollow howl | Use a temporary Stoneblood buffer against the pack. | Warning, a +1 enhancement rune or the cleansing stone. A craftable special rune can coexist with the +1. |
| Under the ice | Bring Light and prepare a rescue coat. | Frost Brand's weapon effects, cold resistance or a Bag of Holding. Rime supplies none of those defensive benefits. |
| The Ash Archivist | Bring Misty Step and a reserve Healing dose for the clerk. | Stoneheart, Flame Tongue or +2. A crafted weapon cannot replicate the fire rider and ignition. |
| Starve the forge | Keep Rain ready near the squad. | Adamantine, fire resistance or passive repair from the mending stone. A smith's ordinary work still takes time and supplies. |
| The spore ledger | Carry Antitoxin while one pawn copies the ledger. | Glamoured, Freedom of Movement or the oil of perfection. The workshop cannot buy a quality increase with a cheap bill. |
| The second funeral | Bring Light and a trap-finding scroll into the crypt. | +3, Disruption or the Jug. No craftable anti-undead execution or enhancement ladder. |
| The last beacon | Use a timed defensive buffer and protect the crew holding the objective. | Death Ward, Self-Repair or the immovable rod. Prevention of a lethal wound stays scarce. |

Keep Dawn Oath as the existing optional-objective choice. The replacements for previously claimed Cinderbrand and Stoneheart, other dungeon runes and equipment remain protected too. Road patrol remains a repeatable silver and XP contract. Never make an expedition pay fewer items, delay its XP, alter rescue credit or grant an extra choice because an industrial project is complete.

**A late colony still has a reason to go out.** Imagine a miner with a favorite masterwork sword, Quarry and the Balanced Grip tune. Winning +2 improves that same sword while keeping the mining benefit and the tune. Later the player can erase Quarry and bind Frost Brand for a raid on the foundry, or spend a Scroll of Disenchantment to move Quarry to another miner first. A second +2 can outfit a second fighter. A richer workshop gives the colony more good equipment worth enchanting.

**Watch the first magical weapon.** Even a utility inscription can overcome resistance to nonmagical weapon hits. Compare the cost and timing of equipping six fighters with Rime against the first Guild trip and temporary Magic Weapon. If this trivializes early encounters, adjust the recipe or its research tier. Keep a single meaning of magical damage across all three sources.

### Let discoveries help without making them compulsory

Prototype a **Study** order on a recovered item only after the three basic products work. Example links are an Alchemy Jug to Medicinal alchemy, Frost Brand to Rune binding, and Glamoured to Greater inscriptions. At an ordinary research bench an eligible researcher studies the selected loose item for 1,500 base work. Show the item, current project, credit and return destination. Respect reservations. Return the exact item unchanged. For a placeable tool, accept its packed state only. The player can skip the study and use or sell the treasure immediately.

Grant up to **20% of that project's base cost once per colony per project**, capped by the eligible work still needed. Require the matching active project and normal prerequisites. Store the study flag against a stable project ID at the same moment as the progress. A second copy, sale, rebinding, rename, board change or second map grants no extra progress. A completed or changed project, cancellation or missing item leaves the opportunity intact. Never teach the recipe for the studied item. If this is too cumbersome, remove the shortcut and retain ordinary research. No new research currency, drop table or additional claim step.

### Keep the loot pools separate in code

- [GuildGoods.Runes](../Source/Guild/GuildWorkshops.cs) currently derives from the broad list of all `GuildRune` definitions except Ember. The [crypt](../Source/Creatures/GuildCrypt.cs) draws a reserved rune chest from that pool and the [board](../Source/UI/GuildBoard.cs) uses it for its catalog. Freeze the current eligible IDs in a baseline test. Explicitly filter by source before adding any workshop definitions. Do not lower the chance of finding rare gear by filling the draw with cheap craftables.
- The [rune commands](../Source/Guild/GuildRuneOrders.cs) still need to find both families. Separate binding eligibility, disenchantment, catalog visibility, loot and production. Give workshop products their own source metadata and inspect the loaded definitions. The [Guild rune base](../Defs/RimRealms_GuildRunes.xml) carries the reward marker and sale restrictions. Never inherit it blindly. Use shared binding behavior, stable effect IDs and a specific target validator for each new effect.
- Keep [Wish](../Source/Spells/Utility/WishItems.cs) exclusions for all Guild rewards. Exclude finished workshop magic from item generation in the pilot so bulk quantity selection cannot bypass production. Leave ordinary resource wishes and legal research completion intact. Do not let Creation, generic salvage, scroll copying, Spell-Storing Item or dismantling turn one reward into two.

## Economy

**Starting cost model.** Recipe work, material supply, carrying weight, market value and actual consumption all matter. Start near 120% of raw input value for most finished goods, rounded to readable prices. Verify real trader spreads and wealth in game. Guild prices are a useful check, but the main dividing line is what an item does. A short-lived dose can be valuable in one fight. A rare relic can change the way a colony spends every day.

| Example | Input value | Proposed output | Question to answer |
| --- | ---: | ---: | --- |
| Healing | 18 medicine + 6 neutroamine + 15 silver = 39 | 48 | Is emergency recovery worth a medicine and 1,200 work when the player can tend normally? |
| Rain | 4.5 cloth + 10 herbal medicine + 6 silver = 20.5 | 26 | Is it worth keeping by a distant wooden storehouse despite firefoam and ordinary firefighting? |
| Rime | 47.5 steel + 40 jade + 25 silver = 112.5 | 135 | Does a cooler or melee binding justify spending a permanent special slot? |
| Fireball | 12 cloth + 46 chemfuel + 60 gold + 60 silver = 178 | 210 | Do manufacturing cost, danger and limited use preserve the advantage of a practiced caster? |

**Pack for The spore ledger.** Make two Healing potions, one Antitoxin, one Rain scroll and one Find Traps scroll. Budget 2 industrial medicine, 3 herbal medicine, 3 neutroamine, 7 cloth, 5 steel and 58 silver. That is 4,850 base work, 0.70 kg of supplies and a proposed 200 silver in stock. Scout the approaches, allow the copier three uninterrupted seconds and keep fire away from the original. All five products are optional. Test whether the extra safety was worth the supplies actually spent.

**Trade and wealth.** Let appropriate traders supply ordinary inputs and buy matching finished goods. Start with occasional small lots of basic potions and utility scrolls. Keep advanced supply player-made during the trial. Track the applied rune's value exactly once when loose, installed, worn, sold or recovered. Erasure removes the premium. Never grant both the loose rune's value and the same premium on the host. Verify caravan loading, CE bulk and mass, split stacks, stockpile wealth and multi-map transfers.

**Artificer contribution.** At level 2, Efficient Work gives **Work speed factor +25%** on six completions of one eligible recipe at a supported bench. For example, six Healing potions still consume six medicine, six neutroamine and 90 silver. At one base work per tick, processing takes 5,760 ticks instead of 7,200 before setup and hauling. A lab can favor the Alchemist's Local Extraction for ordinary local medicine or Continuous Run for eligible potions, giving **Work speed factor +42.9%** from the second consecutive batch through the twelfth. Neither manufactures extra doses or removes minimum costs. The Alchemist's field healing is separate from drinking a bottle. A stored spell is prepaid by a caster and remains limited by the existing item feature. A scroll is paid for by the colony and consumed by the reader. No extra subclass bonus, spell charge, free mastery use or automatic XP from making, reading or selling a stack beyond normal eligible work.

## Playable milestones

1. **Three products in a classless colony.** After the ordinary medicine baseline, make Healing, Rain and Rime. Keep the planned prerequisites in the internal test. A project whose products are still pending stays out of player builds until it unlocks something useful. Use the real research tree and bill menus with Core and Harmony, violent quests off. Include the prerequisite branches, test useful low-tech access and avoid shipping empty research nodes. Verify consumption on a bleeding patient, a fire extinguished before release, a fueled cooler, a melee wound and lossless transfer on a copied save with a real Guild scroll.
2. **Supply a real expedition.** Add Night Sight, Longstrider, Antitoxin, Light, Find Traps, Feather Fall, Lamplight and Lifeline. Run a caravan and a portal rescue. Recheck with a fully classless party. Measure time, materials, safe return, doses actually used and jobs saved. Compare a trip with a caster, a trip with supplies and a trip with both.
3. **Late workshop.** Trial the remaining advanced goods in separate groups. Compare a dozen Fireball readers with an ordinary raid defense, repeated Plant Growth with a hydroponics harvest and Invisibility with actual guards. Verify the workstation, skill, input and output of every row before adding it to the playable catalog. Drop products that only duplicate an existing item or require constant manual maintenance.
4. **Protect Guild value.** Compare all nine named reward lists, bonus choices, replacements, repeatable patrol and reserved rune chest membership against the untouched baseline. Return through both routes on separate fixtures. Verify XP on return, open the claim, cancel it, reload, select a reward and verify exactly one settlement. Run a mature workshop for a quadrum and ask which contracts remain worth the risk. If a craftable erases a signature reward's use, change that craftable first.
5. **Finish the player path.** Follow the [shared completion checks](Phase3Plan.md#completion-checks-for-each-change). Test job reservations, interrupted and simultaneous uses, save/reload before and after each payment, full inventory, no allowed ingredients, high skill, original class spell behavior, unsupported gear and optional providers. Review the research tree, bills, product info, carrier orders, gear menus, trade, active effects and guide in English and Simplified Chinese. Include commands outside the sheet in the handoff. Keep public guide and Workshop edits with their owners.
