# Caster bonus audit

Source review only. Priorities are design recommendations. A stat-only feature can work exactly as advertised. Names and current bonuses come from `Source/MagicClasses.cs` and the selectable options in `Source/ClassDecisions.cs`.

## Highest priority

| Feature | Current evidence | Suggested change |
|---|---|---|
| Life Cleric 6 Blessed Healer, 17 Supreme Healing | Passive injury recovery and rest at 6, medical work bonuses at 17. The Life check in `DivineHealing.MendAmount` already adds 3 at level 3. | Heal the caster once per ranked cast that actually heals another pawn. At 17 increase direct healing by spell rank. Exclude self-heal recursion and regeneration ticks. |
| Stars Druid 6 Cosmic Omen | Surgery and trap modifiers. `DivineReview.cs` handles constellations without a level 6 omen. | Spend a limited reaction to shift a nearby failed ally save by 1d6. Share the reaction lock with other save aids. |
| Lore Bard 14 Peerless Skill | Work and learning bonuses. `NatureActions.cs` spends Inspiration on Cutting Words at 3. | Allow self-Inspiration on a failed ability check where the die can change the outcome. Keep a work bonus for jobs with no roll. |
| Warlock 1 Pact Boon, 12 Lifedrinker | Tome, Blade and Chain grant reading/social, melee and animal stats. `Progression.cs` gates later choices by pact. Lifedrinker grants damage and passive recovery. | Give Chain a familiar, Tome a ritual and Blade a bound weapon. Let Lifedrinker heal on a damaging melee hit with a cooldown. Preserve choice prerequisites. |

## Next candidates

* **Wizard 10 Third Eye** grants trap avoidance and hunting stealth. Offer a timed reveal using the existing Witch Sight scan in `FeatEffects.cs`.
* **Draconic Sorcerer 14 Dragon Wings** grants speed and trap avoidance. Add a short controlled leap to a legal landing cell. Warlock 5 Otherworldly Leap could share it.
* **Trickery Cleric 3 Blessing of the Trickster** grants personal hunting stealth and trap avoidance. Allow transfer to one ally. Invoke Duplicity already has its own action in `DivineReview.cs`.
* **Dance Bard 6 Tandem Footwork** only shortens aim time. Tie it to the inspired ally as well. Avoid duplicating Inspiring Movement, which already boosts speed on combat entry in `ArcaneReview.cs` and on Inspiration in `HeroPowers.cs`.
* **Warlock 5 Gaze of Two Minds** grants aim and ranged cooldown bonuses. Let a linked ally reveal nearby enemies. **9 Ancient Secrets** grants hacking and drug synthesis speed. Extend Tome ritual selection instead.

## Keep or review for balance

* **Reasonable static adaptations** include Wizard Scholar, Bard Expertise choices, Jack of All Trades, Dazzling Footwork and Martial Training, Druidic, and the Thaumaturge and Magician order options. Warlock Eldritch Might, Lessons of the First Ones, Anatomical Insight, Patron's Counsel, Unceasing Assault, Deathless Flesh, Unyielding Will, Devouring Blade and Eternal Vigil also read as passive specializations.
* **Existing mechanics alongside stats** include Bard Countercharm, Superior Inspiration, Leading Evasion and Unbreakable Majesty, Life Disciple of Life (+3 above), and the Protector and Warden armor choices. Moon Druid bonuses are conditional on Wild Shape. Land Nature’s Sanctuary now shelters a targeted area independently of Land’s Aid.
* **Warlock choices with hooks** include Devil's Sight (`RogueHooks.cs`), Eldritch Mind (`SpellActions.cs`), Fiendish Vigor (`ClassIntegration.cs`), Witch Sight and Eldritch Armor (`ClassPowers.cs`). Check the selected option before judging the base invocation row.
* **Review extra stats separately** on Wizard Spell Resistance, Cleric Avatar of Battle, Druid Nature's Ward, Sorcerer Psychic Defenses and Elemental Affinity, Warlock Radiant Soul and Thought Shield. Check `TypedResistance.cs` before changing defenses. Restore Balance, Tides of Chaos, Bend Luck, Celestial Resilience, Searing Vengeance, Dark One's Own Luck, Hurl Through Hell, Awakened Mind and Clairvoyant Combatant already pair their stat lines with distinct effects. Prioritize unrelated bonuses such as mining on Elemental Affinity and surgery on Bend Luck.
