# Core architecture for v0.5.0

[Audit and migration plan](CoreRefactor.md) · [Maintenance and audiovisual review](Phase1Maintenance.md)

Review [recurring failures and change checks](GameplayReview.md) before editing gameplay or presentation.

## Finding the owner of a change

The production build compiles the C# files under `Source` recursively in filename order. Folder moves preserve the order of partial-class fields. Keep filenames unique. The namespaces, assembly, saved field names and Def IDs are independent of these folders.

| Folder | Responsibility |
| --- | --- |
| Core | Mod startup, settings, origin component, localization and developer entry points |
| Industry | Colony discoveries, supply orders, bench recipes, single-use magic and workshop tuning. Guild still owns equipment binding and quest settlement. |
| Characters | Attributes, progression, class features, ancestry powers and companions |
| Combat | Damage, conditions, saves, reactions and hostile adventurer decisions |
| Spells | Catalog, preparation, resources, casting, areas, effects, summons, forms, travel and utility |
| Creatures | Creatures, encounter rules, sites and journal |
| Guild | Colony charter, hidden guild diplomacy, quest lifecycle, portals, settlement, per-weapon enchantment and [magic item jobs and rewards](MagicItems.md). Site generation belongs in Creatures and board commands in UI. |
| Compatibility | Integrations with optional external combat, appearance, equipment and riding mods |
| Presentation | Drawing, status effects, portraits, icons, motion and timing |
| UI | Character sheet, planner, spellbook, trays and dialogs |

`OriginComp` remains the saved pawn component. Moving a partial class leaves its shared mutable state intact. Use plain calculations and explicit inputs for new rules. Keep third-party checks in Core so other providers can supply content independently of the official modules.

## Adding a spell

1. Register its book page, class access, preparation and rank. Run the inventory probe and examine the row, including any deliberate overlap. Symbol and eight image spells use control metadata and resolve as structures.
2. Assign one release route. A shape describes the cells an effect reaches. It cannot determine who pays for it, which factions it hits or whether it starts a concentration effect.
3. For a normal map cast, validate the target, store the payload and call `StartWarmup` in [CastLifecycle.cs](../Source/Spells/Casting/CastLifecycle.cs). Preserve the intended recipient. Check current visibility, position, eligibility, preparation and resources again before release.
4. Point strikes and control spells end their reservation through `CommitPointCast`. Other regular releases call `CommitSpell` once after validation. Gift, Pact and regular slot precedence stay in `PayCast`. A successful save by the target still consumes the cast. Held summons, resurrection, Wish, world travel and other outcomes that can fail late keep their own commit boundaries.
5. In [SpellGeometry.cs](../Source/Spells/Areas/SpellGeometry.cs), choose a disc, rim, cone or line and a cell policy. Use `Contains` for a sparse point query. Snapshot impact cells before changing walls or igniting terrain. Recompute moving hazards on their normal pulse. Lines retain the engine raster and exclude the caster. Aim validation owns line of sight.
6. Borrow a preview list only for a synchronous query. Quit the scope before returning to the game. Never retain a borrowed list in a deferred callback, save record, projectile or animation. The buffer retains capacity, never a pawn or map.
7. Keep the feedback review separate. Automatic coverage of shape and dispatch cannot judge whether a player can recognize a spell in real time. Inspect the actual effect on bare ground, in cover and in a crowd. Check the sound mix.

## Damage and shelter

Keep the damage family independent of the original RimWorld injury worker. Check shelter before consuming defenses. Use a non-consuming classification only when that early veto needs the family. The shared hit pipeline spends resistance, wards, temporary HP and borrowed-body vitality before `TypedResistance.RouteImpact` chooses how to deliver any remainder. Practice uses the same final routing and records the numerical impact. New psychic attacks should supply the correct family through their catalog or `TypedResistance`. No spell handler needs to construct a brain injury.

`PsychicTrauma` uses the normal incoming damage stat and the current body's health scale. Each colony mode includes vitality in one of these factors. Consciousness ceilings apply after penalties. Leave the brain's physical health intact and use the ordinary hediff lifecycle for recovery. A pawn with no surviving consciousness source receives no neural condition.

Keep magical shelter placement in `SpellFootprint` and `StructureAim`. A bed needs its own vanilla building and sleep driver. Its temporary sleeping slot is independent of the pawn's permanent bed. Old one-cell hut runes and new beds call the same ward pulse. Their selection preview and audiovisual event use shared ward drawing and release code.

## Cost and lifetime

