# Spell and ability menu checks

Bundle this pass with the [subclass expansion](SubclassBacklog.md). Keep Steam and the public ZIPs on v0.2.2 until the combined update is ready.

## Player checks

These checks exercise actual mouse input in an isolated RimWorld 1.7 colony with Harmony, Vanilla Expanded Framework, Camera+, Facial Animation, Pumpkin’s hair and Show Me Your Hands.

| Layout | Interaction | Result observed |
| --- | --- | --- |
| English, 1280 × 720 | Filter to R1, right-click Magic Missile, open Cast at rank, click R9 at the bottom edge, cancel | Both automation and rank selection appeared. R9 opened targeting and Escape returned to the same filter. |
| English | Open Creation without components, inspect each disabled rank, press Escape | All five three-line explanations fit. The underlying tray stayed open. |
| English | Right-click Cloud of Daggers on a nonviolent Sorcerer | Metamagic, the rank choice and the casting restriction appeared separately. |
| English | Select Topple at the right edge of the Weapon Mastery row | The Fighter's displayed selection changed immediately. |
| Simplified Chinese, 1152 × 720 | Filter to R5, right-click Creation, select R5, click a locked material, then an available material | Rank buttons stayed put. The locked row stayed open. Marble blocks started ground targeting. Escape preserved R5. |
| Simplified Chinese | Click R9, Wish, object, T-shirt, material, scroll, select elephant leather | The menu remained inside the screen. The item catalogue stayed open and displayed the new material. |

The Chinese session exposed untranslated material, quality, count and free-cast labels. A second run at 1152 × 720 confirmed the corrected labels in Wish and the spell tray. A scrollable test menu with 38 deliberately long Chinese options wrapped each label inside its own row.

## Subclass gameplay pass

In an isolated English colony at 1280 × 720, the Wizard list scrolled to Bladesinger. Clicking near the right edge of its wrapped description selected it. The level-six forecast showed Extra Attack and Spellweaving separately. Confirming level three returned to the colony.

The Arcane Archer accepted a click at the far right of Warding Shot’s wrapped second line. The tray immediately showed the new shot. Switching pawns closed the prior tray. Selecting Fire on a Transmuter changed the stone’s displayed benefit. A level-16 Arcana Cleric advanced with Chain Lightning, Delayed Blast Fireball, Clone and Foresight, with confirmation enabled after the fourth choice.

The first pass exposed stale values in expanded trays and a misleading “No choices required” prompt. A second pass at 1152 × 720 in Simplified Chinese verified the four-spell prompt, translated proficiency paragraphs, selected shot marker and level-20 Arcane Shot numbers. These checks cover representative menus only.

At 125% UI scale on a 1536 × 816 display (1229 × 653 logical pixels), the learning helper covered the close controls on both the planner and expanded combat tray. The layout now skips that overlay while either window occupies the helper area. Simplified Chinese captures confirmed that the planner, expanded tray and all seven Arcane Shot rows fit, and the helper returned after both windows closed. This was a rendering check. The mouse tests above used the earlier scale.

## Repeat before publishing

- Run the smoke build and the menu coverage probe on a free, idle colonist. The probe builds every subclass, enumerates command and spell IDs and opens each distinct rank menu. It does not cast every spell or test the validity of every possible target.
- Test a Sorcerer with Metamagic, rank and automation on the same spell. Check Reserve last, a ritual and an upcast after spending the last slot.
- Test passenger movement while targeting Dimension Door and Teleport. Check that a caster never spends a slot on an abandoned selection.
- Test long modded names, search and keyboard cancellation in the spellbook, summons and Wish. Check UI scaling and the smallest supported viewport.
- For each new subclass, exercise both enabled and disabled actions, all nested menus and the ability to stop ongoing effects. Record any unique interactions here.
