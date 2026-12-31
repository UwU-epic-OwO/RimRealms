# Xenotypes and genes

The current gallery checks 37 definitions using 31 images. The extra page covers Keen Senses, Light Frame, Burrower and seven higher metabolism levels sharing AncestralReserve. See [English](ExtraEnglish.png) and [Simplified Chinese](ExtraChinese.png). Pass the English profile first and the Chinese profile second to Check.ps1. Set the latter's langFolderName to `ChineseSimplified (简体中文)` on RimWorld 1.7.

[Biotech reference](Vanilla.png) · [RimRealms in Chinese](Chinese.png) · [RimRealms in English](English.png)

The reference is a local game capture. Only original drawings go in the player texture folders. Keep xenotypes monochrome at 64 px. Check the silhouette at 26 UI units with the game's tint. Use 128 px transparent images for genes. The game draws the category frame and label. Compare the icon both on its own and in GeneUIUtility.DrawGeneDef. Stature uses the game's plain white body convention. Scales, resistances and metabolism use a small palette. Read the four levels by counting the blocks below the stomach.

Run Draw.ps1 to regenerate the PNGs. Run Check.ps1 to verify dimensions, distinct files, clear edges, tint and definition paths. The three bloodline genes belong to Core, so those icons must resolve without the Ancestries folder. Keep the other textures in Biotech/Ancestries.

For live review, refresh the mod in a disposable RimWorld 1.7 copy in Tests/Profile. Run BuildStudy.ps1 -GameDir with that copy. Use a fresh -quicktest profile with Harmony, Core, Biotech, RimRealms and local.icons last. The probe captures vanilla.png and custom.png, writes icons.txt and exits. Use English and ChineseSimplified preferences separately. Pass the two profile paths to Check.ps1 -Profiles. Confirm the first line of each icons.txt and read the actual labels. These are purpose-built comparison sheets using game controls, not a walkthrough of the character editor.
