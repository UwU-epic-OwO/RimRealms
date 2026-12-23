# Spell coverage

See the [spell audit](SpellAudit.md) for individual design assessments and outstanding decisions.

RimRealms has **364 spellbook entries** across eight schools. The [2024 API index](https://www.dnd5eapi.co/api/2024/spells) used for this review listed 339 names. 337 have a page in the book. Two are class actions.

| Reference name | Where to find it |
| --- | --- |
| Divine Smite | Paladin’s Smite in Martial. Arm the next eligible melee hit or choose an automatic trigger. |
| Hunter’s Mark | Ranger’s Hunter’s Mark command. Uses the ranger’s free charges and the concentration system. |
| Acid Arrow | Melf’s Acid Arrow |
| Hideous Laughter | Tasha’s Hideous Laughter |

The index is a named baseline for coverage. It excludes some published spells. The book also contains 27 entries outside that list, including Cloud of Daggers, Arcane Gate and several summon spells. Each entry below names a RimWorld implementation. Range, duration, components, class access and effects can differ from tabletop rules.

## Using a large book

Choose a school, rank, class or action in the spellbook. Combine filters to narrow the list. Undraft the caster and finish any cast before changing preparation. **Manage** stores or prepares learned spells in the filtered list. Wizards of level 5 or higher can learn the displayed new spells in one pass. Storing a spell keeps its automatic casting settings.

## Important adaptations

* **Planar travel** stays on the current map until dimensions exist. Gate recalls one drafted or downed ally. Plane Shift takes a nearby party to clear ground. Demiplane shelters the group in place for twelve seconds while wounds keep bleeding. Astral Projection watches a distant area and reveals hidden threats. Use Teleport or Teleportation Circle for world travel.
* **Wish** offers colony healing, temporary HP, recovery of shared slots below ninth rank, goods, a legendary weapon with its hostile owner, age reversal or completion of current eligible research. **Time Stop** freezes other spawned things for twelve seconds. The caster can attack freely. Map services, absolute deadlines and world time continue.
* **Magic Jar** leaves the caster helpless while they direct the host’s movement, equipment and attacks. The host can save again. Faction membership stays intact. **Clone** spends a single binding on the next death and restores the original pawn near the casting anchor. It requires fresh viable remains on the same map, preserves implants and restores missing natural parts. **Reincarnate** preserves existing genes by default. With Biotech and Ancestries, eligible baseliners and native lineages can choose a different native ancestry.
* **Simulacrum** copies skills into a temporary worker with a psychic attack. Draft the copy to spend up to six points on prepared single-target attacks through rank 3. Cantrips are free. Equipment stays with the maker. **Find Steed** and **Phantom Steed** give the colony a hauler and combat animal. Both support caravan riding and Giddy-Up on local maps.
* **Modify Memory** can erase one painful temporary mood memory or influence the treatment of a prisoner or slave. Breaking unwavering loyalty, reducing resistance and recruitment are separate choices. Will and suppression require Ideology.
* **Awaken** gives a tame animal a voice and temperament. Select it to ask about its surroundings or toggle voluntary work.
* **Water Breathing** removes movement penalties on passable shallow water and snow. Deep water stays impassable. **Mending** repairs items and player structures with durability.
* **Divinations** combine local reports with read-only forecasts of queued incidents and supported storyteller cycles. **Counterspell** interrupts an ongoing cast on a failed save. Area effects can endanger allies. Check the individual page before casting.

## Catalog by school and rank

### Abjuration (52)

| Rank | Spells |
| --- | --- |
| Cantrip | Blade Ward, Resistance |
| 1 | Alarm, Cure Wounds, Healing Word, Mage Armor, Protection from Evil and Good, Sanctuary, Shield, Shield of Faith |
| 2 | Aid, Arcane Lock, Lesser Restoration, Pass without Trace, Prayer of Healing, Protection from Poison, Warding Bond |
| 3 | Aura of Vitality, Beacon of Hope, Counterspell, Dispel Magic, Glyph of Warding, Magic Circle, Mass Healing Word, Nondetection, Protection from Energy, Remove Curse |
| 4 | Aura of Life, Aura of Purity, Banishment, Death Ward, Freedom of Movement, Private Sanctum, Resilient Sphere |
| 5 | Antilife Shell, Dispel Evil and Good, Greater Restoration, Hallow, Mass Cure Wounds, Planar Binding |
| 6 | Contingency, Forbiddance, Globe of Invulnerability, Guards and Wards, Heal |
| 7 | Symbol |
| 8 | Antimagic Field, Holy Aura, Mind Blank |
| 9 | Imprisonment, Mass Heal, Prismatic Wall |

### Conjuration (65)

| Rank | Spells |
| --- | --- |
| Cantrip | Mage Hand, Produce Flame |
| 1 | Ensnaring Strike, Entangle, Find Familiar, Floating Disk, Fog Cloud, Goodberry, Grease, Ice Knife, Unseen Servant |
| 2 | Cloud of Daggers, Find Steed, Flaming Sphere, Misty Step, Summon Beast, Web |
| 3 | Call Lightning, Conjure Animals, Create Food and Water, Sleet Storm, Spirit Guardians, Stinking Cloud, Summon Fey, Tidal Wave |
| 4 | Black Tentacles, Conjure Minor Elementals, Conjure Woodland Beings, Dimension Door, Faithful Hound, Giant Insect, Guardian of Faith, Secret Chest, Summon Aberration, Summon Construct, Summon Elemental |
| 5 | Cloudkill, Conjure Elemental, Insect Plague, Steel Wind Strike, Summon Celestial, Summon Dragon, Teleportation Circle, Tree Stride |
| 6 | Arcane Gate, Conjure Fey, Heroes’ Feast, Instant Summons, Planar Ally, Summon Fiend, Transport via Plants, Wall of Thorns, Word of Recall |
| 7 | Conjure Celestial, Etherealness, Magnificent Mansion, Plane Shift, Teleport |
| 8 | Demiplane, Incendiary Cloud, Maze, Tsunami |
| 9 | Gate, Storm of Vengeance, Wish |

### Divination (31)

| Rank | Spells |
| --- | --- |
| Cantrip | Guidance, True Strike |
| 1 | Comprehend Languages, Detect Evil and Good, Detect Magic, Detect Poison and Disease, Identify, Speak with Animals |
| 2 | Augury, Beast Sense, Detect Thoughts, Find Traps, Locate Animals or Plants, Locate Object, Mind Spike, See Invisibility |
| 3 | Clairvoyance, Sending, Tongues |
| 4 | Arcane Eye, Divination, Locate Creature |
| 5 | Commune, Commune with Nature, Contact Other Plane, Legend Lore, Scrying, Telepathic Bond |
| 6 | Find the Path, True Seeing |
| 9 | Foresight |

### Enchantment (38)

| Rank | Spells |
| --- | --- |
| Cantrip | Mind Sliver, Vicious Mockery |
| 1 | Animal Friendship, Bane, Bless, Charm Person, Command, Dissonant Whispers, Heroism, Hex, Sleep, Tasha’s Hideous Laughter |
| 2 | Animal Messenger, Calm Emotions, Enthrall, Hold Person, Suggestion, Tasha's Mind Whip, Zone of Truth |
| 4 | Charm Monster, Compulsion, Confusion, Dominate Beast |
| 5 | Dominate Person, Geas, Hold Monster, Modify Memory, Synaptic Static |
| 6 | Irresistible Dance, Mass Suggestion |
| 8 | Antipathy/Sympathy, Befuddlement, Dominate Monster, Glibness, Power Word Stun |
| 9 | Power Word Heal, Power Word Kill, Psychic Scream |

### Evocation (55)

| Rank | Spells |
| --- | --- |
| Cantrip | Acid Splash, Eldritch Blast, Fire Bolt, Light, Ray of Frost, Sacred Flame, Shocking Grasp, Sorcerous Burst, Starry Wisp |
| 1 | Burning Hands, Chromatic Orb, Faerie Fire, Guiding Bolt, Hellish Rebuke, Magic Missile, Searing Smite, Thunderwave |
| 2 | Continual Flame, Darkness, Flame Blade, Gust of Wind, Melf's Acid Arrow, Moonbeam, Scorching Light, Scorching Ray, Shatter, Spiritual Weapon |
| 3 | Crusader’s Mantle, Daylight, Fireball, Lightning Bolt, Tiny Hut, Wind Wall |
| 4 | Fire Shield, Ice Storm, Vitriolic Sphere, Wall of Fire |
| 5 | Arcane Hand, Cone of Cold, Flame Strike, Wall of Force, Wall of Stone |
| 6 | Blade Barrier, Chain Lightning, Freezing Sphere, Sunbeam, Wall of Ice |
| 7 | Arcane Sword, Delayed Blast Fireball, Divine Word, Fire Storm, Forcecage, Prismatic Spray |
| 8 | Sunburst |
| 9 | Meteor Swarm |

### Illusion (29)

| Rank | Spells |
| --- | --- |
| Cantrip | Dancing Lights, Minor Illusion |
| 1 | Color Spray, Disguise Self, Illusory Script, Silent Image |
| 2 | Arcanist’s Magic Aura, Blur, Invisibility, Magic Mouth, Mirror Image, Phantasmal Force, Silence |
| 3 | Fear, Hypnotic Pattern, Major Image, Phantom Steed |
| 4 | Greater Invisibility, Hallucinatory Terrain, Phantasmal Killer |
| 5 | Creation, Dream, Mislead, Seeming |
| 6 | Programmed Illusion |
| 7 | Mirage Arcane, Project Image, Simulacrum |
| 9 | Weird |

### Necromancy (30)

| Rank | Spells |
| --- | --- |
| Cantrip | Chill Touch, Poison Spray, Spare the Dying, Toll the Dead |
| 1 | False Life, Inflict Wounds, Ray of Sickness |
| 2 | Gentle Repose, Ray of Enfeeblement |
| 3 | Animate Dead, Bestow Curse, Feign Death, Revivify, Speak with Dead, Vampiric Touch |
| 4 | Blight |
| 5 | Contagion, Negative Energy Flood, Raise Dead, Reincarnate |
| 6 | Circle of Death, Create Undead, Eyebite, Harm, Magic Jar |
| 7 | Finger of Death, Resurrection |
| 8 | Clone |
| 9 | Astral Projection, True Resurrection |

### Transmutation (64)

| Rank | Spells |
| --- | --- |
| Cantrip | Druidcraft, Elementalism, Mending, Message, Prestidigitation, Shillelagh, Thaumaturgy, Thorn Whip |
| 1 | Create or Destroy Water, Divine Favor, Expeditious Retreat, Feather Fall, Jump, Longstrider, Purify Food and Drink |
| 2 | Alter Self, Barkskin, Blindness/Deafness, Darkvision, Dragon's Breath, Enhance Ability, Enlarge/Reduce, Heat Metal, Knock, Levitate, Magic Weapon, Rope Trick, Shining Smite, Spider Climb, Spike Growth |
| 3 | Blink, Erupting Earth, Fly, Gaseous Form, Haste, Lightning Arrow, Meld into Stone, Plant Growth, Slow, Speak with Plants, Water Breathing, Water Walk |
| 4 | Control Water, Fabricate, Polymorph, Stone Shape, Stoneskin |
| 5 | Animate Objects, Awaken, Passwall, Telekinesis |
| 6 | Disintegrate, Flesh to Stone, Move Earth, Wind Walk |
| 7 | Regenerate, Reverse Gravity, Sequester |
| 8 | Animal Shapes, Control Weather, Earthquake |
| 9 | Shapechange, Time Stop, True Polymorph |
