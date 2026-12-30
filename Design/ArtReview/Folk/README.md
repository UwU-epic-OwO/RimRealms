# Ancestry appearance study

[Custom heads](HeadStudy.png) · [Expressions](Expression.png) · [Adult builds](Build.png) · [Elf and Gnome ears](Ears.png) · [Tail movement](Tail.gif) · [Tiefling lineages](Tiefling.png) · [Overview](Overview.png)

The comparison sheets use local game captures. The previous pilot is the study at 16a5ece. This revision only runs in the disposable study mod. It changes pawn data during generation and on spawn, including when loading the test save.

* High, Wood and Drow Elf ears are shorter. The front roots now sit behind the face and hair. A full hairstyle may leave only the tips visible. The profile keeps a visible ear over the hair with an open inner edge. Gnomes keep their smaller rounded ears.
* The Tiefling tail curls across the front and swings from the base of the spine in back. The map renderer selects among 13 poses over 180 ticks with a different phase per pawn. Portraits, dead pawns and side views use the middle pose. The loop shows two stationary pawns at camera size 6, sampled by advancing the simulation clock.
* Orcs have broad jaws, pointed ears and tusks framing the mouth. Goliaths have angular heads and cheek markings. Both use custom static art and separate head, eye, lid, brow and mouth definitions for NL. The study hides the redundant UNAGI Biotech jaw on the custom Orc head. The simple helmet sits higher to clear the eyes.
* [Adult stature and child control](Stature.png) and [face details](Faces.png) show the rest of the group.

## Adult body choices

| Ancestry | Allowed vanilla adult builds |
| --- | --- |
| All Elves | Thin or standard |
| Orc and Goliath | Hulk |
| Gnome and Halfling | All except Hulk |
| Dwarf | All except Thin |

The study leaves juveniles, other xenotypes and nonstandard meshes alone. On reload the Drow changed from Fat to standard, and the Wood Elf and Gnome changed from Hulk to standard. Both Orcs and the Goliath used Hulk. The child retained the Child body. A fresh generation run without NL also passed the shape checks.

## Live checks

[Ears across mod sets](EarFit.png) · [Horn fit](HornFit.png) · [Face fit](FaceFit.png) · [Rotations](Turns.png) · [Steel helmets](Gear.png) · [Staged expressions](Motion.png) · [UNAGI expressions](MotionStack.png)

RimWorld 1.7.5041 ran with Harmony, Biotech, RimRealms and the study in three disposable profiles. Compare the four map directions at camera size 14 with [animation off](Kin.png), [NL Facial Animation](KinFA.png) and [NL plus Experimentals, UNAGI and its Biotech pack](KinStack.png). All three runs matched on pawn IDs, xenotypes and skin colors. Animation settings and randomly chosen face styles can differ. Portraits use the game cache at zoom 1.75 for heads and 1.03 for bodies. The same pawns switch between original and pilot nodes. The expression sheets stage controller frames with the installed animation mapper. They do not demonstrate natural dialogue.

| Map indices | Left to right |
| --- | --- |
| 0–4 | High Elf, Drow, Wood Elf, Gnome, adult Baseliner |
| 5–9 | Infernal, Abyssal, Chthonic, male Orc, Goliath |
| 10–14 | Aasimar, Dwarf, Halfling, female Orc, eight-year-old Baseliner |

Each profile produced 24 stills and 25 tail samples including the cycle endpoint. The GIF uses the first 24. Both animation profiles logged all five custom controller choices on each of the three custom heads. The static Goliath eyes are darker than the animated eyes. Some hair hides brows and some helmets obscure ear tips or horns. The logs include Steam IPC and shutdown allocation warnings.

Still unverified are walking and distant cached tail movement, independent head turns, natural dialogue and eating, other hair and beard combinations, full helmets, equipment reloads, mixed inheritance, changing ancestry or aging into adulthood, and operation without Biotech.

## Reproduce in isolation

Use PowerShell 7 in STA mode. Run BuildStudy.ps1 with -GameDir pointing to a disposable game copy under Tests/Profile. The local.folk probe changes pawns, clears a test area, saves the initial group and exits automatically. Never load it with a player save.

Run -quicktest with a dedicated -savedatafolder and local.folk last in the load order. Copy the resulting Saves/folk.rws to Saves/autostart.rws in each disposable profile and launch separately. Use study.txt to check IDs. Poses 0 and 1 are the baseline front views in the current study. Poses 2–5 are the new heads facing south, east, north and west. Poses 6–8 are full bodies and 9–11 add helmets. Poses 12–14 exercise animation and 15 restores the original profile. Map frames 0–3 and 4–7 show the four directions at camera sizes 6 and 14. Compare the same pawn IDs against the prior revision for the previous-pilot rows. Frames sway0 through sway24 sample the tail cycle.
