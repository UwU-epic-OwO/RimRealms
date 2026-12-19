# Harmony and Vanilla Expanded Framework in RimRealms

## Recommendation

Keep the base mod playable with Core. Prototype opportunity attacks in an optional Harmony integration. Use VEF adapters for equipment and creatures when a content mod supplies something to recognize. Keep the character sheet, class progression, spell slots, combat conditions, ownership and save data in RimRealms. No player-facing code or dependency changed in this review.

## Where Harmony helps

The [RimWorld Harmony mod](https://github.com/pardeike/HarmonyRimWorld) supplies runtime patching. [Prefix and postfix state](https://harmony.pardeike.net/articles/patching-injections.html) can record the position before a step and compare it with the position afterward. Use [patch ordering](https://harmony.pardeike.net/articles/priorities.html) only for known interactions and check actual outcomes.

| Mechanic | Finding | Next experiment |
| --- | --- | --- |
| Opportunity attacks and Sentinel | A development hook on `Pawn_PathFollower.TryEnterNextPathCell` observed four adjacent cell changes after a restraint expired and zero unexpected transitions. VEF also patched this method. | Compare adjacent opponents at departure and arrival. Queue one response per eligible defender, validate both pawns at resolution and share the six-second reaction timer. Handle normal exit, Disengage, forced movement, teleportation, mounts and reaction loops separately. The experiment only observed walking. A reaction that must stop the **first** step needs earlier intervention. |
| Misses, dodges and critical hits | `Verb_MeleeAttack.TryCastShot` includes separate miss, dodge and damage branches. The current hit-only damage hook cannot distinguish those outcomes. | Verify a narrow combat-log or result hook with missed, dodged, deflected and zero-damage attacks. Keep projectile interceptions and bursts separate. Check Combat Extended before modifying criticals. |
| Death prevention | VEF patches `Pawn_HealthTracker.CheckForStateChange`, `ShouldBeDowned` and `Pawn.Kill`. Vanilla branches include deathrest, lethal injuries and death on downing. | Record the actual sequence before choosing a hook. Test Death Ward, Undying Sentinel, transformations and Power Word Kill together. Cancelling Kill alone can leave fatal injuries in place. |
| Movement control | The current follower suspension let a rooted colonist fire. The suspension flag is serialized by vanilla. | Investigate a temporary movement gate without leaving a serialized flag. Preserve other mods’ restrictions. Require a save/reload test and safe removal before changing this. |

If a shipped hook becomes useful, isolate it in a separately loaded assembly with no framework types in saved state. Disable only the affected feature when a target method is unavailable. Keep expensive work off the per-step path for pawns with no eligible observers.

## Where VEF helps

The [VEF wiki](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/wiki) describes independent modules. [Optional features](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/wiki/OptionalFeatures) can require a content mod to activate them. The following candidates come from the installed 1.7 package. Each content pack still needs testing.

1. **Separate physical shields from energy barriers.** [VEF apparel](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/wiki/Apparel) includes both. RimRealms currently uses one `HasShield` check for Mage Armor and Shield Master, looking for the vanilla shield component. A VEF offhand shield has its own usable and equipped state. Shield Master should recognize a usable physical shield. A wooden shield should not switch off Mage Armor. Verify a personal energy bubble separately from a projected group field. Preserve the shield belt fallback. Test an actual content pack before enabling this.
2. **Use monster metadata when available.** The installed VEF source includes `MonsterAttributeDef` for traits, ability and weapon grants, as well as `CompProperties_MonsterTelegraph` for attack warnings. Check a dragon pack for existing breath weapons, stat factors and telegraphs before adding equivalents. A monster trait's power level is not a challenge rating. Keep the six ability scores and class levels separate.
3. **Keep current casting and learn from the targeting tools.** VEF exposes multiple targets, range modifiers, warmup effects and cast jobs. RimRealms already owns preparation, metamagic, rolling resources, saves, approach jobs, reactions and weapon weaving. A second ability manager would need to synchronize all of those. Test VEF-granted abilities on summons with their original cooldowns before deciding on a tray adapter.
4. **Check non-weapon attacks.** Several RimRealms hit and burst checks rely on `DamageInfo.Weapon` or `PrimaryVerb`. Test actual race, apparel and hediff attacks for missing or duplicate riders. The authors of [MVCF](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/wiki/Multi-Verb-Combat-Framework) recommend native AbilityDefs where possible. MVCF loaded but reported zero patches in this profile.

## Verification

RimWorld 1.7.5041 rev1065, Harmony mod 3.0.5.0 (library 3.0.0.0-rc.11), Core, VEF assembly 1.1.7.0 with MVCF 2.0.0.1, then RimRealms. No DLC or content packs. The development probe verified the load order and assemblies and enumerated 357 patched methods in this profile. That count includes all owners and does not measure conflicts.

- A fresh Crashlanded start retained point buy, rearranged rolls and independent joining allowances. The psionic test initially failed the combined blade and Rend Mind assertion. A controlled repeat with a fixed hit location, fixed damage RNG seed and Sneak Attack disabled passed. The original cause remains unconfirmed.
- The existing gameplay suite finished with 1,176 successful checks including two framework checks. The older fixture produced 52 missing think-node warnings with the frameworks and 52 under Core plus RimRealms alone. A condition save written and reloaded under the combined profile had no such warnings. The round trip preserved fear, charm and restraint, resumed movement and allowed a live rifle burst under restraint.
- These tests establish coexistence in this configuration. They did not exercise a VEF shield, an active MVCF feature, a monster content pack, Combat Extended, or a production opportunity attack.

## Repeating the test

Use `Build.ps1 -Smoke` only in an isolated test installation and profile. Enable the four mods above in order. The probe checks assembly versions and logs patch owners without linking the release DLL to either framework.

- Fresh world with no autostart save — `-rrlanding -rrframeworks -rrpsi`.
- Disposable three-colonist fixture — `-rimdndclass -rrframeworks` for the suite, then `-rimdndclass -rrframeworks -rrcontrol` to write ConditionCheck.
- Reload ConditionCheck — `-rimdndclass -rrframeworks -rrcontrol -rimdndreload -rrstep`. The optional step observer exists only in this test process. It records movement without changing the walk or issuing attacks.
