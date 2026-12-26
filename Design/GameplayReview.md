# Core change checklist

Read [Core architecture](CoreArchitecture.md) for ownership and build instructions. Use this checklist for the paths a change touches. Record the player-visible result, affected files, test and residual uncertainty with each handoff.

## Recurring failures

| Earlier work | What can go wrong | Check before merging |
| --- | --- | --- |
| Martial actions and reactions, 733935f, 1b0576d, 501387f | An armed parry looks like a block. A defensive die or the shared reaction is spent twice. | Arm without taking a hit. Then try a glancing hit, a heavy hit, an immediate second attack and a hit after recovery. Confirm the cost and show the response only at the actual mitigation step. Test manual, auto, pause-auto and disabled. |
| Maneuvers and automation, 22c5aa6, c51b0bf | Bonus swings can erase recovery, interrupt a burst, steal a queued job or charge for a lunge after the target moves. | Use the real attack verb. Preserve the original stance unless interrupted. Cancel after a weapon swap, moving target, unsafe cell, new order or revoked auto permission. A windup or swing need not land. Never play a confirmed wound on an attempt. |
| Reactions and equipment, 6000686, 3101520, 32cedec | A spell shield can count as a physical shield, temporary HP can masquerade as a ward, a CE secondary impact can proc another attack. | Exercise the correct pool and shield type, with and without external providers. Keep secondary-projectile and critical ownership upstream of the cue. |
| Selection and targeting, 3eb2d5d, 2c3e437, 58986ef, 0c559c8 | The targeter can discard a thing before the ability validator runs. Forced orders, neutral animals and downed allies have different needs from automated enemy selection. | Check a real mouse selection, target filters, validator, preview, approach, release and cancellation. Include an item under the cursor, a retaliating animal, downed ally, a wall, empty terrain and a moving target when applicable. Keep manual freedom separate from automatic safety. |
| Concentration and ally buffs, 2c3e437, a28779a | The recipient owns an effect while the caster pays and maintains it. A lost recipient can still cost a slot. | Use two pawns. Test a prior concentration on each, interruption, expiry, damage, save/reload and a target leaving range. Verify one payment, warning ownership and that automatic casts preserve concentration. |
| Area routing, c0dabf8, a28779a | A correct preview and a paid cast can still run the wrong handler. Geometry reused past a wall change can mislead the player. | Keep dispatch independent of shape. Resolve shared geometry again on release and each pulse. Check actual health, fire and cover on an empty tile, one victim, a crowd and map edge. Preserve ordered rolls. |
| Time Stop and motion, 908825e, 192e90f | A captured viewport can leave a visible rectangle. Static copies, trails through walls and repeated sounds can obscure combat. | Zoom out after casting, pan away, pause, accelerate and change maps. Skip fog, hidden actors and transformed humanoid art. Verify retraction on expiry, teleport, death and reload. Use actual positions for travel. |
| Persistence and saves, 87715ac, a28779a | An apparently cosmetic move can reorder partial-class initializers or affect persistent state. | Keep save names, class records and Def IDs stable. Compare a previous save and reload a cast in progress. Never serialize transient render references or advance gameplay randomness for art. |

## Verifying animation compatibility

Use separate profiles with Core alone, Show Me Your Hands, Melee Animation with Show Me Your Hands, and SQUISHY Ranged with SQUISHY Melee and Show Me Your Hands. Load the hand mod before SQUISHY Melee. Keep the two replacements separate. Check a regular human, a replacement form, an invisible actor, a moving beneficiary and a held target. Compare the unarmed probe to the equipped counter. Confirm the verb actually used the weapon in the log. Leave time for delayed contact before checking cleanup, as a provider can start a hit after the attack order. Stop subsequent sparring before checking for stale cues.

Keep the controlled hit tests distinct from footage of native melee verbs. A combat overlay must not invent a second sword, move the actor, expose a hidden source or imply a successful hit during windup. Preserve nonverbal feedback when text is disabled. For attack comparisons, report whether sound was recorded from the game or reconstructed from cue files.

## Where the code goes

- Put ability eligibility, costs and results in the owning feature or spell. Use shared casting, reaction, targeting and area rules before introducing another path. Keep optional mod hooks in Compatibility.
- Pass the resolved event to Presentation. Reuse map-local bounded effects, a fixed material palette and existing sound delivery. Rendering can be skipped without changing the result. Avoid scanning pawns per frame, adding tick work to inactive characters or dispatching a sound per victim.
- Keep interface strings in the localization workflow. Treat duration, role, actual effect and cost as independent checks. Distinguish resistance, partial mitigation, complete prevention, interruption and expiry.
- For each new route add a regression probe in Tests. Keep recording tools and temporary colonies out of player builds. Build both variants. Use the [audiovisual acceptance rules](Phase1Maintenance.md#how-to-approve-an-effect) for manual sign-off. Automated coverage never certifies how an effect reads or sounds.
