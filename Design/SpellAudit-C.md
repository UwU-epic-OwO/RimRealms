# Spell audit C

This source review covers 122 spellbook entries. Complete means the central effect works in the current design. Adapted identifies a meaningful simplification, Redesign flags a missing or interchangeable gameplay loop, and Deferred points to an external dependency. These ratings are design judgments from reading code. They do not certify live play or mod compatibility.

## Enchantment

Handlers include [ControlSpells](../Source/ControlSpells.cs), [AnimalSpells](../Source/AnimalSpells.cs), [BoonSpells](../Source/BoonSpells.cs), [DivineSpells](../Source/DivineSpells.cs), [SavingThrows](../Source/SavingThrows.cs), [PowerWords](../Source/PowerWords.cs), [UtilitySpells](../Source/UtilitySpells.cs), [StrikeSpells](../Source/StrikeSpells.cs).

| Spell | Rating | Effect and assessment |
| --- | --- | --- |
| Mind Sliver | Complete | Scaling psychic hit penalizes the next save by 1d4 within six seconds. Sets up a second caster. |
| Vicious Mockery | Complete | A taunt inflicts psychic damage and halves the next weapon hit. Scales with character level. |
| Animal Friendship | Adapted | Permanently tames a calm eligible wild animal on a failed save. Ordinary animal care then applies. |
| Bane | Adapted | Up to three foes suffer a save penalty and weaker weapon damage. Weapon power substitutes for an accuracy penalty. |
| Bless | Adapted | Grants a fixed melee and shooting accuracy boost to three allies. No saving throw bonus. |
| Charm Person | Adapted | Pacifies a humanlike foe until hurt without switching faction. Social interactions remain unchanged. |
| Command | Redesign | Stuns one humanlike foe for three seconds. Add commands to flee, approach or drop a weapon. |
| Dissonant Whispers | Complete | Psychic injury accompanies a forced retreat. A successful save halves damage and prevents flight. |
| Heroism | Complete | Stops fear and refreshes temporary HP every six seconds. A stronger pool survives the refresh. |
| Hex | Adapted | Repeated weapon hits on the cursed foe gain damage once per second. No transfer on death. |
| Sleep | Adapted | Nearby foes become incapacitated until injured or released. Uses short renewed stuns rather than the sleep need. |
| Tasha’s Hideous Laughter | Complete | Repeatedly incapacitates one foe. Damage or a successful retry can break the fit. |
| Animal Messenger | Adapted | A tame animal physically runs to an ally to deliver a mood boost. Only local delivery is supported. |
| Calm Emotions | Adapted | Clears magical fear and charm and reduces nearby allies’ mental break thresholds. Existing ordinary mental breaks persist. |
| Enthrall | Redesign | Area pacification duplicates other charms. Redirect attention toward a speaker or away from a rescue. |
| Hold Person | Complete | Paralyzes a humanlike target under concentration with repeat Wisdom saves. |
| Suggestion | Redesign | Stops one foe fighting until harmed. Give the caster a choice of safe orders. |
| Tasha's Mind Whip | Adapted | Psychic damage plus a brief movement halt and reaction lock replace turn restrictions. |
| Zone of Truth | Redesign | Gives allies social and trade bonuses. It never detects deception. Use it in interrogation or negotiations. |
| Charm Monster | Adapted | A broader pacification that reaches beasts and transformed opponents. No faction change. |
| Compulsion | Adapted | Forces an area retreat with retry saves. Direction always leads away from the caster. |
| Confusion | Complete | Repeatedly rolls among four action outcomes, including ordinary activity. The victim can save again. |
| Dominate Beast | Redesign | A controlled animal periodically delivers a psychic hit. Let the animal use its actual attacks. |
| Dominate Person | Redesign | A subdued humanlike target channels psychic attacks against its side. Allow restricted combat orders with its weapon. |
| Geas | Redesign | Cancels one weapon hit in the next minute. Replace this with a persistent prohibition and a consequence for disobedience. |
| Hold Monster | Complete | Sustains paralysis on a living opponent across forms until release or a successful save. |
| Modify Memory | Redesign | Temporarily pacifies a humanlike foe. No memory changes occur. Offer selection of a specific mood memory. |
| Synaptic Static | Adapted | Area psychic damage reduces subsequent weapon damage for twelve seconds. A save halves damage and avoids the penalty. |
| Irresistible Dance | Adapted | Action lock begins without a save. The first escape attempt comes three seconds later. No dancing animation. |
| Mass Suggestion | Redesign | Pacifies up to twelve foes until harmed. Needs the same order choices as Suggestion. |
| Antipathy/Sympathy | Redesign | Only the fear aspect exists. Add attraction toward a selected creature or location. |
| Befuddlement | Adapted | A psychic blow interrupts casting and blocks new spells for thirty seconds. Mental attributes stay intact. |
| Dominate Monster | Redesign | A living foe delivers stronger psychic attacks. Reuse the target’s combat capabilities and limit which powers can be ordered. |
| Glibness | Adapted | Doubles negotiation, arrest chance and social impact. Uses the colony’s social stats as the payoff. |
| Power Word Stun | Complete | Stun duration depends on current vitality. Constitution saves can end it early. |
| Power Word Heal | Complete | Restores naturally healing wounds and clears blood loss and the stunning word while preserving implants and scars. |
| Power Word Kill | Complete | Checks current form vitality for an instant kill, falling back to necrotic damage above the threshold. Death Ward still applies. |
| Psychic Scream | Complete | Hits up to ten nearby enemies with psychic damage and stuns failed saves. |

