# Natural armor in Combat Extended

[Core patch](../Patches/RimRealms_NaturalArmor.xml) · [Smoke probe](../Tests/SkyChecks.cs)

A positive armor rating alone does not tell Combat Extended (CE) to use it. On RimWorld 1.7.5041 with CE 17.8.0.0, the summoned skywyrm and all four wild variants had 3.639 sharp and 2 blunt armor. The shared body lacked CE’s `CoveredByNaturalArmor` group. A .303 British FMJ hit on the torso or either wing did exactly as much damage as the same hit with armor bypassed. The thrumbo control reduced the damage.

Core adds the group once on the external surfaces of eight named RimRealms bodies when the group Def exists. Organic eyes, ears, noses and all internal parts stay unmarked. The patch follows CE’s winged quadruped, horned animal and mechanoid precedents. It preserves attack groups, hit probabilities, armor ratings and saved body indices. The optional Bestiary supplies the hydra and gel bodies.

## Repeat the check

1. Build with `./Build.ps1 -Smoke` and use the probe DLL in a disposable Core copy. Enable Harmony. Start with a copy of a colony containing a free colonist as `Saves/autostart.rws` in a fresh developer profile. For CE use a CE-native or CE-resaved fixture to avoid unrelated flak material conversion errors.
2. Launch RimWorld with `-savedatafolder="<profile>" -rimdndclass -rrskyarmor`. Repeat with and without CE, with and without Bestiary. Verify the first line of `classes.txt` and the game log for the intended mods. The probe exits without saving.
3. Require `Sky armor complete`, no failures and no engine errors. Every tested location must take less mean damage than its own armor-bypass control. Check the coverage and attack-group assertions on the shared skywyrm body. To reproduce the old CE failure, omit only the patch from a separate copy. Compare two non-CE runs on the same save with the patch omitted and included.

The probe generates wild adults and calls the normal summoning helpers. It fixes hit location and calls `TakeDamage` with the loaded projectile’s damage type, amount and penetration. It removes injuries between hits. This exercises armor and wounds independently of aim, projectile flight and hit-location selection. Each mean uses 12 .303 FMJ hits under CE or 120 vanilla bolt-action hits. The two gels use a vanilla machine pistol because bolt-action penetration exceeds their armor. Compare each result with its own bypass control because Constitution can change incoming damage between pawns.
