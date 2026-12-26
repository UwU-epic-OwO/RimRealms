# Spell audit C

This source review covers 122 spellbook entries. Complete means the central effect works in the current design. Adapted identifies a meaningful simplification, Redesign flags a missing or interchangeable gameplay loop, and Deferred points to an external dependency. These ratings are design judgments from reading code. They do not certify live play or mod compatibility.

## Enchantment

Handlers include [ControlSpells](../Source/Spells/Effects/ControlSpells.cs), [AnimalSpells](../Source/Spells/Effects/AnimalSpells.cs), [BoonSpells](../Source/Spells/Effects/BoonSpells.cs), [DivineSpells](../Source/Spells/Casting/DivineSpells.cs), [SavingThrows](../Source/Combat/SavingThrows.cs), [PowerWords](../Source/Spells/Effects/PowerWords.cs), [UtilitySpells](../Source/Spells/Utility/UtilitySpells.cs), [StrikeSpells](../Source/Spells/Effects/StrikeSpells.cs).

| Spell | Rating | Effect and assessment |
| --- | --- | --- |
| Mind Sliver | Complete | Scaling psychic hit penalizes the next save by 1d4 within six seconds. Sets up a second caster. |
| Vicious Mockery | Complete | A taunt inflicts psychic damage and halves the next weapon hit. Scales with character level. |
| Animal Friendship | Adapted | Permanently tames a calm eligible wild animal on a failed save. Ordinary animal care then applies. |
| Bane | Adapted | Up to three foes suffer a save penalty and weaker weapon damage. Weapon power substitutes for an accuracy penalty. |
| Bless | Adapted | Grants a fixed melee and shooting accuracy boost to three allies. No saving throw bonus. |
| Charm Person | Adapted | Pacifies a humanlike foe until hurt without switching faction. Social interactions remain unchanged. |
| Command | Complete | Order a humanlike foe to halt, drop an eligible weapon or kneel. |
| Dissonant Whispers | Complete | Psychic injury accompanies a forced retreat. A successful save halves damage and prevents flight. |
| Heroism | Complete | Stops fear and refreshes temporary HP every six seconds. A stronger pool survives the refresh. |
| Hex | Adapted | Repeated weapon hits on the cursed foe gain damage once per second. No transfer on death. |
| Sleep | Adapted | Nearby foes become incapacitated until injured or released. Uses short renewed stuns rather than the sleep need. |
| Tasha’s Hideous Laughter | Complete | Repeatedly incapacitates one foe. Damage or a successful retry can break the fit. |
| Animal Messenger | Adapted | A tame animal physically runs to an ally to deliver a mood boost. Only local delivery is supported. |
| Calm Emotions | Adapted | Clears magical fear and charm and reduces nearby allies’ mental break thresholds. Existing ordinary mental breaks persist. |
| Enthrall | Adapted | Affected enemies approach the speaker and stop fighting until struck or released. |
| Hold Person | Complete | Paralyzes a humanlike target under concentration with repeat Wisdom saves. |
| Suggestion | Adapted | Order a foe to stand down, disarm or withdraw. Harm ends the effect. |
| Tasha's Mind Whip | Adapted | Psychic damage plus a brief movement halt and reaction lock replace turn restrictions. |
| Zone of Truth | Adapted | Question a prisoner for intelligence after a failed Charisma save or bolster nearby allies in negotiations. |
| Charm Monster | Adapted | A broader pacification that reaches beasts and transformed opponents. No faction change. |
| Compulsion | Adapted | Forces an area retreat with retry saves. Direction always leads away from the caster. |
| Confusion | Complete | Repeatedly rolls among four action outcomes, including ordinary activity. The victim can save again. |
| Dominate Beast | Adapted | Direct movement, attacks and hunting with the animal’s own body. No faction or ownership change. |
| Dominate Person | Adapted | Direct a humanlike enemy to move, hold, hunt, attack or change equipment. Orders end with the bond. |
| Geas | Adapted | For one minute, thwart a direct sharp or blunt hit every six seconds and inflict 24 psychic damage on the offender. Remove Curse ends the prohibition. |
| Hold Monster | Complete | Sustains paralysis on a living opponent across forms until release or a successful save. |
| Modify Memory | Complete | Erase a chosen temporary negative mood memory while preserving history and relationships. Alternatively break unwavering loyalty, weaken prisoner resistance or will, recruit an eligible prisoner at zero resistance or strengthen slave suppression. |
| Synaptic Static | Adapted | Area psychic damage reduces subsequent weapon damage for twelve seconds. A save halves damage and avoids the penalty. |
| Irresistible Dance | Adapted | Action lock begins without a save. The first escape attempt comes three seconds later. No dancing animation. |
| Mass Suggestion | Adapted | Give up to twelve foes the same order to stand down, disarm or withdraw. Harm breaks the effect on the victim. |
| Antipathy/Sympathy | Adapted | Choose to repel nearby enemies or lure them to the caster. Affected creatures can save again. |
| Befuddlement | Adapted | A psychic blow interrupts casting and blocks new spells for thirty seconds. Mental attributes stay intact. |
| Dominate Monster | Adapted | Order a susceptible living foe to move or attack with its own weapons. Humanlike hosts can change equipment. Special powers are outside the order menu. |
| Glibness | Adapted | Doubles negotiation, arrest chance and social impact. Uses the colony’s social stats as the payoff. |
| Power Word Stun | Complete | Stun duration depends on current vitality. Constitution saves can end it early. |
| Power Word Heal | Complete | Restores naturally healing wounds and clears blood loss and the stunning word while preserving implants and scars. |
| Power Word Kill | Complete | Checks current form vitality for an instant kill, falling back to necrotic damage above the threshold. Death Ward still applies. |
| Psychic Scream | Complete | Hits up to ten nearby enemies with psychic damage and stuns failed saves. |

