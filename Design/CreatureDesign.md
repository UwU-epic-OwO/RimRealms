# One creature, several ways to meet it

**Proposed design.** The same red dragon might hatch in a colony, appear in a raid, become a shape a druid takes, or arrive from another mod. All four cases need answers to the same questions about its body, senses, fire defense and breath. Only some of them should award XP, accept orders or disappear when a spell ends.

The release goal is a complete character and magic game with optional official content packs. A player who already has a favorite dragon or ancestry mod should be able to keep it. See the [roadmap](Compatibility.md#core-roadmap) for priorities and the [compatibility tables](../Guides/Compatibility.md) for supported providers.

## First playable slice

Core now resolves type, heritage, form, summon status and selected innate defenses in `Source/Creatures.cs`. See `Defs/RimRealms_Creatures.xml` for exact provider mappings. The Creature tab explains the result. Use the native medical body for health and surgery. Keep a transformed pawn’s original implants and health records intact. The broader encounter and capability plans below remain future work.

New celestial summons are winged lions. Each wing has a hit location, damage, loss and regrowth. Either wing below half health grounds the lion. Missing wings change its outline. Existing celestial summons retain their old anatomy until dismissed. Never migrate a live health record by swapping its race definition.

### Creature art

Run `pwsh -STA -File Tools/SpiritSprites.ps1 -Preview Tests/Probe/Spirits.png` on Windows to rebuild the six sets of directional sprites, their injury states and the matching legacy and illusion art. The preview directory must exist if the optional preview is requested.

Keep the silhouette dark and continuous. Prefer broad flat fills, a few gentle gradients and sparse tinted seams for feathers, wing ribs and plates. The approximate 60/30/10 balance is a guide. Check small neutral eyes, folded wings and color contrast against terrain in the live `-rrbodies` capture. Check left and right against the creature’s own facing. Keep missing parts independent of body placement.

### Next art and anatomy passes

Treat the existing art and humanoid work and equipment permissions as provisional. Review each summon and transformation against its intended silhouette and anatomy before carrying anything forward.

- The briar fox and hellhound now have vulnerable antlers and an ember tail. Their jaws handle hauling independently. Test more growing-zone layouts, including modded plants and hydroponics.
- Brass sentinels and earth elementals now have distinct working limbs and cores. The Repair command assigns a crafter or enables automatic field repairs. Separate simulacra from aberration visuals. The summoned skywyrm now has paired wings, a jaw and a flame sac. Compare external providers before extending these rules to wild dragons.
- Test a separate temporary anatomy for transformations. Decide how injuries carry over, including severed parts, death, reversion and implants, before allowing surgery on a form.
- Keep humanoid apparel only where it fits. Evaluate HAR on a playable, clothed humanoid with genuinely unusual proportions. Native animal and mech bodies already support distinct damageable parts.

## What Core should own

Put a shared **creature profile** in Core. Each system asks for the particular fact it needs. For example, Hold Person needs the current target type, a spell needs usable speech and hands, and a surgeon needs the pawn's actual body parts.

| Question | Authority | Example |
| --- | --- | --- |
| Who is this pawn? | Persistent pawn, class history, ancestry, active genes and background | A dragon in human guise remains the same individual. |
| What is it right now? | Effective form, creature type, life stage and temporary conditions | Polymorph into a bear changes targeting and casting. A disguise alone does neither. |
| What body can vanilla operate on? | Race, health, capacities, equipment and body records from the owning mod | An illusion never creates a surgical arm or removes a prosthetic. |
| What can it do? | Powers and defenses with a source, conditions and an owner for each effect | A native breath weapon takes precedence over a matching RimRealms action. Fire resistance from two sources still halves damage once. |
| Why is it here? | Spawn context, faction, bond and summon contracts | A tamed wolf keeps its relationships. A conjured wolf can expire without a colonist death penalty. |
| What does it cost? | Threat and reward policy using the actual creature and class levels | A high-level wild dragon costs more than a hatchling. Summoning or reverting never creates defeat XP. |

Keep Humanoid, Dragon, Undead and other game types distinct from vanilla humanlike, animal, mechanical and flesh properties. A Dragonborn with a breath gene is normally Humanoid. An elf's culture and learned skills belong in backgrounds. A gene transplant can grant a power without changing the recipient's species. True sight can reveal original identity without rewriting the current body.

### Repeating the mixed test

1. Run `Tests/CreatureDownloads.ps1` to fetch five Workshop fixtures anonymously into the ignored lab. Use `-Offline` to read the cached paths. The current Dragons Descent download (`-Experimental`) declares 1.7 and loads definitions from its 1.6 folder. Run its [separate dragon checks](ProviderChecks.md) with VEF.
2. Use a disposable developer profile with Biotech and the other official expansions, Harmony, VEF, Better Prerequisites, Big and Small, Joe’s xenotypes, Alpha Animals, Menagerie and RimRealms. Use a test copy of the mod with the `Build.ps1 -Smoke` assembly and the extra `Tests/Fixtures/Defs/RimRealms_TestDragonborn.xml` under Defs. Never package the fixture or the Workshop content.
3. Copy the early colony fixture to the test profile as `Saves/autostart.rws`. Launch with `-savedatafolder="<profile>" -rimdndclass -rrmixed`. Look for `Mixed colony complete` in `classes.txt`, inspect the player log and check `Colony.png`.
4. Copy the generated `CreatureCheck.rws` to the same autostart path and repeat with `-rimdndreload` appended. Check the new log lines and `ColonyReload.png`. The test colony requires its original fixtures.

## How packs should connect

- **Core** provides a data definition, runtime resolver, spell and combat queries, and an inspection panel showing the source of each answer. It ships fallbacks for vanilla creatures and consumes existing form, summon and resistance data.
- **Ancestries** supplies playable populations, genes where Biotech is available and any unusual anatomy. Keep powers and inherited traits distinct. A supported external ancestry can supply the body and genes while Core supplies class rules.
- **Bestiary** supplies creatures, art, ecology and innate powers. A creature can appear without a faction, quest or class. Ownership of an animal, its training and its AI remain independent of species.
- **Adventures** can request a creature by role and capabilities from installed providers. Encounters must declare a fallback or stay out of the pool when required content is absent.
- **Adapters** attach optional metadata to existing definitions. Prefer conditional XML keyed by package ID and exact definition names. Use code only for behavior XML cannot express. Do not clone external pawns, redistribute assets or require an external pack for Core startup.

A profile references a stable concept ID and one or more explicit provider definitions. Let an adapter claim separate capabilities such as breath, wings, immunity, native reproduction, loot or generation. A provider that implements breath should not also receive our breath command, cooldown, AI cast or second damage event. A pack that only supplies a dragon body may opt into missing abilities. Absence of a declared capability means unknown, so leave unfamiliar mod behavior alone.

Resolve static mappings after definitions load. Build a pawn-specific view for the current form, active genes and conditions. Invalidate it on changes to those inputs, load, growth or transformation. Never cache a pawn's form in a shared race definition. Save only durable choices, ownership, cooldowns and versioned profile IDs. Rebuild derived values on load. An adapter disappearing must not take down Core. Removing a content mod that owns a pawn's actual race still requires that mod's save migration procedure.

## Conflicts players should be able to understand

Default to a tested external equivalent for **future generation** where it covers a concept. Fill missing concepts with official content. Offer a per-concept setting to prefer RimRealms, prefer an external provider, allow both variants or disable RimRealms generation. The setting never deletes existing pawns or forces a xenotype change. If two providers claim the same feature with no clear owner, preserve native behavior, suppress the duplicate Core action and report the conflict once. Do not silently make the last mod in load order win.

Expose a short inspector for debugging. For a selected dragon, show the original race, effective form, resolved type, provider for breath, source of each resistance, current ownership, and whether it can award XP. Include the reason a power was suppressed. Players and compatibility authors should be able to reproduce the decision without reading source.

## Prove the design with one mixed colony

Build the contract against all of these cases together before making a large roster. The first compatibility milestone includes an external monster and an external ancestry alongside the native cases.

| Specimen | Required result |
| --- | --- |
| Vanilla wolf, bonded wolf, summoned wolf and wolf form | Shared physical rules, different ownership, needs, persistence, death and XP. A bonded animal retains implants. |
| Native Dragonborn and an external xenotype | One breath per pawn, no duplicate fire reduction, no class or background reset. Test hybrid children, inactive genes and extraction. |
| External dragon, juvenile and adult | Preserve native attacks, growth and flight. Apply only mapped game types and missing behavior. Confirm a humanoid disguise and an actual form change have distinct results. |
| Foreign golem and bound undead | Healing and poison use appropriate eligibility. Turn Undead targets the undead. Mechanical anatomy stays intact. |
| Unmapped alien and modded animal | Preserve vanilla and provider behavior. Confirm ordinary spell targeting, animal bonding and the attribute compatibility option still work. |

Use an isolated profile with Core alone, official packs individually and together, each adapter with its target, then the mixed set in both supported orders. Record exact versions, DLC, generation conflicts, existing-save results and performance in a large raid. Test a save during transformation, a save with a held summon slot, a provider preference change, and a missing optional adapter. Announce support only for combinations that pass.

## Existing code to connect first

- Route the narrow checks in `Forms.cs` and `DivineReview.Unliving` through the shared questions. Keep the original results as fallbacks and test the differences explicitly.
- Feed profile defenses into `TypedResistance.cs` alongside `AncestryResistance`. Verify the same Fireball against native, external and transformed targets, including immunity, a successful save and damage from a subsequent ordinary fire.
- Preserve `SummonedPawn` and `Companions.cs` ownership behavior. Move reusable species facts out of spirit-specific branches as each case is covered. Do not silently replace a provider's pawn subclass.
- Compare existing encounter power in `CombatExperience.cs` against observed results before applying class or creature adjustments. Count provider-supplied power only once.

The first deliverable is this mixed-colony test and a readable inspector. It should determine the data contract for playable races, monsters, summons and adapters before their individual catalogs expand.
