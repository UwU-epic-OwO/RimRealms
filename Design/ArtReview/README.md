# Creature and ancestry art review

Run `./Design/ArtReview/InstallPortraits.ps1` to rebuild the 380 Folk and 37 Dragonborn PNGs under Biotech/Ancestries/Textures/RimRealms. Add `-Check` to compare a fresh render to the shipped files without overwriting them. The drawings include the reserved Duergar variant. Keep gallery DLLs, probes and saves in disposable profiles.

[绘画手记 · 曲线、分面与游戏缩放](Painting.md) records the current drawing and review method for both creatures and portraits.

[Xenotype and gene icons](Icons/README.md) includes the Biotech reference comparison and checks for the shipped texture paths.

**Creature redraw complete for review.** See the [new field captures and remaining checks](https://github.com/UwU-epic-OwO/RimRealms/blob/v0.7.1/Design/ArtReview/Redraw/README.md). The [winter wolf study](WinterWolf/README.md) established the rendering direction. The original audit and proposed tests below preserve the starting point. Ancestry work remains separate. Keep sketches, assets and captures local to the project. No external AI sharing.

The sheets below document the old build. The original rankings are visual judgments from two specialist reviews and a coordinator pass. No blind scores exist. The new direction below takes precedence over the old ratings.

## First ask what it is. Then ask where it belongs.

![Current skywyrm between vanilla pig and iguana, plus an earlier mounted capture](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Skywyrm.png)

The pig comparison holds most strongly **from the front**. The pigment and wing membranes say fantasy. The low eye dots, paired nostrils inside a curved gold rim and horns enclosed by a smooth oval say snout. Mounted, the rider hides most of the body. In profile the long head is more reptilian, but follows the back almost horizontally. The raised tail, belly and jaw describe a single curved boat. Take away the wings and it could be aquatic. From behind the horns become two patches of gold.

**First silhouette brief.** Draw the grounded side first. Raise the skull above the shoulder on a visible S neck. Cut daylight under the jaw. Use a wedge muzzle, swept horn tips outside the skull, a load-bearing chest and a separately tapering tail. Fold a wing over the ribs with its elbow above the back. Face-on, narrow the jaw toward the tip, move nostrils to the lateral planes, leave space between horns and neck. Hold the rider over the shoulders, clear of the brow. Keep quiet blue-gray planes, warm underside and dot eyes. Enlarging the current sprite would enlarge the snout. Extra scales cannot repair the contour.

![Same camera, in engine](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Field.png)

Read each of the first two panels left to right. The bottom panel is a wider, darker view after one part loss per summon. Compare within a panel, since zoom and lighting change between panels. The dense spacing deliberately exposes overlap. Some bodies touch, especially the hydra. The generated animals can have different ages.

- Pig, skywyrm, iguana, thrumbo, grizzly, owlbear, megasloth, troll.
- Timber wolf, winter wolf, hellhound, cougar, displacer beast, cobra, basilisk, hydra.
- Briar, seraph, brass sentinel, earth elemental, gelatinous cube, mimic, boomalope, elephant.

Look at the belly tuck and haunch of the cougar, the timber wolf's break between brush and back, and how far the thrumbo carries its head above its shoulders. Vanilla can omit legs while keeping a stance. Our long continuous ovals erase that stance. The grizzly also has a simple profile, so the real test is whether the animal keeps its distinguishing features.

## Ranked inventory

The style column records the earlier audit. Every creature still needs the heavier contour and shadow review below, including those rated close. Identity risk measures how easily a viewer could name the wrong subject. Redraw means rebuild the indicated shapes. Adjust means preserve the main construction.

**Calibration first.** In Field the winter wolf looks smaller and flatter than the timber wolf beside it. Its pale ruff merges with its chest and its brush lies along its back. Draw an original larger, whiter relative of the timber wolf. Match the long muzzle, upright ear, lifted shoulder, belly tuck and low detached sweep of the brush. Enlarge the occupied silhouette within the existing frame without clipping. Try a modestly fuller ruff and a cool shadow under the jaw and along the flank. Stop there for fantasy detail. Check that the face survives against snow and that the brush separates from dark ground.

| Priority and family | Style / identity risk | What to check and change |
|---|---|---|
| 1 Redraw skywyrm | Close / high | See above. Start wingless, then one wing, intact and ridden. |
| 1 Redraw displacer beast profile | Mixed / high | The face and tentacles read from the front. East looks serpentine beside the cougar. Establish ears, cheek, shoulder, tucked belly and haunch. Separate the two tentacle tips from tail and each other. |
| 1 Redraw hellhound profile | Close / high | Swept horns and tiny jaw suggest a goat. With the fire tail gone there is little dog left. Place a clear canine ear under the horn, lengthen the muzzle and lift the withers. |
| 1 Redraw seraph profile | Close / high | The front mane works. Side has a dog's jaw and a pale patch on a capsule. Give the lion a blunt jaw, deep mane and protruding wing joint. Check the far-wing-only view. |
| 2 Redraw hydra neck group | Busy / medium | The five heads fan like fingers from one circle. Stagger neck heights, open gaps and simplify repeated collars. Keep five head positions consistent with anatomy. Review missing heads separately. |
| 2 Adjust owlbear | Close / medium | Face reads owl immediately. Low rump and circular eye disc make the profile mostly bird. Add bear shoulder mass and a longer heavy rump while keeping the hooked beak. |
| 2 Adjust briar fox | Close / medium | The brush is a color patch on the torso in profile. Split its underside from the flank. Keep fox ears legible without the crown. |
| 2 Adjust troll | Mixed / high | Front looks like a large Orc. Use hanging wrists, high asymmetrical shoulders and a head carried forward below them. Reduce brow decoration. |
| 2 Adjust aberration | Icon-like / low | Single eye and tentacles work. Reduce glossy eye rings, repeated glints and violet contrast. Preserve the small rear eyes. |
| 3 Adjust basilisk | Mixed / low | Keep low lizard jaw and gaze. Simplify repeated diamonds, especially when small. |
| 3 Adjust gelatinous cube | Icon-like / low | Bones and jelly read. Trim the shiny frame, suggest one upper plane and sink the skull into the mass. |
| 3 Adjust mimic | Mixed / low | Keep chest disguise, teeth and tongue. Lose tiny hardware first. Compare rear closed chest to the separate lure. |
| 3 Adjust brass sentinel | Close / low | Separate arm joints from shell by value. Keep visor visible with both arms gone, where it resembles furniture. |
| 3 Adjust earth elemental | Close / low | Fists and moss work. Keep a visible face and empty core socket after losing both fists. Test against stone. |
| 0 Redraw winter wolf | Reassess / low | First style proof against timber wolf. Check adult size, white coat, weight and taper before carrying the treatment to other species. |

![Source sheet ordered south, east, north within each group. Canvas normalized, not world size.](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Families.png)

## Ancestries in context

Prioritize beauty and faithfulness to D&D over strict vanilla resemblance. Judge appeal, expression and recognizable ancestry separately. Dragonborn is the highest identity risk. Prototype the head without horns first. Give it a short wedge snout with side nostrils, a distinct lower jaw and swept cheek planes framing expressive eyes. Add the crest last. A human face with gold horns still fails.

![South, east, north and west on the map](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Equipped.png)

Upper line in each panel — Baseliner, Dragonborn, Orc, Tiefling, Elf, Goliath, Aasimar, Pigskin. Lower — Dwarf, Halfling, Gnome, Hussar, then helmeted Dragonborn, Orc, Goliath and Aasimar. These are separate generated adults. Hair, build and tint vary. For a controlled fit test change equipment on the same pawn.

| Decision | Style / identity risk | Evidence and next step |
|---|---|---|
| 1 Redraw Dragonborn facial cues | Mixed / high | Face is human plus a segmented gold horn, easily confused with Tiefling. Try a short projecting angular muzzle, brow and broad swept crest. Keep eyes and jaw visible in profile. Test dark hair, beard and neutral skin. |
| 2 Adjust Orc | Close / medium | Tusks sit on the cheeks head-on. Join their bases to the lower jaw and check beards. Preserve blank rear frame. |
| 2 Adjust Goliath | Close / medium | Tall build survives. Small dark shards vanish against slate skin and under helmets. Broaden one cheek band, then tune contrast under actual tint. |
| 3 Adjust Aasimar | Mixed / low | The ring reads well. Spark crowds hair and ring touches helmet. Check vertical offset and glint size before redrawing. |
| 1 Redraw Elf ears | Reassess / low | Aim for cute Japanese isekai elves. Extend long ears almost horizontally beyond the hair, with a soft rise, shallow curved lower edge and gently tapered tip. Avoid steep grimdark spikes. Check Drow as an Elf lineage. |
| 1 Redraw Tiefling tail | Reassess / low | Replace the round vanilla curl with an original tapering S sweep ending in a small swept, notched spade. Keep daylight between tip and hip. Check rear attachment, profile, robes and horn balance. |
| Keep Dwarf | Close / medium | Width and short stature work together. Check beardless adults beside ordinary stocky pawns. |
| Keep Halfling and Gnome | Close / medium | A short adult alone can read as a child. Compare adult Halfling with a child and Gnome with Elf. Preserve pointed ears and shared equipment fit. |

**Rendering first.** The same crest roots sit on top of hair and the back of a steel helmet facing north. The owned crest uses layer 81 and matching front and rear shapes. Vanilla mini-horns move from layer 80 to 10 north. Test rear occlusion and helmet coverage before revising the horn drawing. A new head mesh is a separate compatibility decision. Do not bake stature or hair into an attachment.

![Existing merged portrait comparisons with hair](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Portraits.png)

From left — Goliath, Orc, Dragonborn, Tiefling and Aasimar. In the full 1280×800 lineup, near-black cores across the human hairstyle were about 7 px on a 93 px hairstyle, pointed ear and mini-horn edges about 5 px. Crest and tusk borders were roughly 1–2 px brown. Thicken exposed silhouette edges selectively. A hair-width outline around every tiny tusk would swallow the ivory.

### Facial Animation acceptance plan

**[Other ancestry pilots](Folk/README.md)** compare the same 15 pawns with animation off, base [NL] and the installed UNAGI stack. The [Dragonborn default](Dragonborn/README.md) is now the approved long jaw with corrected eyes. The original audit above is retained for comparison.

**[Dragonborn pilot and in-game captures](Dragonborn/README.md)** cover the same adult in three configurations. Use the study for current evidence and open fit issues. The checklist below describes the wider production target.

**Installed, inspected offline.** The local Workshop copy of [NL] Facial Animation - WIP (`Nals.FacialAnimation`, 1635901197) has a RimWorld 1.7 build. Experimentals (2581693737), UNAGI Facial Animation (3268178647) and its Biotech pack (3287187828) are installed too. The checked preferences list Biotech with Facial Animation absent. Installation and prior transformation tests do not establish ancestry compatibility.

- **Native path.** [LoadFolders.xml](../../LoadFolders.xml) selects Biotech/Ancestries only with Biotech. Its Human xenotypes use gene render nodes. [Stature](../../Biotech/Ancestries/Defs/RimRealms_Stature.xml) attaches `RR_Crest` to Head at 81. [Ancestors](../../Biotech/Ancestries/Defs/RimRealms_Ancestors.xml) uses `Ears_Pointed` and `Tail_Smooth`. Scope replacements to the ancestry so Gnome ears and unrelated pawns stay intact. Anchor ears to head turns and tail to body turns. Preserve gene effects and existing saves.
- **Animated path.** In `1.7/Assemblies/FacialAnimation.dll`, `DrawFaceGraphicsComp.CompRenderNodes` registers master and part nodes under Head. The master worker derives `overrideHeadRot` from facing and flipHead. The part worker uses that rotation. Head, lids and eyes start at 50, skin at 55, mouth at 56, head covers at 57, emotion at 58 and brows at 60 or 100 with DrawBrowsAboveHat. FA also adjusts beard offsets. Inspect actual draw order in both views. A solid muzzle on the crest layer risks covering the moving face.
- **Dragonborn proof.** Separate outer jaw and cheek silhouette from crest and facial features. Leave room for eyelids, pupils and brows across their full travel. Align the animated mouth to the snout in front and profile. If the standard face cannot fit, prototype ancestry-specific positioning or original FA face parts driven by the same controllers. Avoid a global Human adjustment. Reject frozen features, double mouths, drifting eyes or a static mask. Compare with a Baseliner under identical animation settings.
- **Fallback.** Keep FA integration conditional. With FA absent or drawing disabled, retain a complete native head and ancestry silhouette. Without Biotech, load the existing WithoutBiotech path and verify ordinary pawns and forms with FA off and on. No missing definitions or required FA assembly. [AppearanceCompatibility](../../Source/Compatibility/AppearanceCompatibility.cs) filters `CheckEnableDrawing` for body replacements. Use [AppearanceChecks](../../Tests/AppearanceChecks.cs) for form suppression and reversion, then inspect the restored face separately.
- **Live matrix required.** In isolated saves with Biotech, run FA absent, base FA alone with its prerequisites, then the installed Experimentals and UNAGI stack. Cover Dragonborn, Elf, Tiefling, Orc, Goliath, Aasimar, Dwarf, Halfling and Gnome. Record loaded packages, settings and logs. Capture blinks, gaze shifts, talking or eating, moving brows and neutral, happy and angry expressions. Turn the head independently of the body and through both profiles. Compare moving map sequences and refreshed portraits with the control in each view. Check bald, short and long hair, beards, open helmets and full cover on the same pawn, including both brow settings. Confirm intentional occlusion, no rear face leaks and stable alignment after gear swaps and reload. Record unsupported or unobserved states explicitly. All these live checks remain open.

## Production rules

1. **Write the recognition test first.** Name the nearest wrong answer, two anatomical cues that rule it out, and what can be hidden by equipment, a rider or injury. Block out black shapes front and side at actual target size. Cover wings, horns or magic one at a time. If the species disappears, change the underlying anatomy. For hybrids, require both halves in profile.
2. **Show weight without feet.** Sketch shoulder, pelvis, spine, jaw hinge and tail root before smoothing. Remove visible leg detail last. Leave an undercut at the throat, belly or brush and a break in the back. Avoid one shared oval template. Match the camera from above, with a higher rump behind the face when facing south. Keep the head end obvious from the rear.
3. **Compare side by side at gameplay zoom.** Before drawing, name the closest vanilla animal and match its proportions, stance, value grouping, silhouette and rendering in an original drawing. Compare in the same light, facing and camera at ordinary and close zoom. Use substantially thicker near-black contours than our current sprites. Vary the weight around masses and taper into tips and turns as on the pig and elephant. Give overlapping anatomy a full-weight boundary like the boomalope head against its body. Reserve fine lines for surface detail. Judge the visible result after fills and reduction. No fixed stroke ratio or shared pen setting determines approval.
4. **Group values.** Block broad connected shadows like the megasloth and cougar. Cut crisp hard boundaries like the thrumbo's ruff. Keep a dominant local color, a shadow family and a small identifying accent. Check in grayscale against light and dark terrain. Avoid plate-by-plate highlights, rim glow and baked ground shadows.
5. **Spend detail on recognition.** Neutral eye dots by default. Use a larger eye only when it defines the subject. Keep a few large tufts, plates or feather groups. Remove every small mark that disappears at the wider view unless needed in a portrait. Keep surface marks subordinate to anatomical overlaps.
6. **Register and export.** Maintain one origin, canvas, body center and ground contact per family across all facings and injuries. Rotate features around the body, never swap anatomical left and right. Preserve existing named paths, transparent RGBA PNGs and 256-square generator outputs. Keep alpha edges clean. Do not auto-trim. Check mirrored west for three-view sets and explicit west for damaged spirits. Keep tintable planes readable with a neutral base and test actual shader, tint and existing masks before adding new masks. Check empty rear overlays remain transparent.
7. **Isolate rendering faults.** Compare source sheet, neutral pawn, tinted pawn, portrait, then dressed pawn. If only the dressed view breaks, inspect layer, head offset and occlusion. If only the portrait crops, adjust framing. If every facing is oversized, check draw size and transparent padding. If the shape fails everywhere, redraw. Keep VFX in a separate pass.

![All 24 native states, south, east, north, west](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/States.png)

## Asset ownership and reproduction

Paths relative to project root. These 154 PNGs cover the owned directional families and chest. Use vanilla and third-party art only as in-game references. The following inventory records the original audit. The redraw adds an aberration generator, and the winter wolf's live draw sizes are now 1.15, 1.725 and 2.30.

- [Spirits](../../Textures/Things/RimRealms/Spirits) — 117 files. [SpiritSprites](../../Tools/SpiritSprites.ps1) and [shared drawing](../../Tools/SpriteDrawing.ps1) generate 24 four-way states. Briar and hellhound have bare variants. Seraph, skywyrm and constructnew have leftgone, rightgone and grounded. Earthnew combines l, r and c for fists and core. All 18 legacy views matched their native counterparts by hash, respectively fey, fiend, celestial, dragon, construct and earth. The remaining three aberration views have no generator located. Preserve them separately.
- Native pawn graphics come from the corresponding [Defs](../../Defs) and [Celestial.cs](../../Source/Spells/Summons/Celestial.cs) handles missing parts and colonist bar framing. Skywyrm also appears in wild, mounted, borrowed and summoned contexts. Check frost and storm tints and 1.3 / 1.95 / 2.6 sizes. Check the rider anchor in [DragonRiding](../../Source/Compatibility/DragonRiding.cs). [FormVisual](../../Source/Spells/Forms/FormVisual.cs) uses adult race graphics, existing vanilla human, wolf and mist parts or spirit aliases. [ImagePaths](../../Source/Spells/Effects/ImagePaths.cs) also resolves spirit art. Preserve simulacrum likeness and provider-owned textures. No need to redraw vanilla horse or megaspider bodies.
- [Bestiary](../../Bestiary/Textures/Things/RimRealms/Bestiary) — [BestiarySprites](../../Tools/BestiarySprites.ps1) generates eight three-view sets and [closed lure](../../Bestiary/Textures/Things/RimRealms/Bestiary/Chest.png). Keep its lock, band and silhouette aligned with the mimic. [PawnKind definitions](../../Bestiary/Defs) reuse each set at three sizes. Owlbear and cube 1.15/1.72/2.30, wolf and mimic 0.90/1.35/1.80, basilisk 1.13/1.69/2.25, displacer 1.05/1.58/2.10, troll 1.20/1.80/2.40, hydra 1.80/2.70/3.60. Hydra has five damageable heads and one intact sheet. [Regrowth](../../Source/Creatures/BestiaryRegrowth.cs) tracks losses. Changing displayed head count would require renderer work.
- [Ancestry overlays](../../Biotech/Ancestries/Textures/RimRealms/Ancestries) — 12 images from [AncestrySprites](../../Tools/AncestrySprites.ps1) on 128 design units. Crest, Tusks, Marks and Halo attach through [Stature](../../Biotech/Ancestries/Defs/RimRealms_Stature.xml). Ancestors, Folk and Heirs in that folder combine native heads, bodies and genes. Keep skin, hair, stature and apparel independent. Check small, stocky, burly and tall scale at runtime. Leave optional Biotech and external providers independent.

![Dawn, tree cover, roof shadow, losses and movement attempt](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/Lighting.png)

## Pilot sign-off

**First review board.** Place timber wolf, current winter wolf and proposed winter wolf in the same scene, adult profile and front first, then rear and mirrored west. Show ordinary and close zoom at 1:1, color and grayscale. Include the smallest stage. Decide whether the new wolf reads larger, whiter and equally grounded, with similar contour weight and shadow structure. Hold the other families until this comparison passes.

**Recognition review.** Shuffle unlabelled views and record each first noun before revealing the brief. Score each primary view separately. Proposed gate for five independent viewers — at least four identify the intended family per view. Accept “tentacled big cat” and “dragon person.” Two “pig,” “worm” or “human with horns” answers on a view send it back to construction. Ask about creature style or ancestry appeal in a second pass. Record repeated concerns separately. Strong style cannot compensate for mistaken identity.

| Pilot | Required comparisons |
|---|---|
| Skywyrm | Use iguana for the reptilian profile and thrumbo for head carriage. Include pig as a distractor. Score grounded wingless, intact and ridden dragon separately, especially front and profile. Check all views, each wing loss, all sizes and elemental tints, bar portrait and landing. |
| Displacer beast | Use cougar as the body reference and cobra as a distractor. Test cat versus worm in profile with tentacles hidden, then restore both and check distinct tips against the tail. Check low light, smallest stage and moving through trees. |
| Dragonborn | Baseliner, Tiefling and Pigskin. Same hair and gear, then beard, bald, long hair, helmet and full face cover. Include child and adult, portrait and map, front, rear and both profiles. |
| Elf and Tiefling | Compare Elf with Gnome and Tiefling with the old smooth tail. Check ear curvature and tail silhouette in all directions, then hair, gear and movement in the FA matrix above. |

For each, save 1:1 crops at close and ordinary zoom, color and grayscale, still and mid-stride. Include light paving, dense woods and an enclosed dark room. Record facing, age, equipment, injuries, game version and camera size. Compare after reload. Approve one pilot at a time before expanding to other families.

**Evidence limits.** Disposable RimWorld 1.7.5041 sessions used Core, Harmony and Biotech at 1280×800, two-cell spacing and camera sizes 7, 8.3 and 14. The field panel uses the early bright render and a later dawn view. Tree and roof strips tested partial cover. The requested paving did not visibly replace the terrain reliably. Dense forest, enclosed interiors and all ages still need controlled captures. Resuming movement triggered summon effects and obscured or removed several subjects. The lower pair shows that limitation. Do not infer animation quality from it. All loss combinations were reviewed as source images, only a subset live. The mounted shot and portrait lineup are earlier captures. No fresh riding, transformations, external mods, full helmet matrix or player testing. No production art changed.
