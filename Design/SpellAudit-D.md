# Divination audit

This source review covers prophecy, scouting and communication. See [Divinations](../Source/Spells/Utility/Divinations.cs), [Prophecy](../Source/Spells/Utility/Prophecy.cs), [BoonSpells](../Source/Spells/Effects/BoonSpells.cs), [UtilitySpells](../Source/Spells/Utility/UtilitySpells.cs), [UtilityGround](../Source/Spells/Utility/UtilityGround.cs), [FeatEffects](../Source/Characters/Features/FeatEffects.cs), [StrikeSpells](../Source/Spells/Effects/StrikeSpells.cs) and [DivineCombat](../Source/Spells/Effects/DivineCombat.cs).

## Divination

| Spell | Status | Current effect and assessment |
| --- | --- | --- |
| Guidance | Adapted | Adds 25% global work speed for one hour. Most useful for long jobs. |
| True Strike | Adapted | Adds radiant damage to the next weapon hit. It can guide another pawn. |
| Comprehend Languages | Adapted | Doubles reading speed and boosts research. A workable translation for a game with little language simulation. |
| Detect Evil and Good | Adapted | Identifies summoned creatures, Aberrations, Celestials, Elementals, Fey, Fiends and Undead of any faction through shared creature tags. |
| Detect Magic | Adapted | Marks transformed, concentrating and enchanted pawns. Expand to magical objects, structures and traps. |
| Detect Poison and Disease | Adapted | Finds toxic buildup, food poisoning and immunizable conditions on nearby pawns. Review modded pathogen tags. |
| Identify | Adapted | Read object condition, value, provenance, bonds, persona traits, charges, fuel and food contamination where applicable. |
| Speak with Animals | Adapted | Improves taming and training. Ask a nearby animal about visible threats or food. |
| Beast Sense | Adapted | A concentration link lets a tame Beast report the closest visible enemy every six seconds. A tray command takes the camera to the scout. |
| Augury | Adapted | A one-day omen weighs scheduled dangers and trade. Retains the local trap, fire and enemy reading. Empty queues yield uncertainty. |
| Detect Thoughts | Complete | Read mood and a painful memory, uncover metalhorror infection and question prisoners for personal facts and possible site leads. |
| Find Traps | Complete | Marks actual traps near the target without giving away their positions while aiming. |
| Locate Animals or Plants | Complete | Groups known species and locates the nearest specimen relative to the chosen point. |
| Locate Object | Complete | Locates loose item stacks and totals them. Excludes held and unexplored objects. |
| Mind Spike | Adapted | Psychic damage and a reveal on a failed save. Continuous tracking would better distinguish it. |
| See Invisibility | Adapted | Bypasses concealment for personal targeting. Review other mods’ invisibility mechanics. |
| Clairvoyance | Complete | Reports local creatures, equipment and jobs through walls in explored areas. |
| Sending | Adapted | Reassure a local ally, check on a remote caravan or contact eligible factions through vanilla diplomacy. |
| Tongues | Adapted | Improves negotiation and social impact for a colony hour. |
| Arcane Eye | Complete | Reveal fog, creatures, traps and fires within twelve cells of a chosen point up to 36 cells away, even through walls. |
| Divination | Adapted | Seven days of map-specific queued events, supported storyteller cycles and a local force comparison. Dynamic events may arrive without notice. |
| Locate Creature | Complete | Select a species and individual to visit, respecting concealment. |
| Commune | Complete | Choose three of five questions about the coming week. Colony health and mood remain available separately. |
| Commune with Nature | Adapted | Survey weather, biome, wildlife and mature plants. Locate exposed ore deposits and geothermal vents. |
| Contact Other Plane | Adapted | Provides available scheduled faction, points and arrival details and ranks current foes. Psychic fatigue on a failed Intelligence save remains pending. |
| Legend Lore | Adapted | Read a living or dead subject's backstories, skills and recorded deeds. Trace item provenance and persona traits. |
| Scrying | Deferred | Seek explored subjects across loaded maps on the same layer. Hostile targets get a Wisdom save. Tactical previews of unloaded settlements still need safe temporary maps. |
| Telepathic Bond | Adapted | Shares mood among linked allies on one map. Consider remote communication with caravans. |
| Find the Path | Adapted | Suppresses trap spring chance and improves speed for a party. Add world routing once travel work resumes. |
| True Seeing | Complete | Sees through disguises and repeatedly reveals concealed creatures and forms. Integrate future creature tags. |
| Foresight | Complete | Bonuses to saves, accuracy and resistance plus advance warnings for queued threats during the effect. |

## Implementation notes

Temporary settlement previews remain pending for Scrying. Faction communication uses ordinary diplomacy, and caravan contacts report on existing travelers.

See [OracleLore](../Source/Spells/Utility/OracleLore.cs), [Sending](../Source/Spells/Utility/Sending.cs) and the [spell decisions](SpellDecisions.md).
