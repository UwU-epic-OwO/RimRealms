# The Frontier • Workshop captures

Folio.cs composes the bilingual gallery from the project's own sprites, gameplay frames and newly drawn backgrounds. These are editorial layouts. The single-screen captures show the actual game. No gallery scripts enter the player archive.

## Capture sources

Use RimWorld 1.7.5041 with a smoke DLL in disposable profiles under Tests/Profile/Frontier. Capture at 1920 × 991 with the 1536 × 793 logical viewport. Never use a campaign save for these fixtures. Staged encounters and portrait poses can vary between runs.

- WPArt2 uses Biotech and -rrfrontier -rrportraits -rrfolio. The portraits come from the game's portrait renderer. Frames 80 and 96 include the gear and eye checks.
- WPBeast uses -rrfrontier -rrbeastshow. The three rank examples are placed side by side for comparison.
- WPfeat and WPfeatZH use -rrfeatpage. Use Chinese preferences and -rrchinese for the second.
- WPBridgeB, WPEVault and WPGun use -rrfrontier -rrexpedition -rrdeploy -rrenablelineages -rrfieldbattle -rrkit with -rrbridgetoll, -rrhungryvault or -rrgunposts. Their Chinese counterparts are WPZBridge, WPVaultB and WPZGun.
- WPSky uses -quicktest -rrfrontier -rrdragon -rrfilm -rrfighters -rrwildfilm with a trial.txt line of `WildSkywyrm 801 10 4 stock`. Use a wild manhunter for the field encounter. The older artificial assault-lord setup raised a vanilla ThinkNode_Subtree exception during recording. Those frames are excluded. This capture is for presentation and makes no balance claim.

Run Build-Gallery.ps1 then Build-Clips.ps1 in pwsh from the repository root with FFmpeg on PATH. Check poses, cropping, localization and timing before replacing the curated files. Intermediate captures are disposable. Keep only final gallery and listing assets. See [credits](../Showcase/Credits.md).
