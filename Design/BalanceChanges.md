# Balance pass · enemies, vitality, wealth and spell conversion

Audit record for the changes shipped after v0.4.4. This is a balance and observability pass, not the Phase 2 magic-item implementation. The roadmap is in [Compatibility.md](Compatibility.md); the next content direction is [GuildQuests.md](GuildQuests.md).

## 1. Hostile adventurer builds

**Finding.** Enemies are built through `OriginComp.MakeAdventurer` and `AdventurerDraft` in `Source/Adventurers.cs`. The loop already walks normal advancement: class levels, subclass at rank 3, fighting styles, trained skills, class feature choices, epic boons and `FillSpellChoices`. Ability-score improvements were added as points but were spent only at the end, all toward cap 20 in priority order. That could leave DEX untouched and could silently return an unfinished draft when points remained. A null draft left the raider completely unclassed.

**Change.**

- For every hostile single-class draft, ASIs are still taken as ability improvements, not arbitrary stat buffs outside the build. After normal feat choices and the rank-19 boon, the primary ability is raised toward 18 and the next two priorities toward 12. Remaining points go to the priority list up to 20. A melee Fighter from 10s therefore raises STR, DEX and CON; a Wizard raises INT and CON.
- A non-Neutral draft with unspent points is rejected instead of being accepted incomplete. Neutral mode deliberately keeps all attributes at 10, as the world setting promises; it does not secretly apply ASI.
- Origin feat, fighting style, subclass, expertise, invocations and epic boon selection continue through the same normal `NextDecision`/`Take`/`SetGrant` path a recruited adventurer uses. A captured specialist can still be rebuilt from their recorded choices.
- Spell provisioning still prepares a curated hostile loadout, but the loadout now includes high-impact options such as Fireball, Lightning Bolt, Disintegrate, Sun, Strike, Harm and Power Word Kill where the class can learn them. Party role, hit dice, equipment and faction remain from the normal pawn generator.

**Deliberately unchanged.** Budget still pays for actual ranks; `Plan` may lower a rank or reduce party size when points are tight. The ai does not gain extra raw attributes, hit points or free gear. The default subclasses and single-class restriction remain.

## 2. Hostile spell activity and danger settings

World settings now contain three independent controls. All are saved in `Options`, copied by the settings draft and clamped on load.

| Setting | Saved field | Options | Effect |
|---|---|---|---|
| Adventurer level relative to party | `enemyLevelPercent` | 75, 100, 125, 150 | Applied to the leader and party target derived from the strongest three classed adults. Rounded to nearest and clamped to 1–20. Budget still pays the scaled rank. |
| Hostile ability activity | `enemyAbilityActivity` | 0 Measured, 1 Standard, 2 Aggressive | Hostile-only decision interval and raid pause after a release. |
| Highest hostile spell rank | `enemySpellCap` | 0, 3, 6, 9 | Filters hostile preparation and is checked again at cast validation. Higher tiers allow stronger damage, control and Power Word Kill. |

Activity timings, in ticks (60 per second):

| Tier | Decision reconsider | Pause after non-blast | Pause after blast |
|---|---:|---:|---:|
| Measured | 45–55 | 180 | 540 |
| Standard (default) | 18–26 | 30 | 180 |
| Aggressive | 8–12 | 12 | 60 |

These are pauses, not free actions. Warmup, target validity, spell cooldown, slots, materials, range, line of sight, safe blast footprint and friendly-fire checks still apply. The settings never write to a colonist’s policies or AutoPaused flag. Saving throws and existing automatic defensive rules are unchanged.

**AI conservatism removed.** The former damage rotation skipped finishing spells on wounded targets, waited for specific closing conditions and reserved several spells for narrow subclass combinations. That made high-level casters underperform their build. Offensive spells are now attempted in priority order whenever preparation, resource and target validation allow. Duplicate concentration/control effects and friendly fire are still prevented. Healers still triage. Area casts now permit every blast in the kit that passes the common safe-cell check, not only Ice Storm and Shatter. Power Word Kill is allowed for hostile adventurers only when the cap is All ranks; player casting remains manual.

