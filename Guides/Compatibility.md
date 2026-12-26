# Mod compatibility

**[简体中文对照表](Compatibility.zh-Hans.md)** · [All guides](README.md) · [Downloads](https://github.com/UwU-epic-OwO/RimRealms/releases/latest)

[Combat and equipment](#combat-and-equipment) · [Races](#races-and-xenotypes) · [Creatures](#dragons-and-monster-packs) · [Appearance](#appearance-and-animation) · [Automatic support](#automatic-support) · [FAQ](#compatibility-faq)

**RimWorld 1.7** · Core requires Harmony and no DLC. Install only the mods you want with their own dependencies. The integrations below come with Core. Ancestries and Bestiary add content separately.

**[Core v0.4.7](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.4.7)** includes the race powers, Ratkin voices and inventory integration below. Check the version of your own download. Experimental and partial integrations are marked separately.

<a id="optional-mod-support-in-core"></a>

## Combat and equipment

| Mod | What works | Limits and setup |
| --- | --- | --- |
| [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) | Loads Core’s gameplay patches. | **Required.** Load before RimWorld Core. |
| [Vanilla Expanded Framework (VEF)](https://steamcommunity.com/sharedfiles/filedetails/?id=2023507013) | Detects physical shields and energy bubbles. Shield Master and Protection can use a physical off-hand shield. | Optional since v0.3.2. Load before RimRealms. A bubble does not count as a physical shield. |
| [Combat Extended (CE)](https://steamcommunity.com/sharedfiles/filedetails/?id=2890901044) | Quick Toss uses CE ballistics. Precision Attack recognizes firearms. War Priest checks ammo. Champion uses CE melee criticals. Mage Armor uses CE plate values. Includes wound infection checks. | **Experimental.** Keep default vitality-based damage reduction. CE handles ammo and projectiles. In 0.5.0, load the gun before checking [rune damage](Guild.md#bring-magic-home). |
| [Nice Health Tab](https://steamcommunity.com/sharedfiles/filedetails/?id=3328729902) | **0.5.0 preview.** Keeps the Core effects panel visible inside the medical column. | [Checked in both languages](../Design/CoreReleaseChecks.md#v050-health-tab-compatibility) without VEF. |
| [RPG Style Inventory Revamped](https://steamcommunity.com/sharedfiles/filedetails/?id=2478833213) | The gear tab includes Mage Armor in its overall armor readout. | Display only. Disabled when CE is active. |
| [Giddy-Up 2 Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3674332861) | Ride a summoned Faithful Steed. Eligible mounts follow through Misty Step and Arcane Gate. [Skywyrm controls](#riding-dragons). | Mount eligibility and restricted areas follow Giddy-Up settings. |

**Using Tasty Armory?** Load CE first. The High Medieval arming sword passed the Bladesong check. The pack also logged a separate headscarf patch error. [Test notes](../Design/SubclassBacklog.md)

![Dragonborn Paladin summoning and riding a Faithful Steed](../Design/Workshop/Compatibility/Faithful-Steed.gif)

## Races and xenotypes

| Mod | What works | Limits and setup |
| --- | --- | --- |
| [Joe’s DnD Xenotypes](https://steamcommunity.com/sharedfiles/filedetails/?id=3568994651) | Lineage powers, Tabaxi sprints, Warforged repairs and Undead rules. Joe’s Returning Soul handles Undead revival. | Requires Biotech. With Ancestries, Auto leaves shared family spawns to Joe’s. |
| [Humanoid Alien Races (HAR)](https://steamcommunity.com/sharedfiles/filedetails/?id=839005762) | Core recognizes the specific races below on existing and new pawns. | Install HAR when the race requires it. Other HAR races do not automatically gain unique powers. |
| [Squeaky Ratkin](https://steamcommunity.com/sharedfiles/filedetails/?id=3758115669) | Warren Run requests a combat squeak on activation. | The voice mod controls playback. The dash works without it. |

<a id="development-branch-powers"></a>

### Race powers

These powers apply to the original races or xenotypes. Their mods still control appearance, reproduction and existing abilities.

Open **Attributes → Ancestry** for traits. Use **Martial** to activate powers and right-click for automatic use. Each charge recovers separately after 24 colony hours. [Exact values and triggers](Ancestries.md#workshop-ancestries-in-core)

**Pick one Revia edition.** Loading both caused world generation errors. Both editions, MoeLotl and Miho listed support through 1.6 when tested. Try them on a copy of your save.

| Race mod | Passive benefit | Activated power |
| --- | --- | --- |
| [NewRatkinPlus](https://steamcommunity.com/sharedfiles/filedetails/?id=1578693166) | Mining and plant work +20% | **Warren Run** · Move faster and take less damage for 6 seconds. |
| [Milira Race](https://steamcommunity.com/sharedfiles/filedetails/?id=3256974620) | Research +20% | **Dawn Mantle** · Temporary HP for 30 seconds. Excludes Milian machines. |
| [Wolfein Race](https://steamcommunity.com/sharedfiles/filedetails/?id=3473140562) | Movement +8% | **Pack Howl** · You and nearby allies deal 35% more melee damage for 12 seconds. |
| [Kiiro Race](https://steamcommunity.com/sharedfiles/filedetails/?id=2988200143) | Plant work +20% | **Cat’s Flurry** · Shorter melee cooldowns and staggers for 8 seconds. |
| [Rabbie the Moonrabbit](https://steamcommunity.com/sharedfiles/filedetails/?id=1837246563) | Construction +20% | **Moonlit Volley** · Faster aiming and ranged attacks for 10 seconds. |
| [Kurin HAR Edition](https://steamcommunity.com/sharedfiles/filedetails/?id=2326430787) | Negotiation +20% | **Foxfire Veil** · Reveal hidden enemies within 9 cells and take less damage for 8 seconds. |
| [Bun Race](https://steamcommunity.com/sharedfiles/filedetails/?id=2108324996) | Caravan foraging +25% | **Spring Step** · Double speed and 90% lower trap trigger chance for 6 seconds. |
| [MoeLotl](https://steamcommunity.com/sharedfiles/filedetails/?id=3292351432) | Immunity gain +15% | **Second Spring** · Heal your own fresh wounds. Core also skips missing vacsuit art references. |
| [Miho](https://steamcommunity.com/sharedfiles/filedetails/?id=2816826107) | Tend quality +15% | **Spirit Balm** · Heal the worst eligible wound on a visible ally within 6 cells, including yourself. |
| [Revia HAR](https://steamcommunity.com/sharedfiles/filedetails/?id=2020041005) | Hunting stealth +20% | **Blood Hunt** · Move and strike faster for 12 seconds. Choose one edition. |
| [Revia Biotech](https://steamcommunity.com/sharedfiles/filedetails/?id=2893157989) | Hunting stealth +20% | **Blood Hunt** · Same 12-second boost. Requires the original Revian xenotype, not individual genes. |
| [Monolyn](https://steamcommunity.com/sharedfiles/filedetails/?id=3742031864) | Social impact +20% | **Guardian Lantern** · Light the area and grant temporary HP to yourself and nearby allies for 12 seconds. |

**Miho on 1.7** · Tests used [Miho Fix](https://steamcommunity.com/sharedfiles/filedetails/?id=3763119008) after a RemoteRepairer implant error during pawn generation. Both Revia editions passed separate colony and reload checks on 1.7.5041.

![Ratkin Wizard casting Scorching Ray at a Menagerie Beholder in a Medieval Overhaul hall](../Design/Workshop/Compatibility/Ratkin-Wizard.gif)

## Dragons and monster packs

| Mod | What works | Limits and setup |
| --- | --- | --- |
| [Mooloh’s DnD Menagerie](https://steamcommunity.com/sharedfiles/filedetails/?id=2751849453) | 17 species recognized. Creature types affect spells, healing and XP. Selected forms gain powers such as Displacer Beast Blur. | Native creatures keep their original attacks, including Beholder rays. |
| [Alpha Animals](https://steamcommunity.com/sharedfiles/filedetails/?id=1541721856) | 10 species recognized. Selected forms include Forsaken Behemoth fire breath. | Alpha Animals controls the original animal’s breath attack. |
| [Medieval Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3219596926) | **Partial** · Spells classify the Ancient Troll as a Giant and both Mimics as Monstrosities. | None of the three is a playable form. Bestiary can also use the troll and rustic chest mimic. |
| [Dragons Descent](https://steamcommunity.com/sharedfiles/filedetails/?id=2026992161) | Preliminary profiles for 11 dragons, a drake and a talbuk. | **Unverified on 1.7.** Based on 1.6 definitions. |

**Can I become one?** Open **Creature** for type, source, powers and defeat XP. Search **Shapechange** or **True Polymorph** by mod, species or ability. Recognition alone does not unlock a form. Wild Shape and Polymorph use eligible beasts.

<details>
<summary>Creature rules, XP and duplicate encounters</summary>

- Dragons can be trained but cannot receive Animal Friendship, Awaken, Animal Messenger or a Ranger bond. Previously awakened pets keep their voice. Unknown animals normally count as beasts.
- Steel and stone golems reject ordinary healing. Flesh golems can receive wound healing. Fungal husks count as undead.
- Growth scales defeat XP using the average of life-stage health and melee factors, capped between 10% and 200%. Raid costs stay unchanged. Colony animals award no defeat XP.
- [Bestiary](Bestiary.md) can use Menagerie’s owlbear or Medieval Overhaul’s ancient troll and rustic chest mimic. Under **World rules → World & creatures**, Auto prefers supported alternatives. Off stops future Bestiary encounters for that species. Other mods keep their own spawn rules.
- A recognized wild dragon pauses new dragon visits unless you enable **Allow visits alongside other wild dragons**. Tamed dragons never block visits.

</details>

## Appearance and animation

| Mod | What works | Limits and setup |
| --- | --- | --- |
| [Facial Animation](https://steamcommunity.com/sharedfiles/filedetails/?id=1635901197) | Hides the original face when a form or disguise replaces the body. | Reverting restores the original appearance. |
| [Show Me Your Hands](https://steamcommunity.com/sharedfiles/filedetails/?id=2475965842) | Hides separately drawn hands during transformations, Blur and invisibility. | Normal hand settings stay intact. |
| [Melee Animation](https://steamcommunity.com/sharedfiles/filedetails/?id=2944488802) | Filters this mod’s separate hand renderer when the original pawn is hidden. | **Partial.** Transforming during an active duel remains untested. |

**Tested alongside Core** · Facial Animation Experimentals, UNAGI Facial Animation and its Biotech pack, Pumpkin Hairstyles and Nice Hands Retexture appeared in visual tests. These checks covered the tested combinations only.

<a id="creatures-and-mod-compatibility"></a>

## Automatic support

**No dedicated patch?** Core reads ordinary race and backstory definitions at startup. It builds its own local data without editing the other mod. Dedicated profiles take priority.

| Content | Default behavior |
| --- | --- |
| Modded backstories | Skill gains suggest ability bonuses. With no recognized positive skill, the backstory gets a consistent pair of +1 bonuses. |
| Modded animals | Size, health, speed, predation, trainability and petness determine base scores. Eligible beasts can appear in Wild Shape. |
| Other races | Unmapped non-animals, including mechs, get no inferred species bonuses. A replacement pawn or stat system may need its own patch. |
| [Better Gene Inheritance](https://steamcommunity.com/sharedfiles/filedetails/?id=3046776238) | Its xenogene setting determines whether implanted genes can pass to children. An implant alone does not change family identity. |

<details>
<summary>Adjust inference and animal stats</summary>

- **Infer missing animal templates and backstory bonuses** starts enabled. Turning it off preserves existing rolls. When enabled, a saved animal missing a profile can receive one.
- **Limit modded forms to mapped creatures** restricts the picker. Use the race’s ThingDef name for exclusions.
- **Species baseline** measures a bear against a typical bear. A grizzly at Strength 19 gets no extra melee damage. At 20 it gets +28%. **Normalize animal effects against the human score curve** instead divides out the expected species factor, giving about +16.3% at 20. Hover over a stat for the breakdown.

</details>

## Riding dragons

With [Bestiary](Bestiary.md#wild-skywyrms) and Giddy-Up, tame an adult Skywyrm and train **Attack** and **Guard**. Use the mount order. All four variants qualify under default settings.

| Action | Check first |
| --- | --- |
| **Soar** | Draft the rider. Pick an empty outdoor cell within 15 cells along a clear route. Both wings need at least half health. Avoid forbidden riding areas. |
| **Breath** | Select the rider to aim. The jaw and breath sac each need at least half health. Rider and mount share the cooldown and Auto breath toggle. Auto prioritizes the rider’s target and skips allies. |
| **Teleport** | If the destination forbids riding, the rider dismounts first. Downed riders lose control. Dismount to use the rider’s own wings. |

Check injuries in **Creature**. A grounded Skywyrm can still carry a rider if Giddy-Up permits it. With default settings the Forsaken Behemoth is mountable, the decay drake and faerie dragon are not.

<a id="常见问题"></a>

## Compatibility FAQ

[简体中文常见问题](Compatibility.zh-Hans.md#常见问题)

**Can I add Core mid-save?** Yes. Back up first. Load Harmony → RimWorld and active DLC → optional frameworks → Core → optional packs. Restart, check **Attributes**, save under a new name and reload. Existing skills, passions and backstories stay intact. Ability scores can affect stats immediately. Restore the original backup to uninstall.

**Older colony?** v0.4.6 restores [experimental body HP](Combat.md#experimental-health) for saves that retained the option. Saves without the flag use vitality-based damage reduction. Choose the model when starting a new colony. Older saves can opt into combat and illness saves in **World rules**. Spell saves work independently. Updating in place preserves the original RimDND package ID and save keys.

**Which packs do I need?** [Ancestries](Ancestries.md) adds inheritable xenotypes and requires Biotech. [Bestiary](Bestiary.md) adds creatures and encounters without DLC. Keep packs enabled once their content enters the save. Update older Bestiary builds alongside Core.

**Does combat roll twice?** RimWorld handles accuracy, cover and armor. Spells can call for a separate d20 save. Check **Saving throws** for the result. [Combat guide](Combat.md)

**My mod is missing.** Other RPG bonuses can stack. RPG成长系统, 边缘仙路, 华夏, 联合轻工, 长征文化 and 边缘星际 remain unverified. Individual Vanilla Expanded modules need their own checks. [Report a conflict](https://github.com/UwU-epic-OwO/RimRealms/issues) with versions, Workshop links, DLC, load order, reproduction steps and a log with personal information removed. [Test coverage](../Design/CoreReleaseChecks.md)
