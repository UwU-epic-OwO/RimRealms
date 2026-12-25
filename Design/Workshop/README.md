# RimRealms – Dungeons & Drop Pods

## Next Workshop update

The [v0.4.8 GitHub release](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.4.8) includes the Ratkin, Milira and Wolfein integrations in these descriptions. Check Steam availability separately. Harmony is required and VEF is optional.

Use [English](Showcase/Workshop-English.txt) or [简体中文](Showcase/Workshop-ChineseSimplified.txt) for Core. Both link to [credits](Showcase/Credits.md). Open the [module preview](Modules/index.html) locally to copy the Ancestries and Bestiary descriptions.

From a source checkout, run `python Design/Workshop/Showcase/preview.py` at the repository root. Open the printed HTML path to preview both languages with local artwork, switch to a narrow layout or copy the BBCode. The preview approximates Steam. The script checks UTF-8 size with Windows newlines, BBCode nesting, local assets and matching image order.

Open with Time Stop, then show character building, combat and colony life. Pair each expansion with its requirements and a visual. Use the mounted Paladin to introduce compatibility, explain what Core detects automatically, then show the Ratkin encounter. Keep the FAQ short and put caveats such as the experimental CE patch in the [compatibility guide](../../Guides/Compatibility.md). Review both languages together.

## Previous kits

[Core v0.3.2 change notes](Core-v0.3.2-Steam.txt) · VEF became optional.

The original [index.html](index.html) and Compatibility/Open-me.html contain historical copy. Use the current descriptions above for updates. The launch kit includes an offline gallery, stills and a 720p trailer. A source checkout may omit the video.

### Core update · v0.2.2

[Animated cover](RimRealms.gif) · [Author upload helper](../../Tools/WorkshopPreview/README.md)

Wizard, Warlock and Magic Initiate spell choices are available under **Class features → Retrain character** for existing characters. This Core update also stabilizes targeting rings and corrects Time Stop at wide camera zooms. Ancestries and Bestiary are unchanged.

### High magic showcase · v0.2.1

[English Workshop text](Showcase/Workshop-English.txt) · [简体中文](Showcase/Workshop-ChineseSimplified.txt) · [Change notes](Showcase/Core-Change-Notes.txt) · [12 gallery GIFs](Showcase/)

Use Time Stop as the first gallery image. The two UI tours cycle through captured screens. The Skywyrm form shown in Shapechange requires Bestiary. The descriptions use revision-pinned image URLs. The offline preview below covers the original launch kit.

## Original Workshop materials

- [Preview.png](Preview.png) is the 1024 × 576 cover used in About. Extras contains full-size art, the [banner prompt](Extras/Artwork-brief.md), stills, trailer and [credits](Extras/Trailer-credits.md).
- Gallery contains 12 numbered stills in suggested order. The Martial tray is a separate testing capture showing manual and automatic controls. Other images come from the First Spark shoot.
- Media contains four section banners and nine looping GIFs. The recommended page uses character, bear, fireball and gate. Healing, ward, rays, lightning and wish are alternatives for later updates. The Wish loop reveals the trailer’s last joke.
- [Text-only.txt](Text-only.txt) includes complete BBCode and credits without needing an image host. [Illustrated-template.txt](Illustrated-template.txt) uses eight image links. Paste [Illustrated.txt](Illustrated.txt) into the Workshop description. [Image-links.txt](Image-links.txt) includes all 13 individual embeds. The preview defaults to the [pinned media revision](https://github.com/UwU-epic-OwO/RimRealms/tree/3f9d51bb3a688af2eeb17b081404d81a3454e5b6/Design/Workshop/Media). To refresh specific assets later, commit and push the replacements, then update only those image links to the new revision. Keep the old commit reachable and the repository public.
- Check each direct link while signed out and verify the layout on a private Workshop item before publishing. The preview estimates [Valve’s description size limit](https://partner.steamgames.com/doc/api/isteamremotestorage) of 8,000 bytes using UTF-8 and Windows newlines. [Steam’s community formatting guide](https://steamcommunity.com/sharedfiles/filedetails/?id=286731518) covers image links.

## Capture notes

First Spark shows staged RimWorld 1.7.5041 gameplay with Harmony, Vanilla Expanded Framework, RimRealms Core and the three appearance mods named in the credits. No DLC or RimRealms content packs were active. The corresponding effects changes are in revision 94dff8d. The art direction uses the approved First Spark cover. Cover and header illustrations were made with OpenAI image generation. Gameplay loops are edited excerpts, with short holds at the ends and slower playback for Lightning Bolt and Fireball.

| Clip | Scene |
| --- | --- |
| character | Three cropped in-game views of Mara’s attributes, class comparison and spellbook |
| bear | The Druid takes bear form on the approach to the crops |
| fireball | The blast reaches a group of raiders |
| gate | Party members cross the fields through the linked portals |
| healing | A downed colonist rises after a healing spell |
| ward | A protective bubble forms around the caster |
| rays | Scorching Ray crosses the clearing |
| lightning | A bolt passes through a line of enemies |
| wish | The weapon arrives with its owner |

The Workshop text credits the appearance mods, Ludeon Studios and the SRD. Preserve those credits and the [project notices](https://github.com/UwU-epic-OwO/RimRealms/blob/main/NOTICE.md) when adapting the copy or sharing the footage.
