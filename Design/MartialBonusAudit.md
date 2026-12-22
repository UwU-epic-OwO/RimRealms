# Martial stat bonus audit

Source review of [Martial.cs](../Source/Martial.cs) and [ExpansionCatalog.cs](../Source/ExpansionCatalog.cs). Levels refer to class ranks. Priorities and retention decisions are recommendations. A gap means the current stat implements only a proxy for the suggested behavior. No gameplay tests were run.

## Implemented in the healing and senses pass

- Paladin 14 Restoring Touch spends five Lay on Hands points to end one RimRealms condition, prioritizing fear or charm, then blindness, then deafness. Generic mental breaks, possession and native stuns are excluded.
- Mercy Monk 6 Physician’s Touch adds a cleanse to Hand of Healing and weakens one attack after Hand of Harm. It respects poison immunity. The cleanse uses existing magical sight and hearing timers and the existing antidote list.
- Ranger 18 Feral Senses recognizes concealed foes through a clear line of sight within six cells. Gloom Stalker 3 Umbral Sight removes poor-light penalties. Iron Mind at 7 grants Wisdom save proficiency, preserving an existing Resilient selection without adding the bonus twice.

## First priority

| Class and level | Evidence | Suggested replacement |
| --- | --- | --- |
| Rogue 20 Stroke of Luck | Permanent +35% melee damage and −18% ranged recovery. Elusive in CombatConversions.cs prevents criticals at 18, a separate effect. | Spend a daily charge to turn a failed proficient check into a success. Offer a prearmed mode for automatic rolls. |
| Paladin Vengeance 7 Relentless Avenger and 15 Soul of Vengeance | Permanent speed and melee damage. DivineReview.cs tracks vowedFoe and adds 12 damage from rank 3. | Grant pursuit speed after hitting the vowed foe and a cooldown-limited counter when that foe attacks within reach. Prevent counter chains. |
| Monk Open Hand 3 Open Hand Technique | The passive adjusts melee and stagger stats. | Offer a push or stagger on the first Flurry hit. |
| Fighter Battle Master 15 Relentless and Eldritch Knight 15 Arcane Charge | Stagger and aim or movement. MartialActions.cs raises DieMax to six at 15 and manages Surge. | Allow one weaker maneuver when empty with a long cooldown. Offer an optional short relocation after Surge. |

## Second priority

- **Fighter** — Tie Studied Attacks (13) to a recent miss against the same foe. Let Know Your Enemy (7) inspect resistances. Give Telekinetic Adept (7) a push on Psionic Strike. Tie Magic Arrow (7) to Arcane Shot or typed damage instead of universal accuracy.
- **Monk** — Let Uncanny Metabolism (2) restore Focus once daily. Give Empowered Strikes (6) a force conversion option. Upgrade existing Focus actions at Heightened Focus (10). Let Self-Restoration (10) clear a temporary debuff. Shadow Arts (3) could create short-lived darkness compatible with Shadow Step's DimCell test.
- **Rogue** — Apply Reliable Talent (7) to proficient checks only. Let Supreme Sneak (9) preserve concealment, Use Magic Device (13) enable a limited item activation, Thief's Reflexes (17) reset Cunning Action once per engagement and Soul Blades (9) offer a targeted blink. Current bonuses affect stealth/traps, hacking/learning, cooldowns or speed.
- **Barbarian** — Feral Instinct (7) shortens stagger. Consider an opening reaction bonus. Animal Speaker (3) improves animal handling and could additionally reveal an animal's immediate needs.

## Keep as passive adaptations

Fighter Tactical Mind, Student of War and Royal Envoy cover work or social skills. Barbarian Primal Knowledge and Fast Movement cover labor, travel and speed. Monk Martial Arts and Slow Fall model attack tempo and recovery. Rogue Expertise, Expanded Expertise, Thieves' Cant and Second-Story Work cover skills and mobility. Ranger Deft Explorer, Roving, Expertise and Otherworldly Glamour cover exploration and social skills. Revisit if dedicated skill checks or traversal systems become available.

## Runtime effects already present alongside stats

- Fighter Unbroken Guard strengthens Tactical Shift (HeroTechniques.cs), Remarkable Athlete adds critical mobility, and Combat Superiority, Improved Superiority and Master of Maneuvers use maneuver selection and d8/d10/d12 scaling (MartialActions.cs). War Bond already has a recall action.
- Barbarian Danger Sense and Indomitable Might alter saves. Monk and Rogue Evasion alter Dexterity damage outcomes. Disciplined Survivor and Slippery Mind grant save proficiencies. Rogue Elusive blocks weapon criticals.
- Monk Cloak of Shadows, Stride of the Elements and Elemental Epitome have conditional concealment, movement or resistance. Rogue Fast Hands affects item delays and Soulknife Psionic Power can grant a Royalty psylink (Disciplines.cs, TypedResistance.cs, Psionics.cs).
- Ranger Tireless restores rest (HeroPowers.cs). Primal Companion and Exceptional Training affect the companion. Stalker's Flurry also raises dim-light ambush damage from 10 to 20 and Superior Hunter's Defense halves marked attacker damage (HeroHunt.cs). Paladin Undying Sentinel has a daily fatal-wound safeguard (MartialReview.cs).

For each replacement, retire or rebalance the old bonus and test the rank boundary, resource exhaustion, save/load and repeated triggers.
