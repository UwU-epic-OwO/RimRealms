# Designing magic items for RimRealms

[Guild contracts and rewards](GuildQuests.md) · [Core ownership](CoreArchitecture.md) · [Regression checklist](GameplayReview.md)

## The test for a new item

Ask what the colony can do with the item that a larger workforce still could not do. Then count the extra actions the player will take over a quadrum. An item that saves a pawn an hour by asking the player to repeat a command every day needs another design pass.

Use the tabletop fantasy as a starting point. Translate its effect into the economy, equipment and hazards of a RimWorld colony. A jug produces chemfuel, neutroamine, beer or psychite tea. Introducing a parallel set of ingredients just to service the jug would force players to manage another stockpile and another production chain.

- **Recurring work** should run from bills, storage rules, work priorities or passive effects. Let players configure priorities once. A forever bill must also behave sensibly when there are no valid targets.
- **Rare consumables** should offer a single order on the existing target. Show the cost and the consequences before commitment. Let a worker fetch the reagent. Respect reservations, forbidden items, reachability and cancellation. Never silently spend a rare item on the next random construction job.
- **Tactical effects** can justify a manual action when its timing changes the outcome. Preview danger at the target. Use the game's roof physics, damage types and resistance rules.
- **Mod compatibility** starts with using the actual item or blueprint. Keep its identity, material, enchantments and mod components. Prefer a capability check over a whitelist of vanilla items. Keep the Bag of Holding on the existing inventory, caravan and optional Combat Extended capacity paths. Do not introduce another packing screen.
- **Class requirements** belong on the relevant item. Explain the Thief exception once in Use Magic Device. Its class bypass does not waive the item's cost.
- **Balance** by changing scarcity, consumption, risk, scope or throughput. Administrative chores make poor balancing costs. A stat bonus is appropriate where it directly represents the object's purpose, as with carrying capacity.
- **Player-facing review** should cover the command, disabled reason, tooltip, job report, actual outcome, both languages and persistence. Test alongside at least one normal colony process that could compete for the same thing.

## Current field tools

| Item | Player decision | Simulation |
| --- | --- | --- |
| Immovable rod | Install a roof support. Inspect the red danger preview before releasing it with Mage Hand. | Native roof support and collapse. A released rod is packed and can be buried. |
| Marvelous pigments | Select an unstarted researched building blueprint. Inspect success chances and order painting. | Art workers fetch a tin. Cost and work increase difficulty. Artistic skill improves success. One tin replaces all materials or is lost on failure. Failure leaves a normal blueprint. Power, fuel and research requirements remain. |
| Oil of perfection | Select loose apparel or a weapon with quality below legendary. | A crafting worker spends one vial to improve the same instance by one grade. Durability and taint stay unchanged. |
| Cleansing stone | Configure a normal apparel bill, including quality and durability filters. | Crafters remove corpse taint. The original garment remains available for hauling. Clean apparel is excluded. |
| Mending stone | Arrange storage within four cells and set a repair ceiling. | Every hour the stone repairs up to three hit points on the most damaged eligible visible stored item. Worn, forbidden and reserved equipment is skipped. |
| Alchemy jug | Order bills and set target counts. | The first eligible bill produces one batch per 24 hours. A batch yields 15 chemfuel, 3 neutroamine, 6 beers or 4 psychite teas. Each jug has a shared cooldown across its bills. Haulers collect the result. |

Guild chests and non-patrol contract rewards use the same item factory. Placeable tools arrive packed for installation. Keep old reward definitions loadable when removing them from the new reward pool. The mason’s plumb line and rootfinder’s sash remain usable on existing saves.
