# Balance pass · enemies, vitality, wealth and spell conversion

Rules in [Core v0.4.6](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.4.6). See [player settings](../Guides/Combat.md#adjusting-raid-difficulty), [maintenance priorities](Phase1Maintenance.md) and the [guild proposal](GuildQuests.md).

## 1. Hostile adventurer builds

**Finding.** Enemies are built through `OriginComp.MakeAdventurer` and `AdventurerDraft` in `Source/Adventurers.cs`. The loop already walks normal advancement: class levels, subclass at rank 3, fighting styles, trained skills, class feature choices, epic boons and `FillSpellChoices`. Ability-score improvements were added as points but were spent only at the end, all toward cap 20 in priority order. That could leave DEX untouched and could silently return an unfinished draft when points remained. A null draft left the raider completely unclassed.

**Change.**

- For every hostile single-class draft, ASIs are still taken as ability improvements, not arbitrary stat buffs outside the build. After normal feat choices and the rank-19 boon, the primary ability is raised toward 18 and the next two priorities toward 12. Remaining points revisit all six priorities up to 20, then any higher legal cap. Missing score snapshots use tens for allocation. Fully saturated arrays keep any legally unspendable points and remain classed. A melee Fighter from 10s therefore raises STR, DEX and CON; a Wizard raises INT and CON.
- An invalid allocation fails the draft. An exhausted array does not cause a reroll. Neutral mode deliberately keeps all attributes at 10, as the world setting promises; it does not secretly apply ASI.
- Origin feat, fighting style, subclass, expertise, invocations and epic boon selection continue through the same normal `NextDecision`/`Take`/`SetGrant` path a recruited adventurer uses. A captured specialist can still be rebuilt from their recorded choices.
- Spell provisioning still prepares a curated hostile loadout, but the loadout now includes high-impact options such as Fireball, Lightning Bolt, Disintegrate, Sun, Strike, Harm and Power Word Kill where the class can learn them. Class hit dice follow progression. Equipment and faction remain from the normal pawn generator. Hostile casters try eligible ranked offense before fallback cantrips. A Wizard restricted to cantrips can still prepare Fire Bolt.

**Deliberately unchanged.** Budget still pays for actual ranks; `Plan` may lower a rank or reduce party size when points are tight. The AI does not gain extra raw attributes, hit points or free gear. The default subclasses and single-class restriction remain.

## 2. Hostile spell activity and danger settings

World settings now contain three independent controls. All are saved in `Options`, copied by the settings draft and clamped on load.

| Setting | Saved field | Options | Effect |
|---|---|---|---|
| Adventurer level relative to party | `enemyLevelPercent` | 75, 100, 125, 150 | Applied to the leader and party target derived from the strongest three classed adults. Rounded to nearest and clamped to 1–20. Budget still pays the scaled rank. |
| Hostile ability activity | `enemyAbilityActivity` | 0 Measured, 1 Standard, 2 Aggressive | Raid decision interval, reaction threshold and pause after ordinary spells (90/15/6 ticks) or major area attacks (300/90/30 ticks). Normal cooldowns still apply. |
| Highest hostile spell rank | `enemySpellCap` | 0, 3, 6, 9 | Filters hostile preparation and is checked again at cast validation. Higher tiers allow stronger damage, control and Power Word Kill. |

Activity timings, in ticks (60 per second):

| Tier | Decision reconsider | Pause after non-blast | Pause after blast |
|---|---:|---:|---:|
| Measured | 45–55 | 180 | 540 |
| Standard (default) | 18–26 | 30 | 180 |
| Aggressive | 8–12 | 12 | 60 |

These are pauses, not free actions. Warmup, target validity, spell cooldown, slots, materials, range, line of sight, safe blast footprint and friendly-fire checks still apply. The settings never write to a colonist’s policies or AutoPaused flag. Saving throws and existing automatic defensive rules are unchanged.

The level target uses the highest eligible free adult colonist for the leader and the rounded average of up to three highest for the party. Both start at one if nobody qualifies. Percentage scaling then rounds midpoint up and clamps to 1–20. Bestiary camps reuse the scaled party rank. Raid reserves leave vanilla at least 350 points and the majority of the budget.

Default settings are Matched, Standard and All ranks. Invalid percentages reset to 100, activity clamps to 0–2 and intermediate caps round down to a supported tier. Control spells follow the same cap. Changing it refreshes surviving single-class hostile kits on their next idle decision. Release checks both the page and requested rank. Recruitment removes hostile restrictions. New high-level Warlocks choose Power Word Kill as their ninth-rank Arcanum. Existing Arcanum choices stay intact. Players cast it manually.

Blasts recount eligible enemies and reject bystanders again at release. Fireball and Fire Storm also screen for non-hostile structures and explosive objects. Shatter checks destructible edifices. These checks cannot predict spreading fire, later movement or every modded secondary effect.

## 3. Friendly class wealth

An active player humanlike gets a MarketValue factor of 1 + 0.05 × total level. At level 20 this factor is 2. Vanilla pricing, rounding, trade and slave adjustments still apply. Colony slaves qualify while classed. Prisoners, lodgers, hosted visitors, animals and RimRealms summons are excluded. Vanilla WealthWatcher already counts eligible pawn value. Wealth-based storytellers use that total through their normal curves. No second raid-point bonus is added. Fixed-wealth difficulty can ignore the change.

## 4. Vitality and damage order

Base vitality is 50 plus class hit points (including Tough and Fortitude) plus the Constitution modifier for every class level. Each hit die contributes at least 1 after Constitution, before feats. Use one modifier for unclassed pawns. Species use the modifier difference from their baseline. Neutral suppresses Constitution bonuses while retaining class gains. A form that suspends training does not receive class gains. No flesh check is required.

IncomingDamageFactor receives 50 / base vitality once through ClassPart. The sheet shows the Constitution contribution in points. A level 20 Fighter with CON 16 and no HP feats gets 50 + 124 + 60 = 234 vitality, or 78.63% reduction. An unclassed human at CON 16 gets 53 vitality and 5.66% reduction. CON 8 gives an unclassed human 49 vitality, or about 2.04% more incoming damage.

For ordinary external violence, typed defenses, wards, temporary HP and other pre-damage effects act before vanilla armor. Vanilla then applies IncomingDamageFactor to remaining damage. Form vitality intercepts damage separately. Damage workers that bypass the vanilla stat need not behave identically. This is the default health model.

The experimental model is selected at colony creation. It scales the original body’s HealthScale by base vitality / 50 instead of applying the vitality damage multiplier. Natural and tended healing already use HealthScale. RimRealms injury healing scales the treatment budget once. The original body's scale is factored out of the bonus when computing spell thresholds. Transformation pools remain independent.

Saves with rrBodyHealth enabled retain that choice. Missing flags keep damage reduction regardless of the current default. Old opt-in saves use the former class-only scale for migration. Each pawn now stores the last applied vitality pool. On a change, injuries are rescaled together by each part’s rounded new and old maxima. A surviving part retains enough health to round to at least one HP. This does not restore missing limbs or treat diseases. Other mods can also affect health and healing. Keep a backup before removing mods that change health.

Current vitality on the sheet and in spells uses the ceiling of base vitality × pawn HealthScale × remaining health fraction, with a small floating-point tolerance and a minimum of one. A transformed target uses its remaining form vitality instead. Power Word Kill checks 100, Power Word Stun checks 150 and Divine Word checks 50. Current injuries and temporary HP do not alter the base reduction. Temporary HP does not increase current vitality.

## 5. Offensive spells

Scale the chosen hit after any save and upcast adjustments using the source page’s native rank. Round positive damage to nearest with ties away from zero, minimum one. Zero remains zero. Save rounding before conversion can change the result by a point or more. Resolve each pulse, ray and damage type separately.

| Spell rank | Multiplier | Reason |
|---:|---:|---|
| Cantrip | 1.00× | Existing cantrip scaling already grows at levels 5/11/17. |
| 1 | 2.80× | 50 extra baseline vitality dominates low-level targets. |
| 2 | 2.30× | Still mostly baseline vitality. |
| 3 | 2.00× | Fireball 34 → 68; near the D&D share of a level-5 caster’s pool. |
| 4 | 1.80× | Transition to class HP dominating. |
| 5 | 1.65× | Mid-level spells remain worth a slot. |
| 6 | 1.50× | Disintegrate 88 → 132. |
| 7 | 1.40× | High level, closer to raw D&D values. |
| 8 | 1.30× | High level. |
| 9 | 1.25× | Meteor Swarm 80+80 → 100+100. |

This is a first audited calibration, not a claim that every spell matches probabilistic dice. It aims at relative D&D power: burst spells threaten a large part of a same-level pool, halving on a save matters, area spells reward multiple targets, and martials keep persistent passive output. The percentage table lives only in `Source/SpellBalance.cs`. Future passes should tune that table or explicit base values from measured fights rather than adding another per-spell multiplier.

## 6. Audit limits and next tuning inputs

- SpellHit converts recognized spell pages. Effects using another page as a damage type now pass their real source separately, including both Meteor Swarm hits and Prismatic Wall layers. Arcane projectiles convert their stored base amount on impact. Glyph and Symbol traps convert explicitly. Unrelated class attacks keep their own numbers. Other direct damage, structure damage and environmental fire are outside this general conversion. The English and Simplified Chinese spellbook entries use converted damage before defenses. Rank previews compute per-hit values from the slot used. Structure damage, temporary HP, toxin and healing retain their own units.
- ProbeBalance checks level-20 drafts, hostile settings, vitality and storyteller wealth. The raid and Rogue probes exercise actual casts and equipment. This is not a statistical combat balance study.
- Thief 13 can borrow another pawn’s coded or persona weapon without transferring its bond. The separate personal bond and role restrictions still apply. Toggling the daily lance charge does not disable borrowing.
- Guild contracts, bosses and quest-only magic rewards are planned for Phase 2. Production and industry follow in Phase 3.
