# Creature redraw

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
