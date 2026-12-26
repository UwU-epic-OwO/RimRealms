# Abjuration and Transmutation audit

This source review covers 116 entries in [the catalog](SpellCoverage.md). Complete means the primary gameplay loop exists. Adapted marks a usable RimWorld interpretation. Redesign flags a missing decision, weak distinction or major functional gap. Deferred identifies work tied to a future system. The ratings concern implementation scope. They do not certify every interaction in live play.

## Abjuration

Healing values precede casting modifiers and Life bonuses. See [DivineHealing](../Source/Spells/Effects/DivineHealing.cs), [Restoration](../Source/Spells/Effects/Restoration.cs), [DivineSpells](../Source/Spells/Casting/DivineSpells.cs) and [DivineCombat](../Source/Spells/Effects/DivineCombat.cs). For defensive interactions see [BoonSpells](../Source/Spells/Effects/BoonSpells.cs), [SpellActions](../Source/Spells/Casting/SpellActions.cs), [Structures](../Source/Spells/Areas/Structures.cs), [ControlSpells](../Source/Spells/Effects/ControlSpells.cs), [UtilitySpells](../Source/Spells/Utility/UtilitySpells.cs) and [Zones](../Source/Spells/Areas/Zones.cs).

| Spell | Assessment | Gameplay and remaining work |
| --- | --- | --- |
| Blade Ward | Adapted | Reduces incoming damage by 15% and halves stagger duration. A simple combat ward. |
| Resistance | Adapted | Halves tagged spell damage across schools. Mundane damage bypasses it. |
| Alarm | Complete | A visible hostile within ten cells triggers a warning, throttled to one per 30 seconds. |
| Cure Wounds | Complete | Touch heals fresh injuries for base 9. Permanent scars and replaced limbs stay intact. |
| Healing Word | Complete | Ranged triage heals base 5 and supports automated emergency use. |
| Mage Armor | Complete | Uses steel plate coverage and picks the stronger protection on each affected part. Belts remain usable. |
| Protection from Evil and Good | Adapted | Blocks charm and fear and halves undead attack damage. Revisit the creature list with ancestry tags. |
| Sanctuary | Adapted | Reduces hostile pawn damage by 75% until attacking or casting. Attackers can still aim at the bearer. |
| Shield | Complete | Manual or automatic reaction absorbs the triggering blow and leaves a six-second barrier with finite capacity. |
| Shield of Faith | Adapted | Cuts incoming damage by 30%. Vanilla armor continues to resolve separately. |
| Aid | Adapted | Up to three recipients receive 18 temporary HP under the highest-grant rule. Maximum health stays unchanged. |
| Arcane Lock | Adapted | Non-colony pawns cannot open a sealed door while the caster remains on the map. Knock breaks the seal. The door still repairs 25 HP every three seconds. |
| Lesser Restoration | Complete | Removes one qualifying acute affliction. The treatment list protects unrelated implants and mod effects. |
| Pass without Trace | Adapted | Boosts group hunting stealth, halves trap risk and prevents filth. Combat detection remains separate. |
| Prayer of Healing | Adapted | Heals up to six wounded recipients for base 11 each. No separate Hit Dice pool. |
| Protection from Poison | Complete | Clears poisoning and toxic buildup, then reduces subsequent toxin exposure. |
| Warding Bond | Complete | A second pawn within twelve cells shares hostile damage with the caster. Protection depends on proximity. |
| Aura of Vitality | Complete | Every three seconds the bearer automatically heals the worst wounded visible ally in five cells for up to six. |
| Beacon of Hope | Complete | Nearby recipients gain 50% stronger wound healing and double natural injury recovery. |
| Counterspell | Adapted | Manual interruption or automatic selection by threat. Shares a six-second reaction cooldown with Shield and Hellish Rebuke. Cautious guards allies and areas against rank 3+ magic. Balanced includes lower-rank threats and high-rank enemy spells. Eager attempts any opposing cast. The highest eligible rank wins. |
| Dispel Magic | Adapted | Ends concentration, curses and ongoing hostile control on the target. Independent wards and magical buildings survive. |
| Glyph of Warding | Adapted | Choose the first foe, a group, or an actively casting foe. Store radiance, Magic Missile or Thunderwave. The latter two require preparation and an extra rank 1 slot. The paid rune acts independently of its author for a day. |
| Magic Circle | Adapted | Nearby recipients resist summoned and undead attackers and ignore fear and charm. They can leave the circle. |
| Mass Healing Word | Complete | Heals a chosen pawn and up to five allies for base 7 each, prioritizing severe wounds. |
| Nondetection | Complete | Hides a subject from supported magical scans and supplies a +3 saving bonus. |
| Protection from Energy | Adapted | Halves acid, cold, fire, lightning and thunder together. No element selection. |
| Remove Curse | Complete | Breaks Geas, Bestow Curse, Bane and Hex as well as magical fear, charm and maintained control. |
| Aura of Life | Adapted | A group gains necrotic resistance. Downed recipients heal four injury points per pulse. |
| Aura of Purity | Adapted | Group poison resistance, double immunity gain and charm protection. The initial group carries the effect away. |
| Banishment | Deferred | Phases out one enemy in place with repeat saves. Returning outsiders to their home dimension requires planar destinations. |
| Death Ward | Complete | Consumes a ward against a fatal combat wound or killing word. This is a preventive effect. |
| Freedom of Movement | Complete | Clears and prevents grapples and restraints and grants 25% more speed. |
| Private Sanctum | Adapted | A fixed rune screens visible allies against magical scans in eight cells. Teleportation stays possible. |
| Resilient Sphere | Adapted | Blocks combat damage in both directions. Work and movement continue inside the sphere. |
| Antilife Shell | Adapted | Periodic pushes repel nearby living enemies. Undead and machines pass freely between pulses. |
| Dispel Evil and Good | Adapted | Breaks fear and charm and grants temporary mental and necrotic protection. No planar dismissal. |
| Greater Restoration | Complete | Removes one lasting eligible affliction such as a scar or cataracts. Biological age and implants remain. |
| Hallow | Adapted | A placed rune clears and suppresses magical fear and charm for nearby allies. |
| Mass Cure Wounds | Complete | Up to six recipients get base 16 fresh wound healing each within the chosen area. |
| Planar Binding | Adapted | Extends selected timed summons belonging to this caster to five colony days. Hostile and sustained summons are ineligible. |
| Contingency | Adapted | Select a heavy, ranged or any hostile hit. Store 40 temporary HP or spend an extra rank 1 slot for a 60-point Shield. Death removes the safeguard. |
| Forbiddance | Adapted | Blocks local teleport landings and Arcane Gate passage within eight cells. Damages hostile undead and summons every three seconds. World caravan arrivals remain separate. |
| Globe of Invulnerability | Adapted | Grants group immunity to tagged spell damage regardless of rank. Hostile transformations and restraints can still land. |
| Guards and Wards | Adapted | Nearby doors resist hostile entry. Choose a continuous slow or a Wisdom save against restraint. |
| Heal | Complete | Restores base 40 injury points and clears blood loss and eligible acute ailments. |
| Symbol | Adapted | A persistent rune shares Glyph triggers and stored attacks. Its native burst deals 48 psychic damage and stuns for four seconds, with half damage and no stun on a Constitution save. |
| Antimagic Field | Adapted | Prevents casting, interrupts ongoing casts and breaks other casters’ concentration. Independent effects remain. |
| Holy Aura | Adapted | Halves external attack damage on an initial group within nine cells. Recipients keep it when moving away. |
| Mind Blank | Adapted | Grants psychic immunity and blocks magical scans, including Detect Thoughts. Truesight can pierce concealment. |
| Imprisonment | Adapted | A failed save suspends the target’s pawn ticks for up to one colony hour, including needs and bleeding. Break concentration or dispel to release early. |
| Mass Heal | Complete | Base 55 healing per eligible recipient in sixteen cells, including acute remedies and blood loss treatment. |
| Prismatic Wall | Adapted | Five solid panels shed elemental layers as they take damage. Adjacent creatures remain at risk until the panels fall. |

