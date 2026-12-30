## Save and setup policy

For 0.7 development, support saves from the released 0.6.2 build. Do not preserve or migrate unpublished development formats, definitions or settings. Put colony-wide choices that matter from the start at the front of Quick Start and identify what locks at landing.

## Core edits

Before changing Core, read [Core architecture](Design/CoreArchitecture.md) and the [gameplay regression checklist](Design/GameplayReview.md). Follow the folder ownership, shared rules and relevant checks. Record remaining gaps honestly.

## Finish the whole player-facing change

- Include the in-game guide in rule and UI reviews. Flag changed player steps for the guide maintainer, especially commands outside the sheet. Check both `Languages/*/Keyed/Guide.xml` files against the live feature. Chapter order and availability live in `Source/UI/Guide.cs`. Run the smoke build with `-rrguide` in a disposable autostart colony, then repeat with Chinese preferences and `-rrchinese`. Inspect the screenshots and `guide.txt`. Check optional chapters with and without their content.
- Trace each rule change from the shared implementation to every explanation of it. Search by stable ID, English name, old wording and old numbers. Include commands, spellbook, planner, tooltips, stat reports, active effects, settings help, XML definitions and applicable modules. Derive values from the live rule where possible.
- Update English and Simplified Chinese in the same change. Check formatted strings with real arguments, plurals, units, fallbacks and mixed-language fragments. Keep persistent identifiers independent of translated labels.
- Run `Tests/Localization.ps1` and the relevant gameplay checks. Matching key counts cannot detect a stale rule or a missing translation for a composed string. For UI changes, inspect the affected screen in both languages and verify the test actually selected that language. Record untested paths explicitly.
- Update affected regression tests and generated inventories. A failed test may have the wrong setup. Check prerequisites such as draft state, learned and prepared spells, range, resources and recovery before modifying gameplay. Keep the assertion that guards the original behavior.
- Follow the [recurring failures checklist](Design/GameplayReview.md). Add a brief entry with an example and a reproducible check whenever a new failure pattern emerges. Leave publishing copy and public guides to their assigned owner and flag any required updates.

# Release workflow

Push every project commit to GitHub in the same task, including development work between releases. Verify the remote branch matches the local commit. Reserve versioned releases for Workshop-ready builds.

Whenever a Steam Workshop update is ready to upload, push the verified changes to GitHub and publish a matching versioned GitHub release in the same task. Include the Core, Ancestries and Bestiary ZIPs, identify unchanged downloads, and provide English and Simplified Chinese release notes. Verify the published tag and asset hashes against the tested build. Keep local upload tools out of the player ZIPs.

Leave Steam submission to the author unless they explicitly request it. Keep unrelated work out of the release commit.
