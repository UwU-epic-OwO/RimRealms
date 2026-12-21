# Local Workshop cover helper

This author-only mod redirects RimRealms Core's Workshop preview path to its own Cover.gif. The normal Mods menu still reads Core's About/Preview.png. It has no upload button, publication logic or Steam credentials. No part of this helper belongs inside Core or either module.

1. To rerender the loop from the existing artwork, run Tools/WorkshopDie.ps1 in Windows PowerShell 5.1 with FFmpeg on PATH.
2. Run Tools/WorkshopPreview/Build.ps1 in pwsh. Copy Tests/Profile/UploadHelper into a separate RimWorld Mods/RimRealmsLocalPreview folder and enable that local mod after Harmony.
3. Restart the game and use the usual upload action on the local **RimRealms – Dungeons & Drop Pods** entry. Keep the helper enabled for future uploads that should retain this cover. A mod-manager profile change may deactivate it.
4. To change the animation later, replace the helper's Cover.gif with a valid GIF below 1,000,000 bytes. To return to a static cover, disable the helper and update the item.

Valve lists GIF among the [supported primary preview formats](https://partner.steamgames.com/doc/api/ISteamUGC#SetItemPreview). Steam clients can display a still frame. Check the live listing after submission.
