# Designing magic items for RimRealms

[Guild contracts and rewards](GuildQuests.md) · [Core ownership](CoreArchitecture.md) · [Regression checklist](GameplayReview.md)

## The test for a new item

The [Phase 3 proposal](MagicIndustry.md#studying-recovered-items) gives ten existing treasures repeatable recipes. Study preserves the original. Six recipes consume arcane components and four use ordinary materials alone. [Revised contracts](MagicIndustry.md#proposed-contracts) supply both materials and ready-to-use items. Preserve the original effects, paid extraction and uncraftable Scroll of Disenchantment. The implementation notes below describe the shipped systems.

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
| Immovable rod | Install a roof support. Inspect the red danger preview before releasing it with Mage Hand. | Native roof support and collapse. Pack the released rod clear of predicted or pending collapse cells. If no nearby safe placement exists the rod is lost. Exercise the collapse resolver itself, including the letter it builds for crushed items. |
| Marvelous pigments | Select an unstarted researched building blueprint. Inspect success chances and order painting. | Art workers fetch a tin. Cost and work increase difficulty. Artistic skill improves success. One tin replaces all materials or is lost on failure. Failure leaves a normal blueprint. Power, fuel and research requirements remain. |
| Oil of perfection | Select loose apparel or a weapon with quality below legendary. | A crafting worker spends one vial to improve the same instance by one grade. Durability and taint stay unchanged. |
| Cleansing stone | Configure a normal apparel bill, including quality and durability filters. | Crafters remove corpse taint. The stone is reusable. Labor and a bill are the cost, so a standing laundry order never needs replacement charges. The original garment remains available for hauling. Clean apparel is excluded. |
| Mending stone | Arrange storage within four cells and set a repair ceiling. | Every hour the stone repairs up to three hit points on the most damaged eligible visible stored item. Worn, forbidden and reserved equipment is skipped. |
| Alchemy jug | Order bills and set target counts. | The first eligible bill produces one batch per 24 hours. A batch yields 15 chemfuel, 3 neutroamine, 6 beers or 4 psychite teas. Each jug has a shared cooldown across its bills. Haulers collect the result. |

Guild chests and non-patrol contract rewards use the same item factory. Placeable tools arrive packed for installation. Keep old reward definitions loadable when removing them from the new reward pool. The mason’s plumb line and rootfinder’s sash remain usable on existing saves.

## Equipment enchantments

**Phase 3 proposal.** See [weapon tuning and enchantments](ArtificerTuning.md#enchantment-interactions) for how a paid adjustment could coexist with the two current slots. The rules below describe existing equipment.

A favorite weapon or piece of apparel can hold one special effect and one enhancement from +1 to +3. Select loose equipment and choose Enchant, or target an item or its wearer with a rune. A pawn retrieves the reagent and spends 180 ticks applying it. A worn item stays on its owner. An occupied slot must be emptied first. Select a scroll of disenchantment and choose the slot to recover. One successful extraction consumes one scroll and returns one reusable rune. A ward's remaining recharge follows its rune.

The original equipment keeps its identity, damage definitions, quality, durability, stuff, magazine and other components. Old Ember bindings load as a special enchantment. Unique guild relics, stacks and disposable weapons are excluded. Test unusual verbs before advertising compatibility. Ranged effects require a supported projectile path. Passive Warning can also work on other weapons.

### Combat rules

- Each enhancement level grants 5% weapon damage or 5% less injury to covered parts, with only the strongest covering layer applied. Armor effects run after normal wound resolution. Resistance to the same element from several sources halves damage once.
- Follow the [Core damage contract](MagicalDamage.md). Weapons with either slot filled count as magical against defenses restricted to nonmagical attacks. Native physical damage retains its family. The actual tool or projectile decides whether a hit cuts, pierces or bludgeons. The weapon remains subject to armor. DamageDef authors can specify a DamageFamilyExtension for unusual damage types.
- Save the launch state even for an unenchanted shot. A later weapon swap, spell expiry or extraction must never alter it. CE and vanilla retain ownership of trajectories, magazine use, penetration and impact. Additional effects require a damaging, undeflected hit. A secondary damage event cannot trigger the rune again. Read the primary verb at launch. A configured burst of two or more rounds uses the burst column even in CE single fire. Saved shots keep the weapon class and rune they had at launch.
- Each qualifying projectile adds typed damage based on physical damage actually dealt to the pawn. Keep fractional amounts. Each pellet has already paid for spread and armor interaction. Never divide by burst length or pellet count a second time. A Frost Brand minigun round dealing 10 adds 1.5 cold. A Flame Tongue pellet dealing 5 adds 2 from a pump shotgun or 1 from a burst shotgun. Defenses against the extra damage still apply.
- A weapon info card reports the physical enhancement separately from the rune’s flat melee damage or ranged percentage and per-hit cap. Clicking the native Damage row also explains the extra damage and gives a conditional example. Keep its physical value intact. When CE omits this row, use the loaded projectile and explain per-pellet damage. For melee use the melee damage or average DPS explanation. Tint the original equipped material, including CE platform layers, and preserve its alpha, texture and pose. An independent overlay will drift with recoil and can obscure the silhouette. Keep the projectile visibly distinct while making trails and impacts secondary to reading the fight. Do not replace the projectile or alter its physics. An instant hit without a drawn projectile has no flight trail. Throttle impact sounds and sparks for automatic weapons and pellet volleys.
- Flame Tongue also uses Fire Bolt’s terrain ignition rules on wounding impacts and supported bullet landings. One ignition attempt per cell per second keeps a shotgun pellet cloud from rolling repeatedly. Check flammable and nonflammable terrain separately from the chance to ignite the wounded pawn.
- The cap covers direct ranged rune damage. Melee retains the rune's listed flat damage. The separate +1 to +3 enhancement affects physical damage first. A killing blow needs no extra wound. Flame Tongue ignition and Disruption execution each get at most one attempt per target every 60 ticks, shared across attackers. The timer starts on the attempt and resets on load. Delayed burning and executions are outside the direct damage cap.
- Warning can only predict queued enemy raids within three game hours. A successful raid also wakes sleepers. Oathbow automatically marks the first hostile it injures. A different enemy cannot replace a living target on the same map during the 30-second oath.
- Glamoured adds one point of pawn beauty per wearer, even without a model or with another apparel renderer. Additional pieces do not stack. It can also borrow a stored garment's graphic on the same layer. Losing the model ends the disguise. Cast-Off can shed unlocked gear immediately and does so automatically when burning. Feather Fall reduces crushing injuries. Freedom helps with restraint, snow and passable terrain, without enabling travel through walls.
- Guild postings offer a selection by contract, and each crypt reserves one chest for the rune pool. Keep ordinary runes class-independent when adding [Artificer crafting in Phase 3](ColonyMagic.md#artificer-and-roster-expansion).

### Balancing weapon runes

A restriction should buy a meaningful advantage when its condition is met. Check whether a player who knows the threat would deliberately bring the specialist weapon. Compare it against the best general option on the same target. For a single rifle hit dealing 20 physical damage to a dragon, Dragon Slayer adds 20 force while Flame Tongue offers 8 fire before resistance. Against a human the same Dragon Slayer adds nothing. Price and reward frequency should reflect both the strength of the payoff and how often it helps in a RimWorld colony.

Use Flame Tongue as the baseline for reliable direct damage. Trade some damage for defense or immediate battlefield effects. Reserve stronger peaks for a scarce target, a committed quarry or a critical hit. Evaluate actual damage after mitigation, healing, executions, temporary HP and crowd consequences such as fire separately. A theoretical drawback that rarely matters before a raid ends is a poor reason to reduce damage. Keep the effects automatic and let existing pawn jobs handle the response.

| Rune | Burst | Single | Maximum per projectile | Trade-off |
| --- | ---: | ---: | ---: | --- |
| Flame Tongue | 20% | 40% | 12 | Reliable fire damage and ignition |
| Frost Brand | 15% | 30% | 10 | Protects the wielder from fire |
| Dragon Slayer | 50% | 100% | 30 | Force damage against dragons only |
| Disruption | 30% | 60% | 20 | Radiant damage and possible execution against undead and fiends |
| Life Stealing | 40% | 80% | 20 | Critical hits against living enemies grant temporary HP |
| Wounding | 10% | 20% | 8 | Creates a separate bleeding injury |
| Oathbow | 30% | 60% | 18 | Force damage against the marked enemy only |

Wounding puts pressure on the victim during the fight. Only the extra injury has a bleed coefficient of 0.12 per severity, twice the vanilla cut value of 0.06. Leave the original hit, unrelated injuries, bloodless anatomy and normal tending rules alone. Natural healing works. Old saves keep the same injury class and definition. The same-pawn comparison measured 0.353 versus 0.176 in vanilla and 0.551 versus 0.276 in CE. Tending the extra wound stopped only its bleeding. Actual blood loss depends on the body part and other game modifiers. Do not count delayed blood loss as direct damage.

### Regression sequence

Build the smoke DLL and run a copy of the Guild Offer save with Harmony, Core, Tasty Armory Core and Steppe Warriors. Run again with Combat Extended and Combat Extended Guns enabled before Tasty Armory. Use `-rimdndclass -rrguild -rrench`, then load the resulting Enchanted save with `-rimdndclass -rrguild -rrenchload`. Check the latest run in classes.txt and review the entire game log. A save converted from vanilla to CE may report missing stuff on vanilla flak equipment. Recheck the saved CE colony separately.

The probe uses the mod's actual saber, lamellar armor and bow. It launches native projectiles, exchanges weapons and calls the engine impact on a controlled target. This isolates launch and impact from accuracy, cover and travel time. The rifle is a vanilla assault rifle or an AKM from CE Guns. Also check the Enchantments filter using the English board and Simplified Chinese board runs.

### Live firefights

Use a separate copy of an inhabited player map for every run. Keep Tasty Armory Core and Steppe Warriors enabled. For the CE runs also enable Combat Extended with ammunition and Combat Extended Guns. Load the CE save once under that mod list before measuring. Use the smoke build with `-rimdndclass -rrguild` and one switch from the table.

| Switch | Ordinary combat | Combat Extended |
| --- | --- | --- |
| `-rrdragon` | Dragon Slayer bolt-action and assault rifles | Dragon Slayer bolt-action rifles and AKMs |
| `-rrsingle` | Flame Tongue bolt-action rifles | Same rifles with .303 British FMJ |
| `-rrminigun` | Frost Brand miniguns | Same weapons with NATO FMJ |
| `-rrfight` | Flame Tongue assault rifles and pump shotguns | Flame Tongue AKMs and pump shotguns with buckshot and slugs |
| `-rrrapid` | Frost Brand miniguns and Wounding chain shotguns | Same weapons with NATO ammunition, buckshot and slugs |
| `-rrusas` | CE only | Flame Tongue USAS-12 automatic shotguns with three shells per burst and nine pellets per shell |
| `-rrplain` | CE only | USAS-12 control with all equipment unenchanted |

The dragon hunt pits twelve shooters against twelve 12-year-old wild fire skywyrms. Verify their dragon tag, exclude friendly fire from the measured damage and reject any force bonus on a human. The other fights have two teams of twelve pawns wearing lamellar armor with a +2 enhancement except in the control. Mixed fights use barricades. Do not interrupt CE hunkering or cover jobs to retarget shooters. The USAS-12 stress tests use open ground away from the starting colonist. Give the game time to refresh the firing lanes, then run normal attack jobs for 1,080 ticks. The observers in Tests/GuildFirefight.cs count distinct launched projectiles, physical impacts, blocked and lethal hits, eligible contacts, physical damage, eligible damage, requested bonus and final bonus. A gun used in melee also carries the enchantment. Record butt strikes separately and exclude their bonus wounds from projectile totals. Inspect the latest block of classes.txt and the game log together. A green assertion alone can miss exceptions in the game's projectile tick loop.

Compare CE magazine expenditure times pellet count against launches. Check the rate independently from the rune and configured burst and sum the capped bonus for every eligible impact. For the unconditional runes in these tests, every eligible impact must produce one typed damage event and the requested amount must match the sum. Report final bonus damage divided by all physical damage from the same shots, including killing blows. This measures the direct contribution in one fight. It excludes delayed fire, melee and any change to future shots caused by earlier kills. Do not compare raw damage totals from different fights as a DPS measure.

### Dragon Slayer field check

In the first 1,080-tick hunt with the specialist rates, all 137 eligible ranged hits on wild fire skywyrms produced the expected force damage event. The direct contribution is lower than the listed rate where a hit reached the ceiling, a target died or defenses reduced the extra damage. These results cover the Core skywyrm race. External dragons depend on their creature profiles.

| Combat | Weapon | Eligible impacts | Physical | Extra force dealt | Increase |
| --- | --- | ---: | ---: | ---: | ---: |
| Vanilla | Assault rifle | 63 | 959.06 | 462.01 | 48.17% |
| Vanilla | Bolt-action rifle | 22 | 519.00 | 453.00 | 87.28% |
| CE | AKM | 38 | 1,031.67 | 511.18 | 49.55% |
| CE | Bolt-action rifle | 14 | 396.08 | 336.09 | 84.86% |

### Suppression regression

On RimWorld 1.7.5041 the initial USAS-12 probe checked an 8 by 8 area around (150, 97), then placed its west firing line at x = 145. The last pawn spawned on the industrial component deposit at (145, 102). CE's cover search tried to read neighbors of a missing region. A trace before and immediately after spawning identified the same blocked cell. No movement or spell was required to reproduce it. Discard those earlier stress measurements.

The firing field now includes both lines and every row. Check each position after the preparation ticks and check all pawns again before starting combat. The corrected unenchanted control completed with 1,170 pellets and more than 300 cover searches before enabling the compatibility guards.

In normal play, `ExtendedSuppressionGuards` declines smoke requests for off-map pawns and pawns without the suppression component. It declines cover searches without a valid passable region. The `-rrplain` probe checks a rock cell and invokes both CE methods on a despawned fighter after the battle. The guards leave CE's suppression calculation, target selection and smoke jobs intact.

### CE hunkering diagnostic

The mixed minigun and chain shotgun fight logged one “hunkering without suppression” error and the enchanted USAS-12 fight logged two. The same stack occurred without RimRealms. On RimWorld 1.7.5041 with CE 17.8.0.0, stage two lines of twelve pawns ten cells apart, give them miniguns and chain shotguns with buckshot and issue one attack order per pawn. Let CE run its own tactical jobs. The timing is intermittent. Repeated volleys produced a downed pawn with zero suppression, a false suppression flag and 75 hunker ticks at game tick 1054. Its next rare tick at 1055 triggered the error. The diagnostic observer only read the fields. A replay of that save with just Core, Harmony and CE reproduced the error on the same pawn.

In this CE build, `CompSuppressable.AddSuppression` clears the amount and flag when the pawn cannot react, including while downed. It leaves `ticksHunkered` until the component interval update. The tactical manager can run first. `TryGiveTacticalJobs` reads `IsHunkering` before checking `Downed`. A timer between 1 and 239 with the flag clear triggers CE's own error and recovery. Look for this stack separately from invalid cover cells. The original Guild fights lacked per-pawn traces, so the exact transition in each of those fights is unknown.

The Guild build tested here predates the Phase 1 Suppressability stat part on main (2a9ff17). That modifier changes the amount on the reactive path. CE returns before reading the stat in the downed case. When integrating main, preserve both the Phase 1 stat part and the Guild cover and smoke guards. Both branches currently define `Source/Compatibility/ExtendedSuppression.cs`. Recheck classed pawns after integration. Do not suppress the CE log or reset valid suppression to handle this diagnostic.
