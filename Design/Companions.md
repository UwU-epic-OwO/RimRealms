# Companion ownership

The Ranger bond has one owner and one companion. Both pawns save references in OriginComp. A valid link must agree in both directions. A map departure alone never clears a link. A dead companion may be flagged destroyed by RimWorld while its corpse still owns the pawn, so the owner saves that reference until the body is gone. Death of the Ranger releases the bond.

## Animal compatibility

Selection checks the player's faction, native animal classification, current state, exclusions and existing ownership. No animal definition names or fixed anatomy templates are required. A social bond only influences sort order. The mod leaves animal training, assignment, working AI and relationships in place. Commands use the animal's pathing and RimWorld jobs. Creatures that cannot melee, move or accept normal jobs may need a dedicated adapter.

The companion receives stat factors through ClassPart, protection through HeroDamage, and shared magic on successful self-casts. Companion participation gives the Ranger credit in the existing defeat XP pool. Assist respects manual orders and the automation pause. The next automatic command check is deferred for six seconds after a manual order.

## Spirit lifecycle

A primal wolf uses the existing summoned animal implementation with a permanent ownership check. It has its own reference outside the timed spell summon list. Dismissal, downing and death detach the spirit. A saved flag tracks the free first call even across bond changes. Subsequent calls and revivals pay one available shared slot after success. Only a fresh, accessible body that passes the existing safe resurrection checks may be revived. The spell preserves missing parts.

## Regression scenarios

Use a disposable three-colonist fixture and a smoke build. Pass `-rimdndclass -rrframeworks` on every run.

1. Run `-rrbeast` to create PrimalCheck. For Medieval Overhaul and its dependencies, add `-rrmedieval` to test its direwolf.
2. Load PrimalCheck with `-rrbeast -rimdndreload`. Check caravan departures and returns, revival, release, spirit loss and recall, and coexistence with Summon Beast.
3. Load the Core profile's PrimalCheck with `-rrtrial`. Observe a live attack and save FallenBond.
4. Load FallenBond with `-rrtrial -rrfallen`. Verify corpse identity and revival, then save SpiritBond.
5. Load SpiritBond with `-rrtrial -rrprimalwolf` and inspect the restored companion page.

The caravan fixture creates the party directly and exercises the game's map reentry. Additional tests are needed for mods replacing caravan formation, custom animal job drivers and nonstandard resurrection systems.
