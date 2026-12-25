# RimRealms development roadmap

Build a party whose choices matter both on an expedition and back home. A wizard can turn a fight, a healer can change who makes it home, and a relic recovered from a ruin should give the colony a reason to build something new.

Keep real-time play viable with Core alone. Core owns shared rules and compatibility. Ancestries and Bestiary supply optional content. Let players keep their preferred race and creature mods without doubling powers, spawns or rewards.

## Core roadmap

This page sets development priorities. The linked designs explore how to get there. Older audits and test logs describe specific builds. Check the [player guides](../Guides/README.md) and current code for shipped behavior.

| Phase | Direction | What matters |
| --- | --- | --- |
| 1 · Ongoing | [Core maintenance](Phase1Maintenance.md) | Protect saves, make costs and outcomes clear in both languages, and balance characters, colonies and encounters together. |
| 2 · Next | [Guild contracts and magic rewards](GuildQuests.md) | Give a party a reason to leave a defended colony. Test one complete expedition, including retreat and a meaningful reward choice. |
| 3 | [Colony magic and industry](ColonyMagic.md) | Let discoveries lead to enchanting, potions, scrolls and trade. Establish the value of quest rewards before making them reproducible. |
| 4 | Expand the roster | Consider Artificer, [additional subclasses](SubclassBacklog.md#legacy-candidates), new ancestries and [legendary creatures](CreatureDesign.md). |
| 5 | Campaigns | Connect expeditions through factions, dungeons and planar travel. Explore a storyteller that responds to party strength and a crisis for high-level colonies. |
| 6 · Deferred | [Optional turn-based combat](#turn-based-combat) | Revisit once Core is stable enough to test a second combat mode. |

## The next playable milestone

A player accepts a contract, travels to the site, reads the threat, fights or withdraws, and returns home. Reloading at any stage must preserve the outcome and prevent duplicate rewards. Start with a Core-only encounter. Optional providers can add variety later.

[The Fallen Champion](GuildQuests.md#candidate-the-fallen-champion) is one candidate. A ruined fortress, an optional rescue and a leader with two allies would let us test whether different parties can solve the same problem. The encounter choice and release date remain open.

## Ideas worth revisiting

These ideas are unscheduled. Revisit them when designing the related system.

| Idea | What the player could experience | When to revisit |
| --- | --- | --- |
| Lich and phylactery | Defeating the lich buys time. Follow clues to its hidden phylactery and destroy it before the lich returns. | A later [guild contract](GuildQuests.md) with an investigation and a persistent enemy |
| Monster research | Dissect a specimen to uncover a resistance or weakness in the Bestiary field journal. | When expanding field observations and research |
| Hostile Beast Masters | Face a ranger and bonded companion who fight and retreat together. | Once raid costs, faction changes and departure rules cover both partners |
| Magic in social encounters | Silence could hurt a negotiation. Vicious Mockery could land as a real insult, optionally shown through Interaction Bubbles. | The [social spell review](Phase1Maintenance.md#future-ideas-for-social-and-situational-spells) |
| Progression-aware storyteller and endgame crisis | Face threats that reflect the party’s abilities, building toward a crisis that tests a high-level colony. | Campaign design, after comparing party strength with the threat already added by class wealth |

## Turn-Based Combat

Before prototyping [fr0’s Turn-Based Combat](https://steamcommunity.com/sharedfiles/filedetails/?id=3780195289), verify a matching RimWorld version and usable integration hooks. Let the host handle initiative, movement and action points. Reuse Core’s spells and classes. Test a small fight for double charges, reaction timing, duration changes and mid-round reloads. Switching modes must preserve resources and leave other maps running normally.
