# Phase 1 · Core maintenance

[Core roadmap](Compatibility.md#core-roadmap) · [Player compatibility tables](../Guides/Compatibility.md)

Keep Core maintenance and the v0.5.0 overhaul on `main`. Phase 2 has a separate worktree and branch (`guild-phase-2`). Keep its content out of the Core release. Merge fixes forward and reconcile with the v0.5.0 tag before testing expansion content. Shared integration rules stay in Core.

## v0.5.0 release review

The [architecture guide](CoreArchitecture.md) covers the folder migration, cast lifecycle, geometry, idle cost, active effects and test entry points. The remaining work is grouped by the result players should see.

1. **Recognizable spells and abilities.** The [spell ledger](AVSpells.tsv) has 138 priority entries out of 364. The [ability ledger](AVAbilities.tsv) has 54 out of 310. These are review counts. Several entries already have dedicated effects and gameplay checks. Review existing footage and capture missing cases with live sound. Begin with area boundaries, reactions and high-impact spells. Continue through utility, summoning, travel and ordinary variants. Record shared demonstrations by ID and flag failures for rework. Keep formal approval tied to the criteria below.
2. **Predictable combat cost.** Repeat the [raid profile](CoreArchitecture.md#measurements-during-the-overhaul) with the same active population, targets and controlled damage in both runs. Separate idle, ordinary combat and classed combat. Measure tick time, allocations, retained memory and rendered frame time separately. Profile repeated targeting, ally checks, auras, reaction checks and overlapping effects before changing them. Include the larger colony and multiple maps from [release checks](CoreReleaseChecks.md#outstanding-release-checks).
3. **Old colonies and optional mods.** Test a copy of a v0.4.7 colony through a level change and a second save. Verify both vitality modes, existing spell debts, pending casts and held summons. Check concentration and overlapping volleys across reload. Repeat with Core and Harmony alone, then add modules and representative providers independently. Include actual CE mitigation, alternate melee renderers, forms and crowded Health panels.
4. **Candidate build.** Recheck manual targeting at different zoom, cooldown text and spell costs at the rank 3/4 boundary, XP pacing and the new interface in both languages. Run the checks in [the refactor plan](CoreRefactor.md) against the candidate. Build the player DLL, verify ZIP contents and hashes, and keep Workshop submission with the author.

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

Start with the [gameplay checklist](GameplayReview.md). Review [spells](AVSpells.tsv) and [abilities](AVAbilities.tsv) by priority, using the acceptance criteria below. Regenerate with `python Tests/AVReview.py PATH_TO_SPELL_INVENTORY_TSV` after the geometry probe. Use `--check` for a read-only comparison. Candidate cues are search hints from handlers that can serve many abilities. They do not prove the cue plays. The ledgers retain manual verdicts and evidence on regeneration.

- The initial martial probe passed 83 checks. Eleven staged exchanges cover direction, detection, mitigation, feedback, overlapping sounds and short-lived labels. Native combat separately deflected a rifle projectile and launched a Vengeance counter with the reaction spent. Use a level 17 Monk for Quivering Palm. Restore the staged pawn's original stance before asking it to counter. A forced cooldown can outlast a request to cancel busy stances.
- Meteor Swarm passed six pre-save and eleven reload checks. Two volleys resumed after their first impact. Each used its own hit history. The tests exercised entry, escape, fresh cover, a gap, an empty landing with sound, travel to another map, caster death and cleanup. The second volley has reduced damage so a test animal can survive the overlap. Test scheduling advances the saved flight clock directly, so still listen for dropped or stacked sounds at normal and fast game speed.
- The geometry run passed 336 checks, including the eight casting signs, field footprints and sound definitions. The field run passed 48 checks with real casts of Cloud of Daggers, Web, Black Tentacles, Cloudkill, Wall of Fire, Sleet Storm, Meteor Swarm and Misty Step. Choose an open landing after the barrage. Also passed 177 regression checks including travel and summons, plus 70 balance checks.
- The visual pass replaced crossing lines on Web with connected strands, repeated Black Tentacles marks with bending tendrils, and drifting martial text with short screen-space rows. Review Wall of Fire at low zoom for repeated flame shapes. Compare Cloudkill and Sleet Storm in bright snow. Check the same-school cues against unique impacts on both resisted and successful casts.
- Focus transfer from 30d1fce passed five setup and four reload checks. A Wizard sustained Haste on an armored ally. Only the caster held focus. Ending it removed the speed grant while preserving the armor, temporary HP, ward and slot cost.
- The 18-scene status run passed 159 checks per profile with Core and with SQUISHY Ranged + Melee and Show Me Your Hands. The expanded martial run passed 91 checks each with Core, Hands alone, Melee Animation with Hands, and SQUISHY with Hands. The latter moved the draw origin by up to 0.211 cells in the recorded run. Each profile included a native rifle deflection and an equipped longsword counter.
- The pose follow-up supersedes the earlier animation check. Autostart skipped the main-menu setup for Show Me Your Hands. Initialize its race and weapon settings before testing. All four profiles passed 133 martial checks each. Separate live longsword tests with Melee Animation and SQUISHY each triggered Parry and Flurry. Combine native lunge travel with the Monk pose when checking reach. Inspect both fists on alternating Flurry contacts, the longsword grip through Parry, the return from Quivering Palm while armed, and off-hand materials after SMYH replaces its graphics dictionaries. Continue testing transformed pawns, unusual weapons and execution sequences.
- Check mouse selection at varied zoom. Test CE presentation separately. The Mage Armor contact flash uses the vanilla mitigation path. Review normal-speed live audio in both languages before marking an entry approved. Review clips with synchronized sound assets cannot validate the in-game mix.
- Continue through outstanding families. Keep expansion work separate.

## Combat and planning checkpoint for v0.5.0

- Build plans belong to a colony. Selecting a saved route copies it to the pawn. Earned levels and grants must match, the first level requires confirmation and loading a preset pauses automation. Editing an active route preserves auto-leveling. Spell priorities follow the character’s actual preparation limits.
- Show class and level in the selection panel and the highest-level specialist in the normal raid letter. Keep subclasses, feats and prepared spells behind scouting or the visitor setting. Global reveal must never grant permanent scouting.
- Enemy casters use the same spell effects, warmups, slot costs and focus rules. The first 180 ticks of contact exclude ninth-rank openers. Power Word Kill is available at rank 9 against eligible combatants. Meteor Swarm checks all seven footprints again at release. Do not confuse a clear aim point with a clear impact area.
- Test melee pursuit, ordinary defenses and concentrated fire separately. In the seven-turret trial both wizards damaged the line. The vanilla wizard fell after Time Stop, while the CE wizard survived the 1,500-tick observation. The samples demonstrate possible outcomes. They do not establish win rates. A single CE small-raid assertion failed before generation diagnostics were added. Keep logging incident success, arrival count and points.
- The fixed-population benchmark retained 130 standing pawns and 1,032 successful blast checks out of 1,550. Warm damage-hook allocations fell from about 184 to 30 bytes per call with and without CE. Timing varied across concurrent runs. Compare isolated repetitions before predicting frame or tick rates. Never cache a reaction charge, visibility or remaining ward strength across hits.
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
