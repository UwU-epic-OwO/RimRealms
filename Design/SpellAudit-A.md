# Spell audit · Conjuration and Necromancy

This design review uses commit `de342df` as the baseline, updated for the Wish, strike and scouting passes. Ratings describe the RimWorld experience. Complete means the central fantasy works through existing mechanics. Adapted indicates an intentional simplification. Redesign flags a weak or overlapping effect. Deferred identifies a missing dependency while recording what players can use now.

## Conjuration

Travel and logistics use [Conjuration](../Source/Spells/Areas/Conjuration.cs), [WaySpells](../Source/Spells/Utility/WaySpells.cs), [Travel](../Source/Spells/Travel/Travel.cs), [TransitCircle](../Source/Spells/Travel/TransitCircle.cs) and [CraftSpells](../Source/Spells/Utility/CraftSpells.cs). Summoned workers and combatants use [CallSpells](../Source/Spells/Summons/CallSpells.cs) and [SpiritPowers](../Source/Spells/Summons/SpiritPowers.cs). Area and direct effects use [Zones](../Source/Spells/Areas/Zones.cs), [StrikeSpells](../Source/Spells/Effects/StrikeSpells.cs), [BoonSpells](../Source/Spells/Effects/BoonSpells.cs) and [ControlSpells](../Source/Spells/Effects/ControlSpells.cs). See [HighMagic](../Source/Spells/Utility/HighMagic.cs) for Wish.