## Evocation

Handlers include [SpellActions](../Source/Spells/Casting/SpellActions.cs), [DivineCombat](../Source/Spells/Effects/DivineCombat.cs), [StrikeSpells](../Source/Spells/Effects/StrikeSpells.cs), [Evocation](../Source/Spells/Areas/Evocation.cs), [Structures](../Source/Spells/Areas/Structures.cs), [Zones](../Source/Spells/Areas/Zones.cs), [HighMagic](../Source/Spells/Utility/HighMagic.cs), [ControlSpells](../Source/Spells/Effects/ControlSpells.cs), [BoonSpells](../Source/Spells/Effects/BoonSpells.cs), [TypedResistance](../Source/Combat/TypedResistance.cs).

| Spell | Rating | Effect and assessment |
| --- | --- | --- |
| Acid Splash | Complete | A scaling acid burst can catch allies. Each creature makes a Dexterity save. |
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
| Searing Smite | Complete | The next damaging melee weapon hit adds fire damage and ignites a flammable victim. |
| Thunderwave | Complete | A short cone deals thunder damage and pushes creatures on failed saves. |
| Continual Flame | Adapted | A golden lamp burns without fuel for one colony year. Long-lived colony lighting replaces permanence. |
| Darkness | Adapted | Produces ordinary smoke that interferes with shooting and disperses naturally. No supernatural darkness or light cancellation. |
| Flame Blade | Adapted | Repeated adjacent fire strikes end outside reach. The caster never equips a blade. |
| Gust of Wind | Adapted | A short cone pushes and slows creatures. It leaves no sustained wind corridor. |
| Melf's Acid Arrow | Adapted | Two successive acid hits resolve together. The second is never delayed. |
| Moonbeam | Adapted | A moving beam tracks a foe and exposes its form on failure. Allies can be caught in the beam, which cannot be positioned independently. |
| Scorching Light | Complete | A compact radiant burst hits nearby enemies and allows half damage on saves. |
| Scorching Ray | Complete | Multiple fiery rays scale by rank and can endanger nearby pawns and buildings. |
| Shatter | Complete | A thunder burst damages structures twice as hard and counts multi-cell buildings only once. |
| Spiritual Weapon | Adapted | A timed spectral weapon automatically strikes the closest nearby foe. It has no independent position. |
| Crusader’s Mantle | Adapted | Improves allies’ melee damage and ranged recovery. Benefits apply to the initial group. |
| Daylight | Complete | A broad light source interacts with map walls and needs no electricity. |
| Fireball | Complete | A blast damages creatures, ignites terrain and can threaten allies. Sculpting spares direct hits only. |
| Lightning Bolt | Complete | A line strike checks creatures along the beam and allows Dexterity saves. |
| Tiny Hut | Adapted | Conjure a walkable, indestructible 1×2 bedroll for eight colony hours. Right-click with an undrafted pawn to rest without losing their home bed. The sleeper is sheltered from attacks except psychic damage. Allies within four visible cells stay at 21°C, take half ranged damage and receive temporary HP. No physical roof or walls are created. |
| Wind Wall | Adapted | A ward halves hostile ranged damage around allies. It never blocks individual projectiles in flight. |
| Fire Shield | Adapted | Provides cold resistance and retaliates with fire against melee attackers. No alternate shield mode. |
| Ice Storm | Adapted | Frostbite damage and brief stagger replace a lasting patch of difficult terrain. |
| Vitriolic Sphere | Adapted | An acid burst deals its damage immediately to nearby foes. No lingering corrosion. |
| Wall of Fire | Adapted | A burning ring damages creatures on its edge and starts fires. Straight lines and hot-side choice remain open. |
| Arcane Hand | Adapted | Reposition the hand between pulses and choose shove, restraining grasp or a non-damaging block. |
| Cone of Cold | Complete | A broad cone deals cold damage and staggers creatures on failed saves. |
| Flame Strike | Adapted | One burn injury carries both radiant and fire tags. The two components share a single damage event. |
| Wall of Force | Adapted | Five physical panels have very high durability. Placement must preserve a way around the barrier. |
| Wall of Stone | Complete | Five destructible panels temporarily block real movement and require clearance for a detour. |
| Blade Barrier | Adapted | Move with the blades or anchor them to guard a corridor. Stationary blades endanger friend and foe alike. |
| Chain Lightning | Complete | Lightning branches from one opponent to nearby foes. Upcasting expands the target cap. |
| Freezing Sphere | Adapted | A cold explosion briefly roots failed saves. No stored sphere or terrain freezing. |
| Sunbeam | Adapted | A line of radiant damage and brief stuns repeats toward one foe until concentration ends. No manual redirection. |
| Wall of Ice | Adapted | Seven solid ice panels block movement. There is no freezing burst on breakage. |
| Arcane Sword | Adapted | An anchored sword hits the nearest enemy repeatedly with high armor penetration. No manual repositioning. |
| Delayed Blast Fireball | Adapted | A six-second fuse ends in a fiery explosion. Breaking concentration quenches it without detonation. |
| Divine Word | Adapted | A radiant burst can catch allies and checks vitality for an extra stun. No banishment or multiple severity tiers. |
| Fire Storm | Adapted | A single circular area burns creatures and terrain. No custom footprint. |
| Forcecage | Adapted | Nearby foes become individually incapacitated and protected from direct damage. An actual cage never blocks the passage. |
| Prismatic Spray | Adapted | Each creature in a cone rolls an elemental damage type. Special ray conditions are absent. |
| Sunburst | Adapted | A wide radiant burst briefly stuns failed saves in place of prolonged blindness. |
| Meteor Swarm | Adapted | One concentrated impact deals fire and blunt damage and ignites the area. No separate impact sites. |

