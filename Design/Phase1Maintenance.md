# Phase 1 · Core maintenance

[Core roadmap](Compatibility.md#core-roadmap) · [Player compatibility tables](../Guides/Compatibility.md)

**Stable baseline** · [v0.5.0](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.5.0) shipped Guild expeditions and equipment in Core. Keep shared compatibility in Core and both content modules optional. Use [development status](Phase3Status.md) for industry and Artificer coverage and [gameplay checks](GameplayReview.md) for newer changes. The author handles Steam uploads.

## Maintenance priorities

Prioritize reproducible reports of lost items, damaged saves and blocked progression. Work on disposable copies. Keep stable saves and mod lists intact.

1. **Compatibility.** Repeat [skywyrm armor checks](NaturalArmor.md) after anatomy or CE changes. Check [providers](ProviderChecks.md) and [ISEKAI stacking](IsekaiChecks.md) separately.
2. **Protect a colony in mid-expedition.** Keep an untouched v0.5.0 save and run on copies. For both caravan and portal travel, reload before returning home, after XP is awarded and again after payment. Check rescue credit, deadline, surviving party, gear, one item choice and exactly one payout. Exercise a cancelled claim and a late return. See [Guild regression checks](GuildQuests.md#persistence-and-verification) and `Tests/GuildChecks.cs`.
3. **Protect unattended progression.** Use `Tests/BuildPlanChecks.cs` and compare a group assignment with a manual build. Include a partial multiclass match, a recruit awaiting a rebuild and an ineligible pawn. Reload during a pause and after earning enough XP. Confirm existing choices survive, the plan resumes once, and proficiency, feat, attribute points, prepared spells and cantrips obey their limits.
4. **Measure the reported problem first.** Compare idle and crowded maps with identical populations and providers. Separate simulation time, retained memory after collection, rendered frames and audio. Use player reports to select the next compatibility or visual review. A missing review verdict in a ledger does not establish that an effect is missing.

For reports of Anomaly cultists retreating on arrival, capture the raid letter, ritual state, arrival timing and pre-raid save. The [cultist checks](GameplayReview.md) have not established a cause.

Before editing, read [Core architecture](CoreArchitecture.md) and the [gameplay checklist](GameplayReview.md). Keep saved identifiers stable. Check the player path, English and Simplified Chinese explanations and affected tests together. Coordinate guide and publishing changes with their owners. The release checklist and division of responsibility live in [AGENTS.md](../AGENTS.md).

## Backlog · spell components and magic industry

Review verbal, somatic and material requirements against the live spell catalog and colony production. Keep the current Talking and Manipulation thresholds, silence and form exceptions, silver costs and reusable focuses as the starting point. Explore craftable component pouches, reusable focuses and equivalent trade supplies. Preserve a classless, DLC-free route and access for existing saves. Decide which items substitute for silver, which are consumed and where they must be carried. Show requirements and shortages before targeting. Test interruption, lost ingredients, two casters sharing a stack, save and reload, and exactly one payment on release. This is design work for a later pass.

## Regression colony

Keep a disposable fixture outside the player packages with an injured multiclass pawn, a colony slave, mixed ancestry, a summon, a sustained spell and a caravan. Preserve an untouched source save. Run copies under each health model and verify that a missing opt-in flag stays on default reduction. Exercise disabling slave classes only in a separate profile.

## Balance review

Use the [v0.4.6 calculations](BalanceChanges.md) as the baseline. Before another global adjustment, reproduce the problem and separate three questions.

- **Character.** At equal levels compare sustained damage, burst, control, survival, automation and the resources spent. Record equipment and subclass choices.
- **Colony.** Track the wealth added by class levels, work hours saved by magic, treatment time, material costs and recovery after a raid.
- **Encounter.** Record raid budget, relative levels, spell cap, activity, terrain, casualties and retreats. Compare ordinary raids with optional high-level challenges separately.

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

## Audiovisual review

Track individual outcomes in [spells](AVSpells.tsv) and [abilities](AVAbilities.tsv). An unreviewed effect still needs inspection. Use the [recording scenes](CoreArchitecture.md) to reproduce casts. Prioritize large areas and unclear outcomes.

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

## Historical evidence

[Pre-cleanup snapshot](https://github.com/UwU-epic-OwO/RimRealms/tree/fdeece91850579ad85c3a52730924862043ffadd/Design) contains the original questionnaires, class and spell assessments, combat data, release measurements and migration studies. Reproduce old findings against the current build before acting on them.
