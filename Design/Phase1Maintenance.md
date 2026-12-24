# Phase 1 maintenance and ancestry design

Keep fixes and improvements to released systems on main. Keep Phase 2 guild development on the separate phase-2 branch. Merge maintenance forward before testing new content. Keep shared integration rules in Core so players can use other providers independently.

## Maintenance priorities after v0.4.6

| Priority | What to verify |
| --- | --- |
| Save and character integrity | Load a previous release, change class or level, then save and reload. Compare wounds, vitality, progression, active powers, equipment ownership and the colony’s health setting. |
| Costs and controls | Check a legal cast, an interrupted cast, a target that becomes invalid and an automatic cast. Confirm the right resource is spent once and that concentration is preserved unless the player confirms replacement. |
| Feedback and localization | Compare the sheet, target preview, actual result and recovery timer. Repeat in English and Simplified Chinese. Check immunity, resistance, failed saves and interruption feedback. |
| Performance and compatibility | Profile an ordinary colony with no active magic as well as a busy fight. Reproduce player reports with the smallest applicable set of providers. |

**Proposed regression colony.** Keep a disposable fixture outside the player packages with an injured multiclass pawn, a colony slave, mixed ancestry, a summon, a sustained spell and a caravan. Preserve an untouched source save. Run copies under each health model and verify that a missing opt-in flag stays on default reduction. Exercise disabling slave classes only in a separate profile. This fixture remains a testing proposal.

## Balance review

Use the [v0.4.6 calculations](BalanceChanges.md) as the baseline. Before another global adjustment, reproduce the problem and separate three questions.

- **Character.** At equal levels compare sustained damage, burst, control, survival, automation and the resources spent. Record equipment and subclass choices.
- **Colony.** Track the wealth added by class levels, work hours saved by magic, treatment time, material costs and recovery after a raid.
- **Encounter.** Record raid budget, relative levels, spell cap, activity, terrain, casualties and retreats. Compare ordinary raids with optional high-level challenges separately. Keep the [earlier fight logs](AdventurerBalance.md) as historical evidence.

## Backlog — social and situational spell interactions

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

## Ancestries first

The native RimWorld 1.7 Biotech roster now has the following endogene totals. Hybrids inherit a roll of actual genes, so their metabolism varies. Xenogerms and other mods can also change it.

| Ancestry | Metabolism | Adult years per normal year of aging | Selected traits in play |
|---|---:|---:|---|
| Dragonborn | 0 | 1× | Breath, scales and a horned crest |
| Tiefling | 0 | 1.25× | Dark vision, tail and lineage defenses |
| Elf | 0 | 6× | Dark vision and low sleep needs |
| Dwarf | 0 | 3.5× | Toxin resistance and 25% shorter stagger |
| Halfling | 0 | 1.75× | Strong stomach and +2 melee dodge rating |
| Gnome | 0 | 4× | Elongated fingers, dark vision and +2 melee dodge rating |
| Orc | −1 | 1× | 15% more carrying capacity and 10% faster eating |
| Aasimar | 0 | 1.75× | Celestial blood, halo and dark vision |
| Goliath | −1 | 1× | 25% more carrying capacity, cold tolerance and heat sensitivity |

### Inheritance and existing colonies

- At biological age 18, aging slows by the listed factor. An Elf takes six normal adult years to age one biological year. Birthdays, age-related illness and fertility still use biological age. Chronological age and existing birthdays stay intact. The vanilla lifespan stat gets no second multiplier. An active aging curve or longevity gene takes precedence.
- Each genetic parent contributes half their adult multiplier. A Dwarf and Elf have a child with a 4.75× multiplier regardless of the surrogate, growth vat or tradition chosen later. Other providers contribute 1× to this calculation and retain their own genes. Old hybrid records use genetic parents when possible, then equal shares for the distinct recorded origins. Ambiguous origins with external providers count as 1× in that fallback.
- The three levels of ancestral metabolism share an exclusion tag. They have an archite cost and cannot enter ordinary gene extraction or random genepacks. A one-time upgrade supplies the matching gene to intact native genomes, including pawns carrying xenogerms. It leaves hybrids and edited endogenes alone.
- Follow-up checks include third-party aging systems, resurrection and transformation. Active ember scales now provide lineage-dependent thermal tolerance. Gnomes have distinct work bonuses and Aasimar can toggle the halo gene’s light.

