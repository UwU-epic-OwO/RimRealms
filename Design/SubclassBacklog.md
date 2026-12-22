# Next Core update — expand subclass choices

The [generated roster](../CLASS_GUIDE.md) covers the 48 subclasses in the [2024 Player’s Handbook](https://www.dndbeyond.com/sources/dnd/phb-2024). Wizard currently has Abjuration, Divination, Evocation and Illusion. Roster coverage alone does not guarantee feature parity.

Include the [spell and ability menu audit](AbilityMenuAudit.md) in this update and repeat its click checks for each new subclass before publishing.

## First milestone — Wizard

- [ ] Conjurer. Reuse summon ownership, sustained slots and displacement validation. Test caravans and dismissal.
- [ ] Enchanter. Use the existing control and save framework. Respect faction and prisoner rules.
- [ ] Necromancer. Reuse thralls, corpse protection, equipment and resurrection checks. Test loss of control and save reload.
- [ ] Transmuter. Make the stone benefit selectable and test reversion, implants and body restoration.
- [ ] Bladesinger. Give Bladesong a visible active state and validate equipment restrictions, melee weaving and expiry.
- [ ] For each, implement the full level track, school and spell choices, English and Chinese descriptions, recruitment rebuild, hostile use rules, save round trips and UI overflow checks. Keep published subclass identifiers stable.

## Expansion checklist for the twelve Core classes

These 22 options are absent across three official supplements. The five above are included in this count. Track revised versions once even when a legacy book also lists them.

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
