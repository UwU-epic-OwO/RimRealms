# Core subclass expansion

The [development roster](../CLASS_GUIDE.md) now covers 70 subclasses. The 48 from the [2024 Player’s Handbook](https://www.dndbeyond.com/sources/dnd/phb-2024) retain their existing save identifiers. The 22 additions below are RimWorld adaptations. Their exact mechanics and cooldowns are in the guide.

## First milestone — Wizard

- [x] Conjurer. Transpose the caster or swap with an ally. A second, short-lived construct or other eligible spirit shares no persistent bond. Only the primary summon can reserve a spell slot.
- [x] Enchanter. Use Wisdom saves and the existing charm framework. Split eligible control spells and interrupt an attacker. The capstone extends control without rewriting recruitment or memories.
- [x] Necromancer. Restore allied undead with ranked spells, raise stronger bound dead, harvest your own servant or trigger a burst when one falls. The corpse remains separate from the servant.
- [x] Transmuter. Tune a personal stone to movement or one of six resistances. Master Transmuter heals fresh wounds only. It cannot replace body parts or remove implants.
- [x] Bladesinger. Activate Bladesong with a melee weapon, no torso armor and no physical shield. Weave spells into melee hits. Song of Defense is off until enabled because it spends slots.
- [x] The four new school specialists cast their own school 25% faster. The normal Wizard preparation table still applies.

## Before the combined release

- [x] Check 22 level tracks, progression serialization, recruitment rebuilds, unique commands, English and Simplified Chinese keys, and the 70-subclass spell menu scan.
- [x] Exercise Wizard transposition, echo dismissal, held-slot recovery, selectable stone factors, free casting, reaction recovery and Bladesong equipment gates in a temporary colony.
- [x] Run [player-facing menu checks](AbilityMenuAudit.md) in English and Simplified Chinese at two resolutions.
- [x] Reload a full colony save with an active sustained construct and echo, stored stone selection, song timer and reaction settings. Travel out and back with both spirits, dismiss the echo and verify one recovery timer on dismissing the original. The test assigned the stone and song state directly before saving.
- [x] Verify a slain servant releases its gear and corpse, the death burst spares allies, and voluntary dismissal causes no explosion.
- [x] Run controlled mixed-faction combat checks with hostile adventurers. Verify concealment, friendly targets, resource use and cooldowns in the expansion combat probe.
- [ ] Before publication, check interrupted caravan travel, non-default UI scaling, modded melee weapons and physical shields, and observe automatic reactions in a full unscripted raid.

## Implemented additions by supplement

| Class | [Heroes of Faerûn](https://www.dndbeyond.com/posts/2082-weave-your-tale-in-the-forgotten-realms-with-8) | [The Horrors Within](https://www.dndbeyond.com/posts/2191-become-the-monster-in-the-shadows-with-7) | [Arcana Unleashed](https://www.dndbeyond.com/posts/2209-harness-magical-might-with-these-8-arcana) |
|---|---|---|---|
| Bard | College of the Moon | College of Spirits | — |
| Cleric | Knowledge | Grave | Arcana |
| Fighter | Banneret | — | Arcane Archer |
| Monk | — | — | Warrior of the Mystic Arts |
| Paladin | Oath of the Noble Genies | — | — |
| Ranger | Winter Walker | Hollow Warden | — |
| Rogue | Scion of the Three | Phantom | — |
| Sorcerer | Spellfire | Shadow | — |
| Warlock | — | Undead | Vestige |
| Wizard | Bladesinger | — | Conjurer, Enchanter, Necromancer, Transmuter |

## Legacy candidates

This is a second-pass shortlist for 5e conversions. Sources include [Xanathar’s Guide](https://www.dndbeyond.com/sources/dnd/xgte), [Tasha’s Cauldron](https://www.dndbeyond.com/sources/dnd/tcoe), the 2014 core books and setting supplements. Merge renamed options with their modern equivalents. Review setting dependencies before committing to each conversion.

| Class | Additional candidates |
|---|---|
| Barbarian | Ancestral Guardian, Battlerager, Beast, Giant, Storm Herald, Wild Magic |
| Bard | Creation, Eloquence, Swords, Whispers |
| Cleric | Death, Forge, Nature, Order, Peace, Tempest, Twilight |
| Druid | Dreams, Shepherd, Spores, Wildfire |
| Fighter | Cavalier, Echo Knight, Rune Knight, Samurai |
| Monk | Ascendant Dragon, Astral Self, Drunken Master, Kensei, Long Death, Sun Soul |
| Paladin | Conquest, Crown, Oathbreaker, Redemption, Watchers |
| Ranger | Drakewarden, Horizon Walker, Monster Slayer, Swarmkeeper |
| Rogue | Inquisitive, Mastermind, Scout, Swashbuckler |
| Sorcerer | Divine Soul, Lunar, Storm |
| Warlock | Fathomless, Genie, Hexblade, Undying |
| Wizard | Chronurgy, Graviturgy, Order of Scribes, War Magic |

Artificer needs its own class design before Alchemist, Armorer, Artillerist, Battle Smith, Cartographer and Reanimator can join the roster. Track playtests, third-party material and other classes separately. Revisit spell-grant feats including Fey Touched, Shadow Touched and Ritual Caster alongside that work.
