# Spell targeting review

Manual target rules were compared with D&D 5e/2024 creature, object and point targeting. RimWorld adapts time and ranges, so some intentional differences remain. This pass fixes the concrete usability gaps without making automatic or hostile AI waste attacks on helpless targets.

## Implemented rules

### Downed creatures

A downed creature is still a creature target.

- Manual hostile spells now accept downed enemies through a scoped manual-target context. Auto target searches and hostile adventurers never enter that context and continue skipping downed enemies.
- Single-target Strike spells, Magical Missile, Guiding Bolt, Inflict Wounds, damage prayers and Grave damage resolve on a downed enemy instead of silently skipping them. Direct Strike damage uses an explicit manual-release flag carried through concentration ticks.
- Healing already accepted downed patients of either faction. Bless now accepts a downed willing ally too.
- Automatic casts still do not select downed targets. Automatic area damage retains its previous downed exclusion to avoid wasting scarce slots finishing helpless pawns.

### Ally-targeted Haste

Haste now targets **self or a willing allied humanoid with class levels**, including a downed ally. Targeting follows willing/allied rules, not offensive hostility.

- Haste stores a concentration deadline on the caster and a separate beneficiary timer/source on the affected pawn.
- Haste bonuses apply to the beneficiary, not automatically to the caster. A caster may haste an ally while remaining un-hasted.
- The previous self-only save state migrates to a self-beneficiary Haste. Ending concentration, losing readiness, expiry or casting another concentration spell ends the effect on the beneficiary. Re-hasting an already hasted character is rejected instead of stacking.
- The spell entry now reports `Touch · self or willing ally` and explains the choice.

### Objects and buildings

The following spells can directly select supported buildings/walls when clicked:

| Spell | Target | Resolution |
|---|---|---|
| Shatter | Building cell within range and sight | Existing edifice damage in the blast applies |
| Disintegrate | Wall, door or natural rock, via Breach | Existing captured-building damage resolves on release |
| Mending | Damaged object/building point | Existing strongest-damage repair resolves |
| Knock | Door point | Existing nearest-door opening resolves |
| Stone Shape | Stonework point | Existing repair/carve logic resolves |

Only these spells enable building clicks. Fireball, Lightning Bolt and other point-area spells still target ground points; walls and other static objects in the affected cells are handled by their existing area logic.

### Friendly claimed building warning

Shatter and Disintegrate show an explicit targeted warning when hovering a building claimed by the caster’s faction: “Are you sure? This will damage a friendly building claimed by your faction.” Shatter also keeps its existing red blast outline. Mending and Stone Shape repair are not classified as damaging, so they do not show this warning. Enemy or unclaimed buildings do not trigger the friendly warning.

## D&D comparison summary

| Category | D&D normally allows | RimRealms after this pass |
|---|---|---|
| Healing Word/Cure Wounds/Heal | Any creature, including enemies and unconscious | Any visible healable creature, including downed enemies/allies |
| Bless, Aid, Invisibility, Greater Invisibility, Fly, Protection, Stoneskin | Willing creatures within range/touch | Allied classed pawns; Bless now includes downed allies; existing boon/utility “not already active” checks still apply |
| Haste | Willing creature touched | Self or willing allied classed humanoid, including downed; concentration tied to caster |
| Fire Bolt / Scorching Ray | Creature or object for Fire Bolt; ranged spell attack | Creatures yes; **objects are not yet direct targets** |
| Magic Missile / Guiding Bolt / Inflict / Harm-like damage | Chosen creature, including unconscious | Downed enemy now allowed for the implemented direct spells and damage paths |
| Hold/Control, banishment, polymorph | Creature, with D&D’s creature-type and condition rules | Hostile creature rules preserved; downed target is not treated as a free control victim; transformations still require a valid awake body |
| Shatter | Nonmagical object or area | Walls/buildings directly selectable; area still damages eligible structures |
| Disintegrate | Creature or nonmagical object | Creature and documented Breach building mode; target-downed creature accepted through normal damage path |
| Mending, Knock, Stone Shape | Object/structure | Existing point aiming now also permits direct building click for these supported families |
| Fireball, Lightning Bolt, cone/line spells | Point/area origin | Ground cell targeting unchanged; do not pretend a wall is a creature target |
| Revivify/Raise/Finger of Death binding | Dead creature | Existing ally-only resurrection and exposed-corpse homebrew rules remain; not changed here |

## Deliberate or still-open differences

- Enemies are still not valid targets for Beneficial buffs unless the spell explicitly accepts hostile creatures (for example Polymorph has its own rules). “Willing” is represented by same-faction allied pawns, not a new consent UI.
- Haste requires an active classed ally because only active classed pawns receive the stat pipeline that applies Haste. Unclassed-by-RimRealms colonists do not gain the buff.
- Fire Bolt/Scorching Ray object attacks, Levitate/Enlarge object use, Mage Armor on another creature, and transformation of downed creatures are not implemented in this pass. They were reviewed and recorded rather than silently claimed.
- Control effects that do nothing on a downed creature are not all filtered out of manual selection yet; direct damage, finishing spells and healing are the supported downed-target cases.
- Building warning is a mouse-attachment warning, not a modal confirmation dialog. The cast still requires the normal click.

## Probe coverage

`-rimdndclass -rrfixes` checks manual targeting/actual damage on a downed enemy, downed Bless acceptance, hostile rejection, Haste on a downed ally, caster/beneficiary separation, no stacking, concentration end, Shatter wall aim, Disintegrate breach site and friendly-building warning conditions.
