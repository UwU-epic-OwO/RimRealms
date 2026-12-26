# Core maintenance audit after v0.4.7

[Maintenance roadmap and audiovisual review](Phase1Maintenance.md) · Baseline commit `0c559c8` · Source review, before implementation

## v0.5.0 implementation

See [Core architecture](CoreArchitecture.md) for the current source layout, invariants and test entry points. The counts and migration plan below describe the original audit.

- The inventory probe checks the loaded spellbook and writes a TSV with the class grants, targeting route, geometry, saves and resource rules for each spell.
- Shared geometry covers discs, rings, cones and lines, with different policies for wall hits and field movement. The tests cover live drift, changing cover and old-versus-new cell order. Travel destinations, pathfinding, physical panels and ordinary weapon projectiles still use their own rules.
- Shared warmup and release code now handles recurring setup, costs and cooldowns. A two-stage game test reloads a pending Fire Storm alongside an active Guardian of Faith. Scope includes the trial of shared charge spending, count and expiry for martial and ancestry powers.
- The audiovisual audit remains open. Three new area effects and shared targeting do not establish the presentation quality of the remaining spells. Continue the individual checks on the maintenance roadmap.

## v0.5.0 pilot · shared spell areas

The build now discovers nested source directories. Start new area work in `Source/Spells/Areas`. Keep the save owner and existing class names in place while moving responsibilities.

| Spell | Open footprint | Presentation | Gameplay retained |
| --- | --- | --- | --- |
| Fire Storm | 7 cells out, 149 tiles | A rising gale turns into five rotating arms of flame | Hazardous area, including allies and downed pawns, with existing sculpting rules |
| Flame Strike | 4 cells out, 49 tiles | A falling column strikes a circle of fire | Prayer target rules, separate terrain ignition |
| Sunburst | 8 cells out, 197 tiles | An orb gathers light and explodes into rays | Prayer target rules, save against stun, no ground ignition |

`AreaRule` owns the radius, terrain policy and cue IDs. Each preview resolves against the current map. Release resolves again, taking a snapshot before ignition or damage. `SpellArea.Terrain` includes visible cells within line of sight. Prayer victims also require walkable ground. Combat handlers retain their own eligibility, saves, spending and damage. `SpellBursts` holds up to twelve short-lived impacts per map. A visual can expire without changing a cast or save file.

Run a smoke build with `-rimdndclass -rrpilot` in a disposable colony only. The probe changes terrain, creates a caster and removes fires. It compares the footprint with the prior rules behind a wall, removes the wall, checks the edge and casts each spell on empty ground. Add `-rrclip` for a 20 fps frame sequence. Use `-rrfixes` and `-rrbalance` separately for live targets. Regenerate the six sound assets with `Tools/AreaSounds.py`.

Keep spell routing independent of the radius lookup. During the pilot, deriving prayer eligibility from all area definitions sent Fire Storm through the prayer resolver. The preview, charge and release all succeeded while the downed target escaped damage. The route check and armored victim test cover different parts of this failure.

Continue to review combat zoom, off-camera warmups and overlapping effects. The pilot leaves the remaining spell families and project-wide migration open.

## Where changes spread

At the baseline the Core source directory contained 253 C# files and 37,938 lines. Of these files, 165 extend the same partial class, `OriginComp`. Splitting the files gave each feature a home, but they still share mutable pawn state. The counts below are source matches, including declarations, and establish review scope rather than runtime frequency.

