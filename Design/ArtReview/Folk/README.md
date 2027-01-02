# Ancestry appearance study

## Static eyes

[Native and custom lashes](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/LashReference.png) · [Gray eyes and single-eye implants](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/SpecialEyes.png)

The first two columns in the lash sheet use the native male and female eye shapes on Tieflings. Match the short outer lashes in front and profile. Native gray eyes remain visible on the Aasimar. Custom static overlays sit at 53 below gene eyes at 54 and bionics at 56. The separate NL and UNAGI textures are unchanged.

Run the standard, forge and Dragonborn galleries with Biotech and without Facial Animation. After the usual captures the probes fit one BionicEye to the adults in memory. Compare poses 2 and 3 with implant0 through implant2 (south, east, west), and Dragonborn frame 151 with implant.png. Check the near eye covers the dot and the far eye disappears in profile. The custom offsets in StudyEyeFit.cs are for these adult static heads. Other implants and animated prosthetics need separate checks.

Earlier plain-dot studies for comparison include [humanoids](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/DotKin.png), [Dwarves, Orc and Goliath](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/DotHeads.png) and [Goblin, Kobold and Dragonborn](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/DotScales.png).

## Gnome, Halfling, Aasimar and Tiefling

[Face and profile](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/KinLight.png) compares the starting UNAGI gallery (pose 0) with the staged heads (poses 2–3), NL and static. [Stature and expressions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/KinSize.png) adds the human child control in row three. The Gnome uses a standard adult body in the gallery. The Halfling keeps the saved fuller body. Only the head controller changes on the two small adults. The Aasimar keeps Eyes_Gray with a silver tint on the animated iris and small gold accents under the eyes.

[Horn studies](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/KinHorns.png) shows the prior pilot followed by the new front, side, rear and helmet views. Slots 5–7 model the upright, curled and swept designs. This assignment is only for comparison. The earlier run can have different face choices. Horns are drawn over the steel helmet in front. Closed helmets, additional hairs, natural dialogue and a player selection mechanism remain untested.

Run CheckKin.ps1 with -Static, -NL and -Unagi pointing at the three standard gallery profiles after the game exits. Use the same save. Check ear roots, gaze, cheek accents and the horn silhouette visually as well. See [painting notes](../Painting.md).

[Curved shadows and beard sections](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/EdgeStudy.png) · [Orcs, Goliaths, Goblins and Kobolds](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/EdgeFolk.png) · [Animation profiles](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/EdgeAnimation.png)

Read the first two sheets from left to right as early hard edges, diffuse shading, revised front and revised profile. Use curved edges to describe the turn of the jaw. Keep the shadow under the nose compact and separate the beard locks with tapered dark strokes. Reserve soft color for local accents. These are Biotech portrait captures from poses 2 and 3 and Dragonborn frame 151. The animation sheet uses the current art in static, NL and UNAGI profiles. Expressions can differ between runs.

[Dwarf, Duergar, Goblin and Kobold revisions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/BrushDwarf.png) · [Orc and Goliath revisions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/BrushLarge.png) · [Staged expressions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/BrushMotion.png)

The previous diffuse study used the creature brush helpers through PortraitPaint.ps1 to feather cheek and jaw shadows. The Kobold has horns only. The old forked fins read as Goblin ears. Compare poses 2 and 3 from the same save, then check poses 12 and 13 for blinking and mouth movement.

[Dwarves and Duergar](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Dwarves.png) · [Goblins and Kobolds](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Caverns.png) · [Expressions and helmets](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/DeepMotion.png) · [Map](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/DeepMap.png)

## Dwarf, Goblin and Kobold study

Build the disposable mod as below. Create an empty forge.txt in a fresh test save-data folder before quicktest and in every comparison folder before loading the resulting folk.rws. Keep the standard and forge groups in separate profiles. Run CheckForge.ps1 with -Static, -NL and -Unagi pointing to the three profile folders to compare pawn IDs, capture sets, errors and controller choices. Inspect the pictures for alignment and tint as well. The preview sets the eye controller tint to white because each iris already has its own color. The static and animated heads need different XML filenames in their respective Def folders. Poses 0 and 1 show the starting heads with staged hair and skin colors. At frame 120 the probe assigns the trial heads to the nine subjects, suppresses Brow_Heavy only for those preview subjects and switches the five NL controllers where present. The probe does not save those choices. A duplicate relative path across load folders previously hid the static heads when NL was active.

