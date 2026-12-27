# Weapon and colony tuning

**Phase 3 design proposals** · [Artificer](Artificer.md#tuning) · [Production trials](Phase3Plan.md#first-playable-review) · [Existing magic items](MagicItems.md#equipment-enchantments)

[Weapons](#weapons) · [Enchantment interactions](#enchantment-interactions) · [Generators](#generators) · [Batteries](#batteries) · [Hydroponics](#hydroponics) · [Other workshops](#other-workshops) · [Playtests](#playtests)

These are proposed additions to the open catalog. The starting numbers are balance trials. Examples use the installed RimWorld 1.7 definitions. Resolve live stats, supported verbs and recipe details after other mods load.

## Common rules

- **All four Artificer disciplines** can learn these adjustments at the listed class levels. A machinist, farmer, soldier or medic needs no class to benefit. Specialist modes in the [main catalog](Artificer.md#tuning-catalog) remain exclusive to the appropriate discipline. Everything uses existing objects and materials.
- **One adjustment per object.** Select the item, wearer or building, then **Tune**. Show compatible choices, actual before and after stats, drawbacks, cost, duration and renewal. Use the existing 5 steel and 500 base work unless a row names a different price. Never charge per tile, projectile or plant for the setup itself.
- **Service.** Use the standard [renewal, refit and ownership rules](Artificer.md#renewal-replacement-and-ownership). Levels 10 and 18 extend the service budget to 150% and 200%. They never increase the stat bonus, peak storage, outage reserve or damage cap. A group order quotes the total and queues one paid job per eligible target. Never cancel an existing mode on a failed job.
- **Display.** A factor of +10% multiplies the affected quantity by 1.10. An offset of +10 percentage points takes 50% to 60%. Keep fractional results internally. Show the condition on the actual stat, including whether the effect is currently idle. Hide modes with no meaningful effect on this target.
- **Shared systems.** All adjustments are local to an instance. Never edit a shared item, verb, projectile, recipe, component definition or map-wide stat. If another provider owns a calculation, use a verified integration or omit only that option. Ordinary controls continue to work.

## Weapons

An assault rifle used by a hunter needs a good first shot. The same model carried by a door guard needs to come back on target quickly. A high-quality blade can be set up for a single heavy cut or rapid exchanges. Any of these weapons may also carry its existing runes.

### Ranged weapons

| Level | Tune | Inspector effect | Good fit |
| ---: | --- | --- | --- |
| 2 | Quick Shoulder | Aiming delay factor −15% | Short engagements, relocating between shots |
| 2 | Sight Alignment | Accuracy (medium and long) +10% | A hunting rifle or an open approach. Use the existing range bands and cap. |
| 6 | Smooth Action | Ranged cooldown −12%, aiming delay factor +10% | Repeated fire from a prepared position |
| 6 | Heavy Shot | Direct weapon damage +10%, aiming delay factor +15% | A deliberate opening shot. No change to penetration or projectile count. |
| 10 | Reload Drill · provider trial | Reload speed factor +20% | A real magazine reload on a compatible Combat Extended weapon. Hide without a supported reload job. |

### Melee weapons

| Level | Tune | Inspector effect | Good fit |
| ---: | --- | --- | --- |
| 2 | Balanced Grip | Melee hit chance factor +10% | A less experienced defender. Respect the normal hit ceiling. |
| 2 | Quick Return | Melee cooldown −12%, direct weapon damage −5% | Frequent exchanges and more chances to land a flat rune effect |
| 6 | Weighted Head | Direct weapon damage +10%, melee cooldown +15% | Heavy opening hits where the next swing matters less |
| 6 | Defensive Guard | Melee dodge chance offset +3 percentage points while actively wielding the weapon | A melee pawn holding a doorway. No dodge against bullets. |
| 10 | Hardened Edge · trial | Melee armor penetration +10%, melee cooldown +10% | Cutting or piercing attacks against armor. Use the provider's own penetration units. |

**Eligibility.** Start with [GuildEnchantment.Eligible](../Source/Guild/GuildEnchantment.cs) and the real attack verb. Accept compatible nonstacking, reusable weapons, including already enchanted modded gear. Exclude unique Guild rewards, one-use launchers, grenades, natural attacks and temporary conjured weapons for the pilot. Limit direct ranged damage to verified nonexplosive projectiles. A gun used as a club gets no ranged tuning bonus. Do not pass handheld tuning through to a turret, its internal gun or a spell. Never alter burst size, pellets, ammunition selection or range bands to improve a stat.

**Service.** Start at 120 actual firing cycles, 120 attempted melee swings, 120 incoming eligible melee attack attempts for Guard or 30 completed reloads for Reload Drill. A full burst counts once, regardless of pellet count. Reserve on starting the action. Commit on first real launch, swing, defense check or completed reload as applicable. A miss counts. An interrupted aim with no launch releases its reservation. Any accelerated partial work must retain its original cost on resume. Use a weapon-bound attack record so a swap, multihit or last-use expiry cannot give different pellets different settings. For Guard, spend once per actual eligible opposing swing, whether the defender dodges or gets hit. Never spend on a pathing attempt or a ranged shot.

## Enchantment interactions

**One tuning can coexist with both Guild slots.** Tuning adjusts how a weapon handles or delivers its ordinary hit. It supplies no magical damage flag. A plain tuned rifle still faces defenses against mundane weapons.

| Layer | What it does | What changes it |
| --- | --- | --- |
| Original weapon | Material, quality, ammunition, current condition, native attack and provider stats | Normal weapon and equipment rules |
| Enhancement slot | +1 / +2 / +3 gives +5% / +10% / +15% physical damage | Existing rune and disenchantment jobs |
| Special slot | One effect such as Flame Tongue, Frost Brand, Warning or Wounding | Existing rune and disenchantment jobs |
| Tuning | One paid adjustment including any drawback and remaining service | Tune, renew, refit or exhaust it |
| Temporary Magic Weapon | While armed, melee damage factor +30%, aiming delay factor −25%, attacks count as magical | Existing spell on the wielder and its own timer |
| Stored spell | A separate one-use utility spell, if eligible | The [level 11 feature](Artificer.md#field-abilities). It adds no passive weapon damage. |

### Damage and timing order

1. **Calculate the actual attack.** Keep vanilla or CE weapon, ammunition, skill, stance, class and spell calculations. Use the current [Magic Weapon modifiers](../Source/Spells/Effects/BoonSpells.cs) once. Apply a tuning speed factor once to the same stage of the attack. Example with no other modifiers, a 2 s aim under Magic Weapon and Quick Shoulder takes 2 × 0.75 × 0.85 = **1.275 s** before game rounding. Keep native timing floors, burst intervals and the strongest-only Extra Attack rule.
2. **Combine physical bonuses once.** In the [existing weapon hit path](../Source/Guild/GuildWeaponHit.cs), propose `physical × (1 + 0.05 × enhancement level + signed tuning bonus)`. Use +0.10 for Heavy Shot or Weighted Head, −0.05 for Quick Return and zero for other modes. Keep the existing enhancement-only result exactly. The maximum combined increase from these two sources is +25%. Do not also bake this bonus into projectile definitions or the pawn's global damage stat.
3. **Respect protection.** Preserve the original family, armor resolution, damage classification, other class effects and resistance. The [magical damage contract](MagicalDamage.md) still uses the weapon's actual enchantments or active spell. A physical tune on a plain weapon must reach the damage calculation even when the current enchantment path would exit early for an ordinary weapon.
4. **Resolve the special effect once.** [GuildWeapons.Contact](../Source/Guild/GuildWeapons.cs) retains eligibility, flat melee amounts, ranged percentages, caps, conditions, cooldowns and secondary defenses. No rune wound after a miss, deflection, zero damage or lethal primary hit. Leave terrain ignition on its existing path. Never run tuning over a rune wound, Arc Jolt, smite, damage over time, explosion or other secondary event.
5. **Preserve the result.** Save the exact weapon, active adjustment, signed bonus and original burst classification with the existing launch state, even when the weapon has no runes. Old shots default to zero tuning. Replacing or removing a rune, a spell expiring, swapping two identical weapons, or service ending during flight cannot change that shot. Save the attack's remaining burst entitlement separately from the weapon's next use.

### Worked comparisons

| Case | Physical hit | Special effect before its own defenses |
| --- | --- | --- |
| +2 single-shot rifle, Flame Tongue, Heavy Shot | 20 × (1 + 0.10 + 0.10) = 24 before mitigation. Suppose 15 gets through. | 15 × 40% = **6 fire**, capped at 12. No second +10% on the fire. |
| Same loadout on a burst weapon | Suppose a particular projectile deals 15 after mitigation. | 15 × 20% = **3 fire**. The configured burst classification survives CE single-fire mode. |
| +2 sword, Frost Brand, Weighted Head, Magic Weapon | With a controlled 20 base and no other modifiers, 20 × 1.30 × 1.20 = **31.2** before mitigation and engine rounding. | A qualifying wound adds **4 cold**, the same flat melee value as before. |
| Same sword with Quick Return | 20 × 1.30 × (1 + 0.10 − 0.05) = **27.3** and melee cooldown −12%. | Still **4 cold** per qualifying contact. Compare actual damage over a whole fight. |
| Ordinary tuned weapon against a nonmagical defense | Apply the physical tune, then resolve defenses as usual. | No rune event. Magic Weapon can grant magical status only while applicable. |

The examples isolate modifiers. Actual armor, rounding, hit locations and spell or class effects still apply. A faster weapon can produce more qualifying hits over time. Test it against the hardest-hitting option with and without a rune, especially flat melee riders, Life Stealing, ignition and the actual critical-hit rules. Preserve all existing per-target limits.

**Inspection and transfer.** Keep the existing gear name and native Damage row. Add one tuning explanation under the affected stat, including raw value, enhancement, tune, net value, remaining uses and drawback. Explain conditional rune damage separately. Use actual loaded CE ammunition. A scroll can remove either Guild slot and leaves the tune, its service, the remaining rune and any stored spell intact. Tuning cannot erase an oath target, reset a cooldown or produce an extractable rune. If the last source of magic leaves, rerun magical status for subsequent attacks only.

## Generators

Pick a mode on an existing generator. Power factors apply to live positive generation after the source's own fuel, light, wind, river, steam, switch and breakdown checks. Keep the original network and heat behavior. Charge service against actual operating time, up to **15 generating days**. No service use at zero production. All output examples use the installed unmodified definitions.

| Level | Eligible generator | Inspector effect | Practical result |
| ---: | --- | --- | --- |
| 2 | Wood-fired or chemfuel · Lean Burn | Fuel consumption rate −20% | At 1,000 W, wood use falls from 22 to 17.6 per day or chemfuel from 4.5 to 3.6. |
| 6 | Wood-fired or chemfuel · Forced Draft | Power output +25%, fuel consumption rate +40% | 1,000 → 1,250 W. Wood use rises to 30.8 per day or chemfuel to 6.3. |
| 6 | Solar · Light Collection | Power output +15% up to the original peak | At 800 W deliver 920 W. A 1,700 W peak stays at 1,700 W. Night stays dark. |
| 6 | Wind · Low-speed Rotor | Power output +20% up to the original peak | 500 → 600 W in light wind. Preserve obstruction checks, zero-wind output and the 2,300 W ceiling. |
| 10 | Watermill · Turbine Alignment | Power output +10% | 1,100 → 1,210 W on a valid river. Keep placement and spacing restrictions. |
| 10 | Geothermal · Heat Exchange | Power output +10% | 3,600 → 3,960 W. Require the existing vent and an operational plant. |

**Choice.** Forced Draft can keep a hospital or greenhouse online while another generator is being built. Running it without a real shortage wastes fuel. Lean Burn leaves more wood for construction or chemfuel for transport. Use whole-item hauling and fractional tank consumption. Never round the hourly rate to a whole log or grant output after the tank empties. Read actual net supply for each interval, including flicking, refueling and reconnection. Do not compound last tick's tuned output.

**Balance check.** A tuned geothermal plant adds 360 W with no additional fuel bill. Test a higher price of one industrial component plus the usual labor and steel on the two mature continuous sources. Compare against adding another power source, tuning consumers and the cost of maintaining a larger installation. Check a wood or chemfuel farm feeding its own lights, pumps and refinery for a runaway production loop.

## Batteries

One adjustment per real [battery](https://rimworldwiki.com/wiki/Battery). The installed baseline is **600 Wd** maximum stored energy at **50%** charging efficiency. W measures current power. Wd measures energy, so 600 Wd supplies 600 W for one day before other losses.

| Level | Mode | Inspector effect | When it helps |
| ---: | --- | --- | --- |
| 2 | Efficient Charging | Charging efficiency +15 percentage points, capped at 100% | 50% → 65%. An empty battery receiving 400 Wd stores 260 Wd instead of 200 before losses. |
| 6 | Deep Storage | Maximum stored energy +25% | 600 → 750 Wd. Useful if the existing bank fills before noon but runs dry before dawn. |
| 6 | Low Leakage | Self-discharge rate −60% | With 5 Wd daily leakage, lose 2 Wd per day. Best on a disconnected emergency reserve over a long interval. |
| 10 | Protected Reserve · trial | Discharge reserve 20% of current capacity | A 600 Wd battery stops ordinary discharge at 120 Wd. Select **Release reserve** to let that same network draw the remainder. |

**Pay for actual use.** Efficient Charging and Deep Storage last for 20 ordinary capacity equivalents of accepted charge, measured as energy actually added, with an untuned 600 Wd battery providing a 12,000 Wd service budget. Low Leakage lasts 30 days containing charge, including while disconnected or packed if the underlying battery still leaks. Protected Reserve lasts 30 connected days. Preserve ordinary leakage, fire, rain, short circuits, EMP and provider-specific limits. The reserve is a discharge rule only. It neither shields energy from a short circuit nor routes power to a selected building. Use normal switches and separate circuits for critical loads. Hide this option if the network cannot respect a per-battery floor without reporting phantom supply.

**No free energy.** At 440 Wd, applying Deep Storage leaves exactly 440 Wd. Show the new capacity and actual charge. When an over-capacity tune expires or is removed at 710 Wd, retain those 710 Wd and suspend input until ordinary use brings it back below 600. Then return to normal charging. Block replacements that would erase excess charge. A refit, pack, transfer, save, network split or new owner cannot fill the battery, restore old service or create a second reserve. If a provider would clamp the charge on save, defer the capacity change and show it as pending. Never discard energy silently.

**Network test.** Mix all four modes with ordinary batteries. Meter actual incoming and outgoing energy, leakage and overflow. A full battery cannot keep absorbing power for a service benefit. If the reserve is locked, the inspector must distinguish available from held energy. Disable the reserve on a deliberate release until the player re-arms it. Opening a switch, selecting a battery or repeatedly rebuilding a network must never reset a timer or convert existing stored energy at the new efficiency.

## Hydroponics

The installed [hydroponics basin](https://rimworldwiki.com/wiki/Hydroponics_basin) occupies four cells, draws **70 W** and provides **280% fertility**. Tune the basin once. Existing plants, sowing choices, grower assignments and harvest stockpiles stay in place. Charge service against **15 powered days** per basin, independent of the number of plants.

| Level | Mode | Inspector effect | Trade-off |
| ---: | --- | --- | --- |
| 2 | Efficient Pumps | Power consumption −20% | 70 → 56 W. Keep ordinary fertility. |
| 6 | Nutrient Circulation | Fertility +15%, power consumption +30% | 280% → 322%, 70 → 91 W. Better use of scarce lit floor space. |
| 6 | Easy Access | Sowing speed factor +25%, harvesting speed factor +25% | Fewer grower hours on short-cycle crops. No change to yield per plant, skill or failure chance. |
| 10 | Emergency Circulation · trial | Pump reserve 2 colony hours, charging power +14 W | Keep the nutrient pumps operating briefly after a grid shortage. Full reserve needs 10 powered hours at the extra draw. |

**Fertility is a plant input.** Feed the tuned fertility into each plant's existing growth calculation once. A fertility-sensitive crop such as rice should benefit more than potatoes. Inspect both plants in the live fixture. Preserve minimum light, season, temperature, rest, blight, skill, sow tags and a mod's growth caps. No bonus crop at harvest. Work speed applies only to the pawn working this basin. Taking a plant elsewhere removes the benefit. Never alter neighboring soil or a shared plant definition.

**Emergency Circulation.** Start empty. At the vanilla draw a complete reserve stores 140 watt-hours, or about 5.83 Wd. Meter real surplus draw and actual pump demand. Protect only the supported outage mechanism during an ordinary shortage. No export, artificial light, heat, accelerated growth or protection from a destroyed basin. Deliberately flicking the basin off, a breakdown or a solar flare still disables it. Exhaustion returns the crop to normal unpowered behavior without resetting prior damage. Show remaining coverage and charging status. Do not recreate a charge by moving or refitting. If the original plant path cannot distinguish pump support from a powered lamp, defer this mode.

### A greenhouse on one circuit

Consider twelve basins and an existing 1,000 W wood-fired generator. Hold lighting and climate loads constant on a separate supply to isolate the pumps. These are power budgets, not predicted harvest yields.

| Choice | Demand | Supply | Spare power |
| --- | ---: | ---: | ---: |
| Twelve ordinary basins | 840 W | 1,000 W | 160 W |
| Twelve Efficient Pumps | 672 W | 1,000 W | 328 W |
| Twelve Nutrient Circulation | 1,092 W | 1,000 W | −92 W |
| Six Efficient Pumps and six Nutrient Circulation | 882 W | 1,000 W | 118 W |
| Twelve Nutrient Circulation with Forced Draft | 1,092 W | 1,250 W | 158 W |

One generator job adds 250 W at the cost of 8.8 extra wood per day. Twelve pump jobs save 168 W without additional fuel. At 5 steel per setup the latter costs 60 steel and twelve visits, so the short-term and long-term choices differ. If the problem is a six-hour outage instead, twelve ordinary basins need 210 Wd before losses. Efficient Pumps bring that down to 168 Wd. A full normal battery already covers either case on this isolated circuit. Adding capacity would do little here. Check actual sun lamp, heater and cooler demand before recommending a change to a real greenhouse.

## Other workshops

Use the same eligibility and service checks. These are follow-up trials after the four main families. All use existing objects and output definitions.

| Level | Target | Inspector effect | Boundary |
| ---: | --- | --- | --- |
| 2 | Machining table or smithy · Efficient Work | Work speed factor +25% | Extend the existing single-recipe mode to six supported completions. Preserve material filters, skill gates, unfinished work and quality. |
| 6 | Machining table · Production Run | Work speed factor +15% across 20 eligible jobs | Pick this for mixed orders. Skip disassembly and salvage until return values and ingredients are verified. |
| 6 | Electric smelter · Economy | Power consumption −25% | Reuse the powered-bench mode for 15 powered days. Never increase steel yield. |
| 10 | Fabrication bench · Precision Assembly | Work speed factor +20% on one eligible component or prosthesis recipe | 12 completions. Keep research, components, bench links and actual worker skill. |
| 10 | Hospital bed · Surgical Setup | Medical operation speed factor +15% | 6 completed operations. Preserve surgeon eligibility, anesthesia, medical cost and success calculations. |

**Prosthetics.** Improve the production or installation job first. The same artificial limb should remain usable after trade, surgery, amputation or a provider change. Leave installed body-part efficiency, biological healing, implants and persistent health records alone in this pass. A prosthetic bench and a surgical bed can help at different steps. Each still gets only one mode.

## Playtests

1. **Weapons first.** Use an ordinary rifle, a burst weapon, a shotgun, a modded saber and a plain control with identical skill and ammo. Cross no enchantment, +2 only, special only and both with tuning on or off. Repeat with Magic Weapon, a resistant target and a complete deflection. Inspect time to first shot, sustained hits, damage per projectile, defense classification and costs. Follow the [equipment regression sequence](MagicItems.md#regression-sequence) with and without CE.
2. **Test transitions.** Start the last tuned attack, save mid-flight, swap weapons, remove a rune and reload. Repeat with an interrupted aim, burst, failed melee attack, empty magazine, CE reload, dual-wield provider and refit. Reject a provider mode if it cannot identify the actual weapon. Verify no double bonus in stat reports, temporary buffs or on-hit effects.
3. **Meter power.** Compare matched networks at night, noon, no wind, blocked wind, no fuel, excess production and sustained shortage. Check actual fuel, energy delivered, battery input, leakage and service budgets. Repeat with multiple maps, an isolated battery, moving a charged battery and a saved outage.
4. **Grow a quadrum.** Use the same map, growers, light and temperature for rice and potatoes. Compare yield per lit tile, nutrition per Wd, work hours and crops lost after short and prolonged outages. Include an empty basin, a mixed crop, a harvest interrupted by drafting and mid-growth reload. Compare actual work saved with the time to tune and maintain the room.
5. **Finish the interaction.** Verify selection, disabled reasons, comparison values, actual jobs, combat text, item cards, power inspector, plant growth report and chapter availability in both languages. Use the [Phase 3 completion checks](Phase3Plan.md#completion-checks-for-each-change). Log unsupported providers and unresolved paths before broadening the catalog.
