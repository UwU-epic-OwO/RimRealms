# Ancestry attachment study

[Before and after](Overview.png) · [Elf and Gnome ears](Ears.png) · [Tiefling tails and horns](Tiefling.png) · [Orc, Goliath and Aasimar](Faces.png) · [Adult stature and child control](Stature.png)

These are in-game crops from the local test mod. The live mod and the shared build are unchanged. Each alternate attachment is selected by RimRealms xenotype and gene. The original genes still provide their normal effects. Other carriers keep their usual art. Mixed ancestry inheritance needs a separate check before adoption.

* High, Wood and Drow Elves share long, gently lifted ears. Gnomes have shorter, rounded points. Both take their color from the skin. The rear roots pass behind hair.
* Tieflings have curved horns and a skin-tinted tail ending in a notched spade. Compare the three lineages and the long coat in the rear view. The original curl used hair color.
* The two Orcs have smaller ivory tusks beside the lower lip. Goliath cheek bands leave room for the eyes and the forehead has one central mark. The Aasimar ring sits higher with a smaller glint.
* Dwarf and Halfling retain their existing proportions. The last row of each map includes a child for scale. The adult Gnome and Halfling in this sample have different builds.

## Live checks

[Ears across mod sets](EarFit.png) · [Horn fit](HornFit.png) · [Face fit](FaceFit.png) · [Rotations](Turns.png) · [Steel helmets](Gear.png) · [Staged expressions](Motion.png) · [UNAGI expressions](MotionStack.png)

RimWorld 1.7.5041 ran with Harmony, Biotech, RimRealms and the study in three disposable profiles. Compare the four map directions at camera size 14 with [animation off](Kin.png), [NL Facial Animation](KinFA.png) and [NL plus Experimentals, UNAGI and its Biotech pack](KinStack.png). All three runs matched on pawn IDs, xenotypes and skin colors. Animation settings and randomly chosen face styles can differ. Portraits use the game cache at zoom 1.75 for heads and 1.03 for bodies. The same pawns switch between original and pilot nodes. The expression sheets stage controller frames with the installed animation mapper. They do not demonstrate natural dialogue.

| Map indices | Left to right |
| --- | --- |
| 0–4 | High Elf, Drow, Wood Elf, Gnome, adult Baseliner |
| 5–9 | Infernal, Abyssal, Chthonic, male Orc, Goliath |
| 10–14 | Aasimar, Dwarf, Halfling, female Orc, eight-year-old Baseliner |

The unanimated heavy jaw leaves more space below the tusks. Full hair and helmets can hide Gnome ear tips and most of the rear horns. Some fringes cover the eyebrows. No claim of full compatibility yet. Independent head turns, both brow settings, natural talking and eating, full helmets, additional hair and beard styles, equipment reloads, other races with the shared genes, and operation without Biotech remain untested here. All three launches logged a Steam IPC file mapping warning and allocation warnings at shutdown. Each produced the 24 planned captures.

## Reproduce in isolation

Use PowerShell 7 in STA mode. Run BuildStudy.ps1 with -GameDir pointing to a disposable game copy under Tests/Profile. The local.folk probe changes pawns, clears a test area, saves the initial group and exits automatically. Never load it with a player save.

Run -quicktest with a dedicated -savedatafolder and local.folk last in the load order. Copy the resulting Saves/folk.rws to Saves/autostart.rws in each disposable profile and launch separately. Use study.txt to check IDs. Poses 0 and 1 are the original front views. Poses 2–5 are the new heads facing south, east, north and west. Poses 6–8 are full bodies and 9–11 add helmets. Poses 12–14 exercise animation and 15 restores the original profile. Map frames 0–3 and 4–7 show the four directions at camera sizes 6 and 14.