## Evocation

Handlers include [SpellActions](../Source/SpellActions.cs), [DivineCombat](../Source/DivineCombat.cs), [StrikeSpells](../Source/StrikeSpells.cs), [Evocation](../Source/Evocation.cs), [Structures](../Source/Structures.cs), [Zones](../Source/Zones.cs), [HighMagic](../Source/HighMagic.cs), [ControlSpells](../Source/ControlSpells.cs), [BoonSpells](../Source/BoonSpells.cs), [TypedResistance](../Source/TypedResistance.cs).

| Spell | Rating | Effect and assessment |
| --- | --- | --- |
| Acid Splash | Complete | Scaling acid burst affects nearby enemies with individual Dexterity saves. |
| Eldritch Blast | Adapted | Gains extra force beams by character level. All beams focus on one foe. |
| Fire Bolt | Complete | A physical projectile can miss, intercept another target and start a fire. |
| Light | Complete | Creates a fuel-free lamp with an eight-cell light radius. Uses actual map illumination. |
| Ray of Frost | Complete | Cold strike briefly halves movement speed through stagger. |
| Sacred Flame | Complete | A Dexterity save avoids the scaling radiant strike. Leaves no incidental fire. |
| Shocking Grasp | Complete | Lightning at touching range suppresses reactions for six seconds. |
| Sorcerous Burst | Adapted | Random elemental damage has a one-in-eight chance to double. No element selection. |
| Starry Wisp | Complete | A radiant hit disrupts magical concealment and invisibility. |
| Burning Hands | Complete | A five-cell cone damages creatures in its path and can ignite the ground. |
| Chromatic Orb | Adapted | Random element, one secondary enemy and half damage on the bounce. No element or bounce selection. |
| Faerie Fire | Adapted | A pulsing area exposes enemies and amplifies the next direct hit. The mark substitutes for an attack bonus. |
| Guiding Bolt | Complete | A radiant strike marks its victim for one stronger follow-up hit. |
| Hellish Rebuke | Complete | Recent damage opens a short retaliation window against the attacker. Supports automatic casting and half damage on a save. |
| Magic Missile | Complete | Guaranteed force darts scale in number and respect Shield. The salvo focuses on one target. |
| Searing Smite | Redesign | A direct adjacent fire spell ignites the victim’s cell. Arm a weapon hit and sustain burning instead. |
| Thunderwave | Complete | A short cone deals thunder damage and pushes creatures on failed saves. |
| Continual Flame | Adapted | A golden lamp burns without fuel for one colony year. Long-lived colony lighting replaces permanence. |
| Darkness | Adapted | Produces ordinary smoke that interferes with shooting and disperses naturally. No supernatural darkness or light cancellation. |
| Flame Blade | Adapted | Repeated adjacent fire strikes end outside reach. The caster never equips a blade. |
| Gust of Wind | Adapted | A short cone pushes and slows creatures. It leaves no sustained wind corridor. |
| Melf's Acid Arrow | Adapted | Two successive acid hits resolve together. The second is never delayed. |
| Moonbeam | Adapted | A moving beam tracks a foe and exposes its form on failure. It cannot be positioned independently. |
| Scorching Light | Complete | A compact radiant burst hits nearby enemies and allows half damage on saves. |
| Scorching Ray | Complete | Multiple fiery rays scale by rank and can endanger nearby pawns and buildings. |
| Shatter | Complete | A thunder burst damages structures twice as hard and counts multi-cell buildings only once. |
| Spiritual Weapon | Adapted | A timed spectral weapon automatically strikes the closest nearby foe. It has no independent position. |
| Crusader’s Mantle | Adapted | Improves allies’ melee damage and ranged recovery. Benefits apply to the initial group. |
| Daylight | Complete | A broad light source interacts with map walls and needs no electricity. |
| Fireball | Complete | A blast damages creatures, ignites terrain and can threaten allies. Sculpting spares direct hits only. |
| Lightning Bolt | Complete | A line strike checks creatures along the beam and allows Dexterity saves. |
| Tiny Hut | Redesign | Grants temporary HP around a rune. A real shelter should protect sleepers from weather and hostile entry. |
| Wind Wall | Adapted | A ward halves hostile ranged damage around allies. It never blocks individual projectiles in flight. |
| Fire Shield | Adapted | Provides cold resistance and retaliates with fire against melee attackers. No alternate shield mode. |
| Ice Storm | Adapted | Frostbite damage and brief stagger replace a lasting patch of difficult terrain. |
| Vitriolic Sphere | Adapted | An acid burst deals its damage immediately to nearby foes. No lingering corrosion. |
| Wall of Fire | Adapted | A burning ring damages creatures on its edge and starts fires. Straight lines and hot-side choice remain open. |
| Arcane Hand | Redesign | An anchored force effect attacks and pushes nearby foes. Add grasp, block and manual positioning. |
| Cone of Cold | Complete | A broad cone deals cold damage and staggers creatures on failed saves. |
| Flame Strike | Adapted | One burn injury carries both radiant and fire tags. The two components share a single damage event. |
| Wall of Force | Adapted | Five physical panels have very high durability. Placement must preserve a way around the barrier. |
| Wall of Stone | Complete | Five destructible panels temporarily block real movement and require clearance for a detour. |
| Blade Barrier | Redesign | A moving blade aura damages adjacent enemies. Offer a stationary barrier that can deny a corridor. |
| Chain Lightning | Complete | Lightning branches from one opponent to nearby foes. Upcasting expands the target cap. |
| Freezing Sphere | Adapted | A cold explosion briefly roots failed saves. No stored sphere or terrain freezing. |
| Sunbeam | Adapted | A line of radiant damage and brief stuns repeats toward one foe until concentration ends. No manual redirection. |
| Wall of Ice | Adapted | Seven solid ice panels block movement. There is no freezing burst on breakage. |
| Arcane Sword | Adapted | An anchored sword hits the nearest enemy repeatedly with high armor penetration. No manual repositioning. |
| Delayed Blast Fireball | Adapted | A six-second fuse ends in a fiery explosion. Breaking concentration quenches it without detonation. |
| Divine Word | Adapted | A radiant area hit checks vitality for an extra stun. No banishment or multiple severity tiers. |
| Fire Storm | Adapted | A single circular area burns creatures and terrain. No custom footprint. |
| Forcecage | Adapted | Nearby foes become individually incapacitated and protected from direct damage. An actual cage never blocks the passage. |
| Prismatic Spray | Adapted | Each creature in a cone rolls an elemental damage type. Special ray conditions are absent. |
| Sunburst | Adapted | A wide radiant burst briefly stuns failed saves in place of prolonged blindness. |
| Meteor Swarm | Adapted | One concentrated impact deals fire and blunt damage and ignites the area. No separate impact sites. |

