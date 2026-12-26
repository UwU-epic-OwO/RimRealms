# Martial stat bonus audit

Source review of [Martial.cs](../Source/Characters/Progression/Martial.cs) and [ExpansionCatalog.cs](../Source/Characters/Progression/ExpansionCatalog.cs). Levels refer to class ranks. See the MartialFinishChecks and RogueFinishChecks gameplay probes for level gates, resource use and triggered effects.

## Implemented in the saving throw pass

- Rogue 20 Stroke of Luck replaces permanent damage and recovery bonuses with a toggleable daily rescue on a failed saving throw that a 20 can pass.
- Vengeance Paladin 7 gains 30% movement speed for four seconds on hitting the vowed foe. At 15, an adjacent attack by that foe can trigger a melee counter using the shared reaction. Transferring the vow ends pursuit.

## Implemented in the healing and senses pass

- Paladin 14 Restoring Touch spends five Lay on Hands points to end one RimRealms condition, prioritizing fear or charm, then blindness, then deafness. Generic mental breaks, possession and native stuns are excluded.
- Mercy Monk 6 Physician’s Touch adds a cleanse to Hand of Healing and weakens one attack after Hand of Harm. It respects poison immunity. The cleanse uses existing magical sight and hearing timers and the existing antidote list.
- Ranger 18 Feral Senses recognizes concealed foes through a clear line of sight within six cells. Gloom Stalker 3 Umbral Sight removes poor-light penalties. Iron Mind at 7 grants Wisdom save proficiency, preserving an existing Resilient selection without adding the bonus twice.

## Implemented in the combat feature pass

- **Fighter** — Studied Attacks grants 25% additional damage on the next weapon hit against the last missed foe for six seconds. Battle Masters can inspect visible enemies for resistances and immunities, then use Relentless at 15 to fuel Parry or Precision Attack with a d6 every 30 seconds when out of dice. Eldritch Knights can blink eight cells for six seconds after Action Surge. Psi Warriors can toggle a two-cell push on Psionic Strike with a Strength save against Intelligence. Arcane Archers' ready Arcane Shots convert the initiating weapon hit to force for resistances.
- **Monk** — Uncanny Metabolism refills Focus once daily. Empowered Strikes can convert unarmed hits to force for resistances. Heightened Focus increases Flurry speed, adds temporary HP to Patient Defense and doubles mobility during Step of the Wind. Self-Restoration clears magical fear or charm with a six-second cooldown. Open Hand offers push, stagger or off for the first Flurry hit. Shadow Arts spends one Focus for a smoke cloud and Shadow Step recognizes smoke.
- **Rogue implemented.** Reliable Talent raises the stat tier of each trained proficiency by one before Expertise. Supreme Sneak conceals a Thief during Cunning Action until attacking. Use Magic Device can replace one daily charge debit on a worn psychic shock or insanity lance, including a resisted shot. Thief’s Reflexes resets Cunning Action recovery after a minute without combat. Soul Blades offers a 12-cell targeted teleport for 8 neural heat or one psionic die.
- **Barbarian implemented.** Feral Instinct adds six seconds of opening melee accuracy after a minute out of combat. Animal Speaker inspects a visible animal’s needs, health and current activity within 16 cells. Both keep their relevant stagger or handling bonuses.

## Keep as passive adaptations

Fighter Tactical Mind, Student of War and Royal Envoy cover work or social skills. Barbarian Primal Knowledge and Fast Movement cover labor, travel and speed. Monk Martial Arts and Slow Fall model attack tempo and recovery. Rogue Expertise, Expanded Expertise, Thieves' Cant and Second-Story Work cover skills and mobility. Ranger Deft Explorer, Roving, Expertise and Otherworldly Glamour cover exploration and social skills. Revisit if dedicated skill checks or traversal systems become available.

## Runtime effects already present alongside stats

- Fighter Unbroken Guard strengthens Tactical Shift (HeroTechniques.cs), Remarkable Athlete adds critical mobility, and Combat Superiority, Improved Superiority and Master of Maneuvers use maneuver selection and d8/d10/d12 scaling (MartialActions.cs). War Bond already has a recall action.
- Barbarian Danger Sense and Indomitable Might alter saves. Monk and Rogue Evasion alter Dexterity damage outcomes. Disciplined Survivor and Slippery Mind grant save proficiencies. Rogue Elusive blocks weapon criticals.
- Monk Cloak of Shadows, Stride of the Elements and Elemental Epitome have conditional concealment, movement or resistance. Rogue Fast Hands affects item delays and Soulknife Psionic Power can grant a Royalty psylink (Disciplines.cs, TypedResistance.cs, Psionics.cs).
- Ranger Tireless restores rest (HeroPowers.cs). Primal Companion and Exceptional Training affect the companion. Stalker's Flurry also raises dim-light ambush damage from 10 to 20 and Superior Hunter's Defense halves marked attacker damage (HeroHunt.cs). Paladin Undying Sentinel has a daily fatal-wound safeguard (MartialReview.cs).

For each replacement, retire or rebalance the old bonus and test the rank boundary, resource exhaustion, save/load and repeated triggers.
