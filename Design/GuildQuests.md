# Phase 2 · Adventurers, guild contracts and quest rewards

[Roadmap](Compatibility.md#core-roadmap) · [Phase 1 maintenance](Phase1Maintenance.md) · **Proposal only**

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

Magic items remain a Phase 2 code and content project. The current main branch only contains the Use Magic Device weapon ownership rule; it does not contain these item templates yet.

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
