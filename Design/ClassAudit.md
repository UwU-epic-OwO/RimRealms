# RimRealms · Class and feat audit

[Open the questionnaire locally](Questionnaire.html) · [Read all 79 decisions on GitHub](Decisions.md) · [Look up a level or value](../CLASS_GUIDE.md)

## How to use this review

Start with **decisions 1–7**. The first six describe shared rules and the seventh sets the next implementation priority. The other chapters can wait. A is my recommendation for each question. No answer is assumed. Download the HTML and open it in a browser to use the controls. Export a text file before moving the page or changing browsers.

All twelve base classes and their 48 paths have progression entries. A level can pass the progression test while its intended command, trigger or choice is still missing. The linked tables distinguish implemented behavior from remaining gaps. They compare class features with the [2024 character classes](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes). Spell lists, spell balance and new spells are outside this pass. Class features can still affect a weapon hit, a saving throw or a resource shared with casting.

| Class | Decisions | What to inspect first |
| --- | --- | --- |
| [Barbarian](#barbarian) | 8–12 | Alternative work specialties, control and survival |
| [Bard](AuditArcane.md#bard) | 13–17 | Countercharm, Inspiration recovery and College riders |
| [Cleric](AuditDivine.md#cleric) | 18–22 | Channel powers, domain reactions and order choices |
| [Druid](AuditDivine.md#druid) | 23–27 | Sea and Stars activations, form overlap and order choices |
| [Fighter](AuditMartial.md#fighter) | 28–32 | Champion triggers, the second style and psionic dice |
| [Monk](AuditMartial.md#monk) | 33–37 | Shared armor rule, Focus, healing and the two stat-only paths |
| [Paladin](AuditDivine.md#paladin) | 38–42 | Oath powers, rescue priority and equipment |
| [Ranger](AuditDivine.md#ranger) | 43–47 | One active Beast Master bond with commands and revival |
| [Rogue](AuditMartial.md#rogue) | 48–53 | Cunning Strike choices, item actions and psychic blades |
| [Sorcerer](AuditArcane.md#sorcerer) | 54–58 | Failed-save reactions, ancestry and surge risk |
| [Warlock](AuditArcane.md#warlock) | 59–63 | Invocation choices, Archfey mitigation and companion checks |
| [Wizard](AuditArcane.md#wizard) | 64–68 | Stored dice, school interactions and tangible illusions |
| [Feats and styles](#feats-and-styles) | 69–79 | Starting feats, medical care, expertise, styles and boons |

**Shared systems.** Psionic dice, shared conditions and Beast Master companions are implemented. Continue the class reviews using these systems. Keep the [original conversion plan](ClassActions.md) for the long-term concepts. Wizard received review only. Barbarian retains its earlier path implementation and now shares a non-stacking defense calculation with Monk.

## Barbarian

See [martial progression](../Source/Characters/Progression/Martial.cs), [Rage and mastery](../Source/Characters/Features/Barbarian.cs), [path actions](../Source/Characters/Features/BarbarianPaths.cs) and [defense](../Source/Characters/Features/HeroPowers.cs). The [class guide](../CLASS_GUIDE.md) lists values at each level. Choices at 4, 8, 12, 16 and 19 follow shared progression.

| Path | What works | Gaps and tradeoffs |
| --- | --- | --- |
| Base | 1 Rage, unrestricted mastery selection and conditional Unarmored Defense. 2 Danger Sense and Reckless Attack. 5 Extra Attack and speed. 7 Pounce. 9/13/17 selectable Brutal Strike effects. 11 escalating Constitution save on downing. 15 Rage extension and recovery. 18 Strength save floor. 20 actual STR and CON gains. | 3 Primal Knowledge and parts of 18 give overlapping work bonuses. 7 Feral Instinct uses stagger recovery. Combat detection at 15 uses 15 quiet seconds while Bard and Monk use 60. |
| Berserker | 3 Frenzy on a melee hit, 6 mental and stagger protection, 10 retaliation and 14 a Wisdom save on Rage entry. | The save bonus is broad. Intimidation now causes a short retreat. Mindless Rage protects against fear and charm. Retaliation deals fixed blunt damage. |
| Wild Heart | 3 animal handling and spirit choice, 6 an aspect, 10 a Rage-triggered animal heal and 14 another spirit. | Handling and healing stand in for communication with animals. Decide when the player can change the selected spirits. |
| World Tree | 3 temporary HP at Rage start, 6 enemy pull with restraint, 10 prone and 14 short teleport. | Battering Roots uses prone in place of increased reach. Travel currently takes no passengers. |
| Zealot | 3 radiant hit and self-heal charges, 6 failed-save rescue, 10 nearby classed ally support, 14 heavy-hit protection. | The capstone can trigger well before a lethal attack. Presence excludes ordinary allies. |

Clothing, helmets and shield belts remain valid. Torso armor disables Unarmored Defense. A multiclass pawn takes the better of DEX with CON or DEX with WIS once. The capstone score adjustments and allocation limits are separate. Neither changes a pawn’s original backstory.

## Feats and styles

The [feat review](FeatReview.md) supersedes the original gap inventory. The current [catalog](../CLASS_GUIDE.md#feats-and-epic-boons) includes 54 named feats, 12 epic boons, 10 fighting styles and the separate ability improvement. Origin choices, restricted increases, training grants and free retraining are implemented.

## Verification boundaries

[Progression tests](../Tests/Progression.ps1) cover rank validity, multiclass orders, migration, choices and points. The live game probes sample [martial](../Tests/MartialReviewChecks.cs), [divine](../Tests/DivineReviewChecks.cs), [arcane](../Tests/ArcaneReviewChecks.cs) and [recovery](../Tests/RecoveryFeatChecks.cs) mechanics. The isolated choice save verifies training, a restricted increase and style grants after reload. [Choice tests](../Tests/Choices.ps1) cover each feat, boon and origin selection. These checks do not simulate every combat interaction, third-party mod, body type or enemy AI policy.
