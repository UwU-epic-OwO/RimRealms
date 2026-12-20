# Divination audit

This source review includes the first prophecy pass. See [Divinations](../Source/Divinations.cs), [Prophecy](../Source/Prophecy.cs), [BoonSpells](../Source/BoonSpells.cs), [UtilitySpells](../Source/UtilitySpells.cs), [UtilityGround](../Source/UtilityGround.cs), [FeatEffects](../Source/FeatEffects.cs), [StrikeSpells](../Source/StrikeSpells.cs) and [DivineCombat](../Source/DivineCombat.cs).

## Divination

| Spell | Status | Current effect and assessment |
| --- | --- | --- |
| Guidance | Adapted | Adds 25% global work speed for one hour. Most useful for long jobs. |
| True Strike | Adapted | Adds radiant damage to the next weapon hit. It can guide another pawn. |
| Comprehend Languages | Adapted | Doubles reading speed and boosts research. A workable translation for a game with little language simulation. |
| Detect Evil and Good | Deferred | Identifies summoned and undead creatures. Species tags will allow detection of other supernatural creatures regardless of faction. |
| Detect Magic | Adapted | Marks transformed, concentrating and enchanted pawns. Expand to magical objects, structures and traps. |
| Detect Poison and Disease | Adapted | Finds toxic buildup, food poisoning and immunizable conditions on nearby pawns. Review modded pathogen tags. |
| Identify | Redesign | Reports existing item stats. Reveal hidden enchantments, charges and curses when those exist. |
| Speak with Animals | Redesign | Increases taming and training success. Consider letting animals report danger or lead other animals. |
| Augury | Adapted | A one-day omen weighs scheduled dangers and trade. Retains the local trap, fire and enemy reading. Empty queues yield uncertainty. |
| Detect Thoughts | Adapted | Shows mood and the lowest-rated memory. Mind Blank and anti-divination cover exclude the subject. Consider prisoner information. |
| Find Traps | Complete | Marks actual traps near the target without giving away their positions while aiming. |
| Locate Animals or Plants | Complete | Groups known species and locates the nearest specimen relative to the chosen point. |
| Locate Object | Complete | Locates loose item stacks and totals them. Excludes held and unexplored objects. |
| Mind Spike | Adapted | Psychic damage and a reveal on a failed save. Continuous tracking would better distinguish it. |
| See Invisibility | Adapted | Bypasses concealment for personal targeting. Review other mods’ invisibility mechanics. |
| Clairvoyance | Complete | Reports local creatures, equipment and jobs through walls in explored areas. |
| Sending | Redesign | Reassures a visible ally. Connect it to remote caravans and faction diplomacy. |
| Tongues | Adapted | Improves negotiation and social impact for a colony hour. |
| Arcane Eye | Adapted | Scans creatures, hazards and traps in explored cells. A moving scout could reveal unknown areas. |
| Divination | Adapted | Seven days of map-specific queued events, supported storyteller cycles and a local force comparison. Dynamic events may arrive without notice. |
| Locate Creature | Complete | Select a species and individual to visit, respecting concealment. |
| Commune | Complete | Choose three of five questions about the coming week. Colony health and mood remain available separately. |
| Commune with Nature | Redesign | Reports biome, temperature, wildlife and mature plants. Add weather risk and useful world resources. |
| Contact Other Plane | Adapted | Provides available scheduled faction, points and arrival details and ranks current foes. Risk and cost remain open. |
| Legend Lore | Redesign | Reports identity, age, faction, vocation and class. Add personal history and artifact provenance. |
| Scrying | Redesign | Inspects known map creatures through a sensor. Needs a way to seek remote targets. |
| Telepathic Bond | Adapted | Shares mood among linked allies on one map. Consider remote communication with caravans. |
| Find the Path | Adapted | Suppresses trap spring chance and improves speed for a party. Add world routing once travel work resumes. |
| True Seeing | Complete | Sees through disguises and repeatedly reveals concealed creatures and forms. Integrate future creature tags. |
| Foresight | Complete | Bonuses to saves, accuracy and resistance plus advance warnings for queued threats during the effect. |
