# Spell targeting review

Manual target rules were compared with D&D 5e/2024 creature, object and point targeting. RimWorld adapts time and ranges, so some intentional differences remain. This pass fixes the concrete usability gaps without making automatic or hostile AI waste attacks on helpless targets.

## Implemented rules

### Downed creatures

A downed creature is still a creature target.

- Manual hostile spells now accept downed enemies through a scoped manual-target context. Auto target searches and hostile adventurers never enter that context and continue skipping downed enemies.
- Single-target Strike spells, Magical Missile, Guiding Bolt, Inflict Wounds, damage prayers and Grave damage resolve on a downed enemy instead of silently skipping them. Direct Strike damage uses an explicit manual-release flag carried through concentration ticks.
- Healing already accepted downed patients of either faction. Bless now accepts a downed willing ally too.
- **Mind control is allowed on downed targets:** Charm Person/Monster, Dominate Person/Monster/Beast, Command, Suggestion/Mass Suggestion and fear/compulsion effects can be aimed at a downed enemy. The mind can still be influenced while the body is helpless.
- **Physical holds remain rejected:** Hold Person/Hold Monster, Sleep, Forcecage, Imprisonment, Maze, Banishment and Irresistible Dance are not valid on a downed target. “Anything like that” follows the physical-incapacitation category, not the mind-affecting category.
- Damaging control spells may be aimed manually at a downed enemy for execution damage. Their lasting control rider is skipped where the target is already downed.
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
| Fireball, Lightning Bolt, Ice Storm, Thunderwave, Shatter | Direct building cell or ground point | All blast spells now damage hit-point-bearing edifices in their footprint; Shatter keeps double splash damage, fire/lightning use burn, cold uses frostbite. Only actual fire bursts and strong lightning seed RimWorld fires. |
| Disintegrate | Wall, door or natural rock, via Breach | Existing captured-building damage resolves on release |
| Mending | Damaged object/building point | Existing strongest-damage repair resolves |
| Knock | Door point | Existing nearest-door opening resolves |
| Stone Shape | Stonework point | Existing repair/carve logic resolves |

Ground-only non-damaging spells still do not pretend walls are standing space. Blast spells can also be aimed at an adjacent ground point as before. Fire Bolt/Ray building attacks use a persisted `objectTarget` while pawn casts continue using `target`; the target's faction is not used to make it invalid, enabling friendly fire at scenery as requested.

### Friendly claimed building warning removed

Manual fire at friendly claimed buildings is **not blocked and no longer shows a mouse warning**. The prior warning was intentionally removed: players may burn or demolish their own scenery for fun. Blast outlines still warn about friendly pawns in the area, since that concerns characters rather than scenery.

## D&D comparison summary

| Category | D&D normally allows | RimRealms after this pass |
|---|---|---|
| Healing Word/Cure Wounds/Heal | Any creature, including enemies and unconscious | Any visible healable creature, including downed enemies/allies |
| Bless, Aid, Invisibility, Greater Invisibility, Fly, Protection, Stoneskin | Willing creatures within range/touch | Friendly living pawns, including non-classed colonists and living slaves; Bless includes downed allies; existing boon/utility “not already active” checks still apply |
| Haste | Willing creature touched | Self or willing allied classed humanoid, including downed; concentration tied to caster |
| Mage Armor | Self or touched willing creature | Self or willing allied humanoid, including unclassed and downed; armor timer is carried by the beneficiary and no class level is required for Armored |
| Fire Bolt / Scorching Ray | Creature or object for Fire Bolt; ranged spell attack | Creatures and now hit-point-bearing objects/buildings are direct targets; bounded by range, line of sight and normal projectile behavior |
| Magic Missile / Guiding Bolt / Inflict / Harm-like damage | Chosen creature, including unconscious | Downed enemy now allowed for the implemented direct spells and damage paths |
| Hold, Sleep, Banishment, force effects | Creature/control | Physical holds reject downed targets; damaging control can execute for damage only; mind control is allowed on downed |
| Polymorph / True Polymorph / Mist Form | Willing creature or hostile creature per save | Now accepts a valid downed flesh body too (Mist Form for willing allies); form persists while downed as long as caster maintains concentration |
| Shatter | Nonmagical object or area | Walls/buildings directly selectable; area still damages eligible structures |
| Disintegrate | Creature or nonmagical object | Creature and documented Breach building mode; target-downed creature accepted through normal damage path |
| Mending, Knock, Stone Shape | Object/structure | Existing point aiming now also permits direct building click for these supported families |
| Fireball, Lightning Bolt, cone/line spells | Point/area origin | Blasts may target any visible in-range cell, including non-walkable tree, item, rubble, wall and structure cells. Only actual fire bursts and strong lightning leave RimWorld fire; weak shocks and heat-metal magic do not. |
| Revivify/Raise/Finger of Death binding | Dead creature | Existing ally-only resurrection and exposed-corpse homebrew rules remain; not changed here |

