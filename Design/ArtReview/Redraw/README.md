# Creature redraw

## Head size across turns

[Before and after at 8.1](TurnFix.png) · [Four directions at 14](TurnField.png) · [Skywyrm, rider, injuries and juveniles](TurnMount.png)

The displacer beast and basilisk have narrower frontal silhouettes and deeper profiles. The owlbear has a fuller side disk and lower beak. The troll's hair and lower jaw now frame the face more consistently. The skywyrm keeps more depth under the eye in profile. The hellhound and briar fox share a narrower cheek and shoulder transition. The winter wolf, hydra, mimic and cube retain their prior art.

These are native pixel crops from paused RimWorld captures. The revised gallery used Giddy-Up and turned the same pawns south, east, north and west at both camera sizes. The rider faced with the skywyrm in each view. The gallery also includes each single-wing loss, both wings missing, a young skywyrm and a young displacer beast. Continuous movement and the bare canine variants remain untested in game. Run Tests/CreatureArt.ps1 to check the texture sets.

## Original review at c268ac1

[All eight Bestiary creatures](HeadTurns.png) · [Vanilla references and Core summons](HeadControls.png)

Run CompareHeads.ps1 to regroup the original paused captures from c268ac1. Each row uses the original pixels at camera size 14 on the left and 8.1 on the right. Crop windows vary to fit the hydra and avoid neighboring animals. Compare the animal itself within a camera group. The three life stages of each species use one living draw size per stage across facings.

The following landmarks are approximate vertical spans on the 256-unit source drawings, before outer ink. They locate visible differences. A long muzzle projects down in front and forward in profile, so these spans are unsuitable as uniform resizing factors.

| Priority | Subject | Finding and first adjustment to test |
| --- | --- | --- |
| First | Displacer beast | Ear tip to lower cheek spans about 106 units facing south and 71 facing east. The broad cheeks and ears cover nearly the entire shoulder width in front and behind. The profile has a tiny skull between the shoulder and muzzle. Narrow the front and rear cheeks together and give the profile more depth under the eye. Preserve the separation from both paddles. Compare with the cougar. |
| First | Basilisk | Highest head frill to lower jaw spans about 120 units in front and 73 in profile. The eye stays nearly the same size. The forehead and jaw collapse around it. Deepen the side skull and recover the rear frill edge before trimming the front. Keep the low reptile stance and distinct neck spines. |
| Second | Owlbear | The pale facial disk is roughly 90 units high in front and 78 in profile. The swept side ruff blends into the shoulder. Bring the side disk and beak down slightly, preserving the heavy front feathers and the grizzly-like body. |
| Second | Troll | Front hair and chin together read larger. The eye-to-chin gap changes only from about 77 to 66 units. Check the hairline and the way the jaw sits against the raised shoulder before resizing the skull. |
| Keep | Winter wolf | The muzzle points down in front. A similar change occurs on the timber wolf. Keep the current head unless moving footage shows a jump. |
| Keep | Hydra | The five necks fan out differently. Individual heads keep a similar length along their own axes. Compare one head at a time. |
| Keep | Mimic and gelatinous cube | No separate skull. The open lid changes angle and the cube mirrors its contents. Neither shows a comparable change in volume. |

On the control sheet, the skywyrm's broad frontal head becomes a thin profile in all three states. Check the lower jaw against the neck before changing any wings or rider offsets. The hellhound and briar fox share a canine drawing and show a milder change around the cheek fur. These are Core assets. The grounded sample has both wing parts missing.

For the next art pass, turn the same adult south, east, north, west and back at both zooms. Follow the eye, jaw hinge and neck root through the turn. Keep body size, camera, age and equipment fixed. Verify juveniles separately and repeat the skywyrm test with the rider.

[Before and after](Comparison.png) compares equal canvases from 7f7f442 and the redraw. Each pair shows the old texture first. The lure uses a single texture. Use the field images below to judge scale.

![Gameplay zoom in south, east, north and west order](Gameplay.png)

[South](South.png) · [East](East.png) · [North](North.png) · [West](West.png) · [All spirit damage states](States.png)

RimWorld 1.7.5041 with Harmony, Giddy-Up 2 Continued, RimRealms and a local capture mod. Crops retain the original pixels from 1280×800 at camera sizes 14 and 8.1. Each panel shows the same paused lineup. Read across each row.

1. Pig, intact skywyrm, both wings missing, mounted, frost, storm, venom, iguana.
2. Timber wolf, winter wolf, hellhound, briar fox, cougar, displacer beast, basilisk, hydra.
3. Grizzly, owlbear, troll, seraph, sentinel, earth elemental, gelatinous cube, mimic.
4. Boomalope, elephant, aberration, left and right wing losses, then a young skywyrm, displacer beast and winter wolf.

The skywyrm carries its head above the shoulder in profile with a gap under the jaw. Check the horns and narrowing muzzle against the pig in front. The north-facing rider sits between the wings. The displacer beast has two separate paddle tips and a thin tail. Check the ear, short muzzle, haunch and belly tuck against the cougar. The hydra retains five visible heads even when the game tracks fewer living heads. The wolf uses the approved pilot textures and living sizes 1.15, 1.725 and 2.30. Its desiccated graphics retain their previous sizes.

The capture paired a rider and trained skywyrm through Giddy-Up and verified the Mounted job and shared cell. Damage views used missing wing parts. Summons were placed after mounting and held paused to keep unbound spirits present. The aberration used a test animal with the project texture at size 1.8. Its full spell rendering remains unverified. The state sheet is a source comparison. Other spirit injuries, transformations, takeoff and landing, combat, low light, juvenile stages, portraits and blind recognition remain untested.

## Giddy-Up 2 Continued

![Riding before and after the facing and seat corrections](OriginalFacing.png)

The top row shows the problem during normal travel. The bottom row shows a second rider after both fixes. RimWorld mirrors the west mesh even with a dedicated west texture. The original generator also mirrored the image, so the rider looked west while the skywyrm looked east. West textures now retain east coordinates with the appropriate opposite-side injuries. Preview sheets apply the game flip once.

[Seat comparison](Seat.png) isolates the placement change with the same rider after the facing fix. Giddy-Up calculated one height from the raised wing. The lower row uses individual offsets in each direction. The trained skywyrm travelled eight cells in each direction at normal speed on each pass. All four wild variants loaded the optional offsets. Only the ordinary skywyrm was ridden in motion.

Separate English Core and Simplified Chinese Biotech guide smoke runs passed without Giddy-Up. The Chinese log reported seven translation errors whose origin remains unverified. The repository localization check passed. No commands, rules or guide steps changed.

## Reproduction

Run from the repository root with Windows PowerShell 7 in STA mode. The generators overwrite the corresponding production textures. The final check reads the PNGs and compares each legacy alias with its native counterpart.

```powershell
pwsh -STA -File Tools/SpiritSprites.ps1
pwsh -STA -File Tools/BestiarySprites.ps1
pwsh -STA -File Tools/BestiarySprites.ps1 -Dungeon
pwsh -File Tests/CreatureArt.ps1
pwsh -File Tests/Localization.ps1
```
