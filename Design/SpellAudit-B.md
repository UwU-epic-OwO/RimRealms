# Abjuration and Transmutation audit

This source review covers 116 entries in [the catalog](SpellCoverage.md). Complete means the primary gameplay loop exists. Adapted marks a usable RimWorld interpretation. Redesign flags a missing decision, weak distinction or major functional gap. Deferred identifies work tied to a future system. The ratings concern implementation scope. They do not certify every interaction in live play.

## Abjuration

Healing values precede casting modifiers and Life bonuses. See [DivineHealing](../Source/DivineHealing.cs), [Restoration](../Source/Restoration.cs), [DivineSpells](../Source/DivineSpells.cs) and [DivineCombat](../Source/DivineCombat.cs). For defensive interactions see [BoonSpells](../Source/BoonSpells.cs), [SpellActions](../Source/SpellActions.cs), [Structures](../Source/Structures.cs), [ControlSpells](../Source/ControlSpells.cs), [UtilitySpells](../Source/UtilitySpells.cs) and [Zones](../Source/Zones.cs).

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
| Arcane Lock | Redesign | Closes a clear colony door and repairs 25 HP every three seconds. Anyone with normal access can reopen it. |
| Lesser Restoration | Complete | Removes one qualifying acute affliction. The treatment list protects unrelated implants and mod effects. |
| Pass without Trace | Adapted | Boosts group hunting stealth, halves trap risk and prevents filth. Combat detection remains separate. |
| Prayer of Healing | Adapted | Heals up to six wounded recipients for base 11 each. No separate Hit Dice pool. |
| Protection from Poison | Complete | Clears poisoning and toxic buildup, then reduces subsequent toxin exposure. |
| Warding Bond | Complete | A second pawn within twelve cells shares hostile damage with the caster. Protection depends on proximity. |
| Aura of Vitality | Complete | Every three seconds the bearer automatically heals the worst wounded visible ally in five cells for up to six. |
| Beacon of Hope | Complete | Nearby recipients gain 50% stronger wound healing and double natural injury recovery. |
| Counterspell | Redesign | Interrupts a casting enemy after a failed Constitution save. Manual targeting during a short warmup needs an automatic reaction. |
| Dispel Magic | Adapted | Ends concentration and ongoing hostile control on the target. Independent wards and magical buildings survive. |
| Glyph of Warding | Redesign | Single-use trap with a fixed radiant burst and Dexterity save. No stored spell selection. |
| Magic Circle | Adapted | Nearby recipients resist summoned and undead attackers and ignore fear and charm. They can leave the circle. |
| Mass Healing Word | Complete | Heals a chosen pawn and up to five allies for base 7 each, prioritizing severe wounds. |
| Nondetection | Complete | Hides a subject from supported magical scans and supplies a +3 saving bonus. |
| Protection from Energy | Adapted | Halves acid, cold, fire, lightning and thunder together. No element selection. |
| Remove Curse | Redesign | Breaks caster-maintained control and magical fear or charm. Needs explicit handling for persistent curses. |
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
| Contingency | Redesign | One fixed trigger gives 40 temporary HP before a hostile hit of at least 20. Trigger and stored spell need choices. |
| Forbiddance | Redesign | Damages approaching undead and summons every three seconds. It leaves gates and teleport arrivals open. |
| Globe of Invulnerability | Adapted | Grants group immunity to tagged spell damage regardless of rank. Hostile transformations and restraints can still land. |
| Guards and Wards | Redesign | A rune staggers hostile movement in five cells. No configurable ward network, door effects or traps. |
| Heal | Complete | Restores base 40 injury points and clears blood loss and eligible acute ailments. |
| Symbol | Redesign | An immediate psychic blast with a possible stun. No persistent inscription, stored effect or trigger condition. |
| Antimagic Field | Adapted | Prevents casting, interrupts ongoing casts and breaks other casters’ concentration. Independent effects remain. |
| Holy Aura | Adapted | Halves external attack damage on an initial group within nine cells. Recipients keep it when moving away. |
| Mind Blank | Adapted | Psychic immunity and mental safeguards. Also blocks Detect Thoughts and magical scans through the shared concealment check. |
| Imprisonment | Redesign | Phases one foe in place for up to a colony hour. Needs still tick and no release condition can be chosen. |
| Mass Heal | Complete | Base 55 healing per eligible recipient in sixteen cells, including acute remedies and blood loss treatment. |
| Prismatic Wall | Redesign | A damaging ring cycles five damage families. Crossing stays possible and there are no individual layers to break. |

