# RimRealms development roadmap

Keep real-time play viable with Core alone. Core owns shared rules and compatibility. Ancestries and Bestiary supply optional content. Let players keep their preferred race and creature mods without doubling powers, spawns or rewards.

## Core roadmap

| Phase | Direction | What matters |
| --- | --- | --- |
| 1 · Ongoing | [Core maintenance](Phase1Maintenance.md) | Protect saves, make costs and outcomes clear in both languages, and balance characters, colonies and encounters together. |
| 2 · Integrated on main | [Guild contracts and magic rewards](../Guides/Guild.md) | Keep contract outcomes, rescues, travel and reward choices consistent across caravans, portals and reloads. |
| 3 · Includes former Phase 4 | [Industry and Artificer](Phase3Plan.md) | Artificers tune existing labs, apparel and turrets alongside [production, enchanting and trade](Phase3Status.md). Battle Smith supports Biotech mechs when available. Shared industry works without classes or DLC. Explore new ancestries and [legendary creatures](CreatureDesign.md). |
| 5 | Campaigns | Connect expeditions through factions, dungeons and planar travel. Explore a storyteller that responds to party strength and a crisis for high-level colonies. |
| 6 · Deferred | [Optional turn-based combat](#turn-based-combat) | Revisit once Core is stable enough to test a second combat mode. |

Core maintenance owns [new subclasses for the existing classes](SubclassBacklog.md#legacy-candidates) on a separate schedule.

## Ideas worth revisiting

These ideas are unscheduled. Revisit them when designing the related system.

| Idea | What the player could experience | When to revisit |
| --- | --- | --- |
| Monster research | Dissect a specimen to uncover a resistance or weakness in the Bestiary field journal. | When expanding field observations and research |
| Hostile Beast Masters | Face a ranger and bonded companion who fight and retreat together. | Once raid costs, faction changes and departure rules cover both partners |
| Magic in social encounters | Silence could hurt a negotiation. Vicious Mockery could land as a real insult, optionally shown through Interaction Bubbles. | The [social spell review](Phase1Maintenance.md#future-ideas-for-social-and-situational-spells) |
| Progression-aware storyteller and endgame crisis | Face threats that reflect the party’s abilities, building toward a crisis that tests a high-level colony. | Campaign design, after comparing party strength with the threat already added by class wealth |

## Turn-Based Combat

Before prototyping [fr0’s Turn-Based Combat](https://steamcommunity.com/sharedfiles/filedetails/?id=3780195289), verify a matching RimWorld version and usable integration hooks. Let the host handle initiative, movement and action points. Reuse Core’s spells and classes. Test a small fight for double charges, reaction timing, duration changes and mid-round reloads. Switching modes must preserve resources and leave other maps running normally.