| Spell | Status | Current effect and assessment |
| --- | --- | --- |
| Mage Hand | Adapted | Retrieve up to 5 kg from a visible stack. Respects reservations and leaves the remainder in place. Limited to fetching. |
| Produce Flame | Adapted | Throw a scaling fire attack with ignition chance. No carried light mode. |
| Ensnaring Strike | Complete | Arms the next damaging weapon hit to pierce and restrain a foe. |
| Entangle | Complete | Roots foes in a cluster. They can still fight, so placement matters. |
| Find Familiar | Adapted | A persistent cat grants sight nearby. No shared camera or alternative forms. |
| Floating Disk | Adapted | Triples carrying capacity through the hauler's own stat. No independently moving disk. |
| Fog Cloud | Complete | Uses ordinary smoke for shot obstruction, turret interference and dissipation. |
| Goodberry | Adapted | Produces ten real edible berries. They have ordinary nutrition and no medicinal effect. |
| Grease | Complete | Places slick ground with stagger and movement penalties. A new patch replaces the old one. |
| Ice Knife | Adapted | The shard bursts for cold damage and can catch allies. It lacks an initial piercing hit. |
| Unseen Servant | Complete | A persistent noncombat worker takes simple chores including cleaning, hauling and firefighting. |
| Cloud of Daggers | Complete | Cutting pulses keep their schedule when the caster moves the blades. Movement costs no new slot. |
| Find Steed | Adapted | A spirit horse carries cargo and staggers foes. It supports caravan riding and can be ridden on a local map with Giddy-Up. |
| Flaming Sphere | Adapted | A damaging globe rolls toward visible enemies automatically. The caster cannot steer it. |
| Misty Step | Complete | A short blink checks sight and a free landing cell. |
| Summon Beast | Adapted | A wolf hauls and can stun prey with an ally nearby. Other animal forms remain open. |
| Web | Complete | Persistent strands slow everyone caught, with repeat saves to escape. |
| Call Lightning | Adapted | The storm follows an outdoor target with repeated area strikes. No free retargeting. |
| Conjure Animals | Adapted | A spectral pack repeatedly cuts enemies in a fixed zone. No repositioning command. |
| Create Food and Water | Adapted | Places three perishable simple meals. Vanilla food needs cover sustenance, though the yield is modest. |
| Sleet Storm | Complete | Smoke obscures sight while repeated footing checks can knock pawns prone. |
| Spirit Guardians | Adapted | Radiant pulses follow the caster for ten seconds. No slowing aura. |
| Stinking Cloud | Adapted | Living targets can lose a second to each pulse. Stun stands in for retching. |
| Summon Fey | Complete | A briar fox tends crops and stings foes while its flowering antlers remain functional. |
| Tidal Wave | Adapted | A brief impact can catch allies as well as foes. It does not extinguish fire. |
| Black Tentacles | Complete | Tentacles slow and batter occupants. Repeat saves allow escape. |
| Conjure Minor Elementals | Complete | Frost spirits follow the caster, slowing foes and adding 19 cold damage to a nearby weapon hit once per second. |
| Conjure Woodland Beings | Adapted | A stationary field batters and roots foes. It cannot accompany a moving party. |
| Dimension Door | Complete | Bypasses walls to explored ground with one adjacent passenger. Both landing spots must remain open. |
| Faithful Hound | Adapted | A stationary watchdog reveals hidden threats, warns once of an approaching foe within ten cells and bites nearby enemies. |
| Giant Insect | Adapted | A single draftable megaspider hauls and pins enemies with its claws. No insect variants. |
| Guardian of Faith | Complete | A stationary guardian prioritizes the nearest enemy and dissipates after three attacks. |
| Secret Chest | Deferred | Sends one loose stack to eligible colony storage on this map. Secure extradimensional storage awaits pocket maps. |
| Summon Aberration | Complete | A researcher and shooter adds psychic damage and a chance to stun on hit. |
| Summon Construct | Complete | A brass sentinel needs one hammer arm and its ward crystal to protect adjacent allies. Hauling needs both arms. |
| Summon Elemental | Adapted | The earth variant hauls, mines and stuns enemies with stone fists and a resonance core. Other elements are absent. |
| Cloudkill | Complete | A drifting hazard adds toxic buildup to flesh targets through their resistances. |
| Conjure Elemental | Adapted | A fixed frost field singles out the nearest foe for damage and restraint. No elemental selection. |
| Insect Plague | Complete | Repeated piercing damage threatens occupants and a failed save slows them. |
| Steel Wind Strike | Complete | Attacks up to five visible enemies and lands beside one of them. |
| Summon Celestial | Complete | A winged lion periodically heals nearby allies and prioritizes downed patients. Its flight requires two healthy wings. |
| Summon Dragon | Adapted | A sapphire skywyrm uses its jaw and flame sac for a fire cone, its jaw for hauling and its wings for Soar. No breath type selection. |
| Teleportation Circle | Complete | A walkable circle uses a clear seal area and transports people and cargo to permanent settlements on this layer. |
| Tree Stride | Adapted | One short journey between trees ignores walls. Each trip requires a cast. |
| Arcane Gate | Complete | Linked local portals support traversal with cargo and evacuation of downed allies. |
| Conjure Fey | Adapted | A stationary spirit strikes one nearby foe with psychic damage and can stun it. No direction after casting. |
| Heroes’ Feast | Complete | Feeds up to twelve allies and grants temporary HP, fear protection and poison immunity. |
| Instant Summons | Adapted | Retrieves an eligible loose stack through walls across the map. No advance mark or holder tracking. |
| Planar Ally | Adapted | Offer silver for a celestial healer for three days or a champion for one. The champion intercepts hits against adjacent allies. |
| Summon Fiend | Complete | A hellhound uses its ember tail to fight fires and empower melee attacks. |
| Transport via Plants | Complete | Moves the caster and up to eight nearby allies between trees, prioritizing downed travelers. |
| Wall of Thorns | Adapted | A thorn ring damages and briefly roots creatures at its edge. It allows passage between pulses. |
| Word of Recall | Adapted | Returns a party to clear ground near a friendly bed on this map. No designated sanctuary across maps. |
| Conjure Celestial | Complete | The same zone damages enemies and heals a wounded friendly pawn each pulse. |
| Etherealness | Adapted | Ethereal Step carries the traveler through walls to an open cell up to eight cells away. The spell also conceals the traveler and protects them in combat. |
| Magnificent Mansion | Deferred | An enchanted bedroom feeds and rests sleepers. The mansion itself awaits pocket maps. |
| Plane Shift | Deferred | Moves a party through obstacles on the current map. No destination plane exists yet. |
| Teleport | Complete | Local and world travel include group landing, cargo and a world destination risk preview. |
| Demiplane | Deferred | Briefly shelters a party in place. Bleeding continues and there is no persistent space for storage. |
| Incendiary Cloud | Complete | A drifting fire cloud repeatedly burns occupants and can ignite the terrain. |
| Maze | Adapted | A phased target stays on the map and can start escaping after three seconds. No separate labyrinth. |
| Tsunami | Adapted | Repeated impacts push foes around one target. No traveling wall of water. |
| Gate | Deferred | Calls a drafted or downed ally from another cell. A true cross-plane portal awaits destination maps. |
| Storm of Vengeance | Adapted | Four waves cycle damage types around a foe. The storm has no broader weather effect. |
| Wish | Adapted | Choose an item, an armed artifact owner, youth, research, colony restoration, temporary HP or slot renewal. Spell replication, unique relics and consequences remain open. |

## Necromancy

