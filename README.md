# RimRealms – Dungeons & Drop Pods

**[简体中文主页](README.zh-Hans.md)** · [模组兼容表](Guides/Compatibility.zh-Hans.md) · [Mod compatibility](Guides/Compatibility.md)

[![Watch The First Spark, a 90-second gameplay trailer for RimRealms](About/Preview.png)](https://youtu.be/KJo929rToOY)

**[Watch the trailer](https://youtu.be/KJo929rToOY)** · [Player guides](Guides/README.md) · [简体中文入门](Guides/QuickStart.zh-Hans.md) · 中文交流 QQ 群 177795546 · [Classes](CLASS_GUIDE.md) · [Spells](Design/SpellCoverage.md) · [Report a bug](https://github.com/UwU-epic-OwO/RimRealms/issues)

What if your RimWorld colony was also your D&D party? Give your cook a spellbook, send a Druid to hold the door in bear form, and keep an eye out for raiders who brought their own Cleric.

**[GitHub release v0.4.8](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.4.8) · RimWorld 1.7** [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860218979) · English and Simplified Chinese. Core requires [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077). [Vanilla Expanded Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=2023507013) is optional starting with v0.3.2. No DLC required.

[![Time Stop suspends spells and rifle fire until the caster finishes circling the raiders](Design/Workshop/Showcase/Time-Stop.gif)](https://github.com/UwU-epic-OwO/RimRealms/releases/latest)

**Time Stop** gives your caster twelve seconds to move, shoot and cast. Every suspended projectile resumes together. [See more spells and the character builder](Design/Workshop/Showcase/).

**Already playing a colony?** You can add Core mid-save. Back up first, check your colonists’ Attributes, then save under a new name and reload. [Existing saves and optional rules](Guides/Compatibility.md#compatibility-faq)

**Playing with other mods?** Core infers bonuses from modded backstories and animal stats. The [compatibility tables](Guides/Compatibility.md) list dedicated integrations, including [race powers](Guides/Compatibility.md#race-powers), [creatures](Guides/Compatibility.md#dragons-and-monster-packs) and [combat equipment](Guides/Compatibility.md#combat-and-equipment).

## Returning to a colony?

| What changed in 0.4.x | Where to look |
| --- | --- |
| v0.4.7–v0.4.8 add free manual targeting of downed enemies, allies, walls and scenery; Action Surge is six seconds of self haste. v0.4.8 limits real RimWorld ignition to actual fire bursts and strong lightning—Heat Metal and weak shocks do not ignite. | [Targeting rules](Design/TargetingRules.md) · [Polish pass](Design/PolishPass.md) |
| Constitution now contributes vitality per level. Experimental body HP returned in v0.4.6 for saves with the opt-in flag. | [Read the sheet](Guides/Characters.md#base-damage-resistance) · [Check your save](Guides/Combat.md#experimental-health) |
| Enemies can cast Power Word Kill by default. Lower the hostile cap to rank 6 to exclude it. | [Raid settings](Guides/Combat.md#adjusting-raid-difficulty) |
| Class levels affect pawn value. Disabling classes for colony slaves permanently clears their class progress. | [Recruitment and wealth](Guides/Characters.md#recruitment-and-colony-wealth) |
| Choose cantrips per class. Automatic casting preserves concentration. | [Spellbook](Guides/Casting.md#spellbook-and-resource-recovery) · [Targeting](Guides/Casting.md#casting-and-rituals) |

## Your first colony

1. **Install Core.** Back up your save and follow the [manual installation instructions](Guides/Development.md#manual-installation). Load Harmony, RimWorld Core, then RimRealms. Restart the game.
2. **Choose a class.** Select a colonist and open **Attributes → Choose class**. Your first level is free. Work and combat earn XP. Mix 12 classes across 20 levels. Choose from [70 subclasses](CLASS_GUIDE.md).
3. **Prepare for a raid.** Choose spells while undrafted. In battle, open **Martial**, **Spells** or **Reactions** beside Draft. Right-click a supported ability to set when it fires automatically.

| Explore Core | What you'll find |
| --- | --- |
| [Characters](Guides/Characters.md) | Ability scores, backgrounds, feats and multiclassing |
| [Combat](Guides/Combat.md) | Reactions, wards, conditions and classed raiders |
| [Magic](Guides/Casting.md) | Spell slots, saving throws and Metamagic |
| [Healing and necromancy](Guides/Healing.md) | Wounds, disease, resurrection and raising the dead |
| [Companions](Guides/Companions.md) | Beast Master, spirit workers and long-term summons |
| [Travel](Guides/Travel.md) | Gates, teleportation circles and moving supplies |

## Optional packs and development

Combat Extended support is experimental. The [appearance mods in the trailer](Design/Trailer/Credits.md) are optional.

The [latest GitHub release](https://github.com/UwU-epic-OwO/RimRealms/releases/latest) includes Core and two optional downloads. [Ancestries](Guides/Ancestries.md) adds playable lineages and mixed heritage with Biotech. [Bestiary](Guides/Bestiary.md) adds monsters, dragons and expeditions.

Core maintenance continues alongside planning for [guild contracts and quest rewards](Design/GuildQuests.md). Guild contracts are a proposal for Phase 2. Bestiary’s [existing expeditions](Guides/Bestiary.md#caravan-expeditions) are playable today.

[Core roadmap](Design/Compatibility.md#core-roadmap) · [Build and test](Guides/Development.md) · [Release checks](Design/CoreReleaseChecks.md)

Free, unofficial community project. Original contributions are licensed under [CC BY-NC-SA 4.0](LICENSE). See [credits and attribution](NOTICE.md) for the RimWorld and SRD terms.
