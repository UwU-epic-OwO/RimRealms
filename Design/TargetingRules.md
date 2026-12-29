# Spell targeting and release checks

Use [CastingRules.cs](../Source/Spells/Casting/CastingRules.cs) for candidate selection. Recheck eligibility at release. Keep direct orders, automatic target searches and hostile AI separate.

## Downed creatures and allies

- Manual offense can select a downed enemy where the spell permits it. Keep the manual context scoped to that order. Test direct damage through release and concentration pulses. Check that automatic searches still skip downed enemies.
- Test Command and charm effects separately from physical holds. Hold Person, Sleep and Banishment reject downed targets. A damaging control spell can resolve damage while skipping an inapplicable control effect.
- Check healing on a downed patient, Bless on a willing ally and transformations on a valid flesh body. Avoid broadening anatomy-dependent effects to every mech.
- Haste uses a classed beneficiary. Track concentration on the caster separately from the beneficiary’s timer. Verify expiry, lost readiness, interrupted concentration and rejection of stacking. Mage Armor also supports unclassed allies.

## Point and object targeting

Use a visible cell for bursts, cones and beams. The cast keeps its chosen direction or centre through warmup. Sustained spells keep a separate anchor. Control spells such as Slow and Sleep can start without a pawn at the centre. Creature-only spells and weapon riders retain their original conditions.

Fire Bolt and Scorching Ray store a separate `objectTarget` for a visible object with hit points. Keep that reference through approach, warmup and reload. Check building clicks for blasts, Breach, Mending, Knock and Stone Shape. A wall can be a valid blast target while remaining unsuitable for a movement destination. Confirm that manual targeting of a friendly building has no warning and friendly pawn outlines remain visible.

Check [ignition rules](../Source/Spells/Catalog/SpellBalance.cs) against local flammability. Keep eligibility specific to the spell and the affected cells. Test one projectile, an area spell, a sustained pulse and an electrical attack that should leave no fire.

## Probe coverage

Run `-rimdndclass -rrfixes` on a disposable colony for manual targets, allied buffs, downed creatures, structure damage and building warnings. Check [drafted orders and automation](GameplayReview.md#autocast-and-temporary-commands) separately. Object effects for Levitate and Enlarge remain deferred.