The revival and servant rules live in [DivineReturn](../Source/Spells/Effects/DivineReturn.cs), [CorpseBinding](../Source/Spells/Summons/CorpseBinding.cs) and [SoulSpells](../Source/Spells/Effects/SoulSpells.cs). See [GraveMagic](../Source/Spells/Effects/GraveMagic.cs), [DivineCombat](../Source/Spells/Effects/DivineCombat.cs), [StrikeSpells](../Source/Spells/Effects/StrikeSpells.cs) and [ControlSpells](../Source/Spells/Effects/ControlSpells.cs) for hostile effects. The information spells use [Divinations](../Source/Spells/Utility/Divinations.cs) and [WaySpells](../Source/Spells/Utility/WaySpells.cs).

| Spell | Status | Current effect and assessment |
| --- | --- | --- |
| Chill Touch | Adapted | A necrotic hit blocks magical healing briefly. Medical care continues and the hit lacks normal cantrip scaling. |
| Poison Spray | Complete | A scaling dose of toxic buildup respects poison immunity and toxic resistance. |
| Spare the Dying | Complete | Tends bleeding wounds without erasing injury or bypassing recuperation. |
| Toll the Dead | Complete | Scales with the caster and hits harder once the victim has lost health. |
| False Life | Complete | Adds a temporary HP pool only if it improves the current one. |
| Inflict Wounds | Complete | A close necrotic attack tests the victim's save and bypasses ordinary armor. |
| Ray of Sickness | Adapted | Toxic buildup and a short movement penalty represent sickness. |
| Gentle Repose | Complete | Preserves the body, suspends resurrection deadlines and blocks reanimation. An old expired deadline stays expired. |
| Ray of Enfeeblement | Complete | Weakens physical melee attacks and allows repeat saves. Ranged attacks retain full strength. |
| Animate Dead | Complete | Binds a draftable laborer while preserving the original body for revival. Gear drops on release. |
| Bestow Curse | Adapted | A single curse weakens saves and weapon damage. No selectable curse. |
| Feign Death | Adapted | A living ally spends 20 seconds in a protective trance. Ordinary enemies overlook them and physical and elemental hits deal half damage. Psychic damage and bleeding still matter. |
| Revivify | Complete | A one-minute rescue window requires a fresh body and viable organs. |
| Speak with Dead | Adapted | A humanlike corpse that has not dried out recalls its history, skills and wounds. Some remember an existing site belonging to their faction. |
| Vampiric Touch | Adapted | A single drain heals half the damage actually dealt. Repetition requires another cast. |
| Blight | Adapted | A strong hit withers flesh. Crops and other vegetation are outside its target rules. |
| Contagion | Adapted | A nonspreading fever impairs movement and manipulation. Repeated saves determine recovery or lasting sickness. |
| Negative Energy Flood | Adapted | Grants friendly undead 48 temporary HP for 30 seconds or strikes a living enemy for necrotic damage. Eligible kills can be bound. |
| Raise Dead | Complete | Requires a fresh viable body within ten colony days. Missing limbs stay missing. |
| Reincarnate | Adapted | Return a fallen ally within ten days. With Biotech and Ancestries, eligible baseliners and native lineages can return with a different native ancestry. Other gene sets stay intact. |
| Circle of Death | Complete | A broad necrotic burst can catch allies as well as foes. |
| Create Undead | Adapted | Extends the binding to three days and adds temporary HP. It uses the same servant template. |
| Eyebite | Adapted | Choose slumber or panic. While a subject remains, the gaze seeks a new foe every six seconds. Damage wakes sleepers. |
| Harm | Adapted | Decay inflicts potentially lethal wounds. There is no separate temporary maximum-health penalty. |
| Magic Jar | Adapted | The caster lies helpless while directing movement, weapons and equipment through a possessed enemy. A successful save or broken concentration returns control. |
| Finger of Death | Complete | A lethal necrotic hit can bind an eligible victim for one day. The caster opts in and shares a one-servant limit with Negative Energy Flood. |
| Resurrection | Complete | Restores missing natural anatomy on viable remains up to sixty days old while protecting implants. |
| Clone | Adapted | The original pawn returns beside the installed vessel with missing natural anatomy rebuilt and implants intact. Packed vessels are dormant. Earlier coordinate bonds retain their original same-map rule. |
| Astral Projection | Deferred | A remote sensor reveals nearby threats and concealment. Traveling projections await other planes. |
| True Resurrection | Adapted | Removes the age limit and accepts skeletons. A surviving corpse is still required. |

## Implementation notes

The caster can opt into corpse binding. Clone still requires an undiscarded pawn and safe anatomy. True Resurrection still needs a way to retrieve a soul without remains. Temporary maps need safe evacuation before they close.

See [StrikeChoices](../Source/Spells/Effects/StrikeChoices.cs), [StrikeIllness](../Source/Spells/Effects/StrikeIllness.cs), [OracleLore](../Source/Spells/Utility/OracleLore.cs) and the [spell decisions](SpellDecisions.md).
