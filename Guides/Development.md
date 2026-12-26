# Development and testing

[RimRealms](../README.md) / [All guides](README.md)

Use a separate test profile and disposable saves for the developer tools and smoke tests.

[Manual installation](#manual-installation) · [Build and verify](#build-and-verify) · [Developer testing](#developer-testing) · [Screenshot capture](#screenshot-capture) · [Development plans](#development-plans)

## Manual installation

The repository includes the compiled Core mod for RimWorld 1.7. You can try it without a development environment.

1. Back up your colony. Install [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077). [Vanilla Expanded Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=2023507013) is optional starting with v0.3.2.
2. [Download the current source archive](https://github.com/UwU-epic-OwO/RimRealms/archive/refs/heads/main.zip) and extract it outside RimWorld. Create a folder named `RimRealms` inside the game's `Mods` folder.
3. Copy the **About**, **Assemblies**, **Defs**, **Patches**, **Biotech**, **LoadFolders.xml**, **Languages**, **Sounds** and **Textures** items along with **LICENSE** and **NOTICE.md** into that folder. Check that `Mods/RimRealms/About/About.xml` exists. Keep the optional packs and development files outside this folder.
4. Enable Harmony, RimWorld Core and RimRealms in that order. Restart the game. Select a colonist and open **Attributes**.

Upgrading from RimDND? Replace the previous installation in place to avoid loading the same package twice.

## Build and verify

Use PowerShell and a .NET SDK (8 or newer). Run `./Build.ps1` to compile the release DLL against the local game. Pass `-GameDir` for another install. Run `./Tests/Check.ps1` in a fresh PowerShell 7.6 process for the assembly and definition checks. Use a new process after rebuilding to avoid reusing the previously loaded DLL.

Deploy **About**, **Assemblies**, **Defs**, **Patches**, **Biotech**, **LoadFolders.xml**, **Languages**, **Textures**, **Sounds**, **LICENSE** and **NOTICE.md** under one RimRealms mod folder. Keep the project and test profiles outside the game's Mods directory. Build.ps1 accepts -WorkshopDir pointing at the Steam Workshop 294100 folder containing Harmony. See the [framework compatibility tests](../Design/Frameworks.md). Run `./Tests/Progression.ps1` in a separate PowerShell process for XP, training, saves and all 70 subclasses and mixed builds.

`Build.ps1 -Smoke` writes a separate development DLL to Tests/Probe. The probe is for an isolated test profile only. With the explicit -rimdndprobe argument it opens the sheet, writes a test save and exits. Use `-rrlanding` separately with Core and RimRealms in a clean profile without an autostart save to generate a Crashlanded world, apply point buy and a rearranged roll on separate pawns, check their scores after the pods open, and spend both joining allowances. Adding `-rrpsi` exercises both psionic subclasses in the same disposable colony with or without Royalty. The test writes screenshots and `landing.txt` to the test profile and exits. For combat conditions, run the probe with `-rimdndclass -rrcontrol` on a disposable three-colonist test save, then load its ConditionCheck save with `-rimdndclass -rrcontrol -rimdndreload` to verify expiry and live firing. Include both Defs and Patches when installing. Never ship that DLL. Check [Core architecture](../Design/CoreArchitecture.md) and [gameplay regression guidance](../Design/GameplayReview.md) before changing Core. See the [roadmap](../Design/Compatibility.md#core-roadmap) for priorities.

Run `pwsh -NoProfile -File Tests/Preparation.ps1` after building to check class limits and multiclass swaps. Run `pwsh -NoProfile -File Tests/Localization.ps1` to check English and Chinese keys, placeholders and the Biotech language folder.

## Developer testing

Enable **Development mode** in RimWorld options. Select one or more classed colonists and press **DEV: Add XP**. Grant the missing XP for the next level or for level 20, choose a preset, or enter a positive whole number per pawn. Above-cap XP is discarded. Use the planner to choose classes and features. Give an unclassed pawn its free first level before granting XP.

## Screenshot capture

The development build supports `-rimdndscreens` with a dedicated test profile containing an autostart colony. It pauses the simulation, selects a colonist, captures four PNGs and an optional animal sheet in the profile directory, then exits. This flag has no effect in the release build.

## Development plans

Regenerate [the class guide](../CLASS_GUIDE.md) with `pwsh -NoProfile -File Tests/ClassGuide.ps1` after catalog changes. Keep the [English](Compatibility.md) and [Chinese](Compatibility.zh-Hans.md) compatibility tables aligned.

[Phase 1 maintenance](../Design/Phase1Maintenance.md) covers save migration, targeting and balance checks. [Guild contracts and rewards](Guild.md) are integrated into Core on main. See the [Guild design notes](../Design/GuildQuests.md) for implementation details. See the [roadmap](../Design/Compatibility.md#core-roadmap) for later phases.
