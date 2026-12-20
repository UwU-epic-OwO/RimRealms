# Spell audit · Conjuration and Necromancy

This design review uses commit `de342df` as the baseline, updated for the first Wish pass. Ratings describe the RimWorld experience. Complete means the central fantasy works through existing mechanics. Adapted indicates an intentional simplification. Redesign flags a weak or overlapping effect. Deferred identifies a missing dependency while recording what players can use now.

## Conjuration

Travel and logistics use [Conjuration](../Source/Conjuration.cs), [WaySpells](../Source/WaySpells.cs), [Travel](../Source/Travel.cs), [TransitCircle](../Source/TransitCircle.cs) and [CraftSpells](../Source/CraftSpells.cs). Summoned workers and combatants use [CallSpells](../Source/CallSpells.cs) and [SpiritPowers](../Source/SpiritPowers.cs). Area and direct effects use [Zones](../Source/Zones.cs), [StrikeSpells](../Source/StrikeSpells.cs), [BoonSpells](../Source/BoonSpells.cs) and [ControlSpells](../Source/ControlSpells.cs). See [HighMagic](../Source/HighMagic.cs) for Wish.

| Spell | Status | Current effect and assessment |
| --- | --- | --- |
| Mage Hand | Adapted | Retrieve up to 5 kg from a visible stack. Respects reservations and leaves the remainder in place. Limited to fetching. |
| Produce Flame | Adapted | Throw a scaling fire attack with ignition chance. No carried light mode. |
| Ensnaring Strike | Redesign | A direct hit pierces and restrains. Move the trigger onto a weapon hit to distinguish it from Entangle. |
| Entangle | Complete | Roots foes in a cluster. They can still fight, so placement matters. |
| Find Familiar | Adapted | A persistent cat grants sight nearby. No shared camera or alternative forms. |
| Floating Disk | Adapted | Triples carrying capacity through the hauler's own stat. No independently moving disk. |
| Fog Cloud | Complete | Uses ordinary smoke for shot obstruction, turret interference and dissipation. |
| Goodberry | Adapted | Produces ten real edible berries. They have ordinary nutrition and no medicinal effect. |
| Grease | Complete | Places slick ground with stagger and movement penalties. A new patch replaces the old one. |
| Ice Knife | Adapted | The shard bursts for cold damage on nearby enemies. The initial piercing hit and friendly splash are absent. |
| Unseen Servant | Complete | A persistent noncombat worker takes simple chores including cleaning, hauling and firefighting. |
| Cloud of Daggers | Complete | Cutting pulses keep their schedule when the caster moves the blades. Movement costs no new slot. |
| Find Steed | Deferred | A draftable spirit horse hauls and staggers targets. Actual riding awaits a mount adapter. |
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
| Summon Fey | Complete | A draftable woodland worker tends crops and adds piercing damage on hit. |
| Tidal Wave | Adapted | A brief impact pushes nearby foes. It does not extinguish fire. |
| Black Tentacles | Complete | Tentacles slow and batter occupants. Repeat saves allow escape. |
| Conjure Minor Elementals | Redesign | A stationary cold field damages and slows enemies. Consider imbuing the caster's attacks to distinguish this from other zones. |
| Conjure Woodland Beings | Adapted | A stationary field batters and roots foes. It cannot accompany a moving party. |
| Dimension Door | Complete | Bypasses walls to explored ground with one adjacent passenger. Both landing spots must remain open. |
| Faithful Hound | Redesign | A stationary watchdog damages one foe per pulse. Add a detection or warning function beyond another attack zone. |
| Giant Insect | Adapted | A single draftable megaspider hauls and pins enemies with its claws. No insect variants. |
| Guardian of Faith | Complete | A stationary guardian prioritizes the nearest enemy and dissipates after three attacks. |
| Secret Chest | Deferred | Sends one loose stack to eligible colony storage on this map. Secure extradimensional storage awaits pocket maps. |
| Summon Aberration | Complete | A researcher and shooter adds psychic damage and a chance to stun on hit. |
| Summon Construct | Complete | A skilled crafter can intercept heavy blows against adjacent allies. |
| Summon Elemental | Adapted | The earth variant mines, builds and stuns enemies. Other elements are absent. |
| Cloudkill | Complete | A drifting hazard adds toxic buildup to flesh targets through their resistances. |
| Conjure Elemental | Adapted | A fixed frost field singles out the nearest foe for damage and restraint. No elemental selection. |
| Insect Plague | Complete | Repeated piercing damage threatens occupants and a failed save slows them. |
| Steel Wind Strike | Complete | Attacks up to five visible enemies and lands beside one of them. |
| Summon Celestial | Complete | A summoned doctor periodically heals a nearby ally and prioritizes downed patients. |
| Summon Dragon | Adapted | A draftable spirit automatically breathes a cone of fire. No breath type selection. |
| Teleportation Circle | Complete | A walkable circle uses a clear seal area and transports people and cargo to permanent settlements on this layer. |
| Tree Stride | Adapted | One short journey between trees ignores walls. Each trip requires a cast. |
| Arcane Gate | Complete | Linked local portals support traversal with cargo and evacuation of downed allies. |
| Conjure Fey | Adapted | A stationary spirit strikes one nearby foe with psychic damage and can stun it. No direction after casting. |
| Heroes’ Feast | Complete | Feeds up to twelve allies and grants temporary HP, fear protection and poison immunity. |
| Instant Summons | Adapted | Retrieves an eligible loose stack through walls across the map. No advance mark or holder tracking. |
| Planar Ally | Redesign | A three-day celestial doctor shares the normal summon limit. A bargain and distinct services would justify the spell. |
| Summon Fiend | Complete | A sculptor and melee fighter adds fire damage without lighting the colony ablaze. |
| Transport via Plants | Complete | Moves the caster and up to eight nearby allies between trees, prioritizing downed travelers. |
| Wall of Thorns | Adapted | A thorn ring damages and briefly roots creatures at its edge. It allows passage between pulses. |
| Word of Recall | Adapted | Returns a party to clear ground near a friendly bed on this map. No designated sanctuary across maps. |
| Conjure Celestial | Complete | The same zone damages enemies and heals a wounded friendly pawn each pulse. |
| Etherealness | Deferred | Stealth, faster movement, trap avoidance and protection simulate phasing. Ordinary terrain still blocks the traveler. |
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

