# Transformations

A transformed pawn keeps its identity, faction, mind, health records and inventory. The active body provides its own sprite, portrait, ability scores, movement profile, natural attacks and vitality. The character sheet shows those scores and the remaining vitality. Origins still shows the original scores. Spend ability points after reverting.

## Choosing a body

Use **Martial → Wild Shape** from Druid 2. Picking a beast consumes one charge. Automatic Wild Shape remembers the last successful choice. Its first choice is a timber wolf or a grizzly once available. Wild Shape lasts one colony hour and needs no concentration. Druid 18 grants Beast Spells during Wild Shape only.

| Form | Druid | Moon | Base vitality |
|---|---:|---:|---:|
| Hare | 2 | 2 | 6 |
| Timber wolf | 2 | 2 | 28 |
| Muffalo | 2 | 2 | 44 |
| Cougar | 4 | 2 | 38 |
| Grizzly | 6 | 3 | 58 |
| Warg | 6 | 3 | 46 |
| Rhinoceros | 8 | 5 | 78 |
| Elephant | 10 | 7 | 90 |
| Megasloth | 12 | 9 | 104 |
| Thrumbo | 16 | 13 | 150 |

Wild Shape adds one vitality per Druid level, or three for Circle of the Moon. Switching to a beast stows the equipped weapon in inventory. The same item returns if still present, usable and the equipment slot is free. A weapon sold, dropped or taken while transformed stays with its new owner. Equipment, implants and apparel remain real items. Ordinary RimWorld effects from the underlying anatomy, gear, genes or health conditions can still apply.

## Spells

All transformations in the spellbook require concentration. The duration is one colony hour unless noted. Use **Revert** for your own form or release the spell in the caster’s Spells tray. Hostile Polymorph cannot be dismissed by its victim.

| Rank | Spell | Rules |
|---|---|---|
| 2 | Alter Self | Take a human guise with 36 vitality and human physical scores. Keep mental scores and training. |
| 3 | Gaseous Form | Touch an ally or yourself. Gain 20 vitality, resistance to physical damage and a movement base of 6.5 cells/s. Avoid traps. No attacks or spells. Vanilla pathfinding still applies. |
| 4 | Polymorph | Replace all six scores with a beast’s. Suspend class actions and class stat bonuses. Enemies make a Wisdom save. |
| 9 | Shapechange | Keep mental scores and training. Change bodies every six seconds. Changing shape cannot increase vitality or extend the original deadline. |
| 9 | True Polymorph | Replace all scores for up to 24 colony hours. Choose a creature, including a human who can use the subject’s training. Hostile creatures make a Wisdom save. Creature targets only. |
| 9 | Power Word Kill | At 100 vitality or less, kill the original creature outright. Otherwise deal 45 base necrotic damage. Death Ward negates one use. Hover over a valid target to preview the result. |

Power Word Kill and Power Word Stun use the current form’s remaining vitality. For an untransformed creature, start with 50 × health scale. Add internal class hit points, including Tough and the Boon of Fortitude. Add the Constitution modifier for each level, with a minimum gain of one point per level. Multiply by RimWorld’s overall health percentage and round up. Constitution does not grant another damage reduction through this calculation.

A level 20 Wizard with Constitution 12 has 152 vitality at full health. Tough raises that to 192. At half health those values fall to 76 and 96. A healthy Wizard with Constitution 10 and no durability feats has 132 vitality. At level 1 that Wizard has 56, up from 50 before training. Unclassed creatures retain 50 × health scale × current health fraction. The preview can change during warmup. The outcome is checked at release.

## Damage and recovery

1. Apply damage defenses and eligible wards. A transformed body absorbs wound damage with its own vitality. Damage can break concentration.
2. At zero vitality, shed the body. Excess damage passes into the next body. Only the remainder reaches the original anatomy.
3. Polymorph can cover Wild Shape. The underlying form keeps its injuries and its timer continues. Other nested transformations are rejected.
4. A real downing from illness, pain, blood loss or excess injury ends all forms. The pawn stays down if the underlying condition warrants it. An outright death leaves the original corpse. Leaving the map ends transformations.

Wounds, diseases and other health effects on the original pawn continue to exist. Changing form never performs a medical cure or replaces a missing body part. The work and combat restrictions cover vanilla systems and RimRealms abilities. Third-party verbs, implants and custom jobs may require individual compatibility checks.

## Modded forms

Search the picker by translated name, race ID, mod title or package ID. The list shows the source mod, ability scores, speed, vitality and any required Druid level. Core reads installed animal definitions once. Compatible ordinary modded animals can appear without Bestiary or a patch. Turn on **Limit modded forms to mapped creatures** under world creature settings for built-in choices, creature mappings and explicit form profiles only.

