# Polish pass · duplicate automation, Action Surge and Chinese labels

A bounded polish pass after the v0.4.6 balance review. It changes no enemy scaling, wealth, vitality, spell-power table or Phase 2 scope.

## Automatic buffs and debuffs

An automatic cast must not spend a slot or cooldown reapplying the same status to a target that already has it. Manual use can still refresh when the spell allows it.

- **Hold Person:** automatic selection now checks the target’s `Controlled(Condition.Incapacitated)` state, which includes stun and charm/control states, rather than only checking the stunner. A free target is still a valid auto target. Held targets are skipped.
- **Chill Touch:** auto and release checks now require the target’s `chillEnd` to have expired. The necrotic damage and healing block still exist on manual refresh, but auto no longer recasts only to renew an active healing block.
- **Hostile Hold Person:** hostile cast validation uses the same incapacitated check, so a second raider does not re-hold an already controlled colonist.
- **Mantle of Inspiration:** automatic use waits until the caster’s own `inspiringMoveUntil` has expired instead of spending another Bardic Inspiration every decision window. Manual use is unchanged.
- **Bardic command / Beguiling Magic automation:** skips a target already under the matching charm. Manual targeting is unchanged.
- **Divine control powers:** automatic Turn Undead, Abjure Foes and Nature’s Wrath require at least one eligible target that is not already stunned, frightened or restrained respectively. They remain area powers and can include already affected targets alongside a new one. Manual use can still refresh.

Already-guarded effects were left alone: Mirror Image, False Life, Spirit Guardians, Spiritual Weapon, Blade Barrier, Enfeeble, Guiding Bolt, Silence, Haste/Mage Armor, Rage, Bard inspiration, Hunter’s Mark, Form of Dread, Bladesong, Folk stone/rush, and patron insight. Damage spells that leave no lasting detrimental status still auto-repeat normally.

## Action Surge is now self haste

Action Surge (`Fighter` level 2+) no longer makes an immediate bonus weapon attack. It is an instant self-only buff lasting **360 ticks / six seconds**:

- Move Speed ×2 and Work Speed Global ×2.
- Aiming Delay, Melee Cooldown and Ranged Cooldown ×0.5.
- The same dodge bonus as Haste (Agile Defense +5), matching the existing Haste spell’s defensive adaptation.
- No concentration requirement, no target requirement and no interruption of an existing job, movement, cast, burst or recovery.
- If the Haste spell is also active, the shared stat multiplier is applied once, not multiplied twice.
- Real restrictions still apply: once per short rest (twice at Fighter 17), six-second cooldown, conscious capable user. It can be used while undrafted for the work/movement speed portion.

The existing Fighter hooks remain intact: Eldritch Knight Arcane Charge is armed for six seconds on use, and Banneret Inspiring Surge grants its normal temporary HP. Action Surge consumes one `surge` charge and starts its cooldown when activated, not when an attack lands.

Enemy fighters use the same self-haste activation through their hostile controller. The former `ExtraSwing("surge", ...)` route rejects calls, so stale AI or code cannot accidentally issue an extra attack.

## Simplified Chinese coverage

- Explicit Extra Attack labels now cover every progression value shown by the class path UI: `额外攻击` for ×2, `额外攻击 ×3`, and `额外攻击 ×4`. The ×2 value has its own English/Chinese key instead of relying only on phrase composition.
- English and Chinese keyed entries for the Action Surge class feature and Martial command now describe self haste rather than an extra attack.
- The new automatic-use policy is localized in both languages.
- The generated CLASS_GUIDE, Guides/Combat and Design/Abilities are updated to the same behavior. Unrelated historical audit documents and marketing drafts are not rewritten.

## Verification

- `-rimdndclass -rrfixes` on an isolated English test profile: 12 checks pass, covering self-haste usability without drafting or a target, stat profile, expiry, no extra attack, and duplicate suppression for Hold Person and Chill Touch.
- The same probe in a Simplified Chinese profile verifies all Extra Attack labels and the new Action Surge description/policy. Both English and Chinese language files must be installed together because the localization map is built from English values to active-language replacements.
- Release build, repository checks and bilingual localization checks are run after the edits; the verified release DLL and both changed language files are installed together.
- The pre-existing `ProbeSharedReaction` scenario failed during an unrelated legacy Counterspell assertion when invoked alone in this old disposable fixture. The new standalone duplicate-autocast probe was kept separate so that unrelated fixture failure does not mask these fixes. It should be rechecked in the full compatible fixture when auditing older automation tests.
