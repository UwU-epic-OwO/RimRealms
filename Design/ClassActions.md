# Class actions • Conversion plan

**Design draft 2**　·　[System rules](Abilities.md)　·　[Installed class guide](../CLASS_GUIDE.md)

These are proposed playable interactions for the current twelve classes and 48 subclasses. Each row names a representative feature to convert first. The [installed guide](../CLASS_GUIDE.md) describes current behavior. Keep passive benefits when they are genuinely passive. Remove temporary stand-ins only when the corresponding action works. All swaps preserve acquired class ranks and picks.

## Implementation status

The [generated guide](../CLASS_GUIDE.md) lists the shipped features, including every feat choice, each ability point grant and the class powers. Every former reserved entry has a gameplay effect. The proposals below also include interactions beyond those effects.

- Short-rest charges return individually after six colony hours. Long-rest charges take 24 hours. A due charge waits for the same rest and consciousness conditions as a spell slot.
- The spellbook uses existing spells for subclass lists. Divination Savant accelerates spells that force saves. Dragon Companion grants a ward on Summon Elemental, and Create Thrall enhances an existing Fey summon.
- Faithful Steed grants movement and carrying capacity for a day. Wild Shape uses the [transformation framework](Transformations.md). Wild Heart’s Animal Speaker improves handling and Nature Speaker heals nearby animals at the start of Rage. Separate mounts and direct conversations with animals remain design work.
- Innate Sorcery has an optional combat trigger. Metamagic applies per spell, either once on a manual cast or whenever affordable. Portent rerolls a failed save. Choosing exact dice, tailoring a reaction policy for every new action, and selecting from a larger maneuver list are future work.
- Typed mitigation uses the [damage family rules](TypedResistance.md). Draconic resistance is fire and Fiend resistance is piercing. An affinity picker remains open.

## Class review queue

See [feats, fighting styles and retraining](FeatReview.md) for the current implementation and deferred integrations.

The [class and feat audit](ClassAudit.md) tracks gameplay gaps for all 48 paths, the existing feat catalog and missing choices. The [decision list](Decisions.md) separates open proposals from working mechanics. The conversion tables below remain design targets.

The current pass adds critical hits, injury recovery, Cunning Strike, defense and Focus rules, Channel Divinity actions, circle powers, Ranger effects, Bard and Sorcerer save interventions, and Archfey protection. The largest remaining systems include shared psionic mechanics, companion ownership, concealment and control conditions.

## Command rules for every class

Use only **Martial**, **Spells** and **Reactions** in the vanilla pawn command strip. Martial includes class powers, utility actions and maneuvers. Spells holds ordinary casts. Reactions holds event responses including Shield. Keep all orders on the map. Character pages handle planning, learning, preparation and inspection.

Left-click to act immediately, begin a cast or enter native targeting. Show the cost and consequences before the click. Never ask for confirmation. Right-click the action to edit **Off / Cautious / Balanced / Eager** and **Reserve last** inline. Every action ships with automation Off. Apply the same legality, safety and resource checks to manual and automatic execution. Reserve last affects automation only. The strip’s **Auto** control pauses or resumes one pawn or the current selection without changing their individual settings. Preserve each pawn’s pause, policies and reserves across draft, undraft and reload.

Use independent 6 s cooldowns for most actions. Spells have cast times. Reactions share a 6 s lock per pawn. Shared resources stay shared across commands. Use these cases as the first cross-class tests.

| Action | Manual | Automatic |
|---|---|---|
| **Parry** · Reactions | Cover the next eligible melee hit for 3 s. Spend one Superiority Die only if it blocks damage. | Check useful direct melee hits after existing protection and before a new Shield. One block starts the shared lock. |
| **Shield** · Reactions | Cast immediately for one shared rank 1 spell slot, even the last one. Block 48 damage over 6 s. Independent 12 s cooldown plus the reaction lock. | At confirmed impact after wards, require at least 24 / 16 / 12 damage for Cautious / Balanced / Eager. Protect the triggering hit. Ignore chip and periodic damage. Reserve the last rank 1 slot by default. |
| **Lunging Attack** · Martial | Target a legal enemy within 3 cells for a short approach and strike. Spend one die on the attempt to strike. | On defeat, follow up against the nearest legal hostile already engaged within 2 / 3 / 4 cells respectively. Respect held positions, movement orders and safe reach. Never chain or chase. Independent 6 s cooldown. |

