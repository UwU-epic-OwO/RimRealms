# Dragonborn head study

The bottom row of [the edge comparison](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/EdgeStudy.png) shows the White lineage across three revisions. The current cheek scales overlap along curved edges. Keep the approved long jaw and eye placement. The [animation profiles](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Folk/EdgeAnimation.png) still show faint warm flecks near the UNAGI mouth.

[Painted long jaw](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/BrushDragon.png) compares the earlier and current static White lineage with NL and NL plus UNAGI. The same pawn appears in frame 151 in each run. The long muzzle and corrected eye placement remain. The new study softens the transition from the socket to the cheek and curves the jaw. Small warm flecks are visible near the mouth in the UNAGI capture. Their source is unverified. The expression was not synchronized across profiles.

[Short and long jaws with corrected eyes](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/JawOptions.png) · [Long jaw with and without animation](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/LongJaw.png)

Both columns in JawOptions use the same pawn with [NL] and the same corrected eye layers. The left column shows the earlier short-jaw test. The right uses the profile from ab280ab with the socket translation from f76ff0f. Rows show the White lineage, the original skin before selection, a staged open mouth and a map crop. The approved default is the long jaw with corrected eyes on the right. Draw.ps1 generates it.

[Eye correction](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Eyes.png) · [Jaw comparison](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Jaw.png) · [Four directions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Portraits.png) · [Expressions](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/poses.png) · [Map](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Map.png) · [Hair and helmets](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Gear.png) · [Additional comparisons](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Stack.png)

Check the inner eye corner against the bridge of the snout. The upper lid should fall toward the muzzle in both profiles. The east texture uses the same eye slope as the left half of the front drawing. The game mirrors it for west. Eyes.png shows the same White Dragonborn in both passes with [NL] active. Eyes.png and Jaw.png are historical short-jaw comparisons.

The reference called for a broad brow narrowing into a long wedge, with horns swept back along the head. The eye line rose from 137 to 121 on the 256-unit drawing grid. In profile the long muzzle projects past a gently sloped lower jaw. The front and rear artwork are unchanged from the simplification pass. Production genes and art are unchanged.

[Matching skin before and after](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Detail.png) · [Distance comparison](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Distance.png) · [Ten lineages](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Lineages.png) · [Wider map view](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Dragonborn/Far.png)

The simplified head keeps one large cheek plane, the shadow below the jaw, two swept horns with secondary points and slit eyes. Detail and Distance record the earlier simplification pass before the profile adjustment. The older distance row used a pearl preview tint. The new row uses White. Detail.png holds the original unselected skin constant.

The pilot adds Bald and NoBeard filters to RR_Crest. A render subworker skips the human hair and beard nodes on the pilot head, preserving saved styles. We deliberately assigned BriefPonytail and Boxed to Flint before the gear and map shots. The checks cover the ordinary human render tree, not custom third-party hair nodes.

The probe calls OriginComp.ChoosePath on ten pawns and records the displayed skin returned by the existing LineageColors palette. The scales and crest use skin tint. The pre-selection orange and the player's natural-colors option are preserved. No new palette, player commands or gameplay changes are required.

## In-game evidence

RimWorld 1.7.5041, Biotech, Harmony and RimRealms in a disposable install. All three profiles loaded the same adult male Dragonborn, Flint (Human22618). The probe assigned the pilot head to Flint on load. Nine more adult Dragonborn generated with the pilot head, Bald and NoBeard in each configuration. The map crops use camera size 6. Portraits use the in-game portrait cache at 1.88 zoom. Directions run south, east, north and west.

* With no Facial Animation package, the game used the fully drawn head. The crest is a separate skin-tinted attachment.
* With [NL] Facial Animation WIP (1635901197), the five controllers selected the pilot head, eyeballs, lids, brows and mouth through the RR_Crest gene. The probe did not assign these controller types. Animation.xml loads only with Nals.FacialAnimation. Native selection removes the need for a separate xenotype compatibility dependency for this test.
* The same five selections worked with Experimentals (2581693737), UNAGI (3268178647) and its Biotech pack (3287187828) added. The stack selected a cold head state, using the regular art. Additional expression variants still need coverage.
* The expression sheet uses staged frames sent through the installed animation mapper before rendering each orientation. Both animated profiles have logged spontaneous closed lids across the pilot runs. The gaze difference is subtle. The smile uses the extra shape in the full stack. The marine visor has painted amber slits. The pilot raises the simple helmet brim on this head only.

Natural speaking and eating, independent head turns, other hair and equipment, both brow visibility settings, children, gene changes, assignment on existing saves without the probe, no-Biotech fallback and other ancestries remain outside this test. Do not infer production compatibility.

## Local reproduction

Use PowerShell 7 in STA mode with a disposable 1.7 game copy under Tests/Profile and the local Workshop installation. Run BuildStudy.ps1 with -GameDir pointing to that copy. It compiles a test-only mod, local.dragon. Never enable the probe on a player save. It changes the test pawn, captures screenshots and exits automatically.

Create a dedicated save data folder and load Harmony, Core, Biotech, the desired animation stack, RimRealms and local.dragon last. A -quicktest run creates flint.rws. Copy that baseline into separate empty test profiles as Saves/autostart.rws for each comparison and launch with the corresponding -savedatafolder. Check study.txt for the same ID, controller types and unpaused shapes. Use frame91 for unselected orange, 105 for White, 132 for blink, 151 for smile, 190 for open jaw, 234 for glance, 256 for hair, 280 and 297 for helmets. Map frames are 315, 335, 355 and 375. The lineup uses lineage.png, far480.png and far510.png at camera size 14 for the two wider shots. Keep the probe and generated mod out of distribution.
