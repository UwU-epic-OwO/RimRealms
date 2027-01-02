# Winter wolf pilot

Read left to right — vanilla timber wolf, shipped winter wolf, previous pilot (revision 2), new pilot (revision 3). The four adult rows show south, east, north and mirrored west. The last row checks the smallest stage facing east.

![Gameplay zoom](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/WinterWolf/Gameplay.png) ![Closer zoom](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/WinterWolf/Close.png)

[Gameplay grayscale](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/WinterWolf/Gameplay-Gray.png) · [Close grayscale](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/WinterWolf/Close-Gray.png)

RimWorld 1.7.5041, isolated Core quicktest with a local art test mod. These are native pixel crops from the same paused 1280×800 scene at camera sizes 14 and 7.8. Labels sit outside the captures. Separate pawns were generated at four years and 0.1 years. The test used the Bestiary wolf definitions without the gameplay power component and separate kinds for the two pilots. Confirmed adult draw sizes were 1.95, 1.80, 2.30 and 2.30 respectively. Pup sizes were 1.05, 0.90, 1.15 and 1.15. The size change is part of the proposal.

![Source texture details for revisions 2 and 3](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/WinterWolf/Detail.png)

Revision 3 joins a tapered upper lid to the pupil and sweeps the cheek and mane into curved tips. Paired contours vary the ink width. A separate Gaussian blur softens the lower mane stroke and its shadow. Clipped radial washes give the hind leg a warm ivory patch against the cool underside. The detail panel above uses cropped texture pixels. Judge the result on the map first.

Run `pwsh -STA -File Design/ArtReview/WinterWolf/Draw.ps1` from the repository root to regenerate only the three [pilot textures](https://github.com/UwU-epic-OwO/RimRealms/tree/v0.7.1/Design/ArtReview/WinterWolf/Pilot). These boards predate production integration. The [creature redraw](https://github.com/UwU-epic-OwO/RimRealms/blob/v0.7.1/Design/ArtReview/Redraw/README.md) uses revision 3 and its three proposed living draw sizes.

![First pilot and revised proportions at the same zoom in separate colonies](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Design/ArtReview/WinterWolf/Revision.png)

Revision 2 narrowed the skull and ruff in front and rear views, drew in the waist between ribs and hips and added a shallow dip to the back in profile. Revision 3 keeps those proportions. Motion, snow, night, juvenile scale, dense packs and blind recognition remain untested.