## Deliberate or still-open differences

- Enemies are still not valid targets for Beneficial buffs unless the spell explicitly accepts hostile creatures (for example Polymorph has its own rules). “Willing” is represented by same-faction allied pawns, not a new consent UI.
- Haste requires an active classed ally because only active classed pawns receive the stat pipeline that applies Haste. Unclassed-by-RimRealms colonists do not gain the buff.
- Levitate/Enlarge object use and blanket buffs on mechs remain unimplemented after safety review. Mage Armor on allies and Polymorph/True Polymorph/Mist Form on downed bodies are now implemented (Shapechange and Alter Self remain self-only, so a downed caster cannot initiate them).
- Physical holds reject downed targets. Mind control reaches downed targets. Damage-dealing control spells execute for damage but do not apply their control rider to an already downed victim unless they are mind-control spells.
- Friendly-building warning was removed entirely.
- Buildings with hit points are direct projectile targets. Ground blasts can target any visible cell in range where sight applies, including non-walkable wall, tree, item, filth and structure cells, so scenery and unwanted stock can be set ablaze.
- Ignition is explicitly allowlisted by effect, not by damage type. **Target ignition:** Burning Hands, Searing/Scorching Smite, Fireball, Fire Storm, Meteor Swarm, Chain Lightning, Call Lightning, Lightning Bolt and Storm Vengeance. **Ground-cell ignition as well:** the same list except Scorching Smite (a smite sets its struck target alight, not the surrounding ground). **Excluded:** Heat Metal (superheats metal, creates no flame), Flame Blade (fiery weapon, not a blast), Produce Flame (existing cantrip-only behavior is unchanged; it does not join the global ignition blanket), Shock Grasp, Lightning Arrow, and cantrip/ray lightning or fire attacks. Fireball and Lightning Bolt blast code still seeds fires across their affected cells; those two are actual strong bursts. Existing RimWorld spreading, rain and firefighting rules apply.
- Mage Armor now targets self or a willing allied humanoid, including a non-classed friendly pawn. Armored status no longer requires class levels. Haste still requires class levels because its movement/work/cooldown multipliers live in the class power stat pipeline. Non-classed living slaves already qualify as Friendly and receive boon/stat effects through PersonalStatFactor. Fleshless mechs are not blanket-enabled for all buffs: healing, regeneration, polymorph and anatomy-dependent boons are unsafe on them. Only explicitly safe non-flesh effects should be added later, not by removing the IsFlesh gate globally.

## Probe coverage

`-rimdndclass -rrfixes` checks manual targeting/actual damage on a downed enemy; physical-hold rejection; Command, Charm Person and damaging-control acceptance on downed; downed Bless; Haste on a downed ally; caster/beneficiary separation; Mage Armor on a non-classed ally; no Haste stacking; concentration end; Polymorph on a downed willing body; Shatter/Fireball wall aim; Disintegrate breach site; Fire Bolt/Scorching Ray building targets persisted through warmup; actual Lightning Bolt structural damage; and absence of the removed friendly-building warning.