## Illusion

Handlers include [ControlSpells](../Source/Spells/Effects/ControlSpells.cs), [BoonSpells](../Source/Spells/Effects/BoonSpells.cs), [RogueHooks](../Source/Characters/Features/RogueHooks.cs), [Structures](../Source/Spells/Areas/Structures.cs), [CraftSpells](../Source/Spells/Utility/CraftSpells.cs), [CallSpells](../Source/Spells/Summons/CallSpells.cs), [DivineCombat](../Source/Spells/Effects/DivineCombat.cs), [StrikeSpells](../Source/Spells/Effects/StrikeSpells.cs).

| Spell | Rating | Effect and assessment |
| --- | --- | --- |
| Dancing Lights | Adapted | Four fixed blue lights illuminate the cardinal points around a location. Movement would require recasting. |
| Minor Illusion | Adapted | A brief, targetable phantom attracts one attack at a time from deceived foes within four cells. |
| Color Spray | Adapted | A short accuracy penalty affects only sighted foes. Vision remains medically intact. |
| Disguise Self | Adapted | Assume a pilgrim’s appearance and evade ordinary hostile searches until attacking or casting. The disguise leaves faction and social identity unchanged. |
| Illusory Script | Adapted | A temporary ground seal holds an editable inspection note. Access is by inspection rather than a recipient list. |
| Silent Image | Adapted | Place a targetable phantom that draws attacks from fooled foes within six cells. Enemies can save again. |
| Arcanist’s Magic Aura | Adapted | Conceals a creature from magical scanning and thought reading. False identifications are absent. |
| Blur | Complete | A 25% avoidance roll protects against direct hostile pawn attacks. Area threats can still matter. |
| Invisibility | Complete | Breaks hostile aim and target searches until attacking or casting. Truesight can pierce it. |
| Magic Mouth | Complete | Configure a rune’s message, arrival trigger and recipient. Personal alerts appear above a listener on the same map. |
| Mirror Image | Complete | Consumes one illusory double per intercepted hit. Specialization can grant extra doubles. |
| Phantasmal Force | Adapted | Repeated psychic hits briefly stun the victim. The imagined threat has no independent map presence. |
| Silence | Adapted | Interrupts verbal casting and locks speech components on nearby enemies. The debuff travels with victims. |
| Fear | Complete | Drives nearby foes away using the fear state with repeated chances to resist. |
| Hypnotic Pattern | Complete | A sight check gates area fascination. Damage releases affected creatures. |
| Major Image | Adapted | A visible phantom draws up to five attacks per pulse from deceived foes within ten cells. |
| Phantom Steed | Adapted | A swift spectral horse carries cargo and riders in caravans. With Giddy-Up it can carry a rider on a local map. |
| Greater Invisibility | Complete | Concealment persists through attacks and casting. Truesight remains a counter. |
| Hallucinatory Terrain | Adapted | A five-cell mire slows deceived foes and discourages new paths through the area. Existing custom path grids take priority. |
| Phantasmal Killer | Complete | Combines flight with repeating psychic injury and retry saves. |
| Creation | Adapted | Choose permanent materials from a rank-based list. Higher slots increase yields or unlock rarer options. |
| Dream | Adapted | A sleeping ally gets mood and rest benefits. Remote contact and nightmares remain open. |
| Mislead | Adapted | A phantom draws attacks and conceals the caster until the caster attacks or the image disappears. The phantom uses a spirit sprite. |
| Seeming | Adapted | Allies near the target wear pilgrim disguises. Each breaks independently on offense. Factions and relationships stay intact. |
| Programmed Illusion | Complete | Set the rune’s appearance and arrival trigger. An activation within one colony day creates a 30-second decoy. |
| Mirage Arcane | Adapted | A false landscape penalizes new paths through eight cells of terrain and impairs movement and aim. Existing custom path grids take priority. |
| Project Image | Adapted | A projected spirit attracts attacks and reveals visible terrain within twelve cells. Select the rune to inspect nearby threats. |
| Simulacrum | Adapted | A temporary worker copies skills, eligible Sneak Attack and Radiant Strike effects, and prepared direct attack spells through rank three. It has six spell ranks to spend over its lifetime. |
| Weird | Adapted | Recurring psychic bursts can briefly stun any creature that fails its save, including allies. There is no individualized fear response. |

## Implementation notes

Modify Memory preserves social relationships. Possession uses the host’s own jobs. The death-thought hook covers direct vanilla deaths involving an actively controlled pawn. Indirect kills and third-party mood systems need separate testing.

See [ControlDirectives](../Source/Spells/Effects/ControlDirectives.cs), [Simulacrum](../Source/Spells/Utility/Simulacrum.cs) and the [spell decisions](SpellDecisions.md).
