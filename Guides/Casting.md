# Spellcasting and saving throws

[RimRealms](../README.md) / [All guides](README.md)

Choose spells while undrafted, check how each resource recovers and see what happens when a target resists a spell.

[Spellbook and resource recovery](#spellbook-and-resource-recovery) · [Casting and rituals](#casting-and-rituals) · [Saving throws](#saving-throws) · [Metamagic](#metamagic) · [Area evocations](#area-evocations) · [Transformations](#transformations) · [Power words](#power-words) · [Colony magic and high-level spells](#colony-magic-and-high-level-spells)

## Spellbook and resource recovery

The [spell catalog](../Design/SpellCoverage.md) lists 364 spells by school and rank, including the colony-specific uses of Wish, Clone, Gate and other high-level magic. To narrow a large tray, filter the book and choose **Manage** to store or prepare the matching learned spells.

Open the **Spellbook** from Attributes or the Spells tray. Clerics know every cleric spell available at their level. A level 1 Cleric can prepare four leveled spells. New higher-rank spells exclusive to a Wizard’s book must be learned first. At Wizard level 5 you can learn a whole filtered list without preparing it.

**Prepared** shows your current loadout. Hover over the count for the breakdown by class. Each class uses its own level and preparation limit. A spell shared by two classes takes one space, and the game assigns it to whichever class has room. Innate and always-prepared grants do not use leveled preparation spaces.

**Cantrips have their own limits per class.** Choose or swap them while undrafted in the Spellbook. Bonus cantrips from ancestry, feats and class features are free. When converting an older save, Core prioritizes cantrips with automatic casting enabled. Review the selection before a raid.

Change your loadout while undrafted and between casts. When a class is full, choose **Replace a spell…** to swap in a new spell. Use **Manage** to store or fill a filtered list. Stored spells keep their automation settings but cannot be cast. Older saves keep their learned spells. If a loadout exceeds its new limits, the excess is stored in spellbook data order. Check your favorites before the next raid.

Each use of a short-rest resource returns after **six colony hours**. Long-rest resources take **24 hours**. Each use has its own timer and waits for the same recovery conditions as spell slots. Older saves use the first recorded spend time for charges in the old shared pool. New charges track time individually. Brief combat cooldowns run separately.

Warlocks have separate Pact slots and Mystic Arcana. Sorcerers can spend points on Font of Magic and Metamagic. Open **Martial** for class powers, **Spells** for prepared magic and **Reactions** for triggered defenses. See the [class guide](../CLASS_GUIDE.md) for the full catalog.

Ordinary shared slots return **24 colony hours after casting**. Pact slots take six hours. For [long-term summons](Companions.md#long-term-summons), the timer starts when the creature leaves. A slot spent at 9 AM comes back the next morning at 9 AM, even if another slot was spent at noon. A due slot waits for the caster to be awake, not downed, at least 50% conscious and in RimWorld’s Rested category. Pawns without a Rest need skip the fatigue check. Eligibility is checked about every six game minutes, including in caravans. Hover over the slot counts in the spellbook or tray for individual timers. Arcane Recovery restores the most recently spent slot of the highest eligible rank and has its own 24-hour timer. Old saves retain their existing refill deadline for previously spent slots.

[Character controls](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/CharacterHub.png) · [Spellbook](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/LiveSpellbook.png) · [Mage Armor, Shield and Haste](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Magic.png)

## Casting and rituals

**Concentration** is marked in the spell tray. To replace an active effect manually, click again within five seconds. Automatic casting preserves your current concentration. If damage breaks it, listen for the sound and watch for the floating alert.

**Manual targeting** ends when you deselect the caster or change draft status. The preview explains invalid placements.

- Sunburst, Flame Strike, Scorching Light and Silence accept a ground cell or a neutral creature. Only a directly selected neutral is affected alongside enemies. Automatic use still targets enemies.
- Chill Touch, Vampiric Touch and Inflict Wounds can target neutral wildlife manually, even if a retaliating animal briefly loses hostile status. Touch casting can start during melee recovery.
- Persistent attacks such as Call Lightning continue after the original target dies. Cloudkill and Incendiary Cloud drift away from the caster’s current position.

Open **Spells** on a drafted or undrafted caster. For a manual pawn or corpse order outside reach or line of sight, the pawn walks to a reachable casting position. Another order cancels the approach. The pawn checks the target again before starting and at release. Auto-casting never starts a chase.

* **V** requires at least 25% Talking. **S** requires at least 25% Manipulation. The lower required capacity sets casting speed, up to 150%. Healing Word, Mass Healing Word, Prayer of Healing, Misty Step and Dimension Door only require speech. Steel Wind Strike uses Manipulation alone and can be cast while silenced. At 50% Talking, a verbal spell takes twice as long. Losing a required capacity interrupts the cast.
* **M** uses reachable, permitted, unreserved colony stockpiles and shelves on the same map. One gold covers ten silver. Greater Restoration costs 100 silver, Revivify 300, Raise Dead 500, Resurrection 1,000 and True Resurrection 25,000. Successful casts consume those amounts. Bless and Holy Aura require reusable foci represented by 5 and 1,000 silver of stored value respectively. No currency is spent on them. Unpriced materials and copper are ignored.
* **Rituals** take ten seconds at normal capacity and spend no slot. Choose **Action → Ritual** in the spellbook to see eligible spells. Right-click a prepared spell in the tray for a ritual, including Find Familiar, Unseen Servant and Instant Summons. Material costs still apply. Left-click uses a fast cast when a slot or free use is available and otherwise starts the ritual. Beast Sense links you to a tame animal scout. Feign Death hides an ally from most foes and prevents them from acting for 20 seconds. One servant per caster fights fires, handles basic tasks, hauls and cleans indefinitely. It cannot fight or equip gear. Select it and choose Dismiss to release it.
* **Targets** for manual medical spells include eligible living creatures of any faction. Secondary healing targets and automatic triage remain in your faction. Healing can get an enemy back on their feet. Spare the Dying tends bleeding without closing wounds. Buffs and resurrection stay faction-restricted. Fire Bolt and Scorching Ray allow deliberate friendly fire. Targeted offensive prayers and necromancy require a hostile or explicitly attacked wild animal.

[Typed resistances and immunities](../Design/TypedResistance.md) apply to matching damage. Resistance halves the hit once, even with overlapping sources. Immunity takes precedence.

## Saving throws

Open **Attributes → Saving throws** on a classed pawn to see its six bonuses and retry interval. **This pawn** includes rolls it made and rolls against its spells. **All** includes other creatures. The [roll history](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/SavingThrows.png) retains the latest 200 results in the colony save. RimRealms settings let you turn off floating results and recording independently. Pausing recording hides the existing history and leaves gameplay unchanged.

A save succeeds when the d20 plus the ability modifier and any trained bonus reaches the difficulty class (DC). The first class grants two save proficiencies. The trained bonus increases from +2 to +6 at total levels 5, 9, 13 and 17. Monks gain all six at Monk 14. Rogues gain Wisdom and Charisma at Rogue 15. Pawns without a class use their ability modifier alone. A missing attribute counts as 10.

Spell DC is 8 plus the caster’s proficiency bonus and casting modifier. Wizards use Intelligence and Clerics use Wisdom. A character who knows Hold Person through both uses the better modifier. Taking damage while concentrating calls for a Constitution save against half the damage rounded down, with a minimum DC of 10 and a maximum of 30.

| Save | Spells | On success |
| --- | --- | --- |
| Wisdom | Hold Person | Avoid or end the hold |
| Constitution | Ray of Enfeeblement | Avoid or end the weakness |
| Dexterity | Grease, Web | Avoid or escape the slowing effect |
| Dexterity | Black Tentacles | Take half damage and avoid or escape the slow |
| Dexterity | Sacred Flame | Avoid all damage |
| Dexterity | Flame Strike, Blade Barrier, Scorching Light | Take half damage |
| Constitution | Inflict Wounds, Blight, Sunburst, Cloudkill | Take half damage or toxic buildup and avoid Sunburst’s stun |
| Wisdom | Spirit Guardians | Take half damage |

[**Hold Person**](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/HoldPerson.png) is a rank 2 enchantment available at Wizard or Cleric level 3. A humanlike foe that fails the save cannot move or act for up to 24 seconds while the caster concentrates. The caster can release it from the Spells tray.

Hold Person, Ray of Enfeeblement, Web, Grease and Black Tentacles allow repeat saves after a failure. The base interval is 6 seconds. Each positive Constitution or Wisdom modifier point shortens it by 0.25 seconds, down to 3 seconds. A pawn with Constitution 16 and Wisdom 14 retries after 4.75 seconds. Persistent areas check on their next pulse and keep successful results for that casting. Repeated damage alone never triggers another area save. Physical weapon accuracy and armor still use RimWorld’s rules.

## Metamagic

Choose two techniques at Sorcerer 2. At level 7 you can combine both on a suitable spell. At level 10 you learn the remaining technique. Changing your selection outside combat preserves standing orders, but only known techniques can trigger.

[Right-click a spell in the Spells tray](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/Metamagic.png) from Sorcerer level 2. Pick **Next cast** for a manual order or **Always** for both manual and automatic casts of that spell. You can cast from the panel. To change automatic targeting, use its **Auto** button. Unavailable effects are skipped. Canceling a cast keeps the points and the one-shot request.

Each effect costs two sorcery points on release. Select one effect, or two from Sorcerer level 7. When short of points, the caster tries Twinned, Heightened and Quickened in that order. At level 20, Innate Sorcery waives the cost.

- **Twinned** adds the nearest eligible hostile to the first target, within the caster’s range and line of sight. Hold Person, Ray of Enfeeblement, Blight, Sacred Flame, Guiding Bolt and Inflict Wounds qualify. Both Hold Person targets share concentration and roll separate saves and retries. If the second target becomes invalid, only the first is affected and Twinned costs nothing.
- **Heightened** raises the save DC by 2, increasing to 4 at Sorcerer 17. It applies to spells with saving throws.
- **Quickened** doubles casting speed, increasing to triple speed at Sorcerer 10. Shield, ritual casts and world travel use their usual timing.

## Area evocations

Choose a point on the map from **Spells**. The preview shows the cells the spell can reach. A red outline warns of direct hits on allies or neutral creatures. Position your caster before aiming. These five spells are manual, require speech and manipulation, and have individual six-second cooldowns. Right-click to preview higher slots. Damage below is per creature at the lowest slot, before defenses. Each extra slot rank adds four base points before the spell’s [native-rank conversion](../Design/BalanceChanges.md#5-offensive-spells). Saves apply before conversion, so rounding can change the final result.

| Spell | Rank | Area | Failed save | Successful save |
| --- | --- | --- | --- | --- |
| Thunderwave | 1 | 4-cell cone from caster | 45 thunder and push up to 2 cells | CON halves and prevents push |
| Shatter | 2 | 2.5-cell radius | 51 thunder | CON halves |
| Fireball | 3 | 4-cell radius | 68 fire | DEX halves |
| Lightning Bolt | 3 | Line to the chosen cell | 76 lightning | DEX halves |
| Ice Storm | 4 | 5-cell radius | 58 cold and 3 seconds of stagger | DEX halves and prevents stagger |

**Shatter** deals 44 blunt damage per structure at rank 2, once even for a multi-cell building. Structure damage uses a separate calculation. **Fireball** can ignite the area even when every creature saves. Sculpt Spells at Evocation Wizard 6 protects same-faction pawns from the direct blast. It cannot protect buildings, neutral visitors or anyone caught in a spreading fire.

Wizards and Sorcerers learn all five. Bards learn Thunderwave and Shatter. Druids learn Thunderwave and Ice Storm. Light Clerics and Fiend Warlocks gain Fireball.

## Transformations

From Druid 2, choose **Martial → Wild Shape**. The [body picker](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/WildShape.png) shows each beast’s physical scores, base speed and vitality. [The character sheet](https://raw.githubusercontent.com/UwU-epic-OwO/RimRealms/v0.7.1/Screenshots/BearSheet.png) follows the current body. Origins keeps the original scores. **Revert** ends a voluntary transformation.

The spellbook includes Alter Self, Gaseous Form, Polymorph, Shapechange, True Polymorph and Power Word Kill. A form absorbs injuries until its vitality runs out. Excess damage carries over. The killing word checks the current body and can kill the original creature outright. [Full rules, limitations and adding creature profiles](../Design/Transformations.md).

## Power words

- **Power Word Heal** (rank 9, Bard and Cleric) closes eligible injuries, clears blood loss and ends Power Word Stun. Scars, implants, missing limbs and unrelated conditions remain.
- **Power Word Stun** (rank 8, Bard, Sorcerer, Warlock and Wizard) stuns a foe for up to 24 seconds at 150 vitality or less, or 6 seconds above that. Constitution saves can end it early.
- **Power Word Kill** (rank 9) requires a manual order for your colonists. Hostile adventurers can use it under [All ranks](Combat.md#adjusting-raid-difficulty). At 100 vitality or less it kills outright. Above that it deals 56 necrotic damage. Death Ward can stop it. Aim to see the current outcome. [How vitality works](../Design/Transformations.md#spells).

## Colony magic and high-level spells

**Modify Memory** lets you select one temporary painful memory. On a secure prisoner, choose **Break unwavering loyalty** to make recruitment possible. Existing resistance stays intact. Separate casts can remove up to 8 resistance or recruit an eligible prisoner at zero. With Ideology you can remove up to 5 will from a prisoner or increase a slave’s suppression by 50 percentage points. The menu previews the change. Prisoners and slaves get a Wisdom save.

**Awaken** gives a tame animal a permanent voice and temperament. Select the animal to ask what it sees or toggle idle hauling and rescue. **Simulacrum** copies skills, enabled Sneak Attack and Radiant Strike, and eligible prepared single-target attacks through rank 3. Draft the copy to open **Echo spells**. Each cast spends its rank from six lifetime points. Cantrips are free.

**Domination and Magic Jar** add a **Direct** command to the caster. Choose movement, hold position, attack or hunt. Humanlike hosts can equip weapons and clothing. The host keeps its faction. Magic Jar leaves the caster helpless until the bond ends.

**Time Stop** suspends other spawned objects and creatures on the map for twelve seconds. The caster can attack and cast freely. Suspended projectiles resume flight together. World clocks, quests and map services continue. **Sequester** can suspend a bleeding ally. **Imprisonment** seals a foe. Release concentration to end either seal.

**Illusions** can distract enemies, impede pathfinding or reveal distant ground. Select a Magic Mouth rune to write a message and choose its trigger. **Jump**, **Fly** and **Spider Climb** give a drafted recipient a movement command. **Dragon’s Breath** adds a reusable cone attack that can hit allies.

**Etherealness** adds Ethereal Step to the spell tray. Pick a safe, explored cell within eight cells to move through walls. Dismount and put down carried cargo first.

**Reincarnate** preserves the original ancestry by default. With Biotech and Ancestries, eligible baseliners and unmodified native lineages can opt into a permanent random change after selecting the corpse. The new lineage comes from enabled native options or Baseliner. Hybrids and modified gene sets retain their genes. Resurrection keeps implants in place.

**Counterspell** appears in Reactions. Manual and automatic reactions work during weapon recovery. Target a visible enemy while they are casting or choose one of three automatic threat presets. Counterspell shares a six-second reaction with Shield, Hellish Rebuke and opportunity attacks. If Shield goes off before Counterspell finishes, you keep the Counterspell slot. Once you release Counterspell, you spend the reaction and the slot even if the enemy succeeds on their Constitution save.

**War Caster** gives advantage on concentration saves. To use its optional cantrip reaction, enable Opportunity Attack and War Caster in Reactions, then turn on autocasting for a prepared single-target cantrip such as Ray of Frost. A foe leaving reach provokes the highest-priority eligible cantrip, starting with Eager. It fires immediately without Metamagic. If none is available, the pawn can still attempt a normal melee attack. Turning off this reaction leaves the concentration benefit intact.

**Spell Sniper** extends ranged single-target attack spells by 50%. For example, Fire Bolt reaches 36 cells instead of 24. The targeting ring, casting approach and Eager automation use the longer range. Touch, healing and area spells retain their usual reach.

**Glyph of Warding** and **Symbol** can trigger on one enemy, a group or an enemy casting. You can store Magic Missile or Thunderwave for an additional rank 1 slot. **Contingency** can grant temporary HP or store Shield.

**Fabricate** works on a production bench with an eligible production bill. Set up the bill normally, undraft the caster and target the bench. The preview identifies the current or next eligible bill. The caster collects ingredients, then completes one work phase immediately. Vanilla recipe unlocks, skill, quality, restrictions and storage apply. Interrupted work can resume on the same bill within a colony day. A loose stone chunk alone is no longer a valid target.

**Creation** produces permanent goods. Right-click to choose a higher slot for more materials, including steel at rank 6, chemfuel at 7, plasteel at 8 and uranium at 9. **Control Weather** offers choices appropriate to the biome and temperature, with dangerous weather listed separately. Target open sky to override that map’s weather for eight colony hours. The source of forced weather continues to run.

**Wish** can now grant goods, youth, knowledge or a legendary weapon. A newly generated hostile ancient appears 4–8 cells from the caster wielding the legendary weapon. Ordinary item wishes support eligible tradeable vanilla and modded items up to Masterwork. Existing quest artifacts and their owners are untouched.

**Augury** reads the coming day. **Divination**, **Commune** and **Contact Other Plane** look a week ahead. The reading distinguishes scheduled attempts from possible storyteller windows. Select a point for the local reading, then use the lower left button to inspect it. Foresight warns of queued threats within its duration. See the [limits on remote scouting](../Design/SpellAudit.md).