## Transmutation

Check colony effects in [UtilityGround](../Source/Spells/Utility/UtilityGround.cs), [CraftSpells](../Source/Spells/Utility/CraftSpells.cs), [AnimalSpells](../Source/Spells/Effects/AnimalSpells.cs) and [CallSpells](../Source/Spells/Summons/CallSpells.cs). For bodies and movement see [Forms](../Source/Spells/Forms/Forms.cs), [WaySpells](../Source/Spells/Utility/WaySpells.cs) and [BoonSpells](../Source/Spells/Effects/BoonSpells.cs). Combat uses [StrikeSpells](../Source/Spells/Effects/StrikeSpells.cs), [ControlSpells](../Source/Spells/Effects/ControlSpells.cs), [Zones](../Source/Spells/Areas/Zones.cs) and [HighMagic](../Source/Spells/Utility/HighMagic.cs).

| Spell | Assessment | Gameplay and remaining work |
| --- | --- | --- |
| Druidcraft | Complete | Advances the youngest healthy eligible plant by five percentage points. Trees are excluded. |
| Elementalism | Complete | Choose a gust, extinguish a fire, kindle a flame or clear filth. |
| Mending | Complete | Repairs up to 20 durability on a damaged item or player structure, favoring the most damaged fraction. |
| Message | Adapted | Breaks fear and grants another ally +2 on saves for six seconds. This serves as a tactical warning. |
| Prestidigitation | Adapted | Cleans nearby filth, including blood, while leaving toxic pollution alone. |
| Shillelagh | Adapted | Adds melee damage and accuracy while wielding a melee weapon. Any melee weapon qualifies. |
| Thaumaturgy | Adapted | Doubles social impact and improves arrest chance by half. Other supernatural displays are absent. |
| Thorn Whip | Complete | Piercing cantrip with a short pull toward the caster, useful for positioning. |
| Create or Destroy Water | Adapted | Extinguishes local fires. Water storage and removal have no general vanilla resource equivalent. |
| Divine Favor | Complete | Adds six radiant damage to a qualifying weapon hit once per second. |
| Expeditious Retreat | Complete | Doubles movement speed, allowing escape on ordinary paths. |
| Feather Fall | Adapted | Five travelers avoid traps and recover faster from stagger. Actual falls are outside this effect. |
| Jump | Adapted | A drafted target can leap up to 8 cells across open ground every six seconds. Roofs and solid walls block the leap. |
| Longstrider | Complete | Adds 30% movement speed to a touched creature. |
| Purify Food and Drink | Complete | Removes food poisoning and resets spoilage on eligible fresh food while protecting reserved stacks and corpses. |
| Alter Self | Adapted | Human guise restores speech and gestures. No disguise identity, aquatic mode or natural weapon choice. |
| Barkskin | Adapted | Reduces damage by a fifth and halves stagger duration. |
| Blindness/Deafness | Adapted | Choose impaired attack accuracy or suppressed hearing and halved melee dodge. The target can save again. |
| Darkvision | Complete | Removes personal darkness penalties for eight colony hours via the pawn light hook. |
| Dragon's Breath | Complete | Grant a drafted ally repeatable six-cell cones for 30 seconds. Choose acid, cold, fire, lightning or thunder. Allies can be hit. |
| Enhance Ability | Complete | Choose an ability to enhance its related RimWorld stats and gain advantage on matching saves. Base scores stay intact. |
| Enlarge/Reduce | Adapted | Choose a larger or smaller appearance with tradeoffs in carrying, melee, movement and dodge. The underlying anatomy stays intact. |
| Heat Metal | Complete | Sustained fire damage checks for metal equipment before recurring. |
| Knock | Complete | Open a closed door, including a foreign one, and break Arcane Lock. Ordinary closing behavior then resumes. |
| Levitate | Adapted | Avoids qualifying adjacent melee hits at half movement speed. No offensive lifting. |
| Magic Weapon | Adapted | Affects the wielder’s melee power and aiming delay while armed. Swapping weapons keeps the bonus. |
| Rope Trick | Adapted | Stationary concealment ends on movement, attacks or casting. Area effects can still hit the caster. |
| Shining Smite | Complete | Arms a melee weapon hit to deal radiant damage and reveal a concealed foe. |
| Spider Climb | Adapted | A drafted target can scale one unroofed wall from an open approach to an open landing. Climbing uses a targeted leap. |
| Spike Growth | Complete | A persistent hazard slows moving creatures and damages them on movement pulses. |
| Blink | Adapted | Cancels a direct hostile hit of at least ten damage once per six seconds. Position stays fixed. |
| Erupting Earth | Complete | A blunt blast can knock down creatures in the area, including allies. |
| Fly | Adapted | A drafted target flies up to 18 cells in a single hop. The target lands between hops and must avoid roofs and solid walls. |
| Gaseous Form | Adapted | Mist form has its own vitality and physical defenses, avoids traps and cannot attack or cast. Walls still block it. |
| Haste | Complete | Doubles movement and labor speed and halves aiming and attack recovery while sustained. |
| Lightning Arrow | Complete | The next damaging ranged weapon hit adds 36 lightning damage. Other creatures within two cells take half, including allies. |
| Meld into Stone | Adapted | Stone-adjacent concealment and damage protection end upon moving, attacking or casting. The caster stays on the map. |
| Plant Growth | Adapted | Advances healthy non-tree plants by thirty percentage points. No lasting fertility change. |
| Slow | Complete | Applies movement and attack delays to up to six enemies with repeat saves. |
| Speak with Plants | Adapted | Doubles plant work speed for a colony hour. Living plants provide no information. |
| Water Breathing | Adapted | Removes movement costs from shallow water and snow for up to ten allies. Deep water remains impassable. |
| Water Walk | Adapted | Triples movement on passable water terrain for up to ten travelers. Cannot bridge deep water. |
| Control Water | Adapted | A wave near visible water extinguishes fires and pushes and slows nearby foes. The terrain remains unchanged. |
| Fabricate | Adapted | A workbench bill supplies the unlocked recipe and actual ingredients. The caster performs the job with normal skill and instant production. On interruption, the same bill stays charged for one day. |
| Polymorph | Complete | Beast form supplies six scores and limits casting. Unwilling targets can save. |
| Stone Shape | Adapted | Mend nearby stonework or carve one opening through stone masonry or non-resource rock. Unsupported roofs may collapse. |
| Stoneskin | Complete | Halves bludgeoning, piercing and slashing damage through the typed resistance system. |
| Animate Objects | Adapted | Five steel become one forge-capable guardian under the construct limit. It shares no traits with other materials. |
| Awaken | Adapted | A tame animal gains a lasting voice, personality and eligible training. Its anatomy determines whether it can volunteer to haul or rescue. |
| Passwall | Adapted | Crosses a short cardinal stretch of rock or ordinary wall and leaves it intact. Other pawns cannot follow. |
| Telekinesis | Adapted | Pulls a drafted or downed ally or moves one eligible loose stack weighing up to 450 kg. No hostile targeting. |
| Disintegrate | Adapted | Blast a creature with force or breach a door, wall or natural rock. Corpses and equipment stay intact. |
| Flesh to Stone | Adapted | Restrains, then incapacitates a target with repeat saves. Petrification ends with the spell. |
| Move Earth | Adapted | Converts eligible bare sand and gravel to soil. Existing floors, pollution and occupied cells are protected. |
| Wind Walk | Adapted | Up to eleven travelers move at triple speed and avoid traps until attacking or casting. No world travel bonus. |
| Regenerate | Complete | Can replace one natural missing limb or digit and continue healing injuries while preserving prosthetics. |
| Reverse Gravity | Adapted | Repeated blunt impacts and prone simulate dropping creatures in a two-dimensional combat space. |
| Sequester | Adapted | Suspend a living ally, including a downed one, while concentrating. Pawn ticks stop, quest clocks continue and objects cannot be stored. |
| Animal Shapes | Adapted | Choose one beast form for drafted allies within five cells of a selected colonist. Each retains their mind and can revert before the hour ends. |
| Control Weather | Adapted | Select compatible biome weather for eight hours, with hazards listed separately. Forced weather resumes if its source persists. |
| Earthquake | Complete | Recurring tremors damage structures and creatures, with a save against knockdown. Siege use risks collateral damage. |
| Shapechange | Complete | Repeated form changes preserve mental scores, remaining vitality and duration with a six-second interval. |
| Time Stop | Adapted | Pause other spawned things on the map for twelve seconds. Attacks and spells remain available. Projectiles fired during the freeze resume together. Map services and world time continue. |
| True Polymorph | Adapted | Replaces six scores and appearance for one day. Permanent changes and creature-to-object conversions are absent. |

## Implementation notes

The [inscription editor](../Source/Spells/Utility/Inscriptions.cs) supports Contingency, Glyph of Warding and Symbol. Counterspell uses three threat presets. [Jump and Fly](../Source/Spells/Utility/Transmutation.cs) check roofs and landing cells. [Still Time](../Source/Spells/Effects/StillTime.cs) suspends pawn ticks for Imprisonment and Sequester.

See [Awakened](../Source/Spells/Effects/Awakened.cs), [AnimalSpells](../Source/Spells/Effects/AnimalSpells.cs), [StrikeChoices](../Source/Spells/Effects/StrikeChoices.cs) and the [spell decisions](SpellDecisions.md).