Slots 3, 11 and 12 are Dwarves. Slots 4 and 14 are Dwarves with a staged Duergar palette, without a new xenotype or origin choice. Slots 9 and 10 are Goblins, 8 and 13 Kobolds. Metal bands and beards are drawn attachments for the male samples in slots 11 and 14. Other beard styles, automatic appearance selection, children, mixed ancestry, natural speech, full helmets and saves after adoption need separate testing. All sexes currently share their ancestry's facial drawing. The gallery uses the original genes and the installed Biotech expansion.

## Earlier Elf study

[Front ear outline](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/ElfJoin.png) · [Wood Elf close-up, previous, two pixels and about four pixels](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/ElfJoinDetail.png)

[UNAGI ear comparison](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/ElfRoots.png) · [Base NL comparison](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/ElfFit.png) · [All profiles](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/ElfProfile.png) · [Static width and rotations](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/ElfAngles.png) · [Expressions and helmet](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/ElfMotion.png)

All Elves in the pilot use the same original pointed ears. The front rim follows the cheek about four portrait pixels farther out than the previous closed outline. The lower corner moves a little less to stay on the jaw. The tip and other rotations are unchanged. ElfJoin compares three placements using the same static heads. The tip is shorter than the previous RimRealms ear. Gnomes retain their own shorter ears. No Workshop textures are bundled.

UNAGI supplies HeadNormal_NoEar. The installed 1.7 versions of NL and Experimentals provide Normal, Pointy and Square with human ears, so the study supplies StudyElfEarless as a neutral base when NL runs without UNAGI. Both choices use one head contour for the Elves in that setup. The texture loader restores the saved head choice immediately afterwards. Eyes, brows and mouths stay with the active face pack. Without NL the ordinary static head stays in use.

Run CheckEars.ps1 with the same -GameDir after building to compare both sides of the generated textures against the installed add-on. Every reference pixel with alpha at least 180 must have study alpha at least 128 at the corresponding location. For the front roots, the test samples eight texture pixels outward to reflect the intended cheek clearance. It also checks the inner edge at three heights to catch inward drift. On the front texture the check also looks for dark ink along both roots, since skin-colored gaps pass the alpha test. Inspect portraits separately for seams, hair and brow overlap. West mirrors east.

[Orc and Goliath pairs](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/FacesPair.png) · [Earlier UNAGI head comparison](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Earless.png) · [Earlier expressions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/GraceMotion.png) · [Earlier map rotations](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/GraceStack.png)

These pilot captures use a fresh group with a bald female Goliath in slot 4 in place of the previous adult Baseliner. The same save runs without Facial Animation, with NL and with the UNAGI stack. Male and female Orcs and Goliaths now share the same eyes, mouths and facial planes within each ancestry. Female heads have slightly narrower jaws, lighter brows and a small change to the upper lid. Female Orc tusks are a little shorter. The head textures follow NL's Male and Female folders. The static portraits use separate head definitions.

ElfRoots and ElfFit compare the same three pawns in each run before and after switching both the ears and the head. Face styles may vary between runs. The five setups are NL, NL with Experimentals, UNAGI with and without its Biotech pack, and no animation. Expect three Elf entries followed by one Gnome entry in the ears log.

The Beautiful gene change lives in the Biotech ancestry definitions. The extra two points of metabolic cost are covered by ancestral metabolism IV in place of II. Two fresh groups each generated High, Drow and Wood Elves with beauty +2 and neutral metabolism. The probe checks active genes and metabolism before saving. No existing pawn genomes are rewritten. Use a freshly generated study group for this revision.

## Earlier comparison at 0fcbd43

[Custom heads](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/HeadStudy.png) · [Expressions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Expression.png) · [Adult builds](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Build.png) · [Elf and Gnome ears](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Ears.png) · [Tail movement](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Tail.gif) · [Tiefling lineages](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Tiefling.png) · [Overview](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Overview.png)

The comparison sheets use local game captures. The previous pilot is the study at 16a5ece. The visual study only runs in the disposable study mod. It changes pawn data during generation and on spawn, including when loading the test save.

