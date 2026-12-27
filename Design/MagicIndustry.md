# Colony magic industry

**Phase 3 proposal for playtesting** · [Development plan](Phase3Plan.md) · [Tuning](ArtificerTuning.md) · [Guild contracts](GuildQuests.md#contracts)

The party claims a Bag of Holding after The Fallen Champion. The caravan puts it to work on its next trip. Back at the colony a researcher studies the bag, then investigates Expanded storage. A tailor sets a bill for five more. The original bag stays in service.

**An expedition can start a new industry.** Some finds teach techniques that use ordinary materials forever. Others supply the scarce parts for each new item. The best contracts still hand over finished treasures that work immediately. An ordinary colony can do all of this without classes, spell slots or DLC.

[Ordinary research](#research) · [Potions](#potions) · [Scrolls](#scrolls) · [Enchantments](#enchantments) · [Study](#studying-recovered-items) · [Reproduction recipes](#production-after-discovery) · [Guild rewards](#guild-rewards) · [Economy](#economy) · [Playable milestones](#playable-milestones)

## Research

Choose a project in the normal research window. Add a small **Arcane crafts** branch with the following projects and links to their products. Use ordinary research speed and tech-level rules. Costs are base research points. Keep each vanilla prerequisite visible. A colony can pursue any branch independently after the first project. These eight projects make 19 products from ordinary materials. Seven [discovery projects](#discovery-projects) add repeatable recipes for ten existing treasures.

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

A colony can start with Herbal alchemy for early personal effects, then research Drug production and Medicinal alchemy for curatives. To make Healing without buying finished medicine, research Medicine production and manufacture its ingredient at the same lab. These first eight projects have no study requirement.

The [ordinary medicine experiment](Phase3Plan.md#first-playable-review) stays under Medicine production. Its alternate local recipe still produces ordinary medicine. A new magical method never grants a class spell. An existing caster never has to research a spell they know. All 19 ordinary products work with Harmony and Core alone, even with violent quests disabled. Trade also provides a peaceful route to advanced discoveries.

### Running the workshop

1. Select the existing workbench, open **Bills** and add a learned recipe. Show ingredients, worker skill, product, effect, duration and restrictions before selecting it. Group by the product family where the vanilla menu allows. No new bench, skill, work tab or daily spell menu.
2. Choose a count, **Do until you have X** or a standing order. Use real ingredient filters, search radius, work priorities, permitted workers and output destinations. Count the actual product, including stack splits. Preserve the normal result of an interrupted job and the same unfinished work across reload.
3. Haulers take the product to ordinary storage. Include separate filters for potions, scrolls and workshop runes. A player can keep a reserve at home and put the remainder in an existing caravan, portal transfer or trade window. Give each product a stable definition, icon and translated name.
4. **First suggested bills.** Keep two Healing potions in the hospital, two Rain scrolls by the granary and one Find Traps scroll for the next expedition. Make permanent runes once for a chosen item. Never let a standing bill select a colonist's worn gear for alteration.
5. Each production bill makes one finished item. Work is base recipe work before pawn, building and tuning factors. The named skill is the minimum and the skill trained. Verify the loaded work giver accepts the actual bench and recipe. Retain bench fuel, electricity, skill, incapacity and research checks. Use existing vanilla ingredients directly, including cloth for a scroll and silver for its inscription. No empty bottle, parchment, ink, crystal, dust or intermediate reagent for these everyday goods.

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

Use a **fueled or electric smithy**, Crafting and a normal production bill to make a loose rune. No permanent charge, mana tank or item replacement. The first three require Rune binding. The others need Lasting runes. One special rune per item. A weapon or garment can also carry a +1 to +3 enhancement and one compatible [tuning](ArtificerTuning.md#enchantment-interactions).

| Rune | Crafting | Ingredients | Work | Value | Binding and effect |
| --- | ---: | --- | ---: | ---: | --- |
| Rime | 5 | 25 steel, 8 jade, 25 silver | 2,400 | 135 | Passive cooler or melee weapon. On a cooler, **Fuel consumption rate −20%** while running. On a weapon, **+1 cold damage** on a qualifying melee wound. |
| Lamplight | 5 | 15 steel, 6 jade, 20 silver | 2,000 | 95 | Headgear. Shine over a 4-cell radius for nearby workers. Toggle on the wearer. No sunlight for plants, fog reveal or benefit through walls. |
| Lifeline | 6 | 20 steel, 12 cloth, 10 jade, 30 silver | 2,800 | 165 | Torso apparel. Move speed factor +15% while physically carrying a downed ally on a rescue job. Ends on set-down or interruption. |
| Quarry | 8 | 30 steel, 10 plasteel, 8 jade, 40 silver | 4,200 | 275 | Melee weapon. Mining speed factor +20% on natural rock while equipped. Briefly illuminate the newly exposed tile after a successful dig. No extra resource yield. |
| Sure Grip | 8 | 30 steel, 10 plasteel, 5 gold, 35 silver | 4,500 | 280 | Melee weapon. Cancel one ordinary impact stagger while held. Recharge in 60 seconds. No immunity to stun, fear, forced movement or equipment loss. |
| Snaring | 9 | 25 steel, 12 devilstrand, 8 jade, 6 gold, 40 silver | 5,000 | 305 | Bow or supported direct-fire gun. The first qualifying wound on a fleeing hostile or hunted animal gives move speed factor −20% for 3 seconds. Recharge in 12 seconds. No extra wound. |

**Binding and recovery.** The player selects **Enchant** on the loose rune or gear, chooses the real item or wearer and sends a pawn to fetch the rune. Use the existing 180-tick gear job and native reservations. No change to quality, maker, material, ammo, condition or identity. An occupied special slot needs an explicit decision. Offer **Erase workshop rune** only for the six effects above. Warn that erasing destroys the inscription, returns nothing and preserves everything else. To recover the actual rune intact, spend the existing rare Scroll of Disenchantment. A reproduced Guild rune follows the same paid extraction rules as a found one. Never allow free erasure of these effects or a standing order to overwrite them. Unique relics remain ineligible.

**Cooler exception.** Select Rime and a compatible installed passive cooler. Reuse the fetch job and installation checks. Store one binding on the cooler and show remaining fuel and actual burn rate. No cooling while unfueled. Packing transfers the binding. Deconstruction or destruction yields no loose rune. Offer a separate removal order before dismantling with the same erase or paid recovery choice. Moving Rime from the pantry to a sword costs one scroll. The player can also leave the pantry running and forge a second Rime. Exclude any future cooler tuning that discounts the same fuel use.

**Stacking and combat.** A workshop weapon inscription occupies the normal special slot and makes the weapon magical under the [existing contract](MagicalDamage.md). A plain tune does not. Rime never grants Frost Brand's ranged bonus or fire protection. Preserve the qualifying damage checks in [GuildWeaponHit](../Source/Guild/GuildWeaponHit.cs). Snapshot Snaring at launch, validate the victim at impact and keep one cooldown on the actual item across swaps, extraction, rebinding and reload. Apply only the strongest movement condition from this family. A burst, simultaneous pellets and a second shooter cannot repeatedly stack the slow. Check ordinary and modded melee, ammo, mounting, fleeing and hunting. Hide incompatible weapons.

**Wearable safety.** One application per effect per wearer. Remove movement and lighting benefits on swap, death and map exit. Never move a corpse, use an unrelated carried pawn, or create an invisible mobile lamp after removal. Test a drafted rescue and an ordinary rescue, two headgear providers, darkness penalties and a second worker actually doing a job in the light. Allow the wearer to choose whether the light is worth revealing their position.

## Studying recovered items

The first time a colony brings home a Bag of Holding, it can use the bag immediately. Once a researcher studies the bag and completes the project, every qualified tailor can make more. A caravan can eventually leave with six bags even if the party only ever won one.

### From a find to a standing bill

1. **Inspect the offer.** Show the finished item's effect, the project it opens, whether the colony has already studied it and what each copy will cost. On materials, show the quantity and the bills they supply. The research tree shows locked projects with the missing example and where to get one. For example, “Expanded storage · Study a Bag of Holding · The Fallen Champion, Under the ice, dungeon chests or trade”.
2. **Study the real item.** Select a loose example or packed building, choose **Study**, then an awake, capable colonist who can research. Start with half a colony hour of uninterrupted analysis at the item. Respect reservations, forbidden status and access. Use the familiar Study icon and progress bar. No bench, Guild standing, mechanitor, spell, class level or Artificer needed for analysis.
3. **Keep the original.** Successful study records the discovery for the entire colony and returns control of the exact item or stack unchanged. It gives zero research points. The player may equip, install, consume, sell or lose the original afterwards. A component just studied can be spent on the first bill after research. Every other prerequisite still applies.
4. **Research the technique.** The normal Research window now permits the project once the other prerequisites are met. Pay the full research cost at the indicated bench. Allow studying an example before the colony can undertake its research. Show outstanding requirements in the completion letter.
5. **Produce as many as needed.** Add the unlocked bill to an existing bench. Each completion pays the listed inputs once. Use normal counts, ingredient filters and work priorities. The technique stays learned. Only the ingredients and work recur. Bills requiring a scarce component start at **Do 1 time**. Let the player explicitly choose a stock target or continuous production.

Use the installed Biotech signal chip as the reference for `requiredAnalyzed`, `CompProperties_CompAnalyzableUnlockResearch`, 0.5 hours and `destroyedOnAnalyzed=false`. Verify the native path with Core alone, including analysis of packed buildings. Use the smallest Core adaptation needed for unsupported targets. Keep the dependency list unchanged. Store discoveries by stable identity across saves, maps and languages. A second copy, interrupted job, two researchers or a second board cannot advance research twice. No new blueprint items.

**Keep a discovery recoverable.** A found, traded or pre-update example is equally valid. Offer study on a matching bound rune through its actual host, including worn gear with the owner's permission. Do not extract it, consume a scroll or reset recharge. Permit installed tools to be studied in place if supported, otherwise show the normal uninstall step. Warn before spending or selling the last unstudied example. Reacquisition must remain possible. A crafted copy teaches nothing extra.

### Discovery projects

These seven projects extend the eight ordinary projects. Each row requires the single example shown and the listed prior research. Use a simple research bench or better unless marked high-tech. The discovery is an actual prerequisite. No amount of routine bench work alone reveals the technique.

| Project | Points | Study one | Other prerequisites | Enables |
| --- | ---: | --- | --- | --- |
| Arcane assembly | 600 | Arcane component | Rune binding | +1 rune and cleansing stone |
| Expanded storage | 900 | Bag of Holding | Arcane notation, Complex clothing | Bag of Holding |
| Protective weaving | 1,100 | Cold Resistance rune | Rune binding | Cold, Fire and Lightning Resistance runes |
| Everlasting alchemy | 1,400 | Alchemy Jug | Medicinal alchemy, Arcane assembly | Alchemy Jug |
| Flame binding | 1,600 | Flame Tongue rune | Lasting runes, Arcane assembly | Flame Tongue rune |
| Frost binding | 1,600 | Frost Brand rune | Lasting runes, Arcane assembly | Frost Brand rune |
| Greater runes | 2,000 | +2 rune | Lasting runes, Arcane assembly, Microelectronics, high-tech bench | +2 rune |

Cold Resistance is the sample for the common insulating weave. Identify it on all three info cards. This gives a player choosing between Frost Brand and Cold Resistance a reason to take the defensive option even when the colony has plenty of warm clothing. The +1 rune comes from studying the material itself, so a colony can make its first enhancement without already owning one.

### Production after discovery

**One new material for the whole expansion.** An **arcane component** is a physical, reusable research example and a consumable ingredient. Trial value 250 silver, mass 0.2 kg, stack limit 25. Haul, store, reserve and trade it like a component. There is no general magic fuel, exchange counter, fragment tier or separate reagent for each boss. Keep it out of the 19 ordinary products and all Artificer feature costs.

Each recipe makes one item of the existing kind. All use Crafting at the stated minimum. A smithy can be fueled or electric. The Bag uses either tailoring bench. Plain components in the Lightning Resistance recipe are the vanilla industrial component. Check recipe work givers in the loaded game. Pack newly made buildings for installation. Price the original and its copies alike.

| Finished product | Bench and skill | Arcane components | Other ingredients | Work |
| --- | --- | ---: | --- | ---: |
| Bag of Holding | Tailoring bench 8 | 0 | 60 cloth, 30 devilstrand, 20 gold, 180 silver | 6,000 |
| Cold Resistance rune | Smithy 8 | 0 | 30 plasteel, 40 jade, 25 gold, 240 silver | 7,000 |
| Fire Resistance rune | Smithy 8 | 0 | 30 plasteel, 35 devilstrand, 25 gold, 240 silver | 7,000 |
| Lightning Resistance rune | Smithy 8 | 0 | 30 plasteel, 6 components, 25 gold, 240 silver | 7,000 |
| +1 rune | Smithy 6 | 1 | 50 steel, 15 gold, 120 silver | 4,000 |
| Cleansing stone | Smithy 6 | 1 | 60 jade, 10 gold, 150 silver | 5,000 |
| +2 rune | Smithy 10 | 2 | 40 plasteel, 15 gold, 175 silver | 8,000 |
| Flame Tongue rune | Smithy 10 | 2 | 25 plasteel, 40 chemfuel, 15 gold, 90 silver | 8,000 |
| Frost Brand rune | Smithy 10 | 3 | 40 plasteel, 35 jade, 15 gold, 90 silver | 9,000 |
| Alchemy Jug | Smithy 10 | 3 | 20 jade, 10 gold, 50 silver | 10,000 |

**Two kinds of scale.** Five additional bags take 300 cloth, 150 devilstrand, 100 gold, 900 silver and 30,000 work. The original bag can stay with the caravan. Two Flame Tongues take four arcane components plus the regular inputs. A colony can have the expertise for both orders while only having enough parts for one sword. A +2 bill makes a loose rune directly. It never consumes an equipped +1 weapon.

**The Jug pays for itself over time.** Each copy retains the existing one-batch-per-day rule. It can supply neutroamine, chemfuel, beer or tea. A Jug cannot produce arcane components. Compare three working Jugs with trading for neutroamine and growing extra herbs. If the colony can immediately finance another Jug by selling the output, raise the material cost or reduce component availability before changing the existing Jug.

## Guild rewards

**Missed a reward?** [Guild contracts and dungeon finds](GuildRecovery.md) covers all seven examples, including the player who took +2 and wants Flame Tongue. The [development build](Phase3Status.md) already includes peaceful orders and the ten payouts below. The proposed expansion offers four ways to earn each payment. Choose silver and one component at 0 reputation, two components at 5 or one specific finished example at 10. Each group shares a wait across its four jobs. A [targeted dungeon lead](GuildRecovery.md#dungeon-maps) offers two routes to any example from zero reputation.

### Proposed contracts

For the ten returning jobs, use the existing [reputation requirements and contract keys](GuildQuests.md#contracts). Rank here means the posting's minimum reputation, independent of party level. Keep scaled silver, XP on return, goodwill, reputation, objectives, rescuing the scout and existing travel rules. Only the item part of these offers changes. A row with a single material payout has no choice to make. All other rows give **one** of the three listed options. The existing optional Dawn Oath choice still applies when earned and available.

| Contract | Reputation | Item payment | What the colony gets |
| --- | ---: | --- | --- |
| Road patrol | 0 | 1 arcane component, repeatable | A reliable first discovery and continuing supply after named jobs close. |
| The hollow howl | 0 | 2 arcane components | Make two +1 runes or split the haul between a cleansing stone and a rune. |
| The Fallen Champion | 0 | Cinderbrand, Bag of Holding or Alchemy Jug | Keep the full opening choice. The Bag and Jug can both start an industry. |
| The toll at Greymaw Pass | 0 | Cinderbrand, Oathbow rune or 2 arcane components | Choose immediate combat power or parts for the smith. |
| Under the ice | 0 | Frost Brand rune, Cold Resistance rune or Bag of Holding | A strong weapon, a whole family of protective runes or caravan capacity. Each works immediately. |
| The Ash Archivist | 10 | Stoneheart charm, Flame Tongue rune or +2 rune | Keep a rare ward or bring home one of two advanced techniques. |
| Starve the forge | 10 | Adamantine rune, mending stone or 3 arcane components | Choose a finished defense, a workshop tool or enough parts for a Jug. |
| The spore ledger | 10 | Freedom of Movement rune, oil of perfection or 3 arcane components | Equip one pawn, improve a prized item or stock the workshop. |
| The second funeral | 20 | +3 rune, Disruption rune or Alchemy Jug | All three are ready to use. A second route to the Jug for colonies that took the Bag. |
| The last beacon | 20 | Death Ward rune, Self-Repair rune or immovable rod | Three finished rewards with no manufacturing bill. |

**Keep the promise of the footage.** A new colony can still claim and equip Cinderbrand, take a Bag of Holding or install an Alchemy Jug straight from The Fallen Champion. Neither top-rank contract pays materials in place of its finished choice. Preserve Wounding and Dragon Slayer as the respective Cinderbrand replacements and Seal of Refuge as Stoneheart's replacement. Dawn Oath still occupies its own conditional choice. A craft, trade or study never sets a unique claim flag. Check the exact filmed claim against the final board before release. Flag any mismatch to the trailer and guide owners.

**Keep the displaced items in circulation.** Warning, Marvelous Pigments, Fire Resistance and Glamoured retain their existing dungeon sources. Cleansing stones and +1 runes also gain production. Retain the independent crypt's dedicated rune draw and finished tools. Keep all existing definitions loadable. Do not put the 19 ordinary products into these treasure draws. A colony should still be excited to find an intact tool or a costly rune, even after researching it.

### What remains scarce

- **Only the ten products in the discovery table gain bills from the current reward set.** Keep Cinderbrand, Dawn Oath, Stoneheart, Seal of Refuge, +3, Death Ward, Disruption, Oil of Perfection, the Scroll of Disenchantment and other unlisted treasures outside production. Keep all their live effects. Materials never substitute for a disenchantment scroll.
- **A finished reward saves the entire bill.** A recovered Frost Brand equips a fighter now, teaches Frost binding and saves three components plus other inputs and 9,000 work for that first blade. A subsequent copy still saves a full bill. A bag remains useful on another hauler. The first rare find can matter before electricity or advanced research.
- **Keep a renewable supply.** [Repeatable jobs](GuildRecovery.md#repeatable-contracts) and chosen finds let players replace lost examples and replenish components after all nine named jobs close. Keep finished rewards usable immediately. Every acquisition route leads to the same study order, prerequisites and bills.
- **Keep peaceful colonies independent.** Use [ordinary trade and guaranteed orders](GuildRecovery.md#peaceful-acquisition). Rotate missing examples through settlement and exotic stock alongside components. Allow one specific order every seven days for silver even without merchant visits. Review sell-only definitions and trader filters together. Allow buying and selling components and restrict supplier sales of finished examples to these channels. Keep other rare rewards out of generic trader stock.
- **Watch the first magical weapon.** Even a utility inscription can overcome resistance to nonmagical hits. Compare six Rime weapons, the new +1 bill and temporary Magic Weapon. Keep a single definition of magical damage. If this trivializes early fights, tune cost or timing.

### Board, saves and production rules

1. **Persist the promise.** The [ledger](../Source/Guild/GuildLedger.cs) currently reconstructs shortlists and handles Road patrol as silver only. Save the reward version, option IDs, quantities, replacements and conditional bonus eligibility when the posting is generated. Qualify the bonus through the actual objective. Preserve pre-update active postings, accepted jobs, returning parties and pending claims under their original rules, including silver-only patrols. New terms begin at the next refresh. Never reopen a closed job or replace an owned item.
2. **Pay exactly once.** Show guaranteed silver separately from the item payout in the board, native quest, letter and claim. Make the full option list and quantities visible before acceptance. Road patrol and The hollow howl show **Collect payment** with the fixed stack, even when there is no choice. Do not require a fake selection. Validate the stored option, place the correct stack or packed item and settle once. Failed placement leaves the claim retryable without partial payment. Test cancel, save, claim from another board or waygate and reload. No extra XP, silver, materials, goodwill or claim flags.
3. **Separate sources from behavior.** [GuildGoods](../Source/Guild/GuildWorkshops.cs) currently lists almost every rune for both the [crypt](../Source/Creatures/GuildCrypt.cs) and [board](../Source/UI/GuildBoard.cs). Keep explicit membership for treasure, trade, study and production. The board's catalog should show how each item is obtained. The [rune orders](../Source/Guild/GuildRuneOrders.cs) use the same binding and extraction rules for a given effect regardless of origin. An existing +2 rune has one definition and one value whether found or made.
4. **Prevent free copies.** Exclude components, study examples and finished magic from free item generation through [Wish](../Source/Spells/Utility/WishItems.cs) or Creation. A research wish still respects missing analysis. Fabricate may perform an eligible bill only after all prerequisites and with every real ingredient. No component refund from erasing, extraction, dismantling, cancel after completion or generic salvage. Never reset charges by packing or studying. Verify the same stack count through splitting, hauling, interrupted work, transfer, trade and reload.
5. **Artificers improve throughput.** Apply eligible work speed tuning to the bill, including copies made by an ordinary coworker. Local Extraction applies only to its designated medicine recipe. A tuned bench cannot save an arcane component, skip analysis, waive a skill requirement or multiply the output. Equipping a crafted rune leaves both the original equipment and any compatible tune intact.

## Economy

**Starting cost model.** Recipe work, material supply, carrying weight, market value and actual consumption all matter. For the 19 ordinary goods start near 120% of raw input value, rounded to readable prices. Verify real trader spreads and wealth in game. Guild prices are a useful check, but the main dividing line is what an item does. A short-lived dose can be valuable in one fight. A rare relic can change the way a colony spends every day.

| Example | Input value | Proposed output | Question to answer |
| --- | ---: | ---: | --- |
| Healing | 18 medicine + 6 neutroamine + 15 silver = 39 | 48 | Is emergency recovery worth a medicine and 1,200 work when the player can tend normally? |
| Rain | 4.5 cloth + 10 herbal medicine + 6 silver = 20.5 | 26 | Is it worth keeping by a distant wooden storehouse despite firefoam and ordinary firefighting? |
| Rime | 47.5 steel + 40 jade + 25 silver = 112.5 | 135 | Does a cooler or melee binding justify spending a permanent special slot? |
| Fireball | 12 cloth + 46 chemfuel + 60 gold + 60 silver = 178 | 210 | Do manufacturing cost, danger and limited use preserve the advantage of a practiced caster? |

**Pack for The spore ledger.** Make two Healing potions, one Antitoxin, one Rain scroll and one Find Traps scroll. Budget 2 industrial medicine, 3 herbal medicine, 3 neutroamine, 7 cloth, 5 steel and 58 silver. That is 4,850 base work, 0.70 kg of supplies and a proposed 200 silver in stock. Scout the approaches, allow the copier three uninterrupted seconds and keep fire away from the original. All five products are optional. Test whether the extra safety was worth the supplies actually spent.

**Trade and wealth.** Let appropriate traders supply ordinary inputs and buy matching finished goods. Start with occasional small lots of basic potions and utility scrolls. Limit advanced trader supply to the [discovery stock](#what-remains-scarce) during the trial. Track the applied rune's value exactly once when loose, installed, worn, sold or recovered. Erasure removes the premium. Never grant both the loose rune's value and the same premium on the host. Verify caravan loading, CE bulk and mass, split stacks, stockpile wealth and multi-map transfers.

**Value a contract against production.** With trial components at 250 silver, a +1 rune uses 615 silver in inputs against its current 750 value. A Bag of Holding costs 635 against 800. A Jug costs 1,000 against 1,100. Use actual trader quotes for buying and selling. Track sale proceeds from patrol materials alongside scaled silver and XP. Compare a full quadrum of patrols with ordinary manufacturing, including injuries and time away. If players take patrols purely to sell components, adjust resale or the material payout before changing the named rewards.

**Artificer contribution.** At level 2, Efficient Work gives **Work speed factor +25%** on six completions of one eligible recipe at a supported bench. For example, six Healing potions still consume six medicine, six neutroamine and 90 silver. At one base work per tick, processing takes 5,760 ticks instead of 7,200 before setup and hauling. A lab can favor the Alchemist's Local Extraction for ordinary local medicine or Continuous Run for eligible potions, giving **Work speed factor +42.9%** from the second consecutive batch through the twelfth. Neither manufactures extra doses or removes minimum costs. The Alchemist's field healing is separate from drinking a bottle. A stored spell is prepaid by a caster and remains limited by the existing item feature. A scroll is paid for by the colony and consumed by the reader. No extra subclass bonus, spell charge, free mastery use or automatic XP from making, reading or selling a stack beyond normal eligible work.

## Playable milestones

1. **Three products in a classless colony.** After the ordinary medicine baseline, make Healing, Rain and Rime. Keep the planned prerequisites in the internal test. A project whose products are still pending stays out of player builds until it unlocks something useful. Use the real research tree and bill menus with Core and Harmony, violent quests off. Include the prerequisite branches, test useful low-tech access and avoid shipping empty research nodes. Verify consumption on a bleeding patient, a fire extinguished before release, a fueled cooler, a melee wound and lossless transfer on a copied save with a real Guild scroll.
2. **Prove discovery before expanding the catalog.** Claim the Bag from The Fallen Champion, study it, finish Expanded storage and make five more without another expedition. Complete a patrol, study its single component and use that very unit to make a +1 rune. A second bill waits for another component. Repeat with a peaceful trader in a classless Core-only colony. Keep the old claims working until each new payout has a functioning use.
3. **Supply a real expedition.** Add Night Sight, Longstrider, Antitoxin, Light, Find Traps, Feather Fall, Lamplight and Lifeline. Run a caravan and a portal rescue. Recheck with a fully classless party. Measure time, materials, safe return, doses actually used and jobs saved. Compare a trip with a caster, a trip with supplies and a trip with both.
4. **Late workshop.** Add the remaining discovery bills. Verify all seven prerequisites, all ten existing products and repeat production. Trial the remaining advanced goods in separate groups. Compare a dozen Fireball readers with an ordinary raid defense, repeated Plant Growth with a hydroponics harvest and Invisibility with actual guards. Verify the workstation, skill, input and output of every row before adding it to the playable catalog. Drop products that only duplicate an existing item or require constant manual maintenance.
5. **Migrate and exercise the board.** Compare legacy claims, existing industry promises and new offers. Exercise all nine named jobs, twelve repeatables, conditional choices, unique replacements and both dungeon modes. Run the [recovery checks](GuildRecovery.md#acceptance-checks-for-implementation) on both travel routes and a peaceful colony. Run a mature workshop for a quadrum. Record which finished items, samples and materials players choose after completing their research.
6. **Finish the player path.** Follow the [shared completion checks](Phase3Plan.md#completion-checks-for-each-change). Test job reservations, interrupted and simultaneous uses, save/reload before and after each payment, full inventory, no allowed ingredients, high skill, original class spell behavior, unsupported gear and optional providers. Review offers, study orders, missing examples, research tree, bills, product info, carrier orders, gear menus, trade, active effects and guide in English and Simplified Chinese. Include commands outside the sheet in the handoff. Keep public guide and Workshop edits with their owners.
