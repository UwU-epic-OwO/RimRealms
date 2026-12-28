# Phase 1 · Core maintenance

[Core roadmap](Compatibility.md#core-roadmap) · [Player compatibility tables](../Guides/Compatibility.md)

**Maintainer handoff after [v0.5.0](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.5.0).** The author uploaded Core to Steam. The release tag points to `899a39d`. The local Workshop upload folder matched the GitHub Core build at packaging. The Ancestries and Bestiary ZIPs match v0.4.7 byte for byte. Guild contracts, portals, dungeons, rune equipment, tools and group build plans shipped in Core. Keep shared integration rules here and both content modules optional.

## Next maintenance pass

Treat this as a proposed order. Give reproducible save corruption, lost items or blocked progression priority over the rest.

1. **CE natural armor fixed on main.** On the four wild skywyrms and the summon, mean .303 damage fell from 20.000 to 8.803 on the torso and each wing. All 15 vanilla results stayed the same. Repeat [the armor checks](NaturalArmor.md) after a body or CE update. See [optional provider checks](ProviderChecks.md) for Cinders, external dragons, equipment, furniture and stat stacking.
2. **Protect a colony in mid-expedition.** Keep an untouched v0.5.0 save and run on copies. For both caravan and portal travel, reload before returning home, after XP is awarded and again after payment. Check rescue credit, deadline, surviving party, gear, one item choice and exactly one payout. Exercise a cancelled claim and a late return. See [Guild regression checks](GuildQuests.md#persistence-and-verification) and `Tests/GuildChecks.cs`.
3. **Protect unattended progression.** Use `Tests/BuildPlanChecks.cs` and compare a group assignment with a manual build. Include a partial multiclass match, a recruit awaiting a rebuild and an ineligible pawn. Reload during a pause and after earning enough XP. Confirm existing choices survive, the plan resumes once, and proficiency, feat, attribute points, prepared spells and cantrips obey their limits.
4. **Measure the reported problem first.** Compare idle and crowded maps with identical populations and providers. Separate simulation time, retained memory after collection, rendered frames and audio. Use player reports to select the next compatibility or visual review. A missing review verdict in a ledger does not establish that an effect is missing.

Before editing, read [Core architecture](CoreArchitecture.md) and the [gameplay checklist](GameplayReview.md). Keep saved identifiers stable. Check the player path, English and Simplified Chinese explanations and affected tests together. Coordinate guide and publishing changes with their owners. The release checklist and division of responsibility live in [AGENTS.md](../AGENTS.md).

## Backlog · spell components and magic industry

Review verbal, somatic and material requirements against the live spell catalog and colony production. Keep the current Talking and Manipulation thresholds, silence and form exceptions, silver costs and reusable focuses as the starting point. Explore craftable component pouches, reusable focuses and equivalent trade supplies. Preserve a classless, DLC-free route and access for existing saves. Decide which items substitute for silver, which are consumed and where they must be carried. Show requirements and shortages before targeting. Test interruption, lost ingredients, two casters sharing a stack, save and reload, and exactly one payment on release. This is design work for a later pass.

## Next design milestone

[Phase 3](Phase3Plan.md) combines colony industry with Artificer and optional roster expansion. Verify the expedition and equipment loops before extending them. Compare an order for ordinary medicine at an existing drug lab with and without Alchemist tuning. Check labor, ingredients, treatment, packing and resale. Armorer and Artillerist work on existing gear and turrets. Battle Smith is planned for Biotech mechs. Core keeps its current dependencies. Campaigns and optional turn-based combat remain in their [later phases](Compatibility.md#core-roadmap).

## v0.5.0 release review history

The [architecture guide](CoreArchitecture.md) covers the folder migration, cast lifecycle, geometry, idle cost, active effects and test entry points. These were the review criteria for the shipped build. The evidence below records what was exercised and what remains open.

1. **Recognizable spells and abilities.** The [spell ledger](AVSpells.tsv) has 138 priority entries out of 364. The [ability ledger](AVAbilities.tsv) has 143 out of 317. These are review counts. Several entries already have dedicated effects and gameplay checks. Review existing footage and capture missing cases with live sound. Begin with area boundaries, reactions and high-impact spells. Continue through utility, summoning, travel and ordinary variants. Record shared demonstrations by ID and flag failures for rework. Keep formal approval tied to the criteria below.
2. **Predictable combat cost.** Repeat the [raid profile](CoreArchitecture.md#measurements-during-the-overhaul) with the same active population, targets and controlled damage in both runs. Separate idle, ordinary combat and classed combat. Measure tick time, allocations, retained memory and rendered frame time separately. Profile repeated targeting, ally checks, auras, reaction checks and overlapping effects before changing them. Include the larger colony and multiple maps from [release checks](CoreReleaseChecks.md#outstanding-release-checks).
3. **Old colonies and optional mods.** Test a copy of a v0.4.7 colony through a level change and a second save. Verify both vitality modes, existing spell debts, pending casts and held summons. Check concentration and overlapping volleys across reload. Repeat with Core and Harmony alone, then add modules and representative providers independently. Include actual CE mitigation, alternate melee renderers, forms and crowded Health panels.
4. **Candidate build.** Recheck manual targeting at different zoom, cooldown text and spell costs at the rank 3/4 boundary, XP pacing and the new interface in both languages. Run the checks in [the refactor plan](CoreRefactor.md) against the candidate. Build the player DLL, verify ZIP contents and hashes, and keep Workshop submission with the author.

### Combined candidate evidence

- [x] Two isolated colonies generated with tagged v0.4.7 gameplay and test writers passed 50 upgrade and second-load checks. A level 7 Wizard advanced to 8 and retained a quarter-injured arm in both modes. The summoned fey, held slot, independent debt, form, concentration and equipment were checked. These fixtures used official DLC and Harmony without CE. Live area, volley, paired focus and the two-map autosave checks also passed.
- [x] Verified all ZIP entries and checked the running player DLL against the build. The separate ColonyLab observer ran 1,440 ticks and saved each of four scenarios. These included Harmony and Core without DLC, both modules with official DLC, the module set on a CE save, and the two-map checkpoint with 30 colonists and its original VEF dependency. Production saves omit the test-only GameProbe. Use a CE-native or CE-resaved fixture for equipment because installing CE on an existing colony can require flak apparel material conversion.
- [x] Guild dispatch passed 27 checks per run in English with CE and Chinese without it. Menu-driven gear jobs and native portal travel, the board, single settlement and two consecutive raids covered allied intervention. With both modules, dispatch passed 29 checks each with and without CE, including a test-placed mimic that revealed exactly once. The boss death was scripted and the payment check called the normal ledger after the claim screen opened.
- [x] Bedroll protection, the original bed and expiry worked with and without CE. An occupied shelter survived an English-to-Chinese reload. Brain-linked trauma, form overflow, immunity, the training dummy and normal recovery passed in live tests. The vitality planner showed Tough and Boon of Fortitude in both languages. Inspect the guide chapters on defense and work after any future rule changes.
- [x] Both 8 vs 8 normal-speed autonomous fights finished 1,500 ticks. In the 30 vs 100 live simulation, median tick time with classes was 10.88 ms without CE and 10.89 ms with CE. Ordinary pawns measured 7.18 and 10.20 ms respectively. Survivor counts and combat actions differed, so these are scenario results, not a standalone cost estimate. With all 130 pawns held in place, median pre-damage time over three samples of 1,000 calls was 81 µs with classes and 61 µs without. Under CE these figures were 74 and 55 µs. These comparisons kept Core loaded throughout. Concurrent game processes shared the CPU.
- [ ] Keep rendered frame time, long-run memory, alternate renderers and mixed-audio review separate from simulation tests. Repeat any player-visible targeting issues at multiple zoom levels. Check physical clicks on the final reward selection.
- [x] The generated class guide covers Tough, Fortitude, work XP and proficiencies. The bilingual Guild guides and release notes are available. The public tag and three asset hashes were verified. The author confirmed the Workshop upload.

## Maintenance priorities

| Priority | What to verify |
| --- | --- |
| Save and character integrity | Load a previous release, change class or level, then save and reload. Compare wounds, vitality, progression, active powers, equipment ownership and the colony’s health setting. |
| Costs and controls | Check a legal cast, an interrupted cast, a target that becomes invalid and an automatic cast. Confirm the right resource is spent once and that concentration is preserved unless the player confirms replacement. |
| Feedback and localization | Compare the sheet, target preview, actual result and recovery timer. Repeat in English and Simplified Chinese. Check immunity, resistance, failed saves and interruption feedback. |
| Performance and compatibility | Profile an ordinary colony with no active magic as well as a busy fight. Reproduce player reports with the smallest applicable set of providers. |

**Proposed regression colony.** Keep a disposable fixture outside the player packages with an injured multiclass pawn, a colony slave, mixed ancestry, a summon, a sustained spell and a caravan. Preserve an untouched source save. Run copies under each health model and verify that a missing opt-in flag stays on default reduction. Exercise disabling slave classes only in a separate profile.

## Balance review

Use the [v0.4.6 calculations](BalanceChanges.md) as the baseline. Before another global adjustment, reproduce the problem and separate three questions.

- **Character.** At equal levels compare sustained damage, burst, control, survival, automation and the resources spent. Record equipment and subclass choices.
- **Colony.** Track the wealth added by class levels, work hours saved by magic, treatment time, material costs and recovery after a raid.
- **Encounter.** Record raid budget, relative levels, spell cap, activity, terrain, casualties and retreats. Compare ordinary raids with optional high-level challenges separately. Keep the [earlier fight logs](AdventurerBalance.md) as historical evidence.

## Focused checks for future fixes

Choose checks that exercise the affected system. Each check describes a scenario to investigate.

- **Persistence.** Reload during a cast, especially Wish, and after removing a provider from a disposable copy. Check missing definitions, stowed weapons and active effects across a second save.
- **Interface.** Check small screens and modded inspect tabs, one- and two-point awards, effect timers, armor readouts and combat feedback in both languages.
- **Compatibility.** Exercise real CE weapons, area attacks and shields. Try a transformation during an animated duel, a mounted map exit and a mixed-ancestry family with third-party aging. Check that providers retain control of their own abilities and visuals.
- **Raids.** Measure targeting cost with many casters. Watch for friendly fire, competing healers and exhausted spell slots. Keep hostile Beast Masters out of the roster until companion cost, faction changes and departure are resolved.
- **Bestiary.** Observe breeding, taming, habitat pressure and natural departures over a full colony season. Check encounter duplication when more than one mod provides the same species.

## Future ideas for social and situational spells

Deferred for a future Core pass. Review spells whose effects should also change everyday colony life. Prefer vanilla interactions, memories and visible feedback. Keep optional mod integrations in Core.

- **Silence and trade.** When a negotiator is silenced or tries to trade inside a Silence field, apply a substantial trade price penalty comparable to negotiating without speech or hearing. Check how vanilla handles those capacities first. Avoid charging the same penalty twice. Explain the price change in the trade interface and restore normal prices when communication returns.
- **Vicious Mockery.** Make the target experience an actual insult through RimWorld's social system. Explore optional Interaction Bubbles support to show the taunt above the caster. Keep the insult functional without the mod. Check language, target eligibility, repeated casts, social fights and diplomatic consequences before deciding when to apply memories.
- **Further review.** Look for other spells where a visible reaction, social consequence or situational effect would make the magic feel present outside combat. Record the vanilla system involved and how the player can tell what happened.

### Additional candidates for review

| Spells | Question to test before changing gameplay |
| --- | --- |
| Charm Person, Zone of Truth, Detect Thoughts | How should negotiations, recruitment and interrogation respect existing resistance and relationship rules? |
| Enhance Ability, Prestidigitation | Which work, cleaning and recreation effects already exist, and where would a new bonus stack twice? |
| Speak with Animals, Thaumaturgy | Could taming, training, speeches or rituals react to these effects in a way players can see? |
| Gentle Repose | How should existing corpse preservation interact with burial and funeral scheduling? |

## After v0.4.7 — shared gameplay rules

Follow the [Core refactor audit and migration plan](CoreRefactor.md). Start with a shared description of the area a spell affects. Prove it with Fire Storm, Flame Strike and Sunburst before migrating more families. Keep gameplay changes separate from structural changes so a balance difference can be investigated.

## Audiovisual checkpoint for v0.5.0

### Round 1 · Colony spells

- The review sheet now points to WorkSigns for 19 spells, OracleSigns for 30, RestorationSigns for 20 and SupportSigns for 63. These are inspection starting points. Check the resolver for alternate outcomes such as Wish, an existing veil, a resisted scry or an expired body. Foresight retains its signature eye sequence.
- Use the [colony review scenes](CoreArchitecture.md) to reproduce the three local recordings named in the clip column. They use normal speed and recorded game audio. Colony-magic follows 24 growing crops, five wall panels and a damaged table. Healing-and-return shows four patients and a fallen ally. Wards-and-divination compares protected allies with a nearby unprotected colonist, then Detect Magic and Arcane Eye. Keep recordings outside player packages.
- The live scenes ran with and without Combat Extended. The separate colony regression suite passed 470 checks without CE and 474 with CE, including resurrection tiers, preserved implants, bench work and walkable light anchors. The footage samples successful releases in daylight. Inspect failure cases, crowded night scenes, acceleration, simultaneous casts and other variants before formal approval.

### Round 2 · Subclasses, ancestry powers, summons and forms

- Check the [four adventure scenes](CoreArchitecture.md) for entries with local clip evidence. Forms covers Wild Shape, a Bestiary Frost Skywyrm, its breath, a voluntary return and an exhausted body. Subclass covers Bursting Shot, Rime Strike and Distant Palm. Ancestries covers Heavenly Wings, Large Form and lightning breath. Summons covers calling and dismissing a drake and a celestial.
- The tests stage stationary opponents and drive the first two subclass riders at the hit callback. They do not test weapon accuracy. Keep the unreviewed variants open, including every provider-specific ancestry, borrowed power, alternate body, blocked lane, failed save and overlapping effect that has not had a visual review.
- The ability ledger distinguishes callers that share motifs. Check the specific activation and its outcome before signing off. Group scans and split summons should have one main sound, even when many subjects receive effects.

### Round 3 · Control, wards, magical travel and soul magic

- The review sheet points to MindSigns for 31 spells, SealSigns for 22, RiftSigns for 13 and SoulSigns for two. Astral Projection uses the shared divination scan. These are inspection routes, not individual visual approvals.
- Reproduce the four [Arcana scenes](CoreArchitecture.md). Mind shows Mind Sliver, Maze and mixed saves on Psychic Scream. Wards shows four Dancing Lights, Major Image and Tiny Hut. Travel crosses one wall, returns by Dimension Door and finishes with Misty Step. Clone-and-Magic-Jar begins near the end of Clone’s warmup, shows a return to an installed vessel and ends with a resisted possession. Check the successful possession and release separately.
- Local review clips live under `Tests/Profile/Release/Showcase050`. Prior recordings from this conversation on C: were retired. Their ledger references describe historical runs that can be re-created with the listed probes.
- Psychic injury now uses the shared damage-family route. Compare the Health tab with the trauma stages in RimRealms_Damage.xml. A psychic hit must never create an unrelated limb wound.

### Earlier passes

Start with the [gameplay checklist](GameplayReview.md). Review [spells](AVSpells.tsv) and [abilities](AVAbilities.tsv) by priority, using the acceptance criteria below. Regenerate with `python Tests/AVReview.py PATH_TO_SPELL_INVENTORY_TSV` after the geometry probe. Use `--check` for a read-only comparison. Candidate cues are search hints from handlers that can serve many abilities. They do not prove the cue plays. The ledgers retain manual verdicts and evidence on regeneration.

- The initial martial probe passed 83 checks. Eleven staged exchanges cover direction, detection, mitigation, feedback, overlapping sounds and short-lived labels. Native combat separately deflected a rifle projectile and launched a Vengeance counter with the reaction spent. Use a level 17 Monk for Quivering Palm. Restore the staged pawn's original stance before asking it to counter. A forced cooldown can outlast a request to cancel busy stances.
- Meteor Swarm passed six pre-save and eleven reload checks. Two volleys resumed after their first impact. Each used its own hit history. The tests exercised entry, escape, fresh cover, a gap, an empty landing with sound, travel to another map, caster death and cleanup. The second volley has reduced damage so a test animal can survive the overlap. Test scheduling advances the saved flight clock directly, so still listen for dropped or stacked sounds at normal and fast game speed.
- The geometry run passed 336 checks, including the eight casting signs, field footprints and sound definitions. The field run passed 48 checks with real casts of Cloud of Daggers, Web, Black Tentacles, Cloudkill, Wall of Fire, Sleet Storm, Meteor Swarm and Misty Step. Choose an open landing after the barrage. Also passed 177 regression checks including travel and summons, plus 70 balance checks.
- The visual pass replaced crossing lines on Web with connected strands, repeated Black Tentacles marks with bending tendrils, and drifting martial text with short screen-space rows. Review Wall of Fire at low zoom for repeated flame shapes. Compare Cloudkill and Sleet Storm in bright snow. Check the same-school cues against unique impacts on both resisted and successful casts.
- Focus transfer from 30d1fce passed five setup and four reload checks. A Wizard sustained Haste on an armored ally. Only the caster held focus. Ending it removed the speed grant while preserving the armor, temporary HP, ward and slot cost.
- The 18-scene status run passed 159 checks per profile with Core and with SQUISHY Ranged + Melee and Show Me Your Hands. The expanded martial run passed 91 checks each with Core, Hands alone, Melee Animation with Hands, and SQUISHY with Hands. The latter moved the draw origin by up to 0.211 cells in the recorded run. Each profile included a native rifle deflection and an equipped longsword counter.
- The pose follow-up supersedes the earlier animation check. Autostart skipped the main-menu setup for Show Me Your Hands. Initialize its race and weapon settings before testing. All four profiles passed 133 martial checks each. Separate live longsword tests with Melee Animation and SQUISHY each triggered Parry and Flurry. Combine native lunge travel with the Monk pose when checking reach. Inspect both fists on alternating Flurry contacts, the longsword grip through Parry, the return from Quivering Palm while armed, and off-hand materials after SMYH replaces its graphics dictionaries. Continue testing transformed pawns, unusual weapons and execution sequences.
- Check mouse selection at varied zoom. Test CE presentation separately. The Mage Armor contact flash uses the vanilla mitigation path. Review normal-speed live audio in both languages before marking an entry approved. Review clips with synchronized sound assets cannot validate the in-game mix.
- Reviewed sampled frames from seven directed spells and 30 status and signature scenes in both profiles. The comparison exposed small shield rings on Magic Missile, an Elder Champion mark that looked like restraint, solid fire covering the target of Elemental Burst, and a lens over Bless and Haste recipients. The first three now use violet missile heads, growing laurel leaves and narrow radial sparks. The last two retain their glow without the generic lens. The staged images use a close camera. Sparse frames can miss a short response such as Shadowy Dodge.
- Both geometry runs passed 355 checks, including the rendered trail limit, hit count, local sound attenuation and silent lightning forks. In a volley of six or more active rays, draw at most three lanes per ray while preserving the resolved hit count. Nearby cues within five cells and eight ticks recede, leaving the first cast at full volume. Inspect a live crowd to check how this mixes with weapons and persistent areas.
- Final status probes passed 199 checks without CE and 195 with it. The repeat ray probes passed 52 and 53 respectively. Frame 15 of the earlier failed Chain Lightning run showed one 81-point hit. By frame 50 the dummy read 83 across two hits. Isolate the tile fire after the first hit in this test only. The CE repeat logged ignition at tick 986, confirmed one full 81-point hit before extinguishing the fire and still measured that one hit at frame 90. The other repeat covered a cast without ignition.
- `Tests/AVReview.py` checks all 51 Core SoundDefs used by CombatFeedback, including the exact case of clip paths. All 51 Ogg files decoded offline. The initial scan found 20 raw true peaks above 0 dBTP before map attenuation and SoundDef volume. The revised Voltage, Rend, Knell and Volley cues each have at least 1.7 dB of headroom after encoding. Verify the live mix before retuning those sounds. The CE status probe skips vanilla Mage Armor roll checks, which accounts for its missing Bind cue. Check CE armor contact separately.
- Continue through outstanding families. Keep expansion work separate.

## Combat and planning checkpoint for v0.5.0

- Build plans belong to a colony. Select a future feature to plan through that level. Assign build copies a colony preset to compatible selected pawns. Both enable auto-leveling by default, including the free first level. Editing an existing route preserves a manual pause. Earned levels and grants must match. Spell priorities follow the character’s actual preparation limits.
- Show class and level in the selection panel and the highest-level specialist in the normal raid letter. Keep subclasses, feats and prepared spells behind scouting or the visitor setting. Global reveal must never grant permanent scouting.
- Raid upgrades draw two full casters per six seats at most for a complete cycle. Partial parties round the cap up. Price the class upgrade at 1.60× for arcane attackers, 1.40× for supports and 1.15× for Rangers and Paladins. Medics use real healing and Clerics and Druids can spend 300 carried silver on Revivify.
- Enemy casters use the same spell effects, warmups, slot costs and focus rules. The first 180 ticks of contact exclude ninth-rank openers. Power Word Kill is available at rank 9 against eligible combatants. Meteor Swarm checks all seven footprints again at release. Do not confuse a clear aim point with a clear impact area.
- Test melee pursuit, ordinary defenses and concentrated fire separately. Discard earlier paused CE survival comparisons. The test skipped render updates and the collider lagged up to 22 cells behind the moving wizard. Use the normal game loop for a live check and synchronize visual roots only in paused probes. Compare distinct collision candidates, evasion, impacts, armor calls and wounds. Never use a single duel to estimate a win rate.
- In one normal-speed defense trial the CE wizard took ten direct hits through ten native armor checks and fell by tick 465. All three turrets survived. A second CE wizard was still standing after 1,500 ticks despite thirteen direct hits. In the larger CE trial all seven turrets survived and the wizard fell by tick 192. Without CE the wizard used Time Stop and destroyed all three before falling by tick 1,129. Both profiles fired on the caster and retained all three riflemen. Live timing and random rolls can vary.
- Save checks covered an older recruitment fixture through a second load, a named Chinese preset, a two-map colony at tick 7,200,094, injured body-part vitality, linked Haste, a stationary guardian with Fire Storm pending, two meteor volleys and an active enemy Power Word Kill. Newly written saves keep the caster’s contact and decision clocks. Pre-fix saves cannot reconstruct contact during a pending killing word, so that one warmup may cancel on upgrade.
- The paired 56-seed raid sweeps with and without CE produced 100 arriving groups and 12 empty native groups in total. Every empty group kept its 175-point budget and repeated with class upgrades off. Both ordinary suites still require a successful small raid, a disabled control and a large mixed raid.
- The shared clear range retained 130 standing pawns and allowed all 1,550 blast checks with and without CE. The older partially cleared field allowed 1,032. Compare runs on the same terrain. Both profiles completed 24 party fights each and 1,440 ticks of mass combat. Warm damage-hook allocations fell from about 184 to 30 bytes per call with and without CE. Timing varied across concurrent runs. Compare isolated repetitions before predicting frame or tick rates. Never cache a reaction charge, visibility or remaining ward strength across hits.
- The ray, oath and reaction captures verify impact counts, cue requests and effect retirement. Review normal-speed gameplay with sound before marking individual entries approved. The test colony uses a practice target for rays, so crowd readability needs separate review.

## Required audiovisual audit

The previous [spell audit](SpellAudit.md) rated gameplay. Reopen presentation for **every spell**, including those marked complete. Start with large area spells and other effects where players cannot tell what just happened. A preview circle, a handful of sparks, a damage number or a generic sound alone fails this review.

| First review | What players should see | What players should hear |
| --- | --- | --- |
| Fire Storm | A whirlwind of fire sweeps across the affected ground. Rotating tongues of fire and drifting embers reveal the outer reach. Lasting RimWorld fires remain distinct after the surge. | A rising rush of air turns into a roaring flame front, then falls away to the fires left behind. |
| Flame Strike | A tight column descends like an orbital bombardment. A white-hot core hits the chosen point and a ring of radiant fire spreads to the actual edge. | A descending whistle, one heavy impact and a short radiant tail. |
| Sunburst | A suspended orb of sunlight swells, ruptures and throws rays and a wave of light out to the boundary. Preserve visibility of pawns and terrain. | A gathering harmonic tone breaks into a sharp burst and a brief ringing decay. |
| Meteor Swarm | Check the incoming meteors on a bare ground target as well as a pawn. Impacts land within the chosen footprint. | Approach and staggered impacts must still be distinguishable with many victims. |

### How to approve an effect

- Keep a per-spell record with ID, casting variants, expected shape and outcome, audio, clip, reviewer verdict and outstanding issues. Use **unreviewed**, **needs work** and **approved in game**. Source inspection and automated checks can identify gaps. Approval requires watching and listening to gameplay.
- Capture a normal-speed cast at ordinary colony zoom. Hide the selection and targeting overlay after committing. Can a viewer identify the spell's origin, direction, extent, moment of impact and duration? For utility spells, can they identify what changed and where? Can they tell a successful cast from interruption, resistance or expiry?
- For area spells, compare a valid empty tile, one victim, a crowd, a friendly pawn near the edge and intervening cover. Compare against the actual affected cells in a separate debug view. Empty areas should still show the event. A crowded cast should not multiply the main audio by the number of victims. Preserve visibility of protected and unaffected pawns.
- Check day and night, zoom changes, pause, accelerated speed, simultaneous casts, fog and off-screen effects. Record frame cost and audio overlap. Preserve the main shape and timing when reducing particle detail. Check that graphics never consume gameplay randomness or reveal hidden targets.
- Reuse visual and sound families for common buffs, curses, shields, healing and elemental hits. Scale complexity with rank. Give signature spells distinctive motion, silhouettes and sound. Keep the existing high-quality sequences as references and recheck them after migrations.
