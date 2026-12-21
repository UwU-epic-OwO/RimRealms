# RimRealms • Magic and active abilities

**Design draft 2 · RimWorld 1.7.5041**　[Try the three trays](AbilityTray.html)　[Class conversion plan](ClassActions.md)　[Current playable build](../CLASS_GUIDE.md)

A War Cleric is recovering from a hammer swing when a raider reaches the doctor. Open **Martial**, click **War Priest** and target the raider. The cleric gets one extra strike immediately. The old recovery keeps counting down, the cleric spends one use, and a six-second timer appears. If the dog is already between the cleric and the target, the player can see the blocked reach before spending anything.

That is the standard for a good conversion. Preserve the decision, the cost and the consequence. Use RimWorld to resolve the attack, the wound, the cover and the fallout.

The [playable release](../Guides/Combat.md#combat-trays) implements the first set of these actions. This document also covers planned features. All numbers below are playtest settings.

## Three trays in the vanilla command strip

Select a pawn to see its available trays alongside vanilla commands. Each tray opens directly above the strip, leaves the map visible and keeps time running. Opening another tray switches the contents in place. Preserve the scroll position for each pawn and tray. Keep vanilla and other mods’ commands accessible.

| Command | Contents | Examples |
|---|---|---|
| **Martial** | Attacks, maneuvers, stances, class powers and utility actions | War Priest, Rage, Lunging Attack, Second Wind |
| **Spells** | Ordinary casts and cantrips, with rank and source filters | Fire Bolt, Mage Armor, Healing Word |
| **Reactions** | Responses to specific events, including reaction spells | Shield, Parry, Deflect Attacks |

Each action appears once. Shield belongs in **Reactions** and draws from the same spell slots as **Spells**. A multiclass caster can select the source in the tray when ability score, cost or effect differs. Show the current source and payment before use. Display shared resources in the header and keep concentration status and its End control visible while scrolling.

- **Left-click** immediately activates a self action, begins a cast or starts native targeting. Targeted actions collapse the tray while aiming. Right-click on the map or Escape cancels targeting without cost and returns to the same tray. No confirmation dialogs. Put warnings about hazards, resource use or replacing concentration on the command and targeting preview.
- **Right-click an action** to expand its automation settings inline without activating it. Keep the manual command usable even if automation is off or paused.
- **Auto** is a pause/resume control in the strip. It applies to the selected pawn or all selected pawns. Show mixed state explicitly and offer Pause all or Resume all inline. A group change only changes the pause flags. It never copies one pawn’s policies to another or orders a cast. Identify the acting pawn and its charges before a manual order.
- Each entry shows icon, name, available uses, cost, remaining cooldown or effect duration, automation policy and reserve status. Show a reason for disabled commands. Hover for cast time, recovery, range, trigger and restrictions. Paint actual reach, trajectory, cover, affected cells, allies at risk and arrival position on the map. Do not rely on color alone.
- The **Spellbook** handles learning, preparation, preferred sources and payment defaults. **Overview** describes learned actions and resources. The planner handles unlocks and outstanding choices. All casting and combat orders stay in the map command strip. Reuse the sheet themes and gilded separators. Scroll tall trays by row and verify at 1280×720 and higher UI scales.

The [interaction mockup](AbilityTray.html) uses one sample pawn and simulated outcomes. It starts paused. Use +6 s to step time or Resume to watch warmups. Right-click Shield and select Balanced, then compare Light hit and Heavy spell. For Lunging Attack, Defeat enemy simulates an already engaged foe three cells away. The demo stops after two consecutive pursuit steps until Hostile spotted or Reset fight. Hostile spotted represents a fixed priority encounter with a clear lane and a nearby threat. The actual map, path checks, targeting, group selection and real combat hooks remain game implementation work.

## Automation from the first release

Every usable action, including ordinary spells and class powers, starts **Off**. The inline choices are **Off**, **Cautious**, **Balanced** and **Eager**, plus **Reserve last** for limited resources. Cautious waits for high-value opportunities, Balanced accepts ordinary tactical gains and Eager acts on smaller useful openings. Show each action’s exact condition beside the choices. Save policy and reserve by pawn and action ID, and save the pawn’s Auto pause separately. Drafting, undrafting, switching trays and loading a save retain all three settings.

Reserve last prevents an automatic order from using the last available charge of its chosen pool, including resources committed to casts in progress. For Shield this is on by default for rank 1. Count reservations across both spell and reaction trays. An action cannot silently switch payment to evade the reserve. The player can always manually spend the final available use. Pausing Auto cancels unreleased automatic casts without spending their reservations. It suppresses new automatic decisions even for in-flight projectiles, without canceling an already committed attack or removing a live effect. Resuming restores the stored policies.

Use the same target, cost, cooldown and release checks for manual and automatic actions. Manual orders take precedence. Automation must respect player movement and current jobs, avoid friendly fire and unsafe ignition, and never break concentration or spend points on an ineffective heal. A spell with a warmup must still finish casting. If no safe target or useful effect exists, wait. For example, Second Wind needs a real injury, War Priest needs a legal opponent in reach and an automated blast needs a clear impact area. Sensitivity never relaxes these checks.

### Impact reactions

Resolve immunity and existing protection first. For an incoming hit, use the damage still about to land after existing barriers and wards. A projectile launch, possible collision, miss, fully absorbed blow or periodic damage tick does not trigger a spend. Recheck the live policy, pause flag, resource balance and locks at the confirmed impact. Never prompt during impact resolution.

| Action | Manual use | Automatic trigger | Spend and timing |
|---|---|---|---|
| **Shield** | Raise a 48-damage barrier immediately, even with one rank 1 slot left. | A confirmed imminent damaging impact must meet the threshold below. Apply the new barrier to that same hit before injury. Ignore chip damage and damage over time. | Spend one shared rank 1 slot. Cover lasts 6 s or until the 48 damage is exhausted across hits. Independent 12 s cooldown. |
| **Parry** | Cover the next eligible melee hit for 3 s. If the window expires unused, spend nothing. | Only intercept a confirmed direct melee hit when blocking would meaningfully reduce remaining damage. Skip trivial or already covered hits. | Spend one Superiority Die on interception. Block up to 24, 30 or 36 damage plus twice the positive Dexterity modifier at Fighter ranks 3, 10 or 18. |

| Policy | Shield minimum remaining damage | Lunging Attack maximum automatic reach |
|---|---:|---:|
| Off | Manual only | Manual only |
| Cautious | 24 | 2 cells |
| Balanced | 16 | 3 cells |
| Eager | 12 | 4 cells |

A successful reaction locks **all reactions on that pawn for 6 s**. Shield also keeps its own 12 s cooldown. A waiting Parry does not consume a die or start the lock. After physical wards and an active Shield absorb what they can, check eligible Parry before a new Shield on melee hits. Choose at most one response per attack, then apply damage and test concentration only for actual injury. Show the damage blocked and the remaining protection. For example, an incoming 22-damage ranged hit reduced to 15 by a ward triggers Eager Shield only. If a slot is available above reserve, the hit consumes 15 of the new barrier and leaves 33.

### Lunging Attack after a defeat

Lunging Attack stays in **Martial**. The automatic opportunity occurs when the pawn defeats its opponent. From the pawn’s current cell, find the nearest legal hostile already engaged in that fight within the policy radius above. Use a stable tie break. Require a short safe approach and a legal strike. If the target dies, leaves reach or becomes friendly, abandon the follow-up. Never chase a distant target, cross a forbidden boundary, pull the pawn from an assigned position or start another lunge from a lunge defeat. A successful strike attempt spends one die and starts the action’s own 6 s cooldown. This does not consume the shared reaction lock.

## Different actions need different clocks

Use simulation ticks. At normal speed 60 ticks equal one second. A six-second lock lasts 360 ticks at any game speed. Pausing freezes it. A colony hour is 2,500 ticks and a day is 60,000. Combat durations use normal-speed seconds. Rest and long-lived effects use colony time. Most actions have their own 6 s cooldown beginning at commitment. Other ready actions remain available. Spell cast time, resource recovery and the shared reaction lock are separate clocks.

| Behavior | Starting rule | Examples |
|---|---|---|
| Ordinary cast | A pawn job with sight, warmup and interrupt rules, generally 0.5–2 s. One ordinary cast at a time. | Fire Bolt, Haste, teleport |
| Quick self action | Resolves without abandoning a move, job or existing recovery. Reject unconscious, stunned or otherwise invalid users. | Rage, Second Wind |
| Bonus attack | One extra legal attack with its own lock. No repeated shot per pellet, hit or target. | War Priest, Action Surge |
| Reaction | Activate manually or evaluate a confirmed event under the selected policy. One shared six-second reaction lock per pawn. | Parry, Shield, Deflect Attacks |
| Next attack | Arm for up to 10 s. Commit at the next eligible release. Cancel free before release. | Precision Attack, smite |
| Sustained effect | One concentration per pawn. Show remaining time. Replace only on successful new cast. | Bless, Haste |
| Persistent rule | No command unless there is a real player decision. | Extra Attack, passive aura, armor training |

Start with 2–4 s for hard control, 8–15 s for a tactical advantage, 20–40 s for a stance or concentration spell and colony hours for exploration wards. Tune against **actions actually delivered**. A short accuracy effect should cover at least two ordinary rifle shots. If the pawn loses the whole window to aiming, use a next-attack effect instead. No six-second global cooldown on every spell.

## First combat conversions

| Feature | Proposed player action | Cost and boundaries |
|---|---|---|
| War Priest | Select an in-reach opponent for one extra weapon or unarmed attack. No free movement. A normal roll can miss. | WIS modifier uses, minimum one, restored on short or long rest. Independent 6 s cooldown. Melee first. Ranged only when the gun can fire legally. |
| Guided Strike | Trigger a 10 s, 9-cell moving aura on the cleric. Allies in sight including self gain +4 shooting accuracy rating and +4 melee hit rating, subject to vanilla curves. | One Cleric Channel Divinity. No stacking from multiple clerics. Avoid retroactively rewriting a launched projectile. Compare with a single attack blessing in playtests. |
| Action Surge | Pick a target for one immediate additional weapon action. Use the current legal hostile target as a one-click shortcut. A later option offers an emergency sprint for repositioning instead. | Fighter 2 gets one use per short rest, Fighter 17 gets two. Six seconds between surges. Never grants a second spell, resets a power or grants another Surge. Retire the existing 10 s work and cooldown multiplier. |
| Rage | Enter instantly for 30 s. Keep the current +30% melee damage and 25% less attack damage. A hostile exchange refreshes 6 s of remaining time up to 60 s total. End manually or on incapacitation. | Two uses initially. Recover one on a short rest and all on long rest. Disallow spells while raging. Manual Rage ends concentration immediately. Label this consequence before clicking. Auto Rage waits until concentration ends. Heavy armor restrictions need a later apparel compatibility pass. |
| Precision Attack | Arm the next melee strike or aimed weapon volley for extra accuracy. | One Superiority Die at release, including on a miss. No second maneuver on that attack. |
| Parry | Left-click for 3 s of cover against the next eligible melee hit. Automatic Parry intercepts a useful melee hit at impact. | Spend one die when blocking and start the shared 6 s reaction lock. See [impact reactions](#impact-reactions). |
| Lunging Attack | Manually select an enemy within 3 cells for a short approach and strike. Automatic use follows a defeat within the [policy radius](#lunging-attack-after-a-defeat). | One die at strike commitment, 6 s cooldown. No walls, forbidden doors, occupied destinations or spending on a failed approach. |
| Quick Toss | Retain the existing pick as a RimRealms technique. Quick short-range thrown attack with a real projectile and clear friendly-fire preview. | One die. No conjured copy of the equipped weapon or consumable. |

Battle Master learns three techniques at Fighter 3, then two more at 7, 10 and 15. Start with four dice, increase to five at 7 and six at 15. Use deterministic effect magnitudes indexed by die size. For example, Parry blocks a base 24, 30 or 36 at Fighter 3, 10 or 18. Keep existing selections and grant outstanding learning picks. Add Trip, Pushing Attack, Rally, Riposte and Menacing Attack before enabling the full nine-pick progression.

**Avoid duplicate rewards.** Replace the existing War Priest cooldown and Guided Strike aiming passives. Convert the four existing maneuver picks into learned actions, removing their passive bonuses when each replacement ships. Bind rage-only riders to Rage. Preserve unrelated statistics and unlock history. Do not run both old and new implementations of the same benefit.

## Spellcasting

A spell has a stable ID, source, rank, cast profile, target rule, cost, effects, stacking policy and presentation. A character learns a spell from a specific class. Ability checks use that source's stat. A scroll, innate cast or subclass grant can supply another payment method for the same spell. Never deduct both a free use and a slot.

- Full casters contribute all Bard, Cleric, Druid, Sorcerer and Wizard ranks to shared slots. Count half of Paladin and Ranger levels rounded up per class, and a third of Eldritch Knight and Arcane Trickster ranks rounded down per class. Use the 2024 multiclass slot table and single-class progression for a sole casting class. Warlock Pact Magic stays a separate short-rest pool, selectable where legal. Mystic Arcanum has individual daily uses.
- Learn and prepare per class rank. Wizard 3 / Cleric 2 gets the slots of caster level 5, including rank 3 slots. It can learn Wizard spells through rank 2 and prepare Cleric spells through rank 1. It may upcast an eligible spell with a rank 3 slot. Never silently substitute a more expensive slot.
- A cantrip is free with a real cast time. Scale damaging cantrips at character levels 5, 11 and 17. Use class rank for feature upgrades. Intelligence powers Wizard and martial arcane subclasses, Wisdom powers Cleric, Druid and Ranger, Charisma powers Bard, Paladin, Sorcerer and Warlock.
- Keep weapon attacks and ordinary projectile collision on vanilla paths. Use a save only when an effect genuinely needs one. For an initial spell-only test use DC 8 + D&D proficiency bonus + casting modifier, and a target ability save with the corresponding modifier. This bonus is 2 to 6, separate from the sheet's ×1 to ×5 training tiers. Do not add a second avoidance check to a shot already resolved by vanilla. Show odds before targeting. Reserve psychic sensitivity for mental effects.
- Only one concentration effect per caster across classes. After actual injury, test CON against the greater of 10 or half the damage rounded down, once per attack. End on death, downing, Rage, intentional dismissal or failed check. Transient map-bound effects end when the caster leaves the map. No checks for absorbed hits. Do not erase the previous spell on a canceled replacement.
- Learn, prepare or store spells freely while undrafted and between casts. A stored spell keeps its automation policy.

| First spells | Purpose and test |
|---|---|
| Fire Bolt / Scorching Ray | Use real projectiles with friendly fire. Auto needs safe lanes and no unsafe ignition risk. One rank 2 slot buys the whole three-ray cast. Each higher rank adds a ray. |
| Mage Armor | One rank 1 slot for six colony hours of normal steel plate protection. Use the better rating for each part and damage category. Shields remain independent. |
| Shield | Cast from **Reactions**. Manual use raises cover now. Automatic use includes the triggering impact. | One shared rank 1 slot. Block up to 48 damage over 6 s. Cooldown 12 s. See [impact reactions](#impact-reactions). |
| Haste | Rank 3 concentration, 20 s. Double movement and global work speed. Halve aim delay and weapon recovery. Keep reloads and burst timing. Measure actual attack and production throughput. |
| Bless | Rank 1 concentration. Select up to three allies for a short accuracy bonus. Define a shared accuracy-buff category with Guided Strike, strongest only. |
| Healing Word / Cure Wounds | Fast limited ranged aid versus stronger touch healing. Treat eligible injuries, never recreate a missing limb or erase a chronic disease through ordinary healing. |
| Misty Step | Rank 2. Select a visible, walkable, unoccupied cell within 10 cells. Validate destination again on release. |
| Fireball | Rank 3. Target ground and preview a 4.9-cell blast and ignition risk. Auto requires safe placement and a clear blast area at release. Walls and collateral follow the explosion resolver. No automatic ally immunity. |

## Spending and recovery

Keep one authoritative balance per resource. Never give each maneuver its own copy of the same four dice. Store spent amounts, recharge progress, next-use ticks and current effect owners with the pawn. Recompute capacity from class rank, attributes and choices. A temporary modifier expiring must not refill spent charges.

- Each short-rest use returns 15,000 ticks after spending it. Each long-rest use returns after 60,000 ticks. Pools retain separate deadlines even for two uses of the same action.
- Return due resources once the pawn is awake, standing, at least 50% conscious and Rested. Skip the fatigue condition for pawns without a Rest need. Ordinary combat cooldowns run independently.
- An action checks legality at selection, reserves only when the job starts, then rechecks resources, equipment, range, sight, allegiance and target at release. Cancel before release frees the reservation. A miss after release costs the use. Save the job and reservation together. Release orphaned reservations on load. A new order cannot double-spend the last slot.
- Resolve competing same-tick claims in a stable order. Recheck the pool after each spend. Count each attack once, including volleys and multi-packet hits. A shared reaction lock cannot be bypassed by changing the policy or switching trays.

## Implementation notes from the installed game

Inspected stock Core and expansion definitions under Data/*/Defs/AbilityDefs plus public types in the shipped Assembly-CSharp.dll. The following are reference points, not assets to redistribute. Core-only compatibility remains the default. Use expansion hooks when active without requiring a psycaster implant, xenogene, ideology role or anomaly status for a class ability.

| Local example | Observed behavior or setting | RimRealms use |
|---|---|---|
| Core AbilityTouchBase, CastAbilityOnThing and CastAbilityTouch jobs | Configurable cast verbs, jobs and capacity checks | Share targeting, movement and interruption rules with the game. |
| Royalty Stun, Skip, BulletShield | 0.25 s warmup on Stun, a selected destination on Skip, a spawned area shield with a 4.9 radius | Short control, two-stage teleport, persistent area objects. Keep neural heat and psyfocus on psycasts. |
| Biotech AnimalWarcall, Coagulate | Two independently cooling charges on AnimalWarcall, touch targeting for Coagulate | Charge feedback and range handling. Shared dice and slots still need a common owner. |
| Anomaly GhoulFrenzy, UnnaturalHealing | Noninterrupting self-cast with a timed hediff, and a 4.5 s touch warmup on healing | Rage while fighting and interruptible major healing. |
| Ideology CombatCommand, MarksmanCommand | Radius-based ally buff, self-applied aura condition | Guided Strike and paladin auras. |
| Odyssey LaunchFragGrenade | Projectile delivery with a targeted cell | Ballistic area spells with real impacts. |

### Proposed code boundaries

1. Give each unlocked action a stable definition. Record source unlock, tags, resource key, targeting, timing, effect components, UI art and automation permissions. A technique can be magical without counting as a spell for Rage or resource rules. Derive unlocks from the class build. Store acquisition choices separately from transient combat state.
2. Use Core AbilityDef, Ability, Verb_CastAbility and CompAbilityEffect where supported. Check the installed public Pawn_AbilityTracker.GainAbility / GetAbility / RemoveAbility methods. Reconcile only RimRealms-owned definitions at change or load. Try overriding Ability.GetGizmos on RimRealms abilities for custom presentation. Route target orders to QueueCastingJob and the appropriate Activate overload. Confirm job and tracker behavior in the game before migrating all commands.
3. Keep OriginComp as the saved resource owner. Replace the one-timer-per-class arrays in HeroPowers.cs with stable action IDs. Use native cooldowns when an ability owns them, external state for shared pools, never two simultaneous cooldown owners. Route existing ClassPowers.cs and HeroPowers.cs commands to their respective trays. One command factory serves manual use and automation. Do not hide another mod's gizmos.
4. Implement timed pawn conditions with hediffs where injuries, inspectability or persistence matter. Use short-lived map objects for walls and fields, projectiles for flight and custom code for reactions. Cache aura membership locally every 15–30 ticks, expire on death or departure, and invalidate only affected stats. Never scan the map every frame for every spell.
5. Derive preview and execution from one target validator and cost quote. Use one cast ID for all rays of a spell, one attack ID per swing or burst and one reaction decision per relevant event. Associate combat credit with the actual caster. Preserve the existing XP system. A later support-credit pass can recognize beneficial effects on participants.
6. Convert old starter Wizard charges conservatively. An active ward retains its amount and expiry. Track old spent charges as a temporary shared debt against rank 1/2 casts until the next long rest if their exact source cannot be reconstructed. Honor existing power cooldowns as locks until they expire. Allow a running legacy Surge to finish once. Clear old state only after a successful migration. Persist stable IDs, limits spent, deadlines, action policies, reserve flags, pawn Auto pause, learned lists, effect ownership and casts in flight. Loading twice must be idempotent.

### Hardest technical question

A noninterrupting self-cast does not establish that a pawn can swing while already recovering. Probe Pawn_MeleeVerbs.TryMeleeAttack, the equipped Verb.TryStartCastOn and stance handling on an isolated pawn. Record job, stance, remaining recovery, burst state and attack times before and after the bonus action. An ordinary swing scheduled for tick 180 must remain due at 180 after an extra swing at 60. Never clear a pawn's entire busy stance, duplicate a projectile impact, skip ammunition checks or directly forge weapon damage. If a weapon cannot safely make an independent attack, visibly disable that variant with a reason. Test an explicitly labeled recovery-shortening alternative before supporting such weapons. Global patches are a last resort.

### Milestones and acceptance

1. **Three trays and Auto.** Route 30+ commands through Martial, Spells and Reactions. Check left-click targeting, cancellation, inline right-click controls, mixed selection, independent pawn balances and no duplicate commands. Every policy starts Off. Verify Pause all and Resume all across drafting, undrafting and reload without changing per-action settings. Check simultaneous cooldowns, cast times and the absence of confirmation dialogs. Test Core alone, each expansion and then combined.
2. **Martial proof.** Exercise War Priest, Action Surge, Guided Strike, Rage, Parry, Precision Attack and Lunging Attack manually and automatically. Test blocked paths, a moving or defeated target, stun, downing, equipment changes, melee recovery, a firearm mid-burst and a pacifist. Check 2/3/4-cell boundaries, nearest engaged target, held positions and no chained lunges. Confirm exactly one die per committed maneuver. Test manual Rage breaking concentration and Auto declining that trade.
3. **Impact and spell proof.** Migrate the three Wizard starter spells. Add Haste, Shield and a touch heal. At each Shield threshold test a point below, exactly at and above it after wards. Include misses, chip damage, periodic damage, a reserved final slot, a manual final cast, two simultaneous hits and a competing spell reservation. Verify the triggering hit uses the 24-point barrier, 6 s expiry, 12 s cooldown and 6 s reaction lock. Test melee Parry priority, 3 s manual expiry and changing Auto mid-flight.
4. **Persistence and scale.** Check partial sleep, rest cooldowns, shared slots, concentration replacement, canceled upcasts, two aura sources, neutral settings and caravan return. Reload mid-cast, mid-reaction and mid-effect. Check dead targets on load and credit attribution. Profile a large raid before expanding the [class plan](ClassActions.md).

### Rules references

- The [2024 class rules](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes) inform class resources, rest patterns and feature identity. The [multiclass rules](https://www.dndbeyond.com/sources/dnd/br-2024/creating-a-character) inform spell access and slot budgets.
- The supplied [War Domain reference](https://dnd2024.wikidot.com/cleric:war-domain) distinguishes the War Priest and Channel Divinity pools. The [Battle Master reference](https://dnd2024.wikidot.com/fighter:battle-master) informs learned choices and die progression. The timings, range, aura, deterministic damage and recovery conversion are RimRealms proposals.
