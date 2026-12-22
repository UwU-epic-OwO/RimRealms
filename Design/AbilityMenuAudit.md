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

## Repeat before publishing

- Run the smoke build and the menu coverage probe on a free, idle colonist. The probe builds every subclass, enumerates command and spell IDs and opens each distinct rank menu. It does not cast every spell or test the validity of every possible target.
- Test a Sorcerer with Metamagic, rank and automation on the same spell. Check Reserve last, a ritual and an upcast after spending the last slot.
- Test passenger movement while targeting Dimension Door and Teleport. Check that a caster never spends a slot on an abandoned selection.
- Test long modded names, search and keyboard cancellation in the spellbook, summons and Wish. Check UI scaling and the smallest supported viewport.
- For each new subclass, exercise both enabled and disabled actions, all nested menus and the ability to stop ongoing effects. Record any unique interactions here.
