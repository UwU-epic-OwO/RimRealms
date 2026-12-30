# RimRealms development roadmap

Keep real-time play viable with Core alone. Core owns shared rules and compatibility. Core loads ancestry content with Biotech. Core includes the Bestiary and saves the encounter switch per colony. Let players keep their preferred race and creature mods without doubling powers, spawns or rewards.

## Core roadmap

The next update combines Core polish with Ancestries and Bestiary work to prepare for quests and campaigns. Individual additions are still open.

| Work | Next decision |
| --- | --- |
| Core | Test [Guild rewards and travel](GuildQuests.md) alongside [industry and Artificer](IndustryChecks.md). Compare quest, crafting and trade costs in actual colonies. Check old saves, interrupted jobs and repeat claims before changing the balance. |
| Creature providers | Review [creature and ancestry coverage](CreatureDesign.md) against [existing providers](../Guides/Compatibility.md). Look for a daily-life trait and a legendary encounter with a visible countermeasure. Test Bestiary with and without Biotech. |
| Campaigns | Explore linked expeditions, factions, dungeons and [planar travel](SpellAudit.md#future-map-support). Decide how persistent consequences work across travel, failure and reloads. |
| Deferred | Revisit [turn-based combat](#turn-based-combat) once Core can support testing a second combat mode. |

Keep [maintenance](CoreMaintenance.md) and [subclass candidates](SubclassBacklog.md) on their own schedules. See [development and testing](../Guides/Development.md) for build instructions.

## Ideas worth revisiting

These ideas are unscheduled. Revisit them when designing the related system.

| Idea | What the player could experience | When to revisit |
| --- | --- | --- |
| Monster research | Dissect a specimen to uncover a resistance or weakness in the Bestiary field journal. | When expanding field observations and research |
| Hostile Beast Masters | Face a ranger and bonded companion who fight and retreat together. | Once raid costs, faction changes and departure rules cover both partners |
| Magic in social encounters | Silence could hurt a negotiation. Vicious Mockery could land as a real insult, optionally shown through Interaction Bubbles. | The [social spell review](CoreMaintenance.md#future-ideas-for-social-and-situational-spells) |
| Progression-aware storyteller and endgame crisis | Face threats that reflect the party’s abilities, building toward a crisis that tests a high-level colony. | Campaign design, after comparing party strength with the threat already added by class wealth |

## Turn-Based Combat

Before prototyping [fr0’s Turn-Based Combat](https://steamcommunity.com/sharedfiles/filedetails/?id=3780195289), verify a matching RimWorld version and usable integration hooks. Let the host handle initiative, movement and action points. Reuse Core’s spells and classes. Test a small fight for double charges, reaction timing, duration changes and mid-round reloads. Switching modes must preserve resources and leave other maps running normally.
