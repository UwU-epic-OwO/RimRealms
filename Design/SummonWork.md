# Summon work

## Duration and recovery

[Long-term casting](../Guides/Companions.md#long-term-summons) links each creature to a single caster slot. SpellState stores a separate bond with the summon reference, slot rank and pool. Only available capacity subtracts bonds. Recovery abilities operate on timed debts alone. A sustained thrall also keeps its corpse binding past the normal deadline. Dismissal, death, direct destruction or breaking that binding converts its bond to one ordinary recovery timer. Unseen Servant and Find Familiar remain independent of this system.

[Specialist spirits](../Guides/Companions.md#summoned-allies) use the same binding as other summons. New spirit wolves inherit Core’s ThingBaseWolf and AnimalKindBaseWolf. They use the timber wolf body, native attacks, animal hauling AI and a separate draftable binding. The old RimRealms_Beast definition remains available to preserve saved injuries. Dismiss and recast an older wolf to switch bodies. Other specialist spirits use directional artwork on the humanoid worker framework. Equipped items still work even when the spirit sprite hides them. A held rank 6 Warlock binding reserves Mystic Arcanum separately from the Pact pool. Releasing it starts a 24-hour timer.

Thralls and unseen servants share priorities on spawn and reload. RimWorld's
`JobGiver_Work` chooses the actual job, including reservations, designations,
reachability and individual work giver restrictions.

| Priority | Work | Examples |
| --- | --- | --- |
| 1 | Firefighter | Put out home area fires |
| 2 | BasicWorker | Flick switches, open designated containers, release prisoners |
| 3 | Hauling | Move goods and supply buildings |
| 4 | Cleaning | Remove filth |

The default includes loaded work types tagged `AllWork` with no relevant skills.
Mods using the same metadata also qualify. `ManualDumb` alone misses basic
tasks and firefighting. Patient and bed rest lack `AllWork`. The human Biotech
age table allows basic work, hauling and cleaning at three. Firefighting opens
at seven alongside skilled work such as cooking, so age alone cannot separate
the two. A simple job filed under a skilled category stays outside this profile.

## Future specialists

Summon Fey uses this extension on its PawnKindDef to enable two additional jobs at priority 2. The woodland spirit has Plants 12, Melee 10 and Shooting 6.

```xml
<modExtensions>
  <li Class="RimDND.SummonWork">
    <specialties>
      <li>Growing</li>
      <li>PlantCutting</li>
    </specialties>
  </li>
</modExtensions>
```

A future devil could list `Art` and `Warden`. These are work type names.
Artistic and Social are the corresponding skills. Set skill levels during
generation and allow social interactions in the devil's mutant definition.
The extension only assigns priorities. It cannot override disabled work,
grant abilities, or supply a new summon lifecycle.
