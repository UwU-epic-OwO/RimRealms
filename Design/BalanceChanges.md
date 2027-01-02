# Combat and wealth calculations

[Player settings](../Guides/Combat.md#adjusting-raid-difficulty) · [Maintenance priorities](CoreMaintenance.md) · [Guild checks](GuildQuests.md)

## 1. Hostile adventurer builds

Use [AdventurerParty.cs](../Source/Combat/Adventurers/AdventurerParty.cs) for rank and budget calculations. The highest eligible adult colonist sets the automatic raid ceiling after scaling (1–20). Each specialist draws a [rank](https://github.com/UwU-epic-OwO/RimRealms/blob/v0.7.1/Design/RaidLevelProposal.md). Budget can reduce party size or automatic ranks. Fixed ranks override the ceiling. Guild and site party levels still use the average of up to three highest eligible levels. Both calculations start at one if nobody qualifies.

Exercise the actual advancement path, including abilities at cap, Neutral mode and a recruited specialist. Keep equipment and faction from the pawn generator. Check the granted spells against the allowed rank and available resources.

## 2. Hostile spell activity and danger settings

Check `enemyLevelPercent`, `enemyAbilityActivity` and `enemySpellCap` through settings, save and reload. Use [RaidDecisionDelay and RaidCastDelay](../Source/Spells/Catalog/SpellBalance.cs) for the current decision interval and pauses after regular and area casts. These apply to the hostile controller. Preserve player automation settings, including paused policies.

Recheck the page and requested rank at release. Test changes to the cap while an enemy survives and again after recruitment. Verify cooldowns, preparation, materials, range, sight and blast safety. Move a bystander into the footprint during warmup. Check secondary fire and structure damage separately.

## 3. Friendly class wealth

[ClassWealthPart](../Source/Characters/Progression/ClassWealth.cs) gives an active player humanlike a MarketValue factor of 1 + 0.05 × total level. At level 20 this factor is 2. Vanilla pricing, rounding, trade and slave adjustments still apply. Colony slaves qualify while classed. Prisoners, lodgers, hosted visitors, animals and RimRealms summons are excluded. Vanilla WealthWatcher already counts eligible pawn value. Wealth-based storytellers use that total through their normal curves. No second raid-point bonus is added. Fixed-wealth difficulty can ignore the change.

## 4. Vitality and damage order

[Base vitality](../Source/Characters/Attributes/Vitality.cs) is 50 plus class hit points (including Tough and Fortitude) plus the Constitution modifier for every class level. Each hit die contributes at least 1 after Constitution, before feats. Use one modifier for unclassed pawns. Species use the modifier difference from their baseline. Neutral suppresses Constitution bonuses while retaining class gains. A form that suspends training does not receive class gains. No flesh check is required.

IncomingDamageFactor receives 50 / base vitality once through ClassPart. The sheet shows the Constitution contribution in points. A level 20 Fighter with CON 16 and no HP feats gets 50 + 124 + 60 = 234 vitality, or 78.63% reduction. An unclassed human at CON 16 gets 53 vitality and 5.66% reduction. CON 8 gives an unclassed human 49 vitality, or about 2.04% more incoming damage.

For ordinary external violence, typed defenses, wards, temporary HP and other pre-damage effects act before vanilla armor. Vanilla then applies IncomingDamageFactor to remaining damage. Form vitality intercepts damage separately. Damage workers that bypass the vanilla stat need not behave identically. This is the default health model.

The experimental model is selected at colony creation. It scales the original body’s HealthScale by base vitality / 50 instead of applying the vitality damage multiplier. Natural and tended healing already use HealthScale. RimRealms injury healing scales the treatment budget once. The original body's scale is factored out of the bonus when computing spell thresholds. Transformation pools remain independent.

Saves with rrBodyHealth enabled retain that choice. Missing flags keep damage reduction regardless of the current default. Old opt-in saves use the former class-only scale for migration. Each pawn stores the last applied vitality pool. On a change, injuries are rescaled together by each part’s rounded new and old maxima. A surviving part retains enough health to round to at least one HP. This does not restore missing limbs or treat diseases. Other mods can also affect health and healing. Keep a backup before removing mods that change health.

Current vitality on the sheet and in spells uses the ceiling of base vitality × pawn HealthScale × remaining health fraction, with a small floating-point tolerance and a minimum of one. A transformed target uses its remaining form vitality instead. Power Word Kill checks 100, Power Word Stun checks 150 and Divine Word checks 50. Current injuries and temporary HP do not alter the base reduction. Temporary HP does not increase current vitality.

## 5. Offensive spells

Scale the chosen hit after any save and upcast adjustments using the source page’s native rank. Round positive damage to nearest with ties away from zero, minimum one. Zero remains zero. Save rounding before conversion can change the result by a point or more. Resolve each pulse, ray and damage type separately.

Use [SpellBalance.cs](../Source/Spells/Catalog/SpellBalance.cs) for the rank multiplier. For example, Fireball at rank 3 converts 34 to 68 before defenses. Keep the attack source distinct from the damage type, including each Meteor Swarm hit and Prismatic Wall layer. Arcane projectiles convert their stored amount on impact. Glyph and Symbol traps handle conversion explicitly. Class attacks, structures, environmental fires, healing and temporary HP use their own units.

Run `-rimdndclass -rrbalance` on a disposable colony for hostile builds, settings, vitality and wealth. Compare spellbook and upcast previews with actual per-hit values in both languages. Include the [targeting checks](TargetingRules.md) and an equipment control.
