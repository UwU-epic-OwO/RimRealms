# Ability tuning and combat feedback

Run `pwsh -File Tests/WeaponBaseline.ps1` to read tool power, projectile damage and burst count from Core. Use `-GameDir` to point to a different installation. These are raw values from RimWorld 1.7.5041. Quality, material, attacker stats, armor, hit location and missed shots change real outcomes. Three flame projectiles can injure different parts or start fires. Their nominal sum does not predict the injury.

| Decision | Core comparison | Playable effect |
|---|---|---|
| Spend one superiority die against a single blow | Mace 15.7, longsword and spear 23 | Parry blocks 24 / 30 / 36 at Fighter 3 / 10 / 18 plus twice the positive DEX modifier. Excess gets through. |
| Use the Monk's six-second reaction | Bolt-action rifle 18, sniper rifle 25 | Deflect blocks 15 + Monk rank + positive DEX modifier from one physical attack. |
| Spend a slot to survive a burst | Charge rifle 3 × 16 | Shield has 48 capacity across six seconds. Balanced auto starts on a single qualifying 16-point hit after prior wards. |
| Prepare before a raid | Heavy SMG 3 × 12 | Mage Armor uses steel plate ratings and coverage for six colony hours. Penetration applies to every hit. |
| Trade a short warmup for a free attack | Charge rifle 16 per bullet | Fire Bolt starts at 16 + casting modifier and gains 8 at levels 5, 11 and 17. |
| Spend a rank two slot on damage | Assault rifle 3 × 11 | Scorching Ray launches 3 × 18 flame. Each higher slot adds one ray. Evokers add 2 per projectile to both fire spells. |

## Spell presentation

* Give a family a consistent silhouette and sound. Gold rises for blessings, violet contracts for curses, blue rings mark wards and green bubbles track temporary HP. Use a brighter core and longer streaks to distinguish a volley of rays from a single bolt.
* Add information with higher ranks. A greater blessing gets a second rising ring. A damaged wall loses one colored band for each depleted layer. The Time Stop dial shows six seconds of remaining time. Keep the pawn and target cells readable at normal zoom.
* Anchor work effects to the bench or product. Tie a falling meteor to the remaining cast time so cancellation removes it. Keep damage in the spell resolver and decals in the map renderer. Only the central blast plays the impact sound.
* Use the game's live pawn atlas for an illusion of a particular person. A copy can show the caster's current clothes without owning them. Keep the material palette finite, derive motion from game ticks, and keep transient effects out of saves.
* Run the smoke build with `-quicktest -rimdndclass -rrart` in an isolated profile. The second pass uses `-rimdndclass -rrart -rrmoduleload -rimdndreload` in that same profile. The test stages different wall durability levels, records reference frames, packs a vessel, reloads it, then exercises resurrection.

## Adding the next action

1. Choose a single-hit, burst or sustained comparison. Include the resource, number of targets, timing and interruption risk. Keep the effect value and live tooltip tied to one calculation.
2. Start a quiet cue after validation. On interruption, clear the reservation and play the release cue. Fire the main cue only on a committed action. Resolve contact separately at the actual impact position. An attack attempt can still miss.
3. Use `CombatFeedback.Play` with a map location or call `Cue` on the actor. Select a Core MapOnly one-shot and a visual shape. Warmup sparks contract. Wards form a ring, parries cross two streaks, and fire leaves a short trail. Cosmetic work must never spend a charge or advance combat RNG.
4. Group rapid sounds. Only the lead ray carries the volley impact cue. Suppress ordinary ward sounds within ten ticks of the last cue. Always signal depletion. Preserve vanilla weapon hit and miss sounds.
5. Test the threshold, one point under, exact absorption, overflow, repeat hits, cancellation and save/load. Check the low-resource and automation-off paths. Run the disposable in-game probe for actual projectiles and sound definition checks. Listen at normal and accelerated speed before finalizing the mix.
