# Workshop artwork and previews

Keep gallery files, preview tools and author uploads outside the player packages. The [Core English](Showcase/Workshop-English.txt) and [Simplified Chinese](Showcase/Workshop-ChineseSimplified.txt) descriptions are source material for the publishing owner. Check version, class counts, screenshots and gameplay claims against the intended build before reuse.

The latest [0.7.1 release notes](Showcase/Release-0.7.1.md) and [Steam changelog](Showcase/Workshop-0.7.1.txt) are bilingual. The gallery kit still reproduces the 0.7.0 launch presentation.

The 0.7.0 [English patch notes](Showcase/PatchNotes-English.txt) and [Simplified Chinese patch notes](Showcase/PatchNotes-ChineseSimplified.txt) go in the Steam change notes field for the same release.

Run `python Design/Workshop/Showcase/preview.py` at the repository root. Open the printed HTML path, select a description or patch notes in either language and use **Copy BBCode** to copy just that field. Append `?notes&zh` to open the Chinese patch notes directly. **Mobile** switches to a narrow layout. The preview approximates Steam. The script checks UTF-8 size with Windows newlines, BBCode nesting, local assets and matching image order.

For 0.7 run `python Design/Workshop/Showcase/preview.py --kit`. Extract `Tests/Profile/WorkshopReview/RimRealms-Workshop-0.7.0.zip` and open Preview.html. Each gallery contains 15 JPGs and seven looping GIFs in upload order. Rebuild the five gameplay loops with `Frontier/Build-Loops.ps1` after updating the source GIFs. The other two animations use the bilingual Kin and Creatures reels. Each gallery file must stay below our 950,000-byte target. If Steam rejects a GIF or displays only a still frame, substitute the matching numbered JPG from Fallback-EN or Fallback-ZH. Use one set, or pick individual images for a shared Steam gallery. The new [Frontier artwork](Frontier/) uses current portraits, creatures and gameplay. The older Gallery and Gallery-ZH directories supply selected spell, planner and colony scenes. Keep the animated Workshop item thumbnail separate from the in-page Welcome GIF.

Edit the Markdown notes in [English](Showcase/PatchNotes-English.md) and [Simplified Chinese](Showcase/PatchNotes-ChineseSimplified.md) alongside the matching Steam BBCode files. The preview checks that headings, bold text and bullet content agree.

[Former module listings](Modules/README.md) now carry short migration notices. Their older galleries are historical references.

## Artwork

- [Cover](Preview.png), [animated cover](RimRealms.gif) and [author preview helper](../../Tools/WorkshopPreview/README.md).
- [Extras](Extras/) contains master artwork, [banner brief](Extras/Artwork-brief.md), [archived stills](https://github.com/UwU-epic-OwO/RimRealms/tree/v0.7.1/Design/Workshop/Extras/Stills) and [trailer credits](https://github.com/UwU-epic-OwO/RimRealms/blob/v0.7.1/Design/Workshop/Extras/Trailer-credits.md).
- [Compatibility](Compatibility/) contains the optional integration footage. [Showcase](Showcase/) contains the gameplay captures and [credits](Showcase/Credits.md).
- [Media](Media/) contains banners and the following clips.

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