Wild Shape, Animal Shapes and Polymorph require beasts. Shapechange and True Polymorph can also use compatible mapped monsters, including dragons. For example, the Alpha Animals Forsaken Behemoth gains fire breath with a six-second shared cooldown. The Menagerie Faerie Dragon grants no fire attack. Borrowing a form never runs the original animal’s AI, reproduction, loot or training components. The sheet identifies the borrowed anatomy, while wounds and implants remain on the original body. Borrowed limbs have no independent injury records.

Core checks for an adult graphic, body, movement and usable natural attacks. It skips conflicting mappings, opt-outs and RimRealms summons. Unmapped species use RimWorld’s animal classification, so a fantastical animal may count as a beast until mapped. Exclude specific race IDs in settings if necessary. The form stores both the source package and race ID. A missing or changed provider ends the invalid form on spawn and restores any valid underlying Wild Shape. This protects the transformation record only. Removing a mod that also owns actual pawns or items can still break a save.

### Borrowed powers

The picker lists powers before you commit to a ninth-rank form. Search for a creature, mod or power, or hover over a row to see the source and full list. Use a selected pawn’s commands to activate powers. Attacks and euphoric haze share a six-second cooldown across bodies. Flight shares the six-second movement cooldown with other leaps. A single point of remaining vitality is enough to use a power. Casting, stun, pacifism, sight, movement and other ordinary restrictions still apply where relevant.

| Form | What you gain |
|---|---|
| Skywyrms | Elemental breath and 15-cell outdoor flight |
| Faerie Dragon | 12-cell outdoor flight and Menagerie’s own euphoric haze. It lifts a nearby colonist’s mood at the cost of movement, manipulation and aim speed. |
| Beholder, Spectator | A paralyzing ray or fear ray respectively |
| Basilisk, Medusa | A gaze that temporarily restrains a living target |
| Displacer Beast | Blur visuals and the same evasion bonus. The two effects cannot double the bonus. |
| Rust Monster | Temporarily disable a mechanoid or metal-equipped foe. Gear survives intact. |
| Owlbear, Flumph, Annihilator | A close-range rend, acid lash or force attack respectively |
| Gibbering Mouther | A babble that can stun nearby enemies |
| Forsaken Behemoth, Engorged Tentacular Aberration, Unblinking Eye | Regeneration of borrowed vitality only. The Behemoth also breathes fire. The Eye can fly 8 cells and use a heat gaze. |
| Green Goo, Red Goo, Mantrap | Venom spit, a piercing venom barb or acid spit respectively |
| Aurora Sylph | 8-cell outdoor flight |

Regeneration stops at the vitality you had on entering that body. Switching from a wounded hare to a Behemoth cannot heal the earlier wound. Returning to the original body never transfers this healing. For older saves without the new ceiling, a loaded Shapechange starts from its saved remaining vitality.

## Adding creatures

A future monster can call `pawn.GetComp<OriginComp>().AssumeInnateForm("Human", durationTicks)` and `DismissForm()`. The caller controls costs and AI. An innate human guise supplies the speech and gestures needed by an otherwise nonhuman caster. It does not teach spells or assign a class.

An animal ThingDef with adult graphics and natural melee tools can opt into the selection menu. Add a mod extension under its existing `modExtensions` list, for example

```xml
<li Class="RimDND.FormProfile">
  <vitality>130</vitality>
  <wildRank>0</wildRank>
  <beast>false</beast>
  <canCast>true</canCast>
  <scores><li>22</li><li>12</li><li>19</li><li>16</li><li>14</li><li>18</li></scores>
</li>
```

Scores are STR, DEX, CON, INT, WIS and CHA. Omit them to use the species template. Set beast to false to restrict the form to Shapechange, True Polymorph and innate use. A wildRank of zero excludes the form from Wild Shape. The canCast flag supplies spell components for innate forms and Shapechange. Polymorph into an animal always blocks casting.

Without an explicit form profile, Core estimates the Druid level from the higher of combat power divided by 30 and twice the adult health scale, rounded up and bounded to levels 2–20. Base vitality is 26 times health scale plus 12% of combat power, rounded and bounded to 6–240. These estimates cap health scale at 8 and combat power at 1,000. A CreatureProfileDef can specify `formBreath` as Fire, Cold, Lightning or Poison for ninth-rank transformations. Set `formFlight` to an outdoor flight range in cells (maximum 30). Use `denyForms` to exclude a mapped creature.
