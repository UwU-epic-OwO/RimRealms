# Dragonborn head study

[Four directions](Portraits.png) · [Expressions](poses.png) · [Map](Map.png) · [Hair and helmets](Gear.png) · [Additional comparisons](Stack.png)

The reference called for a broad brow narrowing into a long wedge, with horns swept back along the head. The eye line rose from 137 to 121 on the 256-unit drawing grid. The jaw tapers to a pointed chin. Copper uses the saved pawn's orange skin. Pearl uses a temporary skin override on the same pawn. Production genes and art are unchanged.

## In-game evidence

RimWorld 1.7.5041, Biotech, Harmony and RimRealms in a disposable install. All three profiles loaded the same adult male Dragonborn, Flint (Human22618). The probe assigned the new head directly on load. The map crops use camera size 6. Portraits use the in-game portrait cache at 1.88 zoom. Directions run south, east, north and west.

* With no Facial Animation package, the game used the fully drawn head. The crest is a separate skin-tinted attachment.
* With [NL] Facial Animation WIP (1635901197), the five controllers selected the pilot head, eyeballs, lids, brows and mouth through the RR_Crest gene. The probe did not assign these controller types. Animation.xml loads only with Nals.FacialAnimation. Native selection removes the need for a separate xenotype compatibility dependency for this test.
* The same five selections worked with Experimentals (2581693737), UNAGI (3268178647) and its Biotech pack (3287187828) added. The stack selected a cold head state, using the regular art. Additional expression variants still need coverage.
* The expression sheet uses staged frames sent through the installed animation mapper before rendering each orientation. Both animated profiles also logged spontaneous closed lids after unpausing. The gaze difference is subtle. The smile uses the extra shape in the full stack. The marine visor has painted amber slits. The pilot raises the simple helmet brim on this head only.

The boxed moustache sits awkwardly on the profile muzzle and the ponytail fringe covers part of the eye. Keep those fit issues open. Natural speaking and eating, independent head turns, other hair and equipment, both brow visibility settings, other ages and genders, gene changes, assignment on existing saves without the probe, no-Biotech fallback and other ancestries remain outside this test. Do not infer production compatibility.

## Local reproduction

Use PowerShell 7 in STA mode with a disposable 1.7 game copy under Tests/Profile and the local Workshop installation. Run BuildStudy.ps1 with -GameDir pointing to that copy. It compiles a test-only mod, local.dragon. Never enable the probe on a player save. It changes the test pawn, captures screenshots and exits automatically.

Create a dedicated save data folder and load Harmony, Core, Biotech, the desired animation stack, RimRealms and local.dragon last. A -quicktest run creates flint.rws. Copy that baseline into separate empty test profiles as Saves/autostart.rws for each comparison and launch with the corresponding -savedatafolder. Check study.txt for the same ID, controller types and unpaused shapes. Use frame91 for copper, 105 for pearl, 132 for blink, 151 for smile, 190 for open jaw, 234 for glance, 256 for hair, 280 and 297 for helmets. Map frames are 315, 335, 355 and 375. Keep the probe and generated mod out of distribution.
