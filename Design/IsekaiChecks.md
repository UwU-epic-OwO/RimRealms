# ISEKAI RPG LEVELING combat and persistence

[Core compatibility hook](../Source/Compatibility/IsekaiExperience.cs) · [Game probe](../Tests/IsekaiChecks.cs) · [Other provider checks](ProviderChecks.md)

## What changed

ISEKAI 1.2.1 (Workshop item 3657580708, package `JellyCreative.IsekaiLeveling`) batches awards below 20 points within 60 ticks of its previous flush. The stored amount already includes ISEKAI Wisdom. Its global XP and trait multipliers are applied later. The provider saves settled XP but leaves the pending amount and the timer out of `IsekaiComponent.PostExposeData`.

The loss also occurred without RimRealms loaded. In a standalone test component, two same-tick 8-damage hits on a hostile muffalo gave one colonist 6 credited XP and 2 pending. Reloading kept 6 and dropped the 2. A second colonist whose provider queue was flushed before saving kept all 12.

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

## Verified runs

The tests used an isolated copy of RimWorld 1.7.5041 rev1065 and source at `fc95e86` with the smoke hooks, probe and compatibility change. The base game run used Harmony, ISEKAI and Core. The CE run also loaded all five official expansions and Combat Extended 17.8.0.0 (`cd924e57da-dev`). Both saved in English with ISEKAI before Core and reloaded in Simplified Chinese with Core before ISEKAI.

| Check | Base game | CE |
| --- | --- | --- |
| Previously queued XP across reload without hook | 2 → 0 | 2 → 0 |
| With hook, queue and last flush tick after reload | 2 at tick 105 | 2 at tick 11,439 |
| Credited XP before rare tick → after → repeated flush | 59 → 65 → 65 | 86 → 92 → 92 |
| Settled control | 65 → 65 → 65 | 95 → 95 → 95 |
| Fighter levels and remaining XP, both pawns | 2 with 224 | 2 with 224 |
| ISEKAI levels from hit through reload | 39 → 40 and 32 → 33 | Both 32 → 33 |
| Combined incoming damage factor on first pawn | 0.735510 | 0.750075 |
| Combined melee damage and aiming delay factors on respective pawns | 1.694550 and 0.847602 | 1.148648 and 1.054205 |
| Native melee verb and injury severity added | `Verb_MeleeAttackDamage` 16.92 | `Verb_MeleeAttackCE` 21.71 |
| ISEKAI skill + combat grants from the swing | (85 + 4) × 3 = 267 | (78 + 6) × 3 = 252 |

Neither swing downed the target or awarded Core XP. ISEKAI grants separate skill XP when the melee verb teaches the attacker. Initial ISEKAI levels, pawns and encounters can vary. Compare each run with its own expectations and saved record.

An unchanged pre-fix non-CE save lacked both fields. Loading it with the hook recovered the old defaults (0 pending, −999 tick) and both settled balances stayed at 86 and 95 through both flushes. For this check, use a copy of the pre-fix witness with expected queue and timer set to 0 and −999 immediately after credited ISEKAI XP, and omit `-rrisekaiburst` on reload. Leave the save unchanged.

## Limits

The probe uses default settings, stages levels and spends Strength, Dexterity and Vitality points. It calls the provider’s rare tick directly on reload. The native swing uses a steel mace, level 20 Melee and reset stances for retries. The check covers a live melee hit and the aiming stat. It does not test projectile flight, normal attack cadence, long-term balance, other progression mods or future ISEKAI serializers. The combined Simplified Chinese profiles logged translation warnings (39 base, 300 CE). These checks verified active language and gameplay only. They did not attribute those warnings or review third-party translations.
