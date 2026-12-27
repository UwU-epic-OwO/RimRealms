# Phase 2 · Adventurers, guild contracts and quest rewards

[Roadmap](Compatibility.md#core-roadmap) · [Phase 1 maintenance](Phase1Maintenance.md) · **Phase 2 · Core**

This is the Phase 2 baseline for existing saves. The [proposed Phase 3 payouts](MagicIndustry.md#proposed-contracts) introduce material rewards and [study unlocks](MagicIndustry.md#studying-recovered-items) on future postings. Retain the terms below for existing postings, accepted contracts and outstanding claims.

The [Phase 3 development build](Phase3Status.md) already adds study, revised payouts and peaceful supply orders. The [expedition proposal](GuildRecovery.md) expands Road patrol into a choice of twelve repeatable jobs across three payment groups. It also offers two routes to a chosen find and local loot choices in all nine layouts. The tables below preserve the Phase 2 baseline.

## Development build

Build a notice board under Misc for 25 wood. It works without power or research. The colony shares one contract and one independent dungeon lead across boards. Choose Vanilla, Simple or Adventurers’ Guild from the board header. This preference is independent of the character sheet. The two columns scroll separately. The Magic items tab shows all current rewards with their effects and links to native info cards. Read the [magic item design principles and implementation checklist](MagicItems.md) before adding or changing items.

### Contracts

Opening the board lists the available contracts for seven days. Browse locked jobs to see their requirements. Each posting previews a nearby destination, one to five world tiles from the home board. The repeatable patrol is available alongside named contracts. A posting cycle can expire without penalty. Confirmation creates an ongoing RimWorld quest, selects it in Quests and places a world site. The native quest records the guild as an involved faction and shows the destination and guaranteed silver. Violent quests must be enabled. Ordinary raider frequency does not control these encounters.

| Job | Objective | Base silver |
| --- | --- | --- |
| The Fallen Champion | Down or kill a Fighter guarded by a Cleric and Ranger. Right-click the prisoner and choose Free prisoner. | 300 |
| The toll at Greymaw Pass | Defeat a Ranger and evade or fight two accomplices. Win within two hours of arrival for the bonus. | 300 |
| The hollow howl | Down or kill Hollowthroat, the leader of three adult wargs. Leave the marked area, break sight or stun the leader during the three-second warning. A damaging howl slows its victims for two seconds. | 300 |
| Under the ice | Free the scout in the northeast chamber and bring both the scout and a rescuer home alive. The scout joins the colony. The guards can be bypassed. | 300 |
| The Ash Archivist | At 10 reputation, face a Wizard, Paladin and Rogue. Free the clerk before returning home. | 500 |
| Starve the forge | At 10 reputation, enter the foundry and destroy both supply depots in either order. A Fighter and a Ranger guard the wings. Neither guard needs to die. | 500 |
| The spore ledger | At 10 reputation, enter the toxic grotto. Have one colonist spend three uninterrupted seconds copying the ledger in the north chamber. Losing the book before finishing fails the job. | 500 |
| The second funeral | At 20 reputation, enter the crypt and break the phylactery to kill the lich permanently. The entrance clue identifies a side chamber. | 750 |
| The last beacon | At 20 reputation, hold the center of the volcanic cavern for 20 cumulative seconds against two waves. At least one awake, standing party member must stay within four cells. | 750 |
| Road patrol | Repeatable. Defeat a Rogue accompanied by a Fighter. | 150 |

The contract takes its level from the party when accepted. Floors are 3 for ordinary contracts, 7 for Ash, Sabotage and Archive and 10 for Lich and Signal. Contract level scales pay and classed opponents. The warg pack uses ordinary adult stats. Multiply base silver by (level + 1), divide by four and round down. A level 3 Fallen contract pays 300 silver, a level 10 one pays 825, and level 20 pays 1,575. Show the amount the player will receive, even when it takes several stacks.

Pay experience when the first eligible survivor makes it home. Under the ice also requires the freed scout to reach home alive. Surviving classed colonists who were there at victory and can still level get the full amount each. Use one day of the contract level’s work XP allowance, half for a patrol, and one and a half for the lich or beacon. Use the level 19 allowance at 20. A level 3 rescue pays 400 XP and a level 10 lich pays 2,700 XP. This is a combat award, so working earlier that day does not reduce it. The objective is to make expeditions worthwhile for a party that could otherwise have stayed home and worked. A late claim, a reload and changing boards must never repeat the XP.

A single 18-day countdown starts at acceptance. The vanilla Quests tab displays it through QuestPart_Delay. Complete the objective and bring a survivor home before it expires, including time spent in combat or underground. Avoid a marked strike by leaving the circle, breaking sight or stunning the leader. Withdrawing before victory or losing the party fails the job. The prisoner uses RimWorld’s PrisonerWillingToJoinQuestUtility and Free prisoner action. For optional rescues, freeing the prisoner before or after victory counts until a participant gets home. Under the ice requires the scout and at least one expedition member to return. Collect payment at any guild board afterwards, or use Collect payment on the home waygate.

Distinguish guaranteed pay, one choice from the contract shortlist, and possible finds inside an independent dungeon. Dungeon leads offer loot only. The item catalogue describes the entire pool. Named contracts offer three choices each.

| Contract | Choose one |
| --- | --- |
| Fallen | Cinderbrand, Bag of Holding, Alchemy Jug |
| Greymaw | Cinderbrand, Oathbow rune, Marvelous Pigments |
| Ash | Stoneheart charm, Flame Tongue rune, +2 rune |
| Warg | Warning rune, +1 rune, cleansing stone |
| Sabotage | Adamantine rune, Fire Resistance rune, mending stone |
| Rescue | Frost Brand rune, Cold Resistance rune, Bag of Holding |
| Archive | Glamoured rune, Freedom of Movement rune, oil of perfection |
| Signal | Death Ward rune, Self-Repair rune, immovable rod |
| Lich | +3 rune, Disruption rune, Alchemy Jug |

Previously claimed Cinderbrand is replaced by Wounding on Fallen or Dragon Slayer on Greymaw. Seal of Refuge replaces a claimed Stoneheart. An eligible optional objective adds Dawn Oath as a fourth choice until claimed. This sword is usable by everyone and grants a Paladin 6 extra radiant damage on wounding melee hits.

Named jobs close on success or failure. Success grants 10 reputation and goodwill plus a choice of magic item. An optional rescue or a timely Greymaw win adds 5 to both and unlocks Dawn Oath for that claim. Patrol pays 5 of each and silver. The board tracks previously claimed blades and Stoneheart even after sale or destruction. Gear carried by guild members can also be looted.

### Guild relations

First contact registers a hidden RimWorld faction with no settlements. Reputation gates work and reward choices. Native goodwill controls diplomacy. Offer 300 unforbidden silver within five cells of the board for 20 goodwill, or declare a feud while free of obligations. Hostility blocks new work and leads. Expect retaliation after a day and every ten days thereafter while violent quests are enabled. Allied guild parties can answer raids by mutual enemies once every three days. Each dispatched member has a class, a magic blade and a ward. The inspect pane identifies the guild. Its hidden faction still owns the pawn and ordinary prisoner recruitment restrictions apply.

### Travel choice

Use the travel menu beside the theme selector to choose Caravan or Portal. This preference persists with the colony and affects future contracts and dungeon leads. Caravan remains the default.

Portal mode delivers a gate near the notice board. Select it to assign explorers and supplies. Select the illuminated double arrows in the entry hall and confirm the return party. The native transfer dialog releases the selected colonists from draft when confirmed. A victory letter points to the stairs and the return letter points to the waygate. Select Collect payment on the home gate to open the board directly. Choose one reward. If the gate is empty, payment offers to close it. Decline to fetch more loot. Closing is always a separate confirmation. Standard contracts use the same classed enemies and prisoner rules in underground rooms. The lich retains its soul vessel and resurrection countdown. No duplicate world site is created. Independent leads and contracts can coexist. Unvisited exploration gates expire after 18 days. Once visited, keep the gate until everyone returns. Closing it abandons any remaining loot. A contract gate stays open until settlement or failure and cannot close on the party.

### Dungeon maps

The ice cave, toxic grotto and volcanic cavern can each appear on independent expeditions and lich quests. A matching contract selects its own cavern when that particular stair or portal generates the map. Existing pocket maps keep their saved floors and actors.

- The ice cave uses marble rock, limestone, cold blue light and fractured glacier. The outer crescent reaches the scout from the east. A diagonal fissure passes the northern watch. Crystal spires give cover until shattered.
- The toxic grotto has limestone walls and winding mycelium beds. Two paths reach the back of the archive behind a rock screen. Breaking a green cap exposes flesh within three cells and line of sight to 15% toxic buildup before resistance. Ordinary damage that leaves the cap intact is safe.
- In the volcanic cavern, three open lanes converge on a metal platform surrounded by slate and volcanic crust. Vents emit blind smoke once revealed. A Fighter and Ranger attack from the sides when transmission starts. A Rogue and Wizard enter from the north at ten seconds. Leaving the ring pauses the clock. Extra defenders cannot speed it up.

**Guide maintainer handoff** · See the new Cavern expeditions chapter in both languages. Use Free prisoner (释放囚犯) on the scout and send both survivors home. This rescue is mandatory and gives no Dawn Oath bonus. Right-click the archive ledger and choose Copy ledger (抄录账簿). The beacon needs no activation command. Moving into the ring starts the timer. Breaking glowing green mushrooms is hazardous.

Request a site one to five world tiles away independently of contracts. Unvisited leads expire after 18 days. Another lead requires the previous site to close and seven days to pass. Travel to the stair and choose explorers. Nine layouts vary the approach to the north gallery, with different barracks, room sizes, corners, furnishings and trap positions. Use optional medieval furnishings when available. Watch for wooden spike traps, loose supplies, old chests and a sealed crate. Spike traps become visible when the room is unfogged. This does not grant the exploring pawns knowledge of the trap for pathfinding. Use the open lanes alongside the traps. A chest releases its item once, whether opened or shot apart. A dormant rogue reveals itself within four cells and line of sight. See Invisibility and Truesight extend detection to sixteen cells. Living defenders have provisions while on guard. Capturing, recruiting or removing a guard ends that support. New equipment and garrisons apply to newly generated encounters. Core supplies classed guards. With monster sites enabled, Bestiary can replace one guard or disguise a mimic as a chest. Without Bestiary, only animals with verified external creature profiles qualify to replace a guard.

The lich has a separate quest site. Breach a wall of the plasteel vault to reach the phylactery. Stone screens, two extra traps and four permanent armed skeletons defend the outside. A lich restored after the body is lost reappears outside the walls. The skeletal lich and his sentinels count as undead and need no food, sleep or comfort. Breaking the vessel kills the lich immediately and prevents resurrection. Otherwise killing the lich starts a two-hour timer. Save the dead pawn reference and timer so the same necromancer can rise after reload. If the body is destroyed the vessel supplies a replacement.

### Equipment

- A wounding melee attack keeps the source weapon's actual damage definition, armor interaction and material. Cut, stab and blunt hits can trigger a separate resistance-aware effect. Cinderbrand and an Ember rune add 3 fire damage. Dawn Oath adds 6 radiant for a Paladin. No blanket armor bypass applies.
- [Enchantments](MagicItems.md#equipment-enchantments) apply to compatible weapons and apparel. Recover a special effect or a +1 to +3 enhancement with a scroll of disenchantment. The other slot stays on the item. [Phase 3](ColonyMagic.md#artificer-and-roster-expansion) adds Artificer crafting alongside colony production.
- Stoneheart adds 12 percentage points of sharp and blunt armor. A Cleric can break a worn Seal of Refuge for 30 temporary HP for 60 seconds. A level 13 Thief meets both class gates.
- The Bag of Holding adds 35 kg caravan capacity and 40 carrying capacity. Combat Extended adds 35 inventory mass capacity and 25 bulk. The six [guild tools](MagicItems.md#current-field-tools) replace the two work belts in new rewards. Existing belts remain loadable.


### Persistence and verification

Run `-rimdndclass -rrcontracts` with `-rrrescue`, `-rrarchive` or `-rrsignal`. Repeat with `-rrcaravan`. Reload Halfway and Owed with the same flags plus `-rimdndreload`. On separate Halfway copies, add `-rrlostrescue`, `-rrlostarchive` or `-rrlostsignal` respectively to verify failure without payment. Use `-rimdndclass -rrguild` with `-rrcrypt` or `-rrlich` and one of `-rrice`, `-rrtoxic`, `-rrvolcanic` to force each cavern outside its contract.

Disposable runs covered all three contracts by both routes, the native prisoner command, interrupted copying, switching beacon defenders and single settlement after reload. Both independent and lich maps generated with every cavern. Breaking a mushroom affected a nearby unprotected colonist and spared a distant one. Vents emitted smoke on adjacent cells. The probes control movement, jobs and combat timing. They leave live wave difficulty, escort survival and combat with other mods to further testing.

Use `-rimdndclass -rrcontracts` on a fresh colony for the foundry. Add `-rrwarg` for the hunt. Test each with a home portal and repeat with `-rrcaravan`. Reload Halfway and then Owed with the same switches plus `-rimdndreload`. Check that the unbroken depot or named warg persists, one survivor brings the party home, and one XP award and one payment settle the job. Repeat Halfway in the foundry with `-rrlostdepot` to verify that a missing building cannot grant victory. For independent maps and the lich, add `-rrcloister` or `-rrfoundry` to the corresponding dungeon checks below.

The disposable Core runs passed both routes and both depot orders, including a vanished target, saved claims, dodging the howl and interrupting it with a stun. An English portal raid at level 20 with all DLC, ISEKAI, CE and both content modules resumed in Simplified Chinese and settled once for 2,625 silver and one item. Automated checks use simulated travel and controlled damage. They do not measure difficulty or whether an ordinary party can win without casualties.

**Guide maintainer handoff** · The new hunt is available immediately. At 10 reputation the sabotage job always takes the party to the foundry. Caravan parties use the surface stairs and portal parties enter directly. Attack the two red supply depots west and east of center, then take the glowing stairs back. The cloister has sheltered side walks and an exposed marble aisle. The foundry has wood-floored service passages that bypass the guards. These steps are in both in-game guide translations.

`Source/Guild/GuildLedger.cs` owns the charter, deadlines, closed jobs, reward history and active references. Existing saves start with an empty ledger. Keep saved enum names and job bit positions stable. The site generates opponents once. After victory the ledger retains the eligible party, so deleting the site cannot create a second encounter or erase payment. A paid claim cannot reopen.

Build with `Build.ps1 -Smoke`. In an isolated profile with Harmony and Core, use `-rimdndclass -rrguild` and a fresh copy of a vanilla colony. Run again with each output copied to `autostart.rws` in sequence — Offer, Travel, Battle, Claim, Paid. Inspect `classes.txt` and the complete game log. Other cases use the same flags plus one switch.

| Input | Additional switch | Check |
| --- | --- | --- |
| Offer | `-rrbench` | Research gate and both pigment outcomes on the vanilla fabrication bench |
| Offer | `-rrtools`, `-rrjobs` | Installation, daily bill priority, item preservation, stockpile repair, roof prediction and collapse, work giver and pawn job execution |
| Offer, then Waygate | `-rrgate` | Gate without world travel, closure guard, save with explorer inside, return and retire |
| Offer | `-rrmission` or `-rrsoul` | Native quest, armed skeletons, provisions, drafted return order, XP, payment command, stacked silver and one packed reward |
| Fresh colony | `-items` | Wish, recipes, attunement, seal consumption, armor and fire injury |
| Offer or Claim | `-board` or `-rrchinese` | Set the matching language in Prefs first. Check the heading, three board styles, list and details, reward catalogue and native countdown. |
| Travel | `-expiry` | Unvisited site removed |
| Battle | `-retreat`, `-rrlate` or `-loss` | Withdraw before victory, exceed the deadline in combat or lose the last survivor afterwards |
| Paid | `-catalogue` | Rank, Greymaw and Archivist encounters, stun, unique rewards |
| Fresh colony | `-rrdiplomacy` | Hidden faction, hostility, fully equipped parties, allied aid with random adventurers disabled |
| Fresh colony, then Buried | `-rrcrypt` | Independent site, linked pocket map, reachable chests, one payout, exit after reload |
| Fresh colony, then SoulVault | `-rrlich` | Native quest, timer across reload, same pawn rises, destroyed body, vessel and final death |
| Fresh colony, then Runed | `-rrgear`, then `-rrbound` | Bag capacity, CE wearer stats if enabled, one rune, steel mace after reload |
| Fresh colony with Medieval Overhaul | `-rrmedieval` | Apply the rune to a provider weapon and retain material and identity |

Probes move real caravans directly to destinations and force leader deaths. They cover state transitions and persistence. They do not measure travel balance, full live combat, visual readability at speed or compatibility with every modded attack. Check the actual portal and rune jobs, allied raid trigger, loot economy and optional mimic roll in play. Review those before release. Public guide and Workshop copy belong to the documentation owner.

## Original proposal and future ideas

The sections below preserve the initial design questions and sequencing. The development notes above describe the implemented rules.


## Priority decision

Design contracts, encounters and their rewards together. The first test should answer whether leaving a well-defended colony is worth the risk. [Bestiary expeditions](../Guides/Bestiary.md#caravan-expeditions) already exist. Guild reputation, contracts and the rewards described here are future work.

1. **Guild access.** Consider a notice board for low-tech colonies and a communications console for higher-tech colonies. Both should open the same contract records.
2. **Encounters.** Use classed enemies and existing creatures in Core. Bestiary and compatible monster mods can supply optional variants. Keep one viable path with Core alone.
3. **Rewards.** Offer a meaningful choice on the first successful expedition. Test equipment eligibility, value and ownership immediately. Defer production, bulk trade and enchanting to [Phase 3](ColonyMagic.md).

## Candidate: The Fallen Champion

A former adventurer and a mercenary company occupy a ruined fortress. This is a candidate for the first contract. The original guardian hunt below remains an alternative.

| Stage | Player decision | Save and reload check |
| --- | --- | --- |
| Offer | Compare the danger, optional prisoner rescue and reward choices. Accept or decline. | The same offer retains its destination, terms and deadline. |
| Travel | Choose a caravan, supplies and a retreat route. | Reloading creates neither a second site nor a duplicate party. |
| Assault | Face a classed leader with two supporting roles. Give the boss a visible action the party can interrupt or counter. | Preserve injuries, spent charges and objective progress. |
| Rescue or retreat | Risk a detour for the prisoner or leave before losing the party. | Resolve the rescue and retreat independently. Retrying cannot duplicate a prisoner. |
| Settlement | Choose one magical reward and return home for reputation. | Save before and after choosing. Deliver the item and reputation once, even if the site disappears. |

Open decisions include the exact boss counter, whether the rescue changes the reward pool, and what happens if the returning caravan is lost. Prove this loop before adding another family. Later candidates include a rogue archmage, a necromancer’s crypt, a dragon hoard, a missing expedition, a rival company and a sealed vault.

## What the guild is for

The guild is a persistent campaign layer connecting the colony to the world map. It should answer four questions: who is offering work, what happens if I accept, what do I get, and what changes afterwards. It should reuse RimWorld quest and world-map entry points rather than introduce a nested campaign engine.

- **Charter and reputation.** A colony earns a guild charter through a first contract, a resident adventurer, or a small dedicated guild building. Keep the first implementation to one charter per player colony and an integer reputation value. Named guilds, halls and faction politics are later content packs.
- **Contracts.** A small board offers one to three contracts. Each shows rank, estimated enemy level, environment, primary reward, secondary condition and failure consequence before acceptance. Expiry and refresh happen on the world clock, not real time. A player can decline without punishment.
- **Roles.** The guild provides contracts and support, not free super-soldiers. Classed colonists form the party. Caravans and new travel helpers handle arrival and return. Combat uses the same real-time rules, saves, injury and death as ordinary raids.
- **Rewards.** Base pay, reputation and one chosen item from the contract. A successful optional objective upgrades the choice. Rewards are committed only on confirmed success. Failure can mean retreat, injury or lost deposit, never silent double payment.

## Quest families and the first playable slice

| Family | Purpose | First implementation |
|---|---|---|
| Hunt | Fight a named dangerous creature or a strengthened pack in a natural lair. | One named beast with one readable special attack, two supporting creatures and a hunt reward. |
| Reclamation | Clear an occupied place held by classed enemies. | One small ruin or camp with a leader, guards and a recover-object objective. |
| Contract duel | Defeat a strong rival party with classed builds, a leader and a specialist. | Reuse adventurer party generation at the contract's fixed rank; no arbitrary stat buffs. |
| Boss expedition | Combine an elite leader, terrain or mechanic and retained reward. | Later milestone; do not block the first guild loop on custom boss room art. |

**First slice.** One guild charter, one generated map site, one guardian boss with two support roles, one completion reward that can only come from that quest, return-to-colony settlement, and save/reload at every stage. The boss must do something the player can recognize and respond to; increasing only its hit points is not a boss design. The chosen reward should be desirable to more than one class but not mandatory for any build.

After one contract works, test three contracts across two families, two signature rewards and one guild rank-up. Only expand the contract catalogue after a full accept → travel → fight → claim → return → reload cycle is dependable. Do not combine this prototype with crafting, economy or town-management work.

## Rewarding without breaking a colony

- **Unique on success.** A reward is generated or unlocked from a contract record, never spawned when the letter appears and never duplicated by reopening the site or reloading a save. Quest state and payout live in one persisted record.
- **Anti-farming.** A named contract cannot be offered infinitely at the same reward. Once completed or failed it closes. Repeatable bounties pay ordinary silver, reputation or supplies; signature items require a new qualifying contract and a scarce token.
- **Choice over loot rain.** Offer one reward from a short list for the party or colony. Strong signature items appear rarely and visibly. Bosses do not drop a full catalogue.
- **No forced hard lock for regular classes.** Ordinary magic weapons and armor can be useful to anyone. Class-specific benefits should be explicit requirements so Use Magic Device has something meaningful to bypass. A non-Thief Paladin should not be handed a Rogue-only item as its only reward.
- **No production shortcut yet.** Quest reward items are finished objects. Until the production phase, they are not dismantlable into repeatable components, not buyable in bulk and not produced by bills. Their defs should still carry proper value, quality, material and source metadata so later systems can reuse them.

## Magic-item design questions

Start with existing vanilla and modded weapons or apparel where possible. Test a Medieval Overhaul weapon alongside a vanilla equivalent. Decide how eligibility, charges, recovery, attunement, passive triggers and activated powers appear to the player. Accessories, curses and unique artifacts can follow once ownership survives trade, death and reload. The released Thief feature permits borrowing coded weapons. Bypassing a future relic requirement is a separate design decision.

## First magic-item reward set

Use only a few templates to validate the reward loop.

- **A simple weapon enchantment** that adds a small elemental effect on real hits and works for any wielder.
- **A class-attuned relic** with one strong requirement, such as a Paladin-only holy avenger, plus an ordinary baseline weapon attack. This tests requirement display, partial benefits and Use Magic Device.
- **A single-use scroll or talisman** as a consumable alternative reward, to prove that item activation is separate from spell slots. UMD may bypass its class prerequisite but still consumes the item once.
- **A defensive charm** that competes for a limited slot with the offensive choices, so rewards require a decision.

These early proposals predate the playable rewards. See [Magic items](MagicItems.md) for current rules and tests.

## Failure, retreat and consequences

The party can withdraw if it reaches an exit or a companion carries a downed member away. Retreat forfeits completion rewards and reputation but preserves recovered people and their gear. Death is governed by existing game rules and optional revival spells. A TPK moves the contract to failed without spawning a duplicate. Ambushes during travel remain ordinary travel events; contract target state must not accidentally trigger twice.

## Out of scope for the first guild milestone

- Enchanting benches, potion chains, scroll industries, mass-produced magic equipment and economic supply chains. These remain in [ColonyMagic.md](ColonyMagic.md) as the industry phase after questing is fun.
- Custom storytellers and an endgame crisis.
- Full settlement simulation, named guild halls for every faction and voiced quest givers.
- Balance by hidden stat multipliers. Difficulty comes from encounter composition, enemy class builds, legal tactics and explicit player settings such as spell-rank caps.

## Backlog

- [ ] Write the guild charter, reputation and contract record schema with save migration rules.
- [ ] Prototype one contract board through vanilla quest interfaces; verify offer, decline, expiry and reroll do not advance combat RNG unexpectedly.
- [ ] Choose one first contract, the fortress or the guardian hunt. Implement one leader, two support roles and one settlement record.
- [ ] Add one reward item for general use and one with an explicit class prerequisite; verify UMD bypass and ordinary non-owner refusal.
- [ ] Implement single settlement of rewards across success, retreat, death, save/reload and map removal.
- [ ] Test one complete campaign loop in an isolated save: accept, travel, fight, claim, return, reload and confirm no duplicate reward.
- [ ] Only then add a second quest family, reputation rank-up and a boss expedition.
- [ ] Revisit production and magic industries after quest rewards are stable and audited.
