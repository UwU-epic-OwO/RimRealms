# Class implementation and Workshop readiness

**v0.3.0** includes the [22 new subclasses](SubclassBacklog.md), including five Wizard options. See the [Core roadmap](Compatibility.md#core-roadmap) for current priorities.

Use the [class guide](../CLASS_GUIDE.md) for the level tables and this page for implementation boundaries. Earlier audit documents describe previous builds. A filled level table means each entry has a rule or an effect. It does not establish complete tabletop coverage.

## What to try in a colony

| Class | Playtest |
| --- | --- |
| Barbarian | Exhaust Rage and enter combat after a quiet minute at level 15. Check the once-daily refill and try changing Wild Heart spirits during Rage. |
| Bard | Learn an extra Lore proficiency in the ledger. Try Cutting Words on a nearby ally, enter combat as a Dance Bard, or count multiple Valor hits during one Inspiration. |
| Cleric | Use Preserve Life on bleeding, downed allies below half health. Try manual or automatic Warding Flare, swap places with the Trickery double, and fire War Priest with a rifle. |
| Druid | Choose a weapon damage family at level 7. Compare Moon defenses inside and outside Wild Shape. Try Sea knockback, the Land biome resistance and all three Stars forms. |
| Fighter | Select two different effects with Tactical Master, pin a Battle Master maneuver, or recall an unheld bonded weapon on the same map. |
| Monk | Check armor restrictions, dark-to-dark Shadow Step, Elemental Burst, and the delayed Quivering Palm. Mercy's Flurry adds necrotic hits. Ultimate Mercy spends 5 Focus once per day to heal up to 60 points of fresh injuries. |
| Paladin | Try the 1-point and 5-point healing actions and the separate poison treatment. Check Sacred Weapon on unequip, Glory ally protection, and transfer of a Vengeance vow. |
| Ranger | Interrupt enemy aim with Nature’s Veil. Open from darkness as a Gloom Stalker. Undraft a Hunter outside combat to switch between single-target damage and a second nearby victim in Martial. |
| Rogue | Toggle Steady Aim, use Fast Hands and Assassin disguise, operate switches with Mage Hand, or activate Psychic Veil as a Soulknife. |
| Sorcerer | Choose two Metamagic techniques and unlock the third at 10. Pick an ancestry and check the resistance at 6. Share mood, repair the colony or allow Wild Magic to ignite nearby cells. |
| Warlock | Check pact requirements and try Devil’s Sight, Eldritch Mind, Witch Sight and Fiendish Vigor. Compare nearby Fiend defeats and Celestial healing charges. |
| Wizard | Place a destructible Illusory Reality barricade. Test Overchannel’s safe default before enabling progressively more dangerous repeats. |

## Existing saves

Use **Class features → Retrain character** to fill in pending spell choices on older characters. Existing Wizard defaults and legacy Warlock access remain available until choices are committed. Magic Initiate replaces the old force attack, so choose a spell list, ability, two cantrips and one rank 1 spell before using it. Spent charges follow the grant slot through retraining.

- Missing choices default to Quickened and Heightened, Fire ancestry and Flame Strike. A Lore Bard can fill the extra proficiency in the ledger.
- Lifedrinker and Devouring Blade require Blade. Ancient Secrets requires Tome. Older incompatible picks fall back to the first legal option at that rank. Change dependent invocations before changing pacts.
- Keep a backup. Free retraining requires an undrafted pawn outside combat. These migrations have automated progression round trips. Play a disposable copy before adopting the build in a heavily modded colony.

## Follow-up checks from earlier builds

- Battle Master currently has four maneuvers. Several invocations, class flight and some late subclass benefits still use RimWorld stat adjustments. A full flight solution needs safe landings, roof and terrain handling, downing and save tests.
- Invoke Duplicity projects a moving, attacking image. It cannot draw attacks or perform jobs. War Priest uses normal weapon aim and burst behavior. Fast Hands accelerates selected timed vanilla jobs and consumables. Custom progress bars need individual checks.
- Darkness and Land attunement use vanilla light and biome-name heuristics. The latter defaults to lightning on unrecognized biomes. Disguise filters new hostile searches. Veils also interrupt current enemy warmups. Neither can recall a projectile in flight.
- The current reaction pipeline still needs a cross-class test for the cheapest sufficient defense under simultaneous triggers. Some abilities remain manual. Test offensive AI, area safety, resource reserves and enemy policy before expanding enemy loadouts.
- Extend the spell catalog separately. Great Old One's Create Thrall requires Summon Aberration on the same map. Revisit powers tied to named spells as more spells ship.
- For future updates, recheck DLC combinations, long-running colonies, saves in progress, localization, icon coverage, performance in large raids and the compatibility matrix. Keep races, monsters and optional integrations separate from the core character experience. Only list tested integrations as supported.
