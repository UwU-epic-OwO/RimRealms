# Development backlog

[Player compatibility tables](../Guides/Compatibility.md) · [简体中文兼容表](../Guides/Compatibility.zh-Hans.md) · [Core roadmap](#core-roadmap) · [Guild proposal](GuildQuests.md)

<a id="after-v030"></a>

## Current baseline

[GitHub v0.4.6](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.4.6) includes the restored save-specific health option. The three ZIPs carry the same release number. Only Core changed from v0.4.5. Check the Workshop listing separately for Steam availability.

| Shipped | Where to check behavior |
| --- | --- |
| 0.4.0–0.4.1 | [Race powers](../Guides/Compatibility.md#race-powers), [inheritance](../Guides/Ancestries.md) and fixes to ward and Arcane Lock lookups during pathfinding |
| 0.4.2–0.4.3 | [Cantrip selection, targeting and Fabricate](../Guides/Casting.md), [slave class policy](../Guides/Characters.md#recruitment-and-colony-wealth) |
| 0.4.4–0.4.5 | [Thief weapon ownership](../Source/WeaponOwnership.cs), [enemy builds, spell damage and wealth](BalanceChanges.md) |
| 0.4.6 | [Vitality and save migration](../Guides/Combat.md#experimental-health), [neutral targets and concentration](../Guides/Casting.md#casting-and-rituals) |

**Current work** · [Maintain Core](Phase1Maintenance.md) on main. The next proposed content milestone is [one complete guild contract](GuildQuests.md#candidate-the-fallen-champion), including its reward. The older checklists below record what individual test passes covered. Open items remain subject to prioritization.

### Feedback and follow-up

- [x] Store the [earlier Bilibili review](DefenseConversions.md#player-feedback) in a local SQLite database under `LocalData/Feedback/`. Keep summary counts separate from individual comments. Exclude the database from Git and release packages.
- [ ] Refresh from Creator Center or an authorized export. Deduplicate by video and comment ID, preserve reply relationships, record review dates and coverage gaps, and link actionable reports to reproduction status and follow-up work.
- [ ] Continue the outstanding mod compatibility cases listed below after this patch. Include transformations during animated duels, provider removal and mixed saves, Simple Sidearms, HAR, Giddy-Up, CE, Anomaly and additional appearance packs.

## Core v0.3.0

The checked items below are included in v0.3.0. Open compatibility checks remain on the backlog.

- [x] Give qualifying blast hits and sprung spike traps Dexterity saves. Keep CE fragments independent. Preserve original damage when disabled.
- [x] Add Wisdom against shock lances, Charisma against insanity lances and Strength against Push, Forceful and Hill’s Tumble. Preserve existing saves on other control effects and ordinary medical downing.
- [x] Show the source and outcome above the pawn. Respect text and history settings. Opt older colonies in only through global rules.
- [x] Replace Cosmic Omen, Stroke of Luck, Relentless Avenger and Soul of Vengeance stat bonuses with situational effects.
- [x] Complete the [martial](MartialBonusAudit.md) and [caster](CasterBonusAudit.md) conversion lists. Keep ordinary work and proficiency bonuses in RimWorld stats. Keep regular mental breaks on their existing threshold.
- [x] Add a Constitution save after vanilla or CE would cause new food poisoning, wound infection or incident disease. Follow the [illness review](DiseaseSaves.md), including one save per meal or wound, no replacement victims, visible feedback and old-save opt-in.
- [ ] Review targeted psychic attacks and Anomaly possession individually. Preserve scripted incidents, natural mental states and effects with existing rolls. Test optional DLC and other mods before hooking a new source.
- [ ] Follow up on live fragment and area attacks with CE, modded traps, hostile and friendly lances, and old colonies with mixed providers. Verify the history and floating results in both languages.

### Class and illness verification

RimWorld 1.7.5041 passed 275 checks without CE and 284 with CE, including its replacement wound component. A copied legacy colony passed 11 checks across two loads, including default and edited class preferences. A worn lance drew on a Thief’s daily use for the first resisted shot and the item for the second. CE logged null-verb deflection warnings for synthetic cut hits. Retest with ordinary weapon attacks during the mixed-mod release pass. The progression suite covered all 70 subclasses through level 20.

### Saving throw verification

RimWorld 1.7.5041 passed 224 checks without CE and 233 with CE. The probes passed native Explosion and ExplosionCE objects through the damage worker, captured hits before injury, and triggered a real spike trap. Both lance probes forced the success branch after rolling and verified charge use and brain protection. The Paladin probe queued an adjacent attack and executed a melee counter. A copied older colony passed nine checks across two loads, including the opt-in switch and a roster comparison after resaving. These are controlled gameplay probes. Full ordnance launches and visual checks of floating results remain on the compatibility backlog.

## Core compatibility priorities

- [x] **Transform into creatures from other mods.** [Discovery, restrictions and provider mappings](Transformations.md#modded-forms) live in Core. With Alpha Animals and Menagerie together, checked all 111 discovered forms (90 inferred) for sprites, scores, melee tool transfer and restoration. Repeated with CE, Ancestries and Bestiary. Reloaded a Behemoth, restored a stowed weapon and simulated a mismatched provider on another pawn.
- [x] In a disposable three-person colony with CE, call `ProbeProviderRoundTrip` before saving and again on reload with the same two pawns. Verified a missing arm and a bionic arm through all 111 forms and reload, the Behemoth’s physical breath command eligibility under both spells and a real CE melee attack with the borrowed ToolCE. The fixture changes both pawns.
- [x] Grant [selected powers](Transformations.md#borrowed-powers) through Shapechange and True Polymorph. Keep pooled vitality and allow powers until the form breaks. Confirmed outdoor flight maintained both self and ally concentration. Rust Touch spared the target’s weapon. The controlled attack probes exercised the other eight active Menagerie attacks and all four Alpha Animals attacks against hostiles.
- [x] In a disposable quicktest with Alpha Animals and Menagerie, run the smoke build with `-rrappearance -rrformpowers`. Checked both with and without the combination of Facial Animation, Show Me Your Hands, Pumpkin hair, Combat Extended, Ancestries and Bestiary. Tests inspect the render tree and overlay gates, including a synthetic late cosmetic, five replacement bodies, Blur, Greater Invisibility and Disguise Self.
- [x] Visual pass with a disposable colony. Build the smoke DLL, then use `-quicktest -rrgallery` with Alpha Animals and DnD Menagerie to capture five states from three angles in the test save-data directory. The fixture equips three pawns, changes terrain and consumes no player saves. Use an isolated profile. Compare original appearance, replacements, Blur, Greater Invisibility, Disguise Self and equipment after reversion. Wait for spell bursts to fade and keep camera size at 8. Forcing 5 clipped even ordinary pawn graphics.
- [x] Compared the two creature providers alone with the expanded profile containing CE, Ancestries, Bestiary, Facial Animation, Experimentals, both UNAGI face packs, Pumpkin hair, Show Me Your Hands, Nice Hands and Melee Animation. No detached hands or human clothing on the six borrowed bodies. Tested Melee Animation’s hand filter and installation. An animated duel remains unverified.
- [ ] Review stowed weapon selection with Simple Sidearms once a supported 1.7 version is available. Check changes of shape during an ongoing Melee Animation sequence.
- [ ] Test unloading a provider from a disposable world. Review additional species individually. Dragons Descent still needs a compatible 1.7 build for live testing.
- [ ] **Cross-mod review.** Repeat mixed-colony tests with creature and xenotype providers, HAR, CE, Giddy-Up, appearance and equipment mods. Cover load order, duplicates, downing, caravan travel, resurrection, save and reload. Track provider versions and verified combinations separately.
- [ ] **Additional old-save regression coverage.** Load copies of the last public Core release and older colonies with unchanged dependencies, including classed pawns, pending resources, injuries and active effects. Verify choices and health mode before and after a second save. Keep original saves untouched.
- [ ] Repeat the [illness compatibility checks](DiseaseSaves.md#verification) on a larger mixed colony.

### Old-save check for healing and senses

A copy of the earlier two-Wizard test colony loaded with experimental health enabled globally. It kept its saved resistance model and the injured torso stayed at 34 of 40 HP. Both characters’ serialized class and origin data matched the original after saving, and their scores, levels, subclasses and choices matched on a second load. The fixture covered a Transmuter and a Bladesinger. New healing and Ranger mechanics were tested in separate gameplay fixtures. Active spell casts and removed third-party definitions still need dedicated migration tests.

## Localization and video backlog

**Forum promotion is on hold.** Revisit Reddit after the author’s one-month Workshop publication wait for AI-assisted mods, then recheck current subreddit rules and eligibility. Revisit Tieba once an account is available. No posting is scheduled.

- [ ] **Bilibili · 曼波法术篇补拍。** 补充隐形术（Invisibility）、造物术（Creation）和鬼斧神工（Fabricate）。用中文实机镜头展示隐身前后敌人的反应，再对比造物术和鬼斧神工各需要什么、能做出什么。
- [ ] **Reddit · r/RimWorld picture post.** Draft an English first-person play report about a colony doctor trying to save a raid casualty. Lead with the rescue, then show four annotated screenshots covering the original wound, the cleric's loadout, the battlefield decision and the remaining injury. Pair each image with one sentence about what the player did. Close with the Core requirements and an invitation to share unusual colony builds.
- [ ] **贴吧 · 环世界吧图文帖。** 用「我给殖民地招了个医生，结果全村开始兼职」串起一次开局。首楼放救人前后对比和简短介绍，后续楼层用中文界面大图讲背景、购点、选职业、准备法术和自动施放。每张图标一个操作位置，末楼附前置、备份提醒、常见问题和反馈方式。
- [ ] **Before either forum post goes live.** Verify each community's current rules on self-promotion, links, AI and tags. Capture the current public Core build, check mobile readability, disclose authorship and staged scenes, and credit optional mods. Separate optional compatibility examples and unreleased previews from the Core walkthrough. Keep both drafts local for review.

- [x] Publish Simplified Chinese localization for Core and prepare the Workshop copy and quick start.
- [ ] **Chinese UI regression checks.** Check class progression, spell descriptions, combat trays, settings and tooltips in game for clipping, legible fonts and consistent terminology after UI changes.

- [x] **Bilibili · 中文功能介绍（已完成）。** 面向熟悉《环世界》、没接触过 D&D 的玩家。用曼波 AI 配音，语气随意、搞怪，带点抽象梗。先让观众看懂殖民地里发生了什么，再顺手讲清楚职业、升级、施法和自动反应。比如从“让你守门，你怎么变成熊了？”切到德鲁伊变形的实机画面。
- [ ] **YouTube · Optional gameplay explainer.** Lead with *The First Spark* alone. If viewers want a deeper look, follow one colonist from character creation through a raid. Keep the trailer’s cinematic pacing and explain how familiar D&D choices play out in real-time RimWorld combat. Reassess after the trailer has an audience.

## Core roadmap

These are development priorities, with no release dates. Keep real-time play fully functional without optional modules or third-party mods.

1. **[Core maintenance](Phase1Maintenance.md).** Prioritize broken saves, lost resources, targeting, inaccessible choices, performance and mismatches between mechanics and the English or Chinese UI. Use focused regression tests before expanding coverage.
2. **[Guild contracts, bosses and rewards](GuildQuests.md).** Design the first encounter and its reward together. Prove acceptance, travel, a counterable boss, retreat, payout and reload before adding more contracts.
3. **[Colony building, magic production and industries](ColonyMagic.md).** Deferred behind a stable guild quest loop. After quest rewards prove fun, revisit enchanting, scroll workshops, potions, trade, upkeep and industrial supply chains. Establish how knowledge and relics reach a rimworld through campaign play rather than designing a production economy first.
4. **Additional content.** Consider Artificer and [supplementary subclasses](SubclassBacklog.md#legacy-candidates), new ancestries, monsters and legendary creatures. Keep expanding optional integrations where player feedback shows demand.
5. **Adventures, campaign progression and optional systems.** Expand quest families, boss expeditions, faction identity, a progression-aware storyteller, dungeons and planar travel only after the guild/quest loop is solid. Class levels already contribute to colony wealth through market value; see the current [balance audit](BalanceChanges.md).
6. **[Turn-Based Combat integration](#turn-based-combat).** Defer this until Core is mostly complete. Confirm version support and prototype action costs, timing and transitions before adapting the whole roster.

These priorities describe a proposed sequence. No release date or version is assigned to the guild. Continue 0.4.x maintenance independently and bring the latest fixes into the Phase 2 branch before integration testing.

### Phase 1 exit checklist

Post-v0.3.0 Core on RimWorld 1.7.5041 passed 343 checks in three sessions with Harmony, VEF, Royalty, Ideology, Biotech and Ancestries. Use a disposable colony, the [smoke build](../Tests/FinishChecks.cs) and `-rimdndclass -rrfinish`. Start with `-quicktest`, replace it with `-rimdndreload` on the second run and add `-rrlast` on the third.

- [x] An unreadable class string, slot debt and preparation survived two saves. A readable replacement restored progression. This covers the class record and known fields only.
- [x] Direct spell targeting and automatic enemy selection rejected Greater Invisibility. Truesight permitted targeting.
- [x] Shield interrupted automatic Counterspell without spending its slot. Manual Counterspell during weapon recovery spent one reaction and one slot. War Caster respected reaction and automation limits.
- [x] A noncaster used Quick Ritual and retained slow rituals. All 31 ritual classifications, timings and slotless payments passed. The [feat review](FeatReview.md) covers elemental choices and legacy behavior.
- [x] A Wizard 18 / Fighter 2 retained a retrained fighting style. Wish resolved once after two reloads, concentration survived, and a level 20 recruited specialist rebuilt once.
- [x] Seven additional checks with Giddy-Up 2 Continued (`-quicktest -rimdndclass -rrfinishmount`) verified a 20 damage weapon hit stayed at 20 beside a horse and became 25 while mounted. The horse received 15 from a 20 damage hit. A dead Baseliner returned with a different native ancestry and retained both the original bionic arm and heart. These direct gameplay probes exercise the damage callbacks and restoration methods independently of the menus.

### Campaign and presentation

- [ ] Design a custom storyteller that accounts for party progression when choosing threats.
- [ ] Improve spell visuals and audio so players can distinguish casts, hits, ongoing effects and breaks in a crowded fight.
- [ ] Design an endgame crisis for high-level parties.
- [ ] Give adventuring parties distinct faction identities and support factions supplied by other mods.

Core owns shared rules and compatibility. Ancestries and Bestiary are separate optional content projects. New factions and visits to other planes are longer-term ideas.

Use the [shared creature design](CreatureDesign.md) for future packs and adapters.

## Completed creature foundation

- [x] Replace new celestial summons with a winged animal. Verify injury, healing, flight, loss, regrowth and directional art in Core with Harmony and VEF. Review [remaining summon bodies and transformations](CreatureDesign.md#next-art-and-anatomy-passes) individually.
- [x] Verify injuries and targeting during transformations, fatal overflow, reversion with a bionic arm, and one defeat payout even after resurrection. Tested native skywyrms, Alpha Animals Behemoths and Menagerie Faerie Dragons.

- [x] Run the first [mixed-colony test](CreatureDesign.md#prove-the-design-with-one-mixed-colony) with vanilla, native and external monsters and ancestries, a bonded animal, a summon and a transformed pawn. RimWorld 1.7.5041 with all official expansions, Harmony, VEF, Joe’s, Better Prerequisites, Big and Small, Alpha Animals and Menagerie passed 13 setup checks and 11 reload checks. This covers the specified creatures, bonds, targeting, form reversion, XP eligibility and power ownership. The native Dragonborn is a test fixture. Broader provider coverage remains below.

## Core release checks

- [x] Complete the first redesign pass. The [362-entry audit](SpellAudit.md) rates 139 complete, 210 adapted and 13 deferred. No entries remain in the redesign category. These are design assessments.
- [ ] Verify the [spell decisions](SpellDecisions.md) in play, especially modded item generation, age reversal, research, storyteller fallbacks and reloading during Wish warmup.

- [ ] When dimensions exist, extend Gate, Plane Shift, Astral Projection and Demiplane through the shared travel rules. Keep their local uses available.

- [x] Verify progression through level 20 for all 12 classes and 70 subclasses with `Tests/Progression.ps1`, including multiclass builds and save formats 1–4.
- [ ] Check that feat choices, training, expertise, multiclass progression and ability point spending produce the effects shown in the planner and character sheet during play.
- [ ] Finish class and subclass powers alongside the spells they depend on. Review remaining temporary effects against the [class action notes](ClassActions.md).
- [x] Cover the 339-name reference index with 337 spellbook entries and two class actions. See [spell coverage and adaptations](SpellCoverage.md).
- [ ] Playtest each school with single-class and multiclass casters. Verify preparation, targeting, components, saving throws, concentration, reactions, metamagic, autocasting and resource recovery against the [ability design](Abilities.md).
- [ ] Repeat save and reload with a fresh colony and persistent pawns. The isolated class test logs missing think nodes on loading its old fixture and pawn or corpse references without deep saves during test saves. Verify whether either occurs outside the test harness.
- [ ] Playtest the full path from a new character to a high-level multiclass caster. Include interrupted casts, save and reload, and clear feedback in both the spellbook and combat trays.

## Later roadmap

Harmony is required. Vanilla Expanded Framework is optional starting with v0.3.2. See the [player compatibility tables](../Guides/Compatibility.md) for implemented features and limitations. Keep ancestries, the bestiary and adventures independently configurable within RimRealms.

### 1. Creature framework

- [x] Support profiles for Aberration, Beast, Celestial, Construct, Dragon, Elemental, Fey, Fiend, Giant, Humanoid, Monstrosity, Ooze, Plant and Undead. Preserve RimWorld biology and mechanical traits separately. Allow multiple tags where appropriate and safe defaults for unknown species.
- [ ] Share attributes, anatomy, innate powers, resistances, immunities and AI across wild creatures, summons and transformations. Keep ownership, duration, equipment, eligibility and XP rewards specific to each context.
- [ ] Apply profiles to Hold Person, Turn Undead, favored enemies, smites, protection spells, healing, resurrection, Wild Shape and Polymorph. Review vanilla wildlife, insects, mechanoids and Anomaly entities individually.
- [ ] Record challenge rating, combat power, XP, habitats, encounter eligibility, taming, training and loot. Calibrate raid costs against actual combat performance. Prevent XP farming through summons and repeated transformations.

### 2. Monster and dragon mod compatibility

All three optional providers declare Harmony and VEF. The profiles contain independently authored metadata only. No provider code, artwork or DLLs ship with RimRealms.

| Provider | Package ID | Definition checks | Source policy |
| --- | --- | --- | --- |
| Alpha Animals | `sarg.alphaanimals` | 1.7, 10 selected species including decay drake and behemoth | No redistribution assumed |
| Mooloh’s DnD Menagerie | `mooloh.dndmenagerie` | 1.7, all 17 species | MIT license in fixture |
| Dragons Descent | `onyxae.dragonsdescent` | 1.6, all 13 species, 11 dragons | GPL in fixture, no 1.7 runtime claim |

Run `Tests/CreatureDownloads.ps1 -Experimental` then `Tests/MonsterProfiles.ps1` to validate package ownership, duplicate keys, missing races, dragon counts and defense overrides. Keep the experimental provider out of the live 1.7 profile. Run the smoke build with `-rimdndclass -rrmonsters` for either 1.7 pack or both. Reload MonsterCheck with `-rimdndreload` to verify persistence. On RimWorld 1.7.5041 the mixed colony passed 79 checks plus 39 after reload. Separate Core, Harmony and VEF profiles passed 42 checks with Alpha Animals and 37 with Menagerie. The mixed run checks three age bands per dragon, measured wing health, native melee verbs, single flame breath, training data, XP and visit rules. See the Giddy-Up checks below for live combat and injuries. Still test prolonged taming, alternate load orders and live Dragons Descent after a supported release.

- [x] Add a native wild skywyrm with opt-out visits, age-scaled defeat XP, training, directed flight, automatic and manual breath, and wing-loss art. Verify taming, cooldowns and training across a reload with the Core test profile (`-rrsky`, then `-rrsky -rimdndreload` on WildSky).
- [ ] Observe a full breeding cycle and natural departures in a long-running colony. Check predator pressure and raid balance before adding more large predators.

- [x] Pilot [Mooloh’s DnD Menagerie](https://steamcommunity.com/sharedfiles/filedetails/?id=2751849453). Test golems, rust monsters and creatures with unusual anatomy or attacks. Let the original mod handle existing behavior and avoid duplicate damage, abilities, loot and raid spawns.
- [x] Survey dragon mods, starting with Dragon’s Descent, and other fantasy wildlife and monster packs. Record package IDs, supported game versions, dependencies, creature definitions and permissions before implementing adapters.
- [ ] Test dragon life stages, wings and flight, breath attacks, elemental immunity, melee fallback, taming, mounts and raid value. Check native melee and ranged attacks with each pack alone and together with Menagerie. Distinguish a true dragon from a humanoid Dragonborn.
- [ ] Register integrations by stable definitions when present. Test Core alone, each supported pack, mixed load orders and existing saves. Document tested combinations and known conflicts. Keep adapters independently authored. Check asset provenance and license notices before any redistribution.

- [x] Add frost, storm and venom skywyrms. Share the visit timer and native dragon training. Check habitat preference, each breath, growth graphics, resistances and line versus cone targeting with `-rrsky`.

### 3. Ancestries and Biotech

- [x] Resolve the twelve known Joe’s xenotypes by package ID and defName. Show identity independently from current form, and identify gene-granted abilities on the sheet. The heritage test covers Wood Elf, Dark Elf and Dragonborn. The Joe test covers the other nine.
- [x] Ship a separately selectable Biotech module for Dragonborn, Tiefling and Elf. The mixed test exercises both providers side by side, including removal of the resistance gene. The separate heritage probe below covers faction generation and birth.

The ancestry lab uses the existing mixed-colony profile plus `rimrealms.ancestors` after `rimdnd.attributes`. Keep the test fixture in the main mod for this probe only. On RimWorld 1.7.5041, `-rimdndclass -rrmixed` passed 21 checks. Reopening CreatureCheck with `-rimdndclass -rrmixed -rimdndreload` passed 18. The test creates pawns with forced xenotypes. It does not exercise the starting pawn selector or gene extraction.

Use `-rimdndclass -rrmixed -rrheritage` with the ancestry module to exercise the full roster, faction rolls, actual pawn generation, hybrid inheritance and childbirth. Reload HeritageCheck with the same flags and `-rimdndreload` to check persistence. Run once with Joe’s and once without. The expected pool contains five or nine xenotypes respectively. The test gallery shows the same colonists from the front and side.

- [x] Record both known genetic origins at birth without giving out free powers. Biotech determines inherited endogenes and suppressed genes. Verify inheritance of a shared defense, exclusion of an implanted gene and competing stature genes.
- [x] Apply a 20% roll to eligible new baseline adults from the six standard pirate, outlander and tribe faction definitions. Skip forced requests and ancestries supplied by Joe’s. World rules can stop future generation.

- [x] Exercise the vanilla extractor's completion, donor return, genepack persistence and direct xenogene insertion and removal. Test a surrogate birth and a growth-vat birth through the vanilla birth outcome with a live vat and an adult stand-in for the hybrid parent. Verify the three origins and absence of implanted halo after reload. This skips elapsed gestation, aging and the implant operation.
- [x] Check the same family with Better Gene Inheritance enabled. Record its actual halo draw at each birth and compare on reload. Separately verify Joe’s Wood Elf and a native Elf retain one family in a hybrid child. Use `-quicktest -rimdndclass -rrheritage -rrpaths`, then replace `-quicktest` with `-rrmoduleload -rimdndreload` in the same test profile.
- [ ] Extend the existing ancestry genes. Use genes for heritable biology and extractable powers such as breath weapons. Keep learned skills and culture in backgrounds, and track blessings separately.
- [x] Exercise all twelve lineages in [Joe’s DnD Xenotypes](https://steamcommunity.com/sharedfiles/filedetails/?id=3568994651). Run `-rimdndclass -rrmixed -rrjoe` with Ancestries. Reload JoeCheck with `-rimdndreload`. This tests ally and enemy targeting, the repair transaction, real Warforged death and revival, active powers and persistence. For Undead, test the eligibility guards without triggering a Returning Soul transfer. The provider owns that transfer.
- [ ] Test [Forgotten Realms](https://github.com/Outpost-21/Forgotten-Realms) when version-compatible. Map existing genes and abilities without duplicating them. Do not bundle third-party content in the adapters.
- [x] Resolve faction rolls per ancestry with Auto, RimRealms, External, Both and Off. Leave each mod’s own rolls intact. Split the RimRealms roll by family before variant so extra elves do not crowd out other ancestries.

### 4. Playable ancestries

- [x] Add persistent lineage choices, innate magic and ancestry actions for all ten core species. Test both ancestry profiles with `-rrmixed -rrheritage -rrpaths` and reload HeritageCheck. Low Sleep models trance for now.
- [x] Distinguish shared Dragonborn elements by breath shape and reach. Red retains Fire Spew. Gold, Bronze and Copper use cones, Brass and Silver use lines. Provider abilities stay intact.
- [ ] Revisit full trance and individual dragon visuals. Review external lineages individually before mapping more providers.
- [x] Expand the roster with Human (Baseliner), Dwarf, Halfling, Orc, Aasimar, Gnome and Goliath. Give them distinct proportions and inheritable visual traits.

### 5. Original bestiary

- [x] Bestiary registers owlbears, winter wolves and basilisks with biome filters, per-species controls and automatic selection of supported Menagerie animals.
- [x] Forest wildlife, timed visitors, caravan ambushes and guarded hoards use the same species selection. Outlaw camps can draw on Core’s classed adventurers.

- [x] Added trolls, chest mimics, gelatinous cubes, displacer beasts and hydras. Resolve supported Menagerie and Medieval Overhaul alternatives before spawning.
- [x] Generated the Lantern Vault and Broken Keep as caravan destinations with physical loot and defenders.
- [ ] Add liches with phylacteries and expand dungeon layouts.
- [x] Add a colony field journal with habitat hints, sightings, corpse observations, species descriptions and mapped defenses. Keep native and provider discoveries separate through save and reload.
- [ ] Consider research or a formal dissection job to unlock deeper notes on a species.

### 6. Adventures

- [ ] Follow [GuildQuests.md](GuildQuests.md): durable contracts, powerful quest enemies, single reward settlement, then more families and bosses.
- [ ] Expand existing classed raids, quests and dungeons with faction identities, settlements, monster raids and eventually dimensions only after the guild vertical slice. See [classed raiders](#classed-raiders) for hostile casting constraints.

## Turn-Based Combat

**Deferred until Core is mostly complete.** Target [fr0’s Turn-Based Combat](https://steamcommunity.com/sharedfiles/filedetails/?id=3780195289). The listing reviewed for this plan advertises RimWorld 1.6. RimRealms targets 1.7. Confirm a matching version, supported hooks and current rules when work begins. No compatibility claim yet.

- [ ] **Combat ownership.** Let the host mod manage initiative, action points (AP), movement and its world phase. Keep RimRealms integration optional in Core. Activate it only during a turn-based encounter, including when the player switches modes mid-fight. Preserve the real-time path for other maps.
- [ ] **Actions.** Prototype one movement action, weapon attack, cantrip, area spell, self buff and reaction. Use the host’s attack and psycast rules as starting points. Preview the AP, slot and charge costs before targeting. Avoid duplicate charges when a power invokes a weapon verb. Test cancellation, invalid targets and interrupted warmups.
- [ ] **Timing.** Define what advances on a pawn’s turn, once per round and with colony time. Cover ongoing damage, control retries, concentration, summons, wards, Haste, Action Surge, Extra Attack and Time Stop. Preserve remaining durations across switches. Never reset long-rest resources by toggling modes.
- [ ] **Reactions and AI.** Keep reactions automatic and configurable, with no modal prompts. Resolve opportunity attacks and defensive triggers once per eligible event. Give enemies, companions and summons legal actions using the same budget and targeting previews as colonists.
- [ ] **Validation.** Try a small skirmish first. Then test split maps, downing, death, transformation, delayed projectiles, summons entering or leaving initiative, mid-round save and reload, and CE if supported. Confirm disabling the integration leaves ordinary colonies playable.

Decide AP costs, reaction budgets and Time Stop behavior during the prototype. Avoid maintaining a second set of class or spell definitions.

## Frameworks and optional integrations

See the [Harmony and Vanilla Expanded Framework review](Frameworks.md) for test results, limitations and implementation candidates.

- [ ] Stress-test opportunity attacks with other movement mods. Check voluntary movement, disengagement, teleportation, forced movement and reaction loops with and without other pathing patches.
- [ ] Validate Shield Master and Mage Armor with equipped VEF apparel and a projected field.
- [ ] Test a real VEF creature pack for granted abilities, warning graphics and duplicate attack riders before adding species profiles.

## Core integration ownership

Core owns combat and rendering adapters, provider identification, classification, inheritance and ability rules. Content modules supply data and art through the same interfaces available to external providers. Test each provider with the matching official add-on disabled first. Only register native content when the player installs its module. Preserve the external mod’s anatomy, genes, AI and abilities.

## Combat Extended

Core detects CE at startup. The optional adapters cover firearm recognition, magazine checks, pilum flight, Champion melee criticals, Studied Attacks, armor and CE wound infection checks. See [Core release checks](CoreReleaseChecks.md) for measured coverage.

Champion adds 5 percentage points to CE’s comparative melee critical chance at Fighter 3 and 10 at Fighter 15. CE owns the damage roll. A damaging critical triggers Champion’s movement and accuracy benefits once. Other physical hits retain Core’s roll.

Mage Armor substitutes normal steel plate for weaker apparel on covered parts, preserving CE shields and natural armor. Matching or stronger gear keeps CE’s usual layers and wear. Core converts tagged weaponless physical spell penetration into CE units using normal steel plate as the reference for each damage category. A penetration value of 1 matches that rating. The same conversion supplies blunt penetration on deflection. CE weapons keep their own penetration.

Shield Master, Protection and Interception also recognize CE apparel shields. The shield must allow the pawn's primary weapon. CE retains control of projectile interception. An energy barrier alone never qualifies.

Retest after CE updates, especially parries, shield interception, shotgun pellets and follow-up attacks. A single attack must not count twice because two mods report a hit.

## Giddy-Up

- [x] Optional [Giddy-Up 2 Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3674332861) 2.2.5, package `MemeGoddess.GiddyUp`, on RimWorld 1.7.5041. Keep age, weight, tameness and mount settings with Giddy-Up. Expose the trained skywyrm’s commands to the current rider. Use the skywyrm’s paired Soar order while mounted. The rider’s own wings stay disabled.
- [x] Run `-rimdndclass -rrfight` in a disposable smoke profile with Harmony, Core, VEF, Alpha Animals, Menagerie, Giddy-Up and RimRealms. Reload RideCheck with `-rimdndreload`. Verified mounted movement, dismounting, mounted fire breath, friendly protection, automatic frost breath, saved cooldown and pairing, grounded lightning breath, wing recovery, damaged jaws and breath sacs. The behemoth used its real warmup, flame stream and melee attack. The faerie dragon’s periodic haze affected its master. Both the faerie dragon and decay drake landed melee hits after wing loss.
- [x] Include Bestiary in the Giddy-Up profile. During a pirate attack, down a mounted rider mid-flight with anesthetic. Verify safe footing, immediate loss of controls and release of the pair. Verify mounted Misty Step and shared transport in the same tick. Start the behemoth's native verb while mounted, then check its warmup, burns, cooldown and continued Mounted job. Alpha Animals owns the command UI.

- [x] Mounted flight uses the rider’s job while Giddy-Up keeps control of the mount. Run the same profile with `-rrflight` on RideCheck, then `-rrflight -rimdndreload` on SkyRide. Confirm the flight job survives a midair save, both pawns land at the destination and the six-second cooldown remains.
- [x] Run `-rimdndclass -rrmounts` to check the paladin’s free call, shared Find Steed limit, phantom expiry, ridden mount loss, map exits, split parties and cargo transfer. The caravan test moves the caravan between neighboring tiles using the game’s caravan APIs and enters a generated second map. It skips elapsed world travel time. The normal Giddy-Up profile uses package `MemeGoddess.GiddyUp` after Harmony and before RimRealms.

## Humanoid Alien Races

Check existing race and backstory inference first. Exercise generated attribute baselines, race restrictions, spell components and healing on alien bodies in a separate test profile. Add a targeted compatibility patch only where the common pawn APIs fall short.

## Classed raiders

Power Word Kill remains manual for players. Hostile specialists can use it only with All ranks and a legal spell source. See [balance settings](BalanceChanges.md).

Core builds all twelve classes up to level 20, with 69 eligible hostile subclasses. Reserve Beast Master until the companion has a raid cost, faction changes and departure rules. The strongest local adult sets the leader ceiling and the strongest three set the party ceiling. The combat group pays for ranks from its existing raid budget. Keep the first waves ordinary and the specialist share configurable.

Role rotation and spell selection use existing equipment, faction and resources. Raid blasts require multiple valid enemies and a safe footprint at release. Healers coordinate reservations and hostile monks share a stun recovery window per target. Test larger-scale performance, mixed raids and defensive positions before increasing the specialist budget.

RimRealms – Bestiary owns skywyrm arrivals and the monster encounter definitions. Keep future monster raids in the add-on. Retain shared creature behavior, anatomy and compatibility for existing saves in Core.

Test a hostile caster against a player group with friendly fire, partial cover and changing sight lines. Include a melee defender with a shield, multiple enemy healers competing for one casualty, retreat and surrender, and a raid whose caster has exhausted all spell slots. Measure expensive target scans with many simultaneous casters.
