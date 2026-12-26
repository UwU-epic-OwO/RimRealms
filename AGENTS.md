## Core edits

Before changing Core, read [Core architecture](Design/CoreArchitecture.md) and the [gameplay regression checklist](Design/GameplayReview.md). Follow the folder ownership, shared rules and relevant checks. Record remaining gaps honestly.

# Release workflow

Push every project commit to GitHub in the same task, including development work between releases. Verify the remote branch matches the local commit. Reserve versioned releases for Workshop-ready builds.

Whenever a Steam Workshop update is ready to upload, push the verified changes to GitHub and publish a matching versioned GitHub release in the same task. Include the Core, Ancestries and Bestiary ZIPs, identify unchanged downloads, and provide English and Simplified Chinese release notes. Verify the published tag and asset hashes against the tested build. Keep local upload tools out of the player ZIPs.

Leave Steam submission to the author unless they explicitly request it. Keep unrelated work out of the release commit.