## Transmutation

Check colony effects in [UtilityGround](../Source/UtilityGround.cs), [CraftSpells](../Source/CraftSpells.cs), [AnimalSpells](../Source/AnimalSpells.cs) and [CallSpells](../Source/CallSpells.cs). For bodies and movement see [Forms](../Source/Forms.cs), [WaySpells](../Source/WaySpells.cs) and [BoonSpells](../Source/BoonSpells.cs). Combat uses [StrikeSpells](../Source/StrikeSpells.cs), [ControlSpells](../Source/ControlSpells.cs), [Zones](../Source/Zones.cs) and [HighMagic](../Source/HighMagic.cs).

| Spell | Assessment | Gameplay and remaining work |
| --- | --- | --- |
| Druidcraft | Complete | Advances the youngest healthy eligible plant by five percentage points. Trees are excluded. |
| Elementalism | Redesign | Only pushes one foe two cells. Other elements could provide small colony utilities. |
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
| Jump | Redesign | Grants speed and trap avoidance. No targeted leap across a small obstacle. |
| Longstrider | Complete | Adds 30% movement speed to a touched creature. |
| Purify Food and Drink | Complete | Removes food poisoning and resets spoilage on eligible fresh food while protecting reserved stacks and corpses. |
| Alter Self | Adapted | Human guise restores speech and gestures. No disguise identity, aquatic mode or natural weapon choice. |
| Barkskin | Adapted | Reduces damage by a fifth and halves stagger duration. |
| Blindness/Deafness | Redesign | Reduces shooting and melee accuracy by 60% with repeat saves. No choice of sensory impairment. |
| Darkvision | Complete | Removes personal darkness penalties for eight colony hours via the pawn light hook. |
| Dragon's Breath | Redesign | The caster immediately exhales a random elemental cone. No chosen element or reusable breath granted to an ally. |
| Enhance Ability | Redesign | Grants carrying, work and learning bonuses together. Player cannot select a particular attribute. |
| Enlarge/Reduce | Redesign | Doubles carrying capacity and increases melee power while slowing movement. Reduction and actual resizing are missing. |
| Heat Metal | Complete | Sustained fire damage checks for metal equipment before recurring. |
| Knock | Redesign | Opens a closed player door through normal manual opening. No special lock bypass or interaction with Arcane Lock. |
| Levitate | Adapted | Avoids qualifying adjacent melee hits at half movement speed. No offensive lifting. |
| Magic Weapon | Adapted | Affects the wielder’s melee power and aiming delay while armed. Swapping weapons keeps the bonus. |
| Rope Trick | Adapted | Stationary concealment ends on movement, attacks or casting. Area effects can still hit the caster. |
| Shining Smite | Adapted | Adjacent radiant strike clears concealment. This resolves as a direct attack command. |
| Spider Climb | Redesign | Faster movement and immunity to prone on passable tiles. Cannot traverse a wall. |
| Spike Growth | Complete | A persistent hazard slows moving creatures and damages them on movement pulses. |
| Blink | Adapted | Cancels a direct hostile hit of at least ten damage once per six seconds. Position stays fixed. |
| Erupting Earth | Complete | Blunt blast with area knockdown, translating vertical upheaval into a combat condition. |
| Fly | Redesign | Doubles speed, prevents prone and avoids traps. Native flight or a targeted hop would distinguish it from running. |
| Gaseous Form | Adapted | Mist form has its own vitality and physical defenses, avoids traps and cannot attack or cast. Walls still block it. |
| Haste | Complete | Doubles movement and labor speed and halves aiming and attack recovery while sustained. |
| Lightning Arrow | Adapted | Lightning strikes a target and splashes nearby foes at reduced strength. No projectile or ammunition requirement. |
| Meld into Stone | Adapted | Stone-adjacent concealment and damage protection end upon moving, attacking or casting. The caster stays on the map. |
| Plant Growth | Adapted | Advances healthy non-tree plants by thirty percentage points. No lasting fertility change. |
| Slow | Complete | Applies movement and attack delays to up to six enemies with repeat saves. |
| Speak with Plants | Adapted | Doubles plant work speed for a colony hour. Living plants provide no information. |
| Water Breathing | Adapted | Removes movement costs from shallow water and snow for up to ten allies. Deep water remains impassable. |
| Water Walk | Adapted | Triples movement on passable water terrain for up to ten travelers. Cannot bridge deep water. |
| Control Water | Redesign | Extinguishes fires near visible water. Overlaps Create or Destroy Water and offers no flood or flow control. |
| Fabricate | Adapted | A workbench bill supplies the unlocked recipe and actual ingredients. The caster performs the job with normal skill and instant production. On interruption, the same bill stays charged for one day. |
| Polymorph | Complete | Beast form supplies six scores and limits casting. Unwilling targets can save. |
| Stone Shape | Redesign | Repairs nearby damaged stone structures by up to 250 HP. Cannot reshape walls or carve openings. |
| Stoneskin | Complete | Halves bludgeoning, piercing and slashing damage through the typed resistance system. |
| Animate Objects | Adapted | Five steel become one forge-capable guardian under the construct limit. It shares no traits with other materials. |
| Awaken | Redesign | Teaches all currently eligible training with ordinary decay. Intelligence, communication and new work remain unchanged. |
| Passwall | Adapted | Crosses a short cardinal stretch of rock or ordinary wall and leaves it intact. Other pawns cannot follow. |
| Telekinesis | Adapted | Pulls a drafted or downed ally or moves one eligible loose stack weighing up to 450 kg. No hostile targeting. |
| Disintegrate | Redesign | Strong force damage against one creature. Corpses and equipment stay intact and structures cannot be targeted. |
| Flesh to Stone | Adapted | Restrains, then incapacitates a target with repeat saves. Petrification ends with the spell. |
| Move Earth | Adapted | Converts eligible bare sand and gravel to soil. Existing floors, pollution and occupied cells are protected. |
| Wind Walk | Adapted | Up to eleven travelers move at triple speed and avoid traps until attacking or casting. No world travel bonus. |
| Regenerate | Complete | Can replace one natural missing limb or digit and continue healing injuries while preserving prosthetics. |
| Reverse Gravity | Adapted | Repeated blunt impacts and prone simulate dropping creatures in a two-dimensional combat space. |
| Sequester | Redesign | Hostile targeting, immobilization and direct damage immunity overlap Banishment. No voluntary ally or object storage. |
| Animal Shapes | Redesign | Nearby drafted allies all assume grizzly form. No choice of species or per-recipient transformation. |
| Control Weather | Adapted | Select compatible biome weather for eight hours, with hazards listed separately. Forced weather resumes if its source persists. |
| Earthquake | Complete | Recurring tremors damage structures and creatures, with a save against knockdown. Siege use risks collateral damage. |
| Shapechange | Complete | Repeated form changes preserve mental scores, remaining vitality and duration with a six-second interval. |
| Time Stop | Redesign | Stuns visible hostiles in eighteen cells for six seconds. Allies, projectiles and environmental processes continue. |
| True Polymorph | Adapted | Replaces six scores and appearance for one day. Permanent changes and creature-to-object conversions are absent. |

## Decisions with broad impact

1. Should Counterspell offer a right-click reaction policy based on spell rank, target and friendly-fire risk? A manual cast can miss a faster spell's entire windup.
2. Should Contingency, Glyph of Warding and Symbol share a spell storage system? Decide when to spend slots and materials, who counts as a target and what happens if the caster leaves.
3. Should Fabricate run unlocked recipes at the caster's own crafting quality? Decide whether to require a bench, forbid unique products and respect reserved stock.
4. Should Fly use native flight when available and Jump use a targeted landing? Specify treatment of roofs, walls, deep water and carried pawns.
5. Should Sequester and Imprisonment support release conditions and pause biological processes? Consider bleeding, hunger, pregnancy, aging and quest timers separately.
6. Should the colony be able to choose weather from supported loaded definitions, including dangerous and modded weather? Decide whether quests and forced weather override the cast.