## 3. Friendly class wealth

`ClassWealthPart` is a dedicated stat part on `MarketValue`, not a general attribute multiplier. For an active classed pawn whose faction is the player, market value is multiplied by:

`1 + 0.05 × class level`

A level 20 friend is worth 2× their ordinary market value. This enters `WealthWatcher.WealthPawns`, then vanilla colony wealth and storyteller threat-point calculation. It also naturally affects sale, ransom and other market-value consumers. Prisoners, guests, enemies, summons and unclassed friends are unaffected. The multiplier follows the existing generated origin and health factors; it does not directly grant raid points or change gear values. Market-value cache for that pawn is cleared when class choices are invalidated, while `WealthWatcher` keeps its normal recount interval.

## 4. One internal RPG vitality pool

**Old behaviour.** Two colony modes coexisted. Default colonies kept vanilla body HP at a nominal 50 baseline and applied two stat passes: Constitution multiplied IncomingDamageFactor, then class hit points multiplied it again through `points/(50+points)`. Experimental colonies scaled HealthScale instead, then multiplied body HP and healing, while also keeping the old resistance factor to cancel itself. The attribute sheet showed one model or the other.

**New behaviour.** The experimental body-health toggle is removed. Every colony uses the same internal pool:

`effective vitality V = (50 + class hit points) / ConstitutionFactor`

`UnifiedIncomingDamageFactor = 50 / V = ConstitutionFactor × 50/(50 + hit points)`

where class hit points are the normal HitDie gains plus Tough and Boon of Fortitude, and ConstitutionFactor is the existing CON curve relative to baseline 10. For example CON 16 gives 0.76; a level-20 Fighter with 124 class HP has V=(174)/0.76=228.95 and factor≈0.2184. CON 10 with no class has V=50 and factor=1.

- `OriginComp.UnifiedIncomingDamageFactor` is the only calculation of base CON/class mitigation. `ClassPart` publishes it to the game’s incoming-damage stat once.
- `AttributePart` no longer transforms IncomingDamageFactor, so CON is not applied twice. Its explanation and Attribute tab still show the CON effect, including for non-classed pawns.
- Class HP remains part of the same vitality pool even when CON changes. The planner and overview show combined base resistance again; no Body HP multiplier remains.
- Typed resistances (fire, cold, physical…), armor, temporary HP, wards and Reactive Shield are separate encounter effects and still apply after the base conversion. They are not a second CON/class resistance pass.
- Power Word Kill vitality uses the same 50-base + class HP divided by CON factor formula, and form health scaling still applies. Healing no longer has a hidden body-health scale mode.
- Old saves need no new field. A legacy experimental `rrBodyHealth` value is ignored; normal aging, injuries and mod health scaling continue through RimWorld.

## 5. Offensive spell conversion

Offensive spell constants in the code are base damage figures. `SpellHit` now converts them once, before typing/resistance/armor, when the hit belongs to a spellbook page. Saves and upcast increments are already included in the incoming amount; scaling commutes with the halving. Class talents that are not spellbook hits are not automatically converted.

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

- The spell conversion is applied at `SpellHit`; any damage path that calls `TakeDamage` directly and never passes through `SpellHit` still needs individual classification. This was already true of some typed-resistance tagging. All sorcerer, wizard, cleric, druid and ranger strike and evocation paths routed through `SpellHit` are covered.
- Static power-word text, zone descriptions and some old spellbook prose still use base numbers. Runtime damage and newly generated notes should be treated as authoritative until the descriptions are generated from the same table in a follow-up polish pass.
- `ProbeBalance` checks the table, settings, complete level-20 drafts for all 12 classes, Fighter/Wizard ASI distribution, wealth entering vanilla wealth and unified vitality. Broader observed-fight balance still needs samples at levels 5, 11 and 17 with the new settings, as described in [AdventurerBalance.md](AdventurerBalance.md).
- No new magic item, industry, guild or quest content is implemented in this pass. Those are plans only.