* High, Wood and Drow Elf ears are shorter. The front roots now sit behind the face and hair. A full hairstyle may leave only the tips visible. The profile keeps a visible ear over the hair with an open inner edge. Gnomes keep their smaller rounded ears.
* The Tiefling tail curls across the front and swings from the base of the spine in back. The map renderer selects among 13 poses over 180 ticks with a different phase per pawn. Portraits, dead pawns and side views use the middle pose. The loop shows two stationary pawns at camera size 6, sampled by advancing the simulation clock.
* Orcs have broad jaws, pointed ears and tusks framing the mouth. Goliaths have angular heads and cheek markings. Both use custom static art and separate head, eye, lid, brow and mouth definitions for NL. The study hides the redundant UNAGI Biotech jaw on the custom Orc head. The simple helmet sits higher to clear the eyes.
* [Adult stature and child control](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Stature.png) and [face details](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Faces.png) show the rest of the group.

## Adult body choices

| Ancestry | Allowed vanilla adult builds |
| --- | --- |
| All Elves | Thin or standard |
| Orc and Goliath | Hulk |
| Gnome and Halfling | All except Hulk |
| Dwarf | All except Thin |

The study leaves juveniles, other xenotypes and nonstandard meshes alone. On reload the Drow changed from Fat to standard, and the Wood Elf and Gnome changed from Hulk to standard. Both Orcs and the Goliath used Hulk. The child retained the Child body. A fresh generation run without NL also passed the shape checks.

## Live checks

[Ears across mod sets](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/EarFit.png) · [Horn fit](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/HornFit.png) · [Face fit](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/FaceFit.png) · [Rotations](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Turns.png) · [Steel helmets](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Gear.png) · [Staged expressions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Motion.png) · [UNAGI expressions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/MotionStack.png)

RimWorld 1.7.5041 ran with Harmony, Biotech, RimRealms and the study in three disposable profiles. Compare the four map directions at camera size 14 with [animation off](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/Kin.png), [NL Facial Animation](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/KinFA.png) and [NL plus Experimentals, UNAGI and its Biotech pack](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/KinStack.png). All three runs matched on pawn IDs, xenotypes and skin colors. Animation settings and randomly chosen face styles can differ. Portraits use the game cache at zoom 1.75 for heads and 1.03 for bodies. The same pawns switch between original and pilot nodes. The expression sheets stage controller frames with the installed animation mapper. They do not demonstrate natural dialogue.

| Map indices | Left to right |
| --- | --- |
| 0–4 | High Elf, Drow, Wood Elf, Gnome, adult Baseliner |
| 5–9 | Infernal, Abyssal, Chthonic, male Orc, Goliath |
| 10–14 | Aasimar, Dwarf, Halfling, female Orc, eight-year-old Baseliner |

Each profile produced 24 stills and 25 tail samples including the cycle endpoint. The GIF uses the first 24. Both animation profiles logged all five custom controller choices on each of the three custom heads. The static Goliath eyes are darker than the animated eyes. Some hair hides brows and some helmets obscure ear tips or horns. The logs include Steam IPC and shutdown allocation warnings.

Still unverified are walking and distant cached tail movement, independent head turns, natural dialogue and eating, other hair and beard combinations, full helmets, equipment reloads, mixed inheritance, changing ancestry or aging into adulthood, and operation without Biotech.

## Reproduce the current study in isolation

Use PowerShell 7 in STA mode with the isolated RimRealms copy in Mods/RimRealms. The builder refreshes the Elf and metabolism definitions there. Run BuildStudy.ps1 with -GameDir pointing to a disposable game copy under Tests/Profile. The local.folk probe changes pawns, clears a test area, saves the initial group and exits automatically. Never load it with a player save.

Run -quicktest with a dedicated -savedatafolder and local.folk last in the load order. Copy the resulting Saves/folk.rws to Saves/autostart.rws in each disposable profile and launch separately. Use study.txt to check IDs. Poses 0 and 1 are the baseline front and profile views. Compare them with poses 2 and 3. In study.txt, the three Elf earless entries should show HeadNormal_NoEar with UNAGI, StudyElfEarless with NL alone or Experimentals, and unchanged without animation. The Gnome always reports unchanged. Poses 2–5 are the new heads facing south, east, north and west. Poses 6–8 are full bodies and 9–11 add helmets. Poses 12–14 exercise animation and 15 restores the original profile. Map frames 0–3 and 4–7 show the four directions at camera sizes 6 and 14. Compare the same pawn IDs against the prior revision for the previous-pilot rows. Frames sway0 through sway24 sample the tail cycle.
