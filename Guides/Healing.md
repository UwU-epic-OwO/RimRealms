# Healing, resurrection and necromancy

[RimRealms](../README.md) / [All guides](README.md)

Compare the treatment options for injuries, illness and death. The final section covers raising and commanding the dead.

[Cleric magic](#cleric-magic) · [Treating conditions](#treating-conditions) · [Bringing allies back](#bringing-allies-back) · [Battle and colony prayers](#battle-and-colony-prayers) · [Wizard necromancy](#wizard-necromancy)

## Cleric magic

[Cleric spellbook and resurrection tiers](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/ClericReturns.png) · [Inline ability points](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/SpendPoints.png)

At Cleric 1, select a pawn and open **Spells**. Use **Spare the Dying** to tend a bleeding wound without erasing the injury. **Healing Word** takes a quarter second from up to 18 cells away. **Cure Wounds** takes 1.5 seconds at touch range and heals four more damage. All three can target wounded enemies, neutrals and allies. The caster needs line of sight. Moving out of range or finishing treatment before release returns the reserved slot.

Healing uses natural injuries, starting with the worst. Add the Wisdom modifier and another 3 for Life Clerics to each listed healing amount, once per patient. Ordinary healing, automatic triage, stabilization and martial self-healing only consider naturally recoverable injury records on present, natural parts. They leave implants, missing parts, scars, diseases and other status effects alone. Heal and Mass Heal also have explicit curative effects, described below. Regenerate can also regrow one unoccupied limb or digit. The spell skips replacements and hidden missing parts under them. Remove an unwanted prosthesis through surgery before regrowing the limb.

| Cleric level | Spell | Effect |
|---|---|---|
| 1 | Spare the Dying | Free. Tend eligible bleeding injuries within 6 cells. |
| 1 | Sacred Flame | Free. Focused radiant beam damage within 24 cells, scaling at character levels 5, 11 and 17. |
| 1 | Healing Word / Cure Wounds | Heal 5 / 9 injury damage. |
| 1 | Bless | Three allies gain +3 shooting and melee ratings for 30 seconds. |
| 3 | Lesser Restoration | Touch to cure one eligible acute condition. |
| 3 | Protection from Poison | Clear food poisoning and toxic buildup, then halve remaining toxin exposure for one colony hour. |
| 3 | Gentle Repose | Pause natural decay and revival deadlines for ten colony days. |
| 5 | Mass Healing Word | Heal 7 damage each on up to six allies within 6 cells of the target. |
| 7 | Death Ward | Negate one external hit of at least 20 damage over six colony hours. |
| 9 | Mass Cure Wounds | Heal 16 each on up to six allies within 6 cells of the target. |
| 9 | Greater Restoration | Touch to remove one natural scar, chronic ailment, hypothermia or heatstroke. |
| 11 | Heal | Heal 40 damage on one ally and clear blood loss and eligible acute conditions. |
| 13 | Regenerate | Regrow one eligible limb or digit, heal 18 damage and heal one per second for 30 seconds. |
| 15 | Holy Aura | Allies within 9 cells of the target at release take half external damage for 30 seconds. |
| 17 | Power Word Heal | Close all eligible injuries on one creature, clear blood loss and end Power Word Stun. |
| 17 | Mass Heal | Heal 55 per eligible ally within 16 cells of the target and clear blood loss and eligible acute conditions. |

Choose cantrips separately in the [Spellbook](Casting.md#spellbook-and-resource-recovery). A first-level Cleric can prepare four leveled spells. Higher prayers become available as you level. Each uses its own rank in the shared slot pool and has a six-second cooldown. Right-click Spare the Dying, Healing Word, Cure Wounds or Heal to enable triage. Cautious covers downed patients and those below 35% health. Balanced adds bleeding and health below 70%. Eager includes any eligible injury. Sacred Flame also supports Auto against engaged enemies and ordered wildlife. Group spells, wards, restoration and regeneration are manual.

## Treating conditions

Use **Spells** and choose a restoration spell. Hover over the patient to preview the treatment. Press **Tab** to cycle if several conditions qualify, then click to cast. Each cast treats the chosen condition only. If the condition resolves during the warmup, the spell releases its reservation.

* **Lesser Restoration** covers Core wound infection, flu, plague, malaria, sleeping sickness, gut worms, muscle parasites, lung rot, food poisoning, toxic buildup, blindness and hearing loss. It includes animal flu and plague. It cannot replace a missing sense organ.
* **Heal** and **Mass Heal** clear those conditions and restore lost blood. Auto triage still requires an injury, so use manual casting for an otherwise unwounded patient. Treat a serious bleed first to prevent more blood loss.
* **Greater Restoration** covers one permanent natural injury, bad back, frailty, cataract, dementia, Alzheimer’s, asthma, heart artery blockage, carcinoma, hypothermia or heatstroke. Biological age stays the same. A condition can develop again, especially in continued heat or cold.
* **Protection from Poison** applies to vanilla toxic resistance. It stacks with equipment by halving remaining exposure and leaves fallout on the map. The spell does not remove unrelated mod effects.

These are RimWorld adaptations. Disease treatment follows the [2014 Basic Rules](https://www.dndbeyond.com/sources/dnd/basic-rules-2014/spells). The poison, sensory and preservation effects draw on the [2024 spell descriptions](https://www.dndbeyond.com/sources/dnd/br-2024/spell-descriptions). The blood-loss, temperature, scar and chronic-condition rules are specific to this mod. Only recognized Core conditions receive these cures.

## Bringing allies back

Select **Spellbook → Death** to compare the four tiers. Cast manually from **Spells** on an exposed same-faction corpse in sight. Bodies in graves or being carried must be placed on the map first. These prayers spend a shared spell slot. They require no serum. A failed eligibility check at release refunds the reservation.

**Gentle Repose** is a rank 2 touch spell in **Death**. A fresh or rotting corpse stays at its current decay level for ten colony days. Time spent preserved does not count toward any revival deadline. Recasting refreshes the duration. Refrigeration alone still counts against the deadline. Preservation never reverses existing decay or resets an expired window. Check the corpse inspector for remaining time and effective age. Gentle Repose blocks Animate Dead, dismisses an existing servant and protects against Anomaly deadlife dust. A ward applied during the three-second cast cancels animation without spending the slot. Voluntary resurrection remains available. Other mods that bypass the vanilla shambler check may still reanimate the body.

| Spell | Cleric level | Cast | Eligible body |
|---|---|---|---|
| Revivify | 5 | 1.5 s | Fresh, dead for at most 60 seconds of simulation time. Range 6 cells. |
| Raise Dead | 9 | 4 s | Fresh, at most 10 colony days old. Touch. |
| Resurrection | 13 | 6 s | Fresh or rotting, at most 60 colony days old. Touch. |
| True Resurrection | 17 | 8 s | Any age, including a skeleton. Touch. |

The first two require viable organs and preserve amputations. The last two can rebuild missing natural parts including a lost brain. All tiers keep installed replacements. The game handles resurrection, including its normal resolution of lethal conditions and effects specifically marked for removal on resurrection. Third-party resurrection callbacks can change that behavior. A destroyed corpse cannot be targeted.

## Battle and colony prayers

The book groups spells under **All**, **Support**, **Combat** and **Death**. Each domain gets one exclusive spell alongside the 29 common Cleric spells. Additional prayers are manual.

| Cleric level | Spell | Effect |
|---|---|---|
| 1 | Guidance | Touch a worker for +25% global work speed for one colony hour. |
| 1 | Guiding Bolt | 50 radiant damage. The next direct hit within 10 seconds deals 50% extra. |
| 1 | Inflict Wounds | 78 necrotic damage at touch range, bypassing armor. |
| 3 | Hold Person | A humanlike foe makes a Wisdom save against paralysis. Concentration, up to 24 seconds. |
| 3 | Silence | Interrupt speech-dependent casts and block them for 12 seconds in a four-cell radius. [Neutral targeting](Casting.md#casting-and-rituals) applies. |
| 3, Life | Prayer of Healing | Heal 11 plus Wisdom modifier and Life bonus on up to six allies. |
| 3, Light | Scorching Light | 51 radiant damage in a three-cell radius. |
| 3, Trickery | Mirror Image | Three images each intercept one direct hit. Lasts 20 seconds. |
| 3, War | Spiritual Weapon | Strike the nearest enemy within eight cells each second for ten seconds. |
| 5 | Spirit Guardians | Deal 10 radiant damage to nearby enemies per second for ten seconds. |
| 5 | Create Food and Water | Place three ordinary simple meals near the caster. |
| 9 | Flame Strike | 59 combined fire and radiant damage in a four-cell radius. |
| 11 | Blade Barrier | A moving barrier cuts nearby enemies for 18 damage per second for ten seconds. Placing the blades away from the caster can also hit allies. |
| 15 | Sunburst | 70 radiant damage and three seconds of stun in an eight-cell radius. |

## Wizard necromancy

[Death spellbook](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Necromancy.png) · [Summoned worker](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Servant.png)

Learn advanced spells in **Spellbook** and cast manually from **Spells**. Wizard and Cleric levels can both unlock the same Gentle Repose page.

| Wizard level | Spells |
|---|---|
| 1 | Chill Touch deals 8 necrotic damage at touch range and suppresses RimRealms wound healing for 6 seconds. False Life grants 16 temporary HP for 30 seconds. |
| 3 | Ray of Enfeeblement halves an enemy’s direct melee damage for up to 12 seconds on a failed Constitution save. Gentle Repose protects a body for ten colony days. |
| 5 | Animate Dead binds a mobile servant for one colony day by default. Vampiric Touch deals 48 necrotic damage and heals recoverable wounds for half the damage dealt. |
| 7 | Blight deals 79 necrotic damage to a flesh target within 18 cells. |

**Animate Dead** takes three seconds at touch range. Choose an exposed humanlike corpse or skeleton. The body remains where it is, with all implants and apparel intact. It still decays and normal corpse reactions still apply to it. A separate thrall appears for one colony day by default. It shares the [servant work priorities](../Design/SummonWork.md), including firefighting and basic tasks. Draft it to fight, select **Equip gear** to give it a weapon or clothing from the ground, or use **Dismiss** to end the binding. The spell also ends if the master dies or leaves the player faction, the body is destroyed or revived, or Gentle Repose is cast on it.

A thrall has no mood or hunger. With Anomaly inactive, it uses guest status under the Ancients internally to stay out of Core’s free-colonist count. It dissolves when defeated, leaving no new corpse, funeral obligation or colonist death. It drops its gear in place. Clean apparel stays clean and tainted gear stays tainted. Successful Cleric revival clears taint from apparel still worn by the returning pawn. Loose equipment is unaffected.

**Damage types** use existing RimWorld injuries where they fit. Radiant attacks use beam wounds and heat armor. Necrotic attacks bypass armor and cause nonbleeding wounds that can be tended and healed. The new damage type applies to Chill Touch, Vampiric Touch, Blight and Inflict Wounds.
