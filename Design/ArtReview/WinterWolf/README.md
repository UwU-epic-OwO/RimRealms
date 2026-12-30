# Winter wolf pilot

Review the right column against the vanilla timber wolf on the left and the current winter wolf in the middle. The four adult rows show south, east, north and mirrored west. The last row checks the smallest stage facing east.

![Gameplay zoom](Gameplay.png) ![Closer zoom](Close.png)

[Gameplay grayscale](Gameplay-Gray.png) · [Close grayscale](Close-Gray.png)

RimWorld 1.7.5041, isolated Core quicktest with a local art test mod. These are native pixel crops from the same paused 1280×800 scene at camera sizes 14 and 7.8. Labels sit outside the captures. Separate pawns were generated at four years and 0.1 years. The test used the Bestiary wolf definitions without the gameplay power component and a second kind for the pilot. Confirmed adult draw sizes were 1.95, 1.80 and 2.30 respectively. Pup sizes were 1.05, 0.90 and 1.15. The size change is part of the proposal.

Run `pwsh -STA -File Design/ArtReview/WinterWolf/Draw.ps1` from the repository root to regenerate only the three original [pilot textures](Pilot). Production art and definitions remain unchanged.

The darker rim holds against grass and the belly tuck separates the chest from the haunch. The shoulder ruff still looks more angular than the timber wolf's. Trees sit behind the pilot in the north and pup rows. Motion, snow, night, juvenile scale, dense packs and blind recognition remain untested.