| Finding | Consequence | First change |
| --- | --- | --- |
| `GenRadial.RadialCellsAround` occurs 33 times in 28 files. Strike, prayer, blast, control and zone code each handle areas. | Preview, victim selection, ignition and art can disagree on the edge or on cover. Some searches are unrelated to spells. | Share the shape and obstruction calculation for spells only. Keep geometry separate from who may be affected. |
| `BeginSpell` appears in 15 files. `PayCast` appears in 10. Eight files write cooldowns through `divineReady`. | A new cast path can miss a cost, repeat it or clear the aim before impact. | Snapshot the accepted target before clearing warmup state. Share release validation and payment while preserving exceptional timing. |
| `CombatFeedback.Play` appears in 48 files. `CombatFeedback` receives a cue and a point. `SpellBursts.Blast` already accepts affected cells. | A valid spell can leave only a generic flash or effects on individual victims. | Extend the map-local renderer with spell identity, phase, origin, aim, affected cells and actual impact time. Play the main cue once. |
| `SpellEntries`, `Spellbook`, family tables, targeting rules and translated text carry overlapping facts. Some descriptions substitute digits in prose. | A change to damage, range or duration can leave a stale tooltip in either language. | Move numeric substitutions to named gameplay values and keyed message parameters. Keep narrative prose authored in each language. |
| `new CombatAction` occurs in 37 files. Tick dispatch, condition expiry, charges and display timers span many partials. | A class or ancestry action can gain a UI or recovery rule that a similar action misses. | Reuse availability, cooldown display, auto policy and active-effect reporting where behavior matches. Preserve special reactions and sustained summons. |

## Migration order

1. **Record current behavior.** Build a spell inventory from the loaded book. Track casting route, legal targets, shape, save, duration, resource owner, feedback and existing test coverage. Flag missing handlers and conflicting registrations. Keep exceptions visible. Capture v0.4.7 clips and saved casts for the pilot.
2. **Prove the area calculation and presentation together.** Compare Fire Storm in `StrikeSpells` with Flame Strike and Sunburst in `DivineCombat`. The first uses a seven-cell radius and victim beams. The others use four and eight cells with a shared Grace cue and per-victim Impact feedback. Calculate affected tiles once per impact, then use those tiles for victims, terrain and the visible spell. Preview runs the same calculation with current map data. Recheck on release if a door, wall or target changes. Preserve different friendly-fire, save, ignition and damage rules. Follow the audiovisual review above.
3. **Unify aim and release.** Adapt existing `SpellState` fields into a read-only view of the current cast. Keep pawn, object, cell, direction and corpse distinct. Leave ongoing concentration anchors independent. Share eligibility across tray, cursor, approach, warmup and release, with explicit manual, automatic and raider restrictions. Test a downed target, a moved object, a blocked line, interrupted casting and a cast during existing concentration. Check that Meteor Swarm's pawn-only warmup in `StatusVisuals.PostDraw` also works with a cell aim.
4. **Consolidate spending and outcomes.** Retain `PayCast`, spell balance, typed defenses and existing resource ledgers. Extract the repeated release steps from point strikes and control spells first. Compare successful, resisted, countered, cancelled and invalid casts. Check free uses, Pact slots, rituals, metamagic, cooldowns and held summons separately. Keep world travel, resurrection and Wish on dedicated paths until their side effects and save boundaries are covered.
5. **Move repeated facts into shared definitions.** Start with values that already have more than one owner. Derive preview text, rank menus, effects and bilingual tooltips from the same values. Validate IDs, class grants, preparation, cooldowns and scaling against the loaded book. Keep special mechanics in C# handlers. Avoid a single giant spell switch or a new scripting language.
6. **Extend proven patterns beyond spells.** Pilot shared action display and timed effects on one martial action and one ancestry power. Keep Core independent of optional providers. Profile idle colonies and large raids before changing tick scheduling or caching. Treat save migration and third-party hooks as separate high-risk work.

## Guardrails

- Keep `OriginComp` as the pawn and save entry point. Preserve existing field names, spell IDs, class records and Harmony integration points. Avoid mass renames and new per-pawn allocations for unused features.
- Compare old and new geometry and eligibility on the same inputs. Run combat effects, random rolls, costs and rewards only once. Avoid retaining map cells or references past their lifetime.
- Run the existing `-rrfixes` and `-rrbalance` probes, preparation and localization checks, then load a prior save and reload a pending cast or persistent effect. Review English and Chinese UI and actual audio/video. Verify Core alone with its required dependencies before adding CE, appearance mods or optional modules.
- Migrate one family per reviewable change. Leave a special case explicit when forcing it through the common path would change gameplay. Remove the old branch only after its replacement passes. Keep expansion changes on their separate branch. Bring the v0.5.0 release fixes forward before integrating expansion work.