See the [impact order and examples](Abilities.md#impact-reactions) for same-tick outcomes. For other powers, define the useful trigger, safe targets, reserve behavior and sensitivity thresholds alongside the manual action.

## Martial and hybrid classes

| Class | First actions and common resource | First conversion in each subclass |
|---|---|---|
| Fighter | Second Wind heals self from its own uses. Tactical Shift adds a reposition option. Action Surge has its own pool. Indomitable prepares a save retry in Reactions. | **Champion** keeps improved critical outcomes passive. **Battle Master** shares dice between Martial maneuvers and Reactions such as Parry. **Eldritch Knight** recalls a bonded weapon and weaves a cantrip into a weapon sequence. **Psi Warrior** spends energy dice on a protective reaction, force strike or telekinetic move. |
| Barbarian | Rage uses scale with class rank. Manual Rage breaks concentration immediately. Auto waits for concentration to end. Reckless Attack is a stance with incoming risk. Brutal Strike trades accuracy for a selected rider. | **Berserker** attaches Frenzy to the first qualifying hit in each interval. **Wild Heart** selects a beast aspect on entering Rage. **World Tree** pulls a target to a legal adjacent cell. **Zealot** spends healing dice and gets a limited emergency survival reaction. |
| Monk | Focus points equal class rank. Spend on Flurry, Patient Defense or Step of the Wind. Offer a free Deflect Attacks reaction, with optional paid redirection. | **Warrior of Mercy** chooses a healing or harmful touch. **Warrior of Shadow** steps between dark cells. **Warrior of the Elements** arms reach and elemental strikes. **Warrior of the Open Hand** adds shove or stagger to Flurry. |
| Rogue | Cunning Action offers a quick dash or evasive retreat. Sneak Attack checks an opening once per interval. Cunning Strike trades part of the bonus for a rider. | **Thief** gets quick item use with an actual inventory check. **Assassin** retains an opening strike trigger. **Arcane Trickster** targets a nearby object with a spectral hand. **Soulknife** throws psychic blades or spends energy dice to teleport to a valid cell. |
| Ranger | Hunter’s Mark can use a free class use or slot, with a targeted transfer or safe automatic transfer under the chosen policy. Tireless restores endurance. | **Beast Master** orders a bonded companion to engage, guard or return. **Fey Wanderer** redirects a resisted fear or charm. **Gloom Stalker** spends Dreadful Strike uses on a selected hit. **Hunter** reads the marked target’s defenses and selects an attack rider. |
| Paladin | Lay on Hands has a divisible five-points-per-rank healing pool. Arm Divine Smite with a slot ceiling, spend only on a qualifying hit. Keep auras passive. Paladin Channel Divinity has its own recharge. | **Oath of Devotion** empowers the current weapon. **Oath of Glory** grants nearby protection after a smite. **Oath of the Ancients** restrains nearby enemies with roots. **Oath of Vengeance** marks one foe for focused attacks. |

## Full casters and pact magic

| Class | First actions and common resource | First conversion in each subclass |
|---|---|---|
| Cleric | Channel Divinity starts with two uses. Divine Spark heals or harms one target. Turn Undead uses explicit creature tags. Set the legal spell for Divine Intervention inline before casting. | **Life** distributes a finite healing budget to injured allies. **Light** arms Warding Flare against an incoming attack. **Trickery** places a decoy with a controlled swap. **War** has separate War Priest uses and Guided Strike from the cleric pool. War God’s Blessing later adds two alternative Channel Divinity casts. |
| Druid | Wild Shape spends form uses. Choose a movement, combat or utility profile. Keep the existing pawn, injuries and equipment identity. Wild Companion draws from the same pool. | **Land** calls a small nature burst with a healing center. **Moon** gains tougher combat forms. **Sea** summons a mobile storm with a controlled push. **Stars** spends a shape use for Archer, Chalice or Dragon stance. |
| Bard | Give an ally a Bardic Inspiration charge, limited by the bard’s Charisma pool. Use it on a selected action or an armed eligible event. Recharge changes with Font of Inspiration. | **Dance** converts inspiration into quick ally movement. **Glamour** offers a group retreat and short protection. **Lore** spends a reaction on Cutting Words. **Valor** lets the recipient consume inspiration on a weapon hit or defense. |
| Wizard | Learn through a spellbook, prepare a subset and recover selected spent ranks through Arcane Recovery. Show remaining recovery capacity. Shield uses the shared slot balance from Reactions. | **Abjuration** accumulates a ward and can project it to an ally. **Divination** stores limited favorable or unfavorable outcomes for saving throws. **Evocation** can exclude selected allies from a blast, with separate ignition warnings. **Illusion** places a temporary decoy and can reshape it. |
| Sorcerer | Innate Sorcery starts a casting stance. Spend Sorcery Points on metamagic attached to the chosen spell. Font of Magic converts resources at explicit rates. | **Aberrant** offers psionic payment on eligible spells. **Clockwork** arms a reaction against a hostile advantage. **Draconic** activates flight or a terrain-crossing move on supported maps. **Wild Magic** presents Tides of Chaos and a visible surge condition. |
| Warlock | Pact slots recharge on short rest. Invocations modify eligible actions. Magical Cunning recovers pact capacity. Each Mystic Arcanum has a distinct long-rest use. | **Archfey** selects a rider for a limited teleport. **Celestial** allocates Healing Light dice to a visible ally. **Fiend** arms a limited saving throw boost. **Great Old One** links minds with a target and enables a focused psychic assault. |

## Delivery order

1. Build the three trays, per-action automation, pawn and group pause, resource reservations and persistence together. Wrap existing powers first. Verify targeting, mixed selections, draft transitions, interrupted casts and reloads.
2. Prove attacks, stances and shared charges with Battle Master, War Cleric and Barbarian. Include Parry, Lunging Attack and Shield on a multiclass pawn. Test impact order, opportunity range, final-use protection and independent timers.
3. Migrate starter Wizard spells and test projectiles, wards, concentration, healing, multi-target selection and area previews. Reuse the same validation for smites, inspiration, monk attacks, cleric healing and sorcery. Test automation and manual use together for every conversion.
4. Add movement and terrain validation, forms, companion orders, summons and decoys. Give each temporary map object an owner, expiry, map exit policy and cleanup on load. Test safe automatic destinations as well as player-selected cells.

**Dependencies to resolve before promising a full conversion.** Mind-affecting powers need clear immunity and faction consequences. Teleports must respect roofs, doors and map boundaries appropriate to each action. Weapon reactions need a reliable attack identity. Effects requiring an actual missed projectile, such as a literal Guided Strike rewrite, stay approximated until there is a safe event to observe. No automatic attack may consume resources on a friendly target.
