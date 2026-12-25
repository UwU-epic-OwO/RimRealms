# Phase 1 · Core maintenance

[Core roadmap](Compatibility.md#core-roadmap) · [Player compatibility tables](../Guides/Compatibility.md)

Keep fixes and improvements to released systems on main. Keep Phase 2 guild development on the separate phase-2 branch. Merge maintenance forward before testing new content. Keep shared integration rules in Core so players can use other providers independently.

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

## After v0.4.7 — shared spell rules

- Consolidate targeting one spell family at a time. Reuse the rules for tray availability, cursor selection, approach, warmup and release. Keep separate policies for manual casting, autocast and raiders.
- Share area geometry across previews, impact, recurring pulses and ignition. Separate the current aim from persistent concentration. Resolve elemental variants before applying fire rules.
- Derive bilingual descriptions and values from gameplay rules. Preserve spell IDs and saved casts. Compare each migrated family against the existing targeting probes and a saved colony before moving on.