- Tick guards represent real pending work. When adding an effect, test the undrafted, classless, off-map and expired states as appropriate. Check whether the recipient needs to invalidate a cached RimWorld capacity.
- Keep short-lived bonuses in their original saved deadline fields. `StartTimedCharge` spends one charge and starts a duration. `ExpireStatEffect` invalidates affected stats. Resource recovery retains its own timer.
- Keep mutable decisions local. The tray builds commands for the requested category and defers descriptions until use. Live target validity and costs can change during a single pause. An aura index stores possible sources and checks current eligibility on use.
- A simulated tick benchmark excludes rendering. Measure actual colony time separately from per-component work, UI allocations and changing raid populations.

## Combat presentation

- Send a resolved event to `SpellBursts` on its actual map. Use `Facing` with `AngleFlat` headings. The two Verse angle helpers disagree by a quarter turn. Keep attacks, saves, damage and gameplay RNG independent of graphics.
- `SchoolSigns` reads the live warmup and snapshots the visible recipient before release. Give signature spells their own sequence. A school sign alone cannot show the extent of an attack.
- `MindSigns` captures individual contacts before damage or phasing. `ControlRipple` distinguishes empty, resisted and successful casts. `SealSigns` uses actual anchors, including an inscription consumed during its activation. `RiftSigns` shares passage storage and draws the actual wall tiles crossed. `SoulSigns` snapshots a nearby visible corpse position before resurrection consumes it, then emits a recall only on success. Rebirth owns that sound.
- `SubclassSigns` draws successful hit riders. Use `PrayerHit(...,customContact:true)` only when the caller already owns the impact. Save-dependent marks must reflect the actual control or protection applied. `AncestrySigns` shares breath rendering between lineages, borrowed powers and natural creatures. Respect line versus cone, range, sight and native Fire Spew.
- `FormSigns` listens after body changes. It captures the old form on exit and distinguishes depleted vitality from dismissal. `SummonSigns` uses the passage pool for arrival and collapse, with a separate bounded queue for powers. Keep split arrivals and secondary hits silent.
- `PersistentFields` and `FieldArt` use the occupied cells and lifetime of existing spells. `PassageSigns` marks successful arrivals, departures and dismissals. Group movement shares one sound. `MartialMotion` handles short exchanges and reserves audio for defensive reactions.
- `MeteorFlights` owns pending gameplay and saves it. Each actual landing requests its own impact sound. Never schedule the entire barrage as an audio track. Regenerate the local assets with `Tools/AreaSounds.py`, `Tools/MeteorSounds.py`, `Tools/SchoolSounds.py` and `Tools/StatusSounds.py` when changing their synthesis.
- `ConditionSigns` reads the caster’s focus and the recipient’s actual effect independently. `DefenseMotion` draws armor, wards, timed Shield and temporary HP as separate layers. `SignatureMotion` receives committed support and technique events. Keep all three transient. Use the shared caption stack for fast combat feedback.
- For colony magic, pass the changed cells to `WorkSigns`, the actual patients to `RestorationSigns` and the recipients of each boon to `SupportSigns`. Give the first visible recipient the group sound. `OracleSigns` distinguishes a search area from the positions of confirmed matches. Keep discovery, resistance and revival decisions in the spell resolver. Regenerate individual cues with `python Tools/StatusSounds.py Sprout RaiseWall Rebirth Oracle`.
- Leave poses and weapons to the animation provider. `MeleeAppearance` binds optional renderer methods once and disables unavailable adapters. Where another mod draws the swing, shorten the accent, track a small local offset and suppress overlays during a captured execution. Leave attack selection, recovery, damage rolls and job ownership to gameplay.
- `MotionTrail` checks the movement state in one place. A second gate in the caller can prevent the first sample from ever being taken. A paused capture that advances the simulation must sample the path root in the test harness. Never reset tweeners to force movement in the player build.

## Display text and language files

Keep English and Simplified Chinese entries paired. Labels resolved from English text use `RRText_` entries. Direct keyed messages use `.Translate()`. RimWorld may leave the English table empty in a translated game. `Build.ps1` embeds a fallback index of English source phrases for this case. Rebuild the DLL after editing English phrases and deploy the updated language files alongside it. Run `Tests/Localization.ps1` and check representative assembled strings on screen.

## Reproducing checks

Run `Build.ps1` for the player DLL, `Build.ps1 -Smoke` for the isolated probe and `Build.ps1 -Benchmark` for the separate ColonyLab harness. Use fresh test profiles and copies of saves only. The probes modify the loaded colony and can exit the game.

