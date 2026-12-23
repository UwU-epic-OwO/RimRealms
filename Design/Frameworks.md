# Harmony and Vanilla Expanded Framework in RimRealms

## Current integration

Harmony is required. Load Harmony before RimWorld Core. If using VEF, load it after RimWorld Core and before RimRealms. Only Harmony is referenced at build time. Run `pwsh -File Tests/OptionalShields.ps1` and repeat with `-WithVEF` in a fresh process to check the optional bridge. Build against the Workshop copy using `Build.ps1 -WorkshopDir <294100 folder>`. The distribution contains neither framework. The save format uses vanilla primitives for toggles, timers and queued rescues.

* **Movement.** In `TryEnterNextPathCell` the departure check runs after doors and collisions, before the position write. A normal melee verb can still reach the pawn. A damaging Sentinel hit suspends the path follower for 120 ticks. Entry compares committed positions in the postfix. Direct position changes outside walking do not trigger attacks. Check movement replacements and mounts separately.
* **Injuries.** At the health tracker call inside `FinalizeAndAddInjury`, check vanilla’s fatality forecast after armor and storyteller mitigation. Suppress the fatal injury and its accounting. A weak reference to the damage result groups propagation on the same pawn. This leaves other wounds and independent hits intact. Direct kills, death on downing rolls and progressive conditions bypass the wound hook.
* **Rescues.** The `MakeDowned` postfix queues combat cases. Resolve Relentless Rage, Boon of Recovery and Searing Vengeance in order outside the health callback. Stop after the first successful heal. Native health determines whether the patient stands.
* **Shields.** VEF personal bubbles and vanilla belts work alongside Mage Armor. Shield Master and Protection require a usable physical shield equipped off hand. Interception also accepts a weapon. Projected fields are separate. The probe attaches VEF components to worn apparel. Test coverage, equipment rules and field behavior again with content packs.

* **Mage Armor.** A hook in `ArmorUtility.GetPostArmorDamage` redirects only the apparel pass when steel plate covers the struck part and beats each garment for that damage category. It calls the native armor roll without an item and retains natural armor. A tie goes to worn apparel. Shield reactions still evaluate incoming damage before the armor roll.

## Further integration candidates

`Verb_MeleeAttack.TryCastShot` includes separate miss, dodge and damage branches. The current hit-only damage hook cannot distinguish those outcomes. Verify a narrow combat-log or result hook with missed, dodged, deflected and zero-damage attacks. Keep projectile interceptions and bursts separate. Check Combat Extended before modifying criticals.

## Where VEF helps

The [VEF wiki](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/wiki) describes independent modules. [Optional features](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/wiki/OptionalFeatures) can require a content mod to activate them. The following candidates come from the installed 1.7 package. Each content pack still needs testing.

1. **Use monster metadata when available.** The installed VEF source includes `MonsterAttributeDef` for traits, ability and weapon grants, as well as `CompProperties_MonsterTelegraph` for attack warnings. Check a dragon pack for existing breath weapons, stat factors and telegraphs before adding equivalents. A monster trait's power level is not a challenge rating. Keep the six ability scores and class levels separate.
2. **Keep current casting and learn from the targeting tools.** VEF exposes multiple targets, range modifiers, warmup effects and cast jobs. RimRealms already owns preparation, metamagic, rolling resources, saves, approach jobs, reactions and weapon weaving. A second ability manager would need to synchronize all of those. Test VEF-granted abilities on summons with their original cooldowns before deciding on a tray adapter.
3. **Check non-weapon attacks.** Several RimRealms hit and burst checks rely on `DamageInfo.Weapon` or `PrimaryVerb`. Test actual race, apparel and hediff attacks for missing or duplicate riders. The authors of [MVCF](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/wiki/Multi-Verb-Combat-Framework) recommend native AbilityDefs where possible. MVCF loaded but reported zero patches in this profile.

## Verification of the integrated build

The gameplay suite passed 1,176 checks on the Core profile with both frameworks. The focused combat probe passed with that profile and again with Royalty, Ideology, Biotech, Anomaly and Odyssey enabled. It drove the actual path follower through a departure and entry, verified Sentinel expiry, checked shield eligibility with attached components, inflicted lethal brain damage, and exercised the downing callback on a wounded ally. The fixture controls the starting stance and invokes the downing transition explicitly. Third-party equipment packs and other combat overhauls remain untested.

## Earlier coexistence tests before integration

RimWorld 1.7.5041 rev1065, Harmony mod 3.0.5.0 (library 3.0.0.0-rc.11), Core, VEF assembly 1.1.7.0 with MVCF 2.0.0.1, then RimRealms. No DLC or content packs. The development probe verified the load order and assemblies and enumerated 357 patched methods in this profile. That count includes all owners and does not measure conflicts.

- A fresh Crashlanded start retained point buy, rearranged rolls and independent joining allowances. The psionic test initially failed the combined blade and Rend Mind assertion. A controlled repeat with a fixed hit location, fixed damage RNG seed and Sneak Attack disabled passed. The original cause remains unconfirmed.
- The existing gameplay suite finished with 1,176 successful checks including two framework checks. The older fixture produced 52 missing think-node warnings with the frameworks and 52 under Core plus RimRealms alone. A condition save written and reloaded under the combined profile had no such warnings. The round trip preserved fear, charm and restraint, resumed movement and allowed a live rifle burst under restraint.
- These tests establish coexistence in this configuration. They did not exercise a VEF shield, an active MVCF feature, a monster content pack, Combat Extended, or a production opportunity attack.

## Repeating the test

Use `Build.ps1 -Smoke` only in an isolated test installation and profile. Enable the four mods above in order. The probe checks assembly versions and logs patch owners.

- Temporary HP — run `-rimdndclass -rrframeworks -rrbubble`, then load BubbleCheck with the same flags and `-rimdndreload`.
- Steel plate comparison — `-rimdndclass -rrframeworks -rrplate`.
- Isolated combat fixture — `-rimdndclass -rrframeworks -rrhooks`.
- Fresh world with no autostart save — `-rrlanding -rrframeworks -rrpsi`.
- Disposable three-colonist fixture — `-rimdndclass -rrframeworks` for the suite, then `-rimdndclass -rrframeworks -rrcontrol` to write ConditionCheck.
- Reload ConditionCheck — `-rimdndclass -rrframeworks -rrcontrol -rimdndreload -rrstep`. The optional step observer exists only in this test process. It records movement without changing the walk or issuing attacks.