### Optional alien races

Run `Tests/CreatureDownloads.ps1 -Items 839005762,2988801276,1578693166,3256974620,3473140562,2988200143,1837246563,2326430787,2108324996` with the IDs passed as strings in PowerShell. Use Harmony, Royalty, Biotech, HAR, Ancot Library, NewRatkinPlus, Milira, Wolfein, Kiiro, Rabbie, Kurin HAR Edition, Bun and Core. Test with and without both RimRealms add-ons. Run the smoke build with `-quicktest -rimdndclass -rrframeworks -rrheritage -rrpaths -rrallied -rrextrafolk`, then replace `-quicktest` with `-rrmoduleload -rimdndreload` in the same isolated profile. The native checks include color restoration, Halo Light and Silver Dragonborn temperature tolerance.

MoeLotl and Miho · Add Workshop items 3292351432, 2816826107 and 3763119008 (Miho Fix), with the latter after Miho. Despite the 1.6 metadata, 1.7.5041 loaded the native pawn kinds Axolotl_Colonist and Miho_PlayerColonist. Use `-rrcelestialtest` instead of `-rrextrafolk` for a two-race manual healing check. Combine both flags and `-rrbalmauto` for all nine races and automatic healing. Check the new colony and its reload. Recheck the upstream version, the Miho implant issue and the two missing Odyssey apparel lookups after provider updates.

Revia and Monolyn · Run the allied probe with Monolyn (3742031864), HAR and either Revia HAR (2020041005, `-rrrevia -rrhar`) or Revia Biotech (2893157989, `-rrrevia -rrbio`). Never combine the editions. Check both powers, charge counts, automatic settings and the lantern after reload. Add NewRatkinPlus (1578693166), Squeaky Ratkin (3758115669) and `-rrvoice` to count combat voice requests and playback attempts. Playback depends on the provider. Track Monolyn's occasional duplicate LIGHT deity naming error with Ideology. Evaluate Epona (2405585786) in a future compatibility pass.

## Pack boundaries

Ancestries and Bestiary are released packs. Improve both before expanding the catalog. Bestiary priorities include habitats, life stages, taming, animal jobs, distinct encounter behavior and duplicate handling with other providers.

Candidate content packs below group existing roadmap ideas. Names and packaging remain open.

- **Relics and workshops** are a Phase 3 industry candidate, after [guild contracts and quest-reward items](GuildQuests.md) exist. They could add recipes, special materials and artifacts using shared crafting and research rules.
- **Factions** could add settlements, equipment and party rosters using Core's hostile adventurers.
- **Adventures** could add quest chains, dungeon layouts and encounters built on existing site tools.
- **Planes** could add destinations, creatures and planar hazards once travel and save transitions are reliable.

Keep additional ancestries and monsters in the existing packs unless their requirements differ. Class options, compatibility, storyteller logic and crisis mechanics belong in Core by default. Treat turn-based combat as a future optional integration.

## Verification backlog

- Reproduce missing inspect tabs with the reporting players' UI stacks. Verify the alternate sheet command at small resolutions and both one-point and two-point awards. Check neutrality, transformation and max-score restrictions.
- Verify rendered inventory percentages with ArmorCapBreaker and the CE-specific inventory UI. Test natural armor, helmets, stronger torso layers, expiry and recasting. The RPG readout patch currently skips CE.
- Extend active effects to remaining individual timers and conditions. Keep the effect view independent of VEF.
