# RimRealms · Missing mechanics and vanilla integration

Reviewed against 8ddb994 and the installed RimWorld 1.7.5041 rev1065. This is a design review. The native findings come from local game definitions, method signatures and the calls made by the compiled game. Proposed interactions still need live tests, especially with DLC disabled. See [class audit](ClassAudit.md) for individual levels and [character choices](FeatReview.md) for the implemented rules.

## Current status

The [character choices and feat pass](FeatReview.md) supersedes the earlier proposals in this review. Battle Medic now uses carried medicine within the patient’s policy and tends a single injury. Durable improves natural recovery. Expendable class Hit Dice and furniture-based rest are out. Psionic paths can grant psylinks when implemented. Truesight now detects native invisibility, magical transformations and metalhorrors. The goal is to see every supernatural disguise and future ethereal creature in range.

## Previous inventory before the character choices and feat pass

| Area | Live coverage | Remaining work |
| --- | --- | --- |
| Character creation | Origins, attributes, free first class, multiclass progression and ASI | Free origin feat including existing characters, multiple choices per rank, half-feat score restrictions, free safe retraining |
| Proficiencies | Eleven merged proficiencies, expertise, trained saves | Skilled, Skill Expert, Resilient choices, more class-dependent training, duplicate protection on retraining |
| Feats and styles | 16 ordinary named choices, six epic boons, three Fighter styles | [Full missing options](ClassAudit.md#missing-selections), Champion second pick, Paladin and Ranger styles, Fighting Initiate route, equipment-aware benefits and active boon outcomes |
| Combat cadence | Real-time cooldowns, bursts, triggers and global automation pause | A common 60-second encounter reset, free prevention before limited reactions and class → feat → ally rescue priority |
| Rolls and positioning | Saving throws, retries, some rerolls, weapon riders and conditional attacks | Shared advantage and disadvantage where rolls exist, cover and concealment interactions, threatened movement, reach, opportunity attacks and grappling |
| Conditions | Stuns, movement modifiers, typed damage and local effects | Shared fear, charm, restraint, prone, blinding, invisibility, incapacitation and detection rules that abilities can query |
| Survival | Native injuries, bleeding, downing, recovery features and resurrection | Coordinate rescue effects. Keep vanilla dying and blood loss unless a feature specifically needs a roll. No general death-save overlay required. |
| Resources | Rolling recovery, separate class charges, some spell conversions | Optional active rest, patient treatment redesign, psionic heat and conditional refresh behavior |
| Magic | Slots, preparation, concentration, saves, rituals, some material costs and several spell families | Broader spell coverage, remaining school and class interactions, costly components, countering, dispelling and magic item interactions. Deferred. |
| Creatures and world | Transformed bodies, temporary allies, summons, travel and corpse handling | Permanent companions, mounts, classed enemies, racial modules, monster integrations, extraplanar travel and encounters |
| Equipment and exploration | Vanilla armor, inventory, work, traps, caravans and social skills | Weapon bonds, fast item interactions, attunement, enchanted items, disguise and scouting. Preserve vanilla work and skill systems. |

## Class paths still missing their defining interactions

| Class | Key open work |
| --- | --- |
| Barbarian | Berserker flee, spirit switching restrictions, Zealot lethal protection. Keep work bonuses and solo Tree travel. |
| Bard | Humanlike recipients, Dance opening speed, Glamour ward, Lore proficiency and ally protection, Valor timed buffs. |
| Cleric | Life triage, Light interception and barrier, temporary Trickery combat double with accuracy aura, all-weapon War Priest. Keep Divine Order stats. |
| Druid | Primal Order and element choices, biome Land effects, Moon form restriction, Sea knockback and mutually exclusive Stars forms. |
| Fighter | Dual mastery, second style, maneuver progression and favorites, War Bond recall, Psi Warrior. |
| Monk | Torso armor mobility, Shadow Step, elemental mode, timed Quivering Palm. Mercy remains injury-only. |
| Paladin | Lay on Hands cost tiers, equipment-bound Devotion, Glory counter, real roots, vow transfer and future mounts. |
| Ranger | Veil target loss, one bonded or conjured companion, Twist on resisted control, dark opener and switchable Hunter. |
| Rogue | Attention-aware Sneak Attack, Steady Aim stance, Fast Hands, disguise, remote interactions and empty-handed psychic blades. |
| Sorcerer | Metamagic selection, telepathic mood link, inorganic repair mode, ancestry choice and hazardous surges. |
| Warlock | Invocation prerequisites, Archfey escape and reflection, Celestial pool and rescue, nearby Fiend kill credit and aberration-only thrall. |
| Wizard | Projected ward priority, escalating Overchannel injuries with a safety toggle, temporary solid illusions. Keep Scholar and Portent adaptations. |

## Native integration findings

| System | Verified in the game | Design implication |
| --- | --- | --- |
| Psionics | Pawn_PsychicEntropyTracker exposes MaxEntropy, RecoveryRate, WouldOverflowEntropy and TryAddEntropy. The base definitions give 30 capacity and 0.54 heat per second recovered before modifiers. PsychicEntropyGain already scales additions. | Share actual heat between Psi Warrior and Soulknife when the tracker is live. Check headroom before triggering. Avoid multiplying sensitivity twice. Test a pawn without a psylink, a psycaster, a psychically deaf pawn and a no-DLC profile. Keep a fallback when native support is absent. |
| Telepathy | Biotech’s PsychicBondProximity thought gives +12 nearby and −10 when separated. Hediff_PsychicBond checks proximity. | Use a separate link with a capped positive mood benefit based on the partner’s ordinary state. Exclude link-generated thoughts from feedback. Avoid romantic bonding, separation grief and permanent gene changes. |
| Darkness | Biotech DarkVision sets ignoreDarkness. Pawn_GeneTracker exposes AffectedByDarkness. GlowGrid exposes GroundGlowAt and PsychGlowAt. Separate combat stats cover indoor and outdoor darkness. | Darkvision should suppress relevant personal penalties. Shadow Step should read real light at both cells. A darkvision pawn still stands in a dark cell. Do not stack duplicate bonuses or change map lighting. |
| Invisibility | HediffComp_Invisibility supports disruption and forced visibility. InvisibilityUtility.IsPsychologicallyInvisible is queried by Anomaly’s proximity detector. CompSightstealer.PawnCanDetect uses sight radius and line of sight. | Nature’s Veil should break existing target locks and prevent reacquisition. Test manual attacks, turrets and queued jobs separately. Give Truesight a per-observer exception where possible. Global disruption reveals the target to everyone. |
| Hidden infection | MetalhorrorUtility.Detect is separate from invisibility. It can roll for detection and issue a letter. | Consider a deliberate examination or one bounded check per exposure. Never scan every pawn every tick. A reveal has colony-wide consequences. |
| Flight | Pawn_FlightTracker checks MaxFlightTime and cooldown. FlightTick has a lethal branch for a downed pawn on an unwalkable cell. Movement costs also consult path grids, edifices and terrain modifiers. | Track a legal fallback throughout the flight. Handle downing before the lethal branch, loss of the effect, roof transitions, gear changes and save reload. Test water, rubble, doors and walls. Do not assume starting flight cancels every movement modifier. |
| Fear | MentalStateDefOf exposes PanicFlee and Terror. | Prototype timed fleeing, preserve existing mental states and end only the state created by the ability. Charm needs separate hostility controls so it cannot permanently change faction or recruitment. |

## Deliberate adaptations

Keep native weapon accuracy, armor, movement, professions, work speed and downing. A parallel Armor Class, universal d20 work checks, turn order, manual death saves, fatigue track or tabletop skill list would duplicate systems already doing useful work. Spend complexity on decisions the player can see and control.