## Illusion

Handlers include [ControlSpells](../Source/ControlSpells.cs), [BoonSpells](../Source/BoonSpells.cs), [RogueHooks](../Source/RogueHooks.cs), [Structures](../Source/Structures.cs), [CraftSpells](../Source/CraftSpells.cs), [CallSpells](../Source/CallSpells.cs), [DivineCombat](../Source/DivineCombat.cs), [StrikeSpells](../Source/StrikeSpells.cs).

| Spell | Rating | Effect and assessment |
| --- | --- | --- |
| Dancing Lights | Adapted | Four fixed blue lights illuminate the cardinal points around a location. Movement would require recasting. |
| Minor Illusion | Redesign | Halves the target’s next weapon hit. A decoy position that can attract attention would distinguish it from Vicious Mockery. |
| Color Spray | Adapted | A short accuracy penalty affects only sighted foes. Vision remains medically intact. |
| Disguise Self | Redesign | Hides the caster from target acquisition until attacking or casting. It currently plays like Invisibility without assuming an identity. |
| Illusory Script | Adapted | A temporary ground seal holds an editable inspection note. Access is by inspection rather than a recipient list. |
| Silent Image | Redesign | Reduces one foe’s accuracy. Add a placeable image to draw fire or block perceived sight. |
| Arcanist’s Magic Aura | Adapted | Conceals a creature from magical scanning and thought reading. False identifications are absent. |
| Blur | Complete | A 25% avoidance roll protects against direct hostile pawn attacks. Area threats can still matter. |
| Invisibility | Complete | Breaks hostile aim and target searches until attacking or casting. Truesight can pierce it. |
| Magic Mouth | Redesign | A visitor alarm only. Add configurable triggers, text and recipients. |
| Mirror Image | Complete | Consumes one illusory double per intercepted hit. Specialization can grant extra doubles. |
| Phantasmal Force | Adapted | Repeated psychic hits briefly stun the victim. The imagined threat has no independent map presence. |
| Silence | Adapted | Interrupts verbal casting and locks speech components on nearby enemies. The debuff travels with victims. |
| Fear | Complete | Drives nearby foes away using the fear state with repeated chances to resist. |
| Hypnotic Pattern | Complete | A sight check gates area fascination. Damage releases affected creatures. |
| Major Image | Redesign | An area fear effect. Make the illusion distract or redirect enemies toward a chosen cell. |
| Phantom Steed | Deferred | A fast, draftable spirit horse can haul. Actual riding awaits a mount adapter. |
| Greater Invisibility | Complete | Concealment persists through attacks and casting. Truesight remains a counter. |
| Hallucinatory Terrain | Redesign | Affects movement, aiming and recovery on selected foes. The terrain itself never changes for new arrivals. |
| Phantasmal Killer | Complete | Combines flight with repeating psychic injury and retry saves. |
| Creation | Adapted | Choose permanent materials from a rank-based list. Higher slots increase yields or unlock rarer options. |
| Dream | Adapted | A sleeping ally gets mood and rest benefits. Remote contact and nightmares remain open. |
| Mislead | Redesign | Applies weaker weapon damage and worse saves to one foe. The caster gains neither a decoy nor concealment. |
| Seeming | Redesign | Area concealment breaks individually on offense. Needs appearance or identity changes to distinguish it from mass invisibility. |
| Programmed Illusion | Redesign | Cancels the next weapon hit of nearby foes. No stored trigger or configurable apparition exists. |
| Mirage Arcane | Redesign | Applies movement and combat penalties to a group. A lasting false landscape should influence movement through a place. |
| Project Image | Redesign | Pacifies nearby enemies at range. Add a remote projection with perception or interaction. |
| Simulacrum | Adapted | A temporary worker copies skill levels and has its own psychic attack. It inherits neither equipment nor spell preparation. |
| Weird | Adapted | Recurring psychic bursts briefly stun foes that fail saves. There is no individualized fear response. |

## Decisions worth making together

1. Should domination enable limited orders, and should a victim’s equipment, consumables or class charges be spendable? A restricted attack and movement mode would also serve Magic Jar.
2. Should Modify Memory permit erasing witnessed atrocities and relationship memories, or only ordinary temporary mood memories?
3. Should decoys attract attacks, and should false terrain affect enemy pathfinding? A single perception rule could cover several illusions, invisibility and truesight.
4. Which battlefield spells need manual placement, retargeting or stored triggers? Start with Blade Barrier, Arcane Hand, Programmed Illusion and Magic Mouth.
5. Should the higher-rank area spells share a friendly-fire policy? Creature-centered strikes sometimes filter allies while other cones and blasts can harm them.