Run `-rrguide` separately in English and with Chinese preferences plus `-rrchinese`. Check the guild, contract, dungeon, cavern, relation, rune, tool, Arcane crafts and Artificer tuning pages in Core. Repeat with both optional modules for the ancestry and bestiary chapters.

| Switch alongside `-rimdndclass` | Coverage |
| --- | --- |
| `-rrpsychic -rrcandidate` | Damage families, borrowed body overflow, recovery, mind protection, physical brain health, practice and structure definitions. Repeat with CE. Use `-rrpsychic` alone on a body-health colony. |
| `-rrhut`, then `-rrhut -rimdndreload` | Save TinyHut050 with an occupant. Restore in a fresh profile. Verify the original bed, remaining shelter lifetime, sleep, immunity and expiry. |
| `-rrguild -rrdispatch` | Exercise the gear commands and work jobs, portal menu in both directions, reward collection and allied reinforcements in successive raids. Add `-rrmimic` with Bestiary to trigger a disguised chest on the mission map. |
| `-rrpersist -rrupgrade` | Write RRIntegrityA with the old gameplay code and a test writer. Preserve rrIntegrity.txt, add `-rimdndreload` in the newer build, then load RRIntegrityB with `-rrfinal`. Run both modes, adding `-rrbodyhp` for the opted-in fixture. |
| `-rrindustry` | [Phase 3 workshop and Artificer probes](Phase3Status.md). Load IndustryCheckpoint with `-rrindustry -rrindustryload` to check persistence. |
| `-rrguild` | [Guild save sequence and focused switches](GuildQuests.md#persistence-and-verification) for offers, sites, return, settlement and magic items |
| `-rrcontracts` | Foundry raid by default. Select `-rrwarg`, `-rrrescue`, `-rrarchive` or `-rrsignal` for the other [contract checks](GuildQuests.md#persistence-and-verification). Add `-rrcaravan` to use surface travel. Reload Halfway and Owed with `-rimdndreload`. |
| `-rrcontracts -rrrepeats` or `-rrcontracts -rrloot` | [Repeatable jobs and dungeon finds](GuildRecovery.md#acceptance-checks-for-implementation). Check shared waits, blocked payment, individual objectives, route generation and chest choices on disposable saves. |
| `-rrisekai -rrisekaiburst` | [ISEKAI combat and XP checks](IsekaiChecks.md) with and without CE. Preserve the witness file for the reload. |
| `-rrsupport` | Build preset round trips, multiclass choices, spell grants, automatic advancement and invalid-plan handling, training dummy impacts, practice orders and sleep disturbances from Unseen Servant versus other pawns |
| `-rrsheets -rrplans` | Start from a colony with no plans. Save BuildPlan with one earned level, queued choices, auto-leveling and a named preset. Capture the route, ability points, spell priorities and next-level draft. |
| `-rrsheets -rrplans -rimdndreload` | Use BuildPlan as the starting save. Check the independent preset, pawn plan, XP and origin. For a cross-language test, change the profile to Simplified Chinese and include `-rrchinese`. |
| `-rrmigrate` | Use a copy of the older `-rrrecruitpersist -rrslave` fixture, with RecruitCheck.rws as Saves/autostart.rws and its original recruitCheck.txt in the profile root. Check all three characters against that record. Add a named colony preset and save Migration050. |
| `-rrmigrate -rimdndreload` | Start from Migration050 in a separate profile. Keep the original recruitCheck.txt. Check old identities, XP, abilities, recruitment and magic alongside the newly saved preset. |
| `-rryears -rimdndreload` | Load a copy of a two-map endurance checkpoint and its original .witness as Saves/autostart.rws and Saves/autostart.rws.witness. Compare the tick and player records without extending the simulation. |
| `-rrcooldowns` | Automation, shared reactions, Pact slot rank and interleaving attacks with spells. Look for any `FAIL` line across the complete log. |
| `-rrformwork` | Restore work priorities after Wild Shape. Repeat on WorkingBear with `-rimdndreload`. |
| `-rrspellorder` | Drafted right-click spell targeting and independent weapon engagement. Reload AimedSpell with `-rimdndreload` to check the saved target and pending attack. |
| `-rrspellorder -rrspelllines` | Inspect OneCaster, SharedTarget, SplitTargets and DistantTargets. Undrafting one caster should remove just their arrow in OneUndrafted. NoOrders should show neither arrow. |
| `-rrsheets` | Health list, Mage Armor, movement breakdown, Vanilla and Glacier screenshots. Run again with the profile’s `Prefs.xml` set to `ChineseSimplified (简体中文)` and add `-rrchinese` to assert the actual translations. |
| `-rrsheets -rrhealthlayout` | Active effects on the Health tab, long injury list, collapse, scrolling and switching pawns. With Nice Health Tab enabled add `-rrnice` for its new, legacy and original layouts. Test either load order and use `-rrchinese` for a Chinese profile. |
| `-rrgeometry` | Ordered footprints, walls and edges, moving zones, projection cleanup, classless hearing, spell inventory TSV and tray parity |
| `-rrduel -rrcontact` | Native melee swings with Parry armed, then a Monk with Flurry active. Read the contact log, since a swing alone can miss. |
| `-rrmartialav` | Controlled sparring, actor poses, alternating SMYH fists, armed guard, grip recovery, crowded feedback, native rifle deflection and melee counter outside CE |
| `-rrstatus` | 30 defensive, condition, support, movement and signature scenes. Add `-rrsignatures` to start at Action Surge. The probe records cue requests by simulation tick in sound.txt. |
| `-rrduel` | Two steel longswords. Observe native verb launches, timing and the actual outcome. A miss is legal. |
| `-rrfocuspair` | Write FocusPair with two pawns, shared Haste, armor, a ward and temporary HP. Use the same probe on the earlier source tree to test an upgrade. |
| `-rrfocuspair -rimdndreload` | Load a copy of FocusPair as the starting save and verify ownership, payment and ending concentration. |
| `-rrpilot`, `-rrfields` | Separate runs for large strikes and persistent spells. The latter ends with Meteor Swarm and a checked Misty Step arrival. |
| `-rrmeteors` | Save InFlight with two volleys, each after the first landing |
| `-rrmeteors -rimdndreload` | Load a copy of InFlight and check later hits, cover, deduplication, caster transfer and death, audio and cleanup |
| `-rrgeosave` | Saves GeoCheck with Guardian of Faith active and Fire Storm warming up |
| `-rrgeosave -rimdndreload` | Load a copy of GeoCheck as the starting save and verify one release and continued pulses |
| `-rrgeoperf` | Same 20 idle pawns before and after class assignment, plus repeated radius-seven previews |
| `-rrfixes`, `-rrbalance`, `-rrspellinterface` | Run separately for actual combat, resource and interaction regressions |
| `-rrpilot -rrrays` | Seven separate casts on the practice target, including a walking touch attack. Check each launch, impact count, sound and recovery. |
| `-rrpilot -rrinspection` | Select a hostile specialist. Compare the summary, locked tab, global reveal and individual scouting. Repeat with `-rrchinese` in a Chinese profile. |
| `-rrraidmagic` | Test hostile target choice, step destinations, ally reservations, wall breaches, combatant status and late cancellation. The CE run also places an actual embrasure. |
| `-rrraidmagic -rrraidresume` | Save RaidResume050 during a legal Power Word Kill warmup. Start a fresh profile with a copy as Saves/autostart.rws and add `-rimdndreload`. Verify the siege role, contact and decision timers, target and single slot payment. |
| `-rrraids -rrraidseeds` | Exercise 56 small incident seeds. Add `-rrraidbaseline` in a separate profile to disable upgrades. Compare generator points, group counts and actual arrivals by seed. The ordinary `-rrraids` run must still pass at all sizes. |
| `-rrmagefight -rrlive` | Let the normal game loop advance the turret battle. Never force a hit or reset the visual root in this mode. Compare the trace against the paused `-rrline` probe and a stationary `-rrstatic` target. Add `-rrstaletween` to a paused line trial only to reproduce stale collision bounds as a negative control. |
| `-rrreview` | Normal-speed 8 vs 8 with three opening orders, then real casts and weapon jobs. The test writes numbered frames and wall-clock and simulation timestamps to frames.tsv. Use a fresh disposable profile for each run. Add `-rrnocapture` for a log-only run. |
| `-rrreview -rrbox` | Without CE, verify an ordinary nonbreaching wizard can path through the double bend to four shotguns and three turrets. Record first sight, shots, spells, losses and entry. |
| `-rrreview -rrcorner` | With CE, place a manned KPV at a right angle behind an embrasure. Verify sight to the weapon and solid cover for its operator. Compare a 23-cell start with `-rrclose` at 17 cells. Log belt use, gun health and mage actions. |
| `-rrreview -rrphase` | Walk a drafted Wizard up to a sealed room, reject a blocked and a distant destination, cross twice with Ethereal Step and check the next movement order. Run with and without CE. |
| `-rrreview -rrtriage` | Set up a drafted Cleric with automation paused. Run the divine healing checks including simultaneous treatment of two wounds. |
| `-rrreview` with `-rrmindfilm`, `-rrsealfilm`, `-rrriftfilm` or `-rrsoulfilm` | Use a disposable colony for each. Check `Arcana review complete`, sound counts and engine errors. Confirm that a wall stays intact, four lights share a sound, saves change the psychic contact, and the marked colonist returns after death. Add `-rrnocapture` for logs only. |
| `-rrreview` with `-rrheroclip`, `-rrsummonclip`, `-rrfolkclip` or `-rrshapeclip` | Run each in a separate disposable colony, with and without CE. Enable Biotech and Ancestries for folk, Bestiary for forms. Use `-rrnocapture` for logs only. Check one primary cue, the resolved marks and their retirement. The weapon fixtures inject successful hit callbacks. The last Wild Shape step applies an exact form-depleting hit. |
| `-rrreview -rrcolonychecks` | Exercise healing, failed cures, prosthetics and resurrection, then undraft for fabrication. Check divination, lighting, walls and boons. |
| `-rrreview` with `-rrworkfilm`, `-rrmercyfilm` or `-rromensfilm` | Use a separate disposable colony per scene. Match the effect count and release sound to real crops, panels, patients or scan results. Arcane Eye opens a report which the test dismisses to resume time. Add `-rrnocapture` for logs only. |
| `-rrmagefight` | Observe a level 20 Evoker against a pursuing Rogue and then a line of three turrets and riflemen. Add `-rrfortress` for seven turrets and six level 16 Champion snipers. Count shots and read the trace for releases, interrupts and remaining defenses. |
| `-rrraidperf -rrfixed` | Repeat sight checks and synthetic damage hooks on the same 130 pawns at a fixed tick. Compare the three samples and allocation counts, then run the live tick test separately. |
| `-rrraidperf` | 30 defenders and 100 attackers. Add `-rrordinary` to remove classes from both armies while keeping Core loaded |

For the separate ColonyLab profile use `-rrbench -rrsteady`. It warms up for 14,400 ticks, then measures eight consecutive batches of 3,000 ticks. Compare independent launches with identical saves. Read `bench.txt` and check the loaded mod count, starting tick, pawns, batch sizes and completion. Treat single-run timing differences as estimates.

## Measurements during the overhaul

Each launch began with a copy of the same vanilla colony at tick 95. It still had 68 map pawns, including three colonists, at the end of warmup. The benchmark harness was active in every launch. These are medians across eight batches covering 24,000 simulation ticks per launch. Allocation counts cover the simulation thread. Rendering and audio costs are outside this test.

| Enabled alongside the benchmark | ms per tick | Managed bytes per tick |
| --- | ---: | ---: |
| Vanilla game | 0.163 | 1,512 |
| Harmony | 0.170 | 1,538 |
| Harmony and Core pilot c0dabf8 | 0.198 | 1,542 |
| Harmony and reworked Core, run 1 | 0.159 | 1,528 |
| Harmony and reworked Core, run 2 | 0.150 | 1,500 |

The quiet-colony runs show no clear penalty for Core at this scale. Timing varies across launches and part of the pilot comparison overlapped a build. Avoid inferring a speedup over vanilla.

In a separate geometry probe, a radius-seven preview went from 1,480 to zero managed bytes per call and from 51.8 to 35.5 microseconds per call over 2,500 measurements per implementation. This measures cell selection before drawing. Building the spell tray used 72 to 81 percent fewer managed bytes across the Cleric, Wizard and Sorcerer probes.

The live raid comparison used Core in both runs. After 180 warmup ticks, seven batches of 180 ticks produced these results.

| Armies | Median ms per tick | Mean ms per tick | Median managed bytes per tick |
| --- | ---: | ---: | ---: |
| 30 ordinary defenders, 100 ordinary attackers | 5.136 | 7.532 | 24,449 |
| 30 level-11 defenders, 20 level-11 and 80 ordinary attackers | 11.126 | 10.004 | 83,093 |

The ordinary defenders were all down or dead by the end of the third measured batch. The classed defenders were still fighting at the end of the seventh. The first two measured batches averaged 12.25 and 11.82 ms per tick respectively. The full-run difference includes the cost of continuing combat. Profile a fixed population with identical targets and controlled damage before assigning that difference to class logic.