The revival and servant rules live in [DivineReturn](../Source/DivineReturn.cs), [CorpseBinding](../Source/CorpseBinding.cs) and [SoulSpells](../Source/SoulSpells.cs). See [GraveMagic](../Source/GraveMagic.cs), [DivineCombat](../Source/DivineCombat.cs), [StrikeSpells](../Source/StrikeSpells.cs) and [ControlSpells](../Source/ControlSpells.cs) for hostile effects. The information spells use [Divinations](../Source/Divinations.cs) and [WaySpells](../Source/WaySpells.cs).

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
| Revivify | Complete | A one-minute rescue window requires a fresh body and viable organs. |
| Speak with Dead | Redesign | Reports identity, history and wounds from a humanlike corpse. Tactical intelligence would give the conversation stakes. |
| Vampiric Touch | Adapted | A single drain heals half the damage actually dealt. Repetition requires another cast. |
| Blight | Adapted | A strong hit withers flesh. Crops and other vegetation are outside its target rules. |
| Contagion | Redesign | Toxic buildup and a slow substitute for disease. Consider a bespoke noncontagious affliction with recovery progress. |
| Negative Energy Flood | Redesign | Damages the living and excludes undead. No alternate undead benefit or corpse binding. |
| Raise Dead | Complete | Requires a fresh viable body within ten colony days. Missing limbs stay missing. |
| Reincarnate | Deferred | Rebuilds natural anatomy within ten days but keeps genes and species. Revisit after ancestry conversion is safe. |
| Circle of Death | Complete | A broad necrotic burst can catch allies as well as foes. |
| Create Undead | Adapted | Extends the binding to three days and adds temporary HP. It uses the same servant template. |
| Eyebite | Redesign | Frightens up to three foes and reduces accuracy. Consider a recurring gaze with selectable effects. |
| Harm | Adapted | Decay inflicts potentially lethal wounds. There is no separate temporary maximum-health penalty. |
| Magic Jar | Redesign | The caster and host are incapacitated while the host channels psychic attacks. Direct control remains absent. |
| Finger of Death | Redesign | A powerful necrotic hit leaves the body for a separate animation. Consider an opt-in binding on a qualifying kill. |
| Resurrection | Complete | Restores missing natural anatomy on viable remains up to sixty days old while protecting implants. |
| Clone | Redesign | A one-use binding attempts revival of the original fresh corpse. It cannot provide a separate backup body. |
| Astral Projection | Deferred | A remote sensor reveals nearby threats and concealment. Traveling projections await other planes. |
| True Resurrection | Adapted | Removes the age limit and accepts skeletons. A surviving corpse is still required. |

## Decisions with the widest impact

* Should Wish fetch an existing relic with its living owner, generate a new contested relic or let the player choose? How should it treat quest characters and faction leaders?
* Should a marked corpse be bound automatically by lethal magic, or should the player opt in per caster? Preserve access to resurrection either way.
* Should Clone and True Resurrection recover someone whose body has been destroyed? Decide which history, genes and implants survive before implementing backup bodies.
* Should temporary dimensions persist after caster death? Mansion, Secret Chest and Demiplane need a common evacuation rule for occupants and goods.
* Should players direct spectral zones after casting, or have them follow a pawn? This affects both combat controls and enemy automation.
