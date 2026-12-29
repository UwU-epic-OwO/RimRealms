# ISEKAI RPG LEVELING combat and persistence

[Core compatibility hook](../Source/Compatibility/IsekaiExperience.cs) · [Game probe](../Tests/IsekaiChecks.cs) · [Other provider checks](ProviderChecks.md)

## Save ownership

ISEKAI 1.2.1 (Workshop item 3657580708, package `JellyCreative.IsekaiLeveling`) batches awards below 20 points within 60 ticks of its previous flush. The stored amount already includes ISEKAI Wisdom. Its global XP and trait multipliers are applied later. The provider saves settled XP but leaves the pending amount and the timer out of `IsekaiComponent.PostExposeData`.

Core records the raw queue and last flush tick under `rrIsekaiPendingXP` and `rrIsekaiLastXPFlushTick` alongside ISEKAI’s data. Saving does not award XP or trigger a level. ISEKAI handles payment through its usual code. Old saves without either field start with an empty queue and the provider’s default timer. Previously lost awards cannot be reconstructed. The hook checks the component and field types, skips serializers that directly reference either field and leaves data already restored by the provider alone.

## Run the regression

1. Run `./Build.ps1 -Smoke` in a disposable source copy. Copy `Tests/Probe/RimDND.dll` into that copy’s `Assemblies` folder. Load the copy in a disposable RimWorld 1.7.5041 installation with Harmony and ISEKAI 1.2.1. Use fresh profiles and default settings. Copy an early colony into `Saves/autostart.rws`. The first two eligible free colonists by thing ID must be unclassed and at least one must be capable of violence. For Combat Extended use a colony saved with CE enabled.
2. Start the game with `-savedatafolder="<profile>" -rimdndclass -rrisekai -rrisekaiburst`. Check the loaded providers in the game log and inspect `classes.txt`. The probe creates two Fighters and puts both progression systems one XP short of leveling. It uses a real pirate, controlled hit locations, forced nonlethal downing and a scripted kill.
3. Copy `Saves/IsekaiCheck.rws` as `Saves/autostart.rws` and copy `isekai.txt` to the root of a fresh profile. Reverse the relative order of ISEKAI and Core. Repeat the switches with `-rimdndreload`. For Chinese, use Simplified Chinese preferences and add `-rrchinese`. Check the active language in `classes.txt`. Require `Isekai complete` on both runs and inspect the full logs for errors.
4. Repeat with and without CE. The burst switch saves one unflushed hit and one settled control. Omit it on both runs for two settled characters. The reload checks both identities, levels, choices, allocated points, XP balances and timers. It runs ISEKAI’s rare tick, tries a second flush, then uses a native melee verb against a standing hostile muffalo.

## Reading the results

- Each controlled hit gave one ISEKAI Combat award. Downing the pirate split 450 Core XP equally. Each Fighter spent 300 to reach level 2 with 224 remaining. Death paid one ISEKAI Kill share per attacker and no further Core defeat XP.
- Equal contribution can still yield different ISEKAI totals. A separate 831-point control at Wisdom 5 paid 2,493. At Wisdom 6, the provider rounded 831 × 1.02 to 848, then tripled it to 2,544. The 51-point difference came entirely from ISEKAI. The setup discards these control grants before combat.
- The stat checks temporarily isolate each mod’s parts on the same pawn and restore them immediately. Incoming damage, melee damage and aiming delay should each equal Core-only × ISEKAI-only ÷ baseline. With CE, ISEKAI deliberately supplies separate CE melee and aim parts alongside its ordinary parts.

## Limits

The probe uses default settings, stages levels and spends Strength, Dexterity and Vitality points. It calls the provider’s rare tick directly on reload. The native swing uses a steel mace, level 20 Melee and reset stances for retries. The check covers a live melee hit and the aiming stat. It does not test projectile flight, normal attack cadence, long-term balance, other progression mods or future ISEKAI serializers. Check Simplified Chinese warnings separately. Active language checks cannot verify third-party translations.
