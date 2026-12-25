# Spell targeting review

Manual target rules were compared with D&D 5e/2024 creature, object and point targeting. RimWorld adapts time and ranges, so some intentional differences remain. This pass fixes the concrete usability gaps without making automatic or hostile AI waste attacks on helpless targets.

## Implemented rules

### Downed creatures

A downed creature is still a creature target.

- Manual hostile spells now accept downed enemies through a scoped manual-target context. Auto target searches and hostile adventurers never enter that context and continue skipping downed enemies.
- Single-target Strike spells, Magical Missile, Guiding Bolt, Inflict Wounds, damage prayers and Grave damage resolve on a downed enemy instead of silently skipping them. Direct Strike damage uses an explicit manual-release flag carried through concentration ticks.
- Healing already accepted downed patients of either faction. Bless now accepts a downed willing ally too.
- Pure control effects remain ineligible on downed targets. Damaging control spells (Vicious Mockery, Mind Sliver, Symbol damage, Befuddlement, Whispers, Synaptic Static and Psychic Scream) may be aimed manually at a downed enemy just like any other execution spell; their lasting control rider is skipped, so no spell slot is wasted trying to charm an unconscious creature.
- Automatic casts still do not select downed targets. Automatic area damage retains its previous downed exclusion to avoid wasting scarce slots finishing helpless pawns.

### Ally-targeted Haste

Haste now targets **self or a willing allied humanoid with class levels**, including a downed ally. Targeting follows willing/allied rules, not offensive hostility.

- Haste stores a concentration deadline on the caster and a separate beneficiary timer/source on the affected pawn.
- Haste bonuses apply to the beneficiary, not automatically to the caster. A caster may haste an ally while remaining un-hasted.
- The previous self-only save state migrates to a self-beneficiary Haste. Ending concentration, losing readiness, expiry or casting another concentration spell ends the effect on the beneficiary. Re-hasting an already hasted character is rejected instead of stacking.
- The spell entry now reports `Touch · self or willing ally` and explains the choice.

### Objects and buildings

The following spells can directly select supported buildings/walls when clicked. The guiding idea is manual FPS-like freedom: shoot the scenery for fun, while automatic and hostile target selection stay conservative.

| Spell | Target | Resolution |
|---|---|---|
| Fire Bolt / Scorching Ray | Spawned visible building or object with hit points in range and sight | Object target is serialized separately from pawn targets, survives warmup/approach and the projectile is launched at that Thing |
| Fireball, Lightning Bolt, Ice Storm, Thunderwave, Shatter | Direct building cell or ground point | All blast spells now damage hit-point-bearing edifices in their footprint; Shatter keeps double splash damage and fire/lightning use burn, cold uses frostbite |
| Disintegrate | Wall, door or natural rock, via Breach | Existing captured-building damage resolves on release |
| Mending | Damaged object/building point | Existing strongest-damage repair resolves |
| Knock | Door point | Existing nearest-door opening resolves |
| Stone Shape | Stonework point | Existing repair/carve logic resolves |

Ground-only non-damaging spells still do not pretend walls are standing space. Blast spells can also be aimed at an adjacent ground point as before. Fire Bolt/Ray building attacks use a persisted `objectTarget` while pawn casts continue using `target`; the target's faction is not used to make it invalid, enabling friendly fire at scenery as requested.

### Friendly claimed building warning

Every damaging building-capable spell (Fire Bolt, Scorching Ray, Shatter, Fireball, Lightning Bolt, Ice Storm, Thunderwave and Disintegrate) shows an explicit targeted mouse warning when hovering a building claimed by the caster’s faction: “Are you sure? This will damage a friendly building claimed by your faction.” Blast previews paint a red danger outline for friendly pawns or claimed buildings in the area. Mending, Knock and Stone Shape repair/utility do not show this damage warning. Enemy or unclaimed buildings do not trigger the friendly warning; the warning informs the player without vetoing the cast.

## D&D comparison summary

| Category | D&D normally allows | RimRealms after this pass |
|---|---|---|
| Healing Word/Cure Wounds/Heal | Any creature, including enemies and unconscious | Any visible healable creature, including downed enemies/allies |
| Bless, Aid, Invisibility, Greater Invisibility, Fly, Protection, Stoneskin | Willing creatures within range/touch | Allied classed pawns; Bless now includes downed allies; existing boon/utility “not already active” checks still apply |
| Haste | Willing creature touched | Self or willing allied classed humanoid, including downed; concentration tied to caster |
| Fire Bolt / Scorching Ray | Creature or object for Fire Bolt; ranged spell attack | Creatures and now hit-point-bearing objects/buildings are direct targets; bounded by range, line of sight and normal projectile behavior |
| Magic Missile / Guiding Bolt / Inflict / Harm-like damage | Chosen creature, including unconscious | Downed enemy now allowed for the implemented direct spells and damage paths |
| Hold/Control, banishment, polymorph | Creature, with D&D’s creature-type and condition rules | Pure control rejects downed; damaging control can execute for damage only; transforms still require a valid awake body |
| Shatter | Nonmagical object or area | Walls/buildings directly selectable; area still damages eligible structures |
| Disintegrate | Creature or nonmagical object | Creature and documented Breach building mode; target-downed creature accepted through normal damage path |
| Mending, Knock, Stone Shape | Object/structure | Existing point aiming now also permits direct building click for these supported families |
| Fireball, Lightning Bolt, cone/line spells | Point/area origin | Ground cell targeting unchanged; do not pretend a wall is a creature target |
| Revivify/Raise/Finger of Death binding | Dead creature | Existing ally-only resurrection and exposed-corpse homebrew rules remain; not changed here |

## Deliberate or still-open differences

- Enemies are still not valid targets for Beneficial buffs unless the spell explicitly accepts hostile creatures (for example Polymorph has its own rules). “Willing” is represented by same-faction allied pawns, not a new consent UI.
- Haste requires an active classed ally because only active classed pawns receive the stat pipeline that applies Haste. Unclassed-by-RimRealms colonists do not gain the buff.
- Levitate/Enlarge object use, Mage Armor on another creature, and transformation of downed creatures are not implemented in this pass. They were reviewed and recorded rather than silently claimed.
- Pure control effects are rejected for downed targets. Damage-dealing control spells execute for their damage but do not apply their control rider to an already downed victim.
- Building warning is a mouse-attachment warning, not a modal confirmation dialog. The cast still requires the normal click.
- Only Buildings with hit points are direct projectile targets here; loose inventory items are not yet aimed individually by Fire Bolt. Ground blast spells can affect structures in the area as before.

## Probe coverage

`-rimdndclass -rrfixes` checks manual targeting/actual damage on a downed enemy, pure control rejection and damaging-control acceptance on downed, downed Bless acceptance, hostile rejection, Haste on a downed ally, caster/beneficiary separation, no stacking, concentration end, Shatter/Fireball wall aim, Disintegrate breach site, Fire Bolt/Scorching Ray building targeting and persisted object state, actual Lightning Bolt damage to a wall, and friendly-building warning conditions for physical and spell attacks.
