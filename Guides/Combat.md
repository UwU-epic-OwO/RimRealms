# Combat and automation

[RimRealms](../README.md) / [All guides](README.md)

Use the commands beside Draft to control powers in real time. This guide covers automatic reactions, defenses and conditions.

[Combat trays](#combat-trays) · [Passives and combat orders](#passives-and-combat-orders) · [Combat reactions](#combat-reactions) · [Temporary HP and wards](#temporary-hp-and-wards) · [Combat conditions](#combat-conditions) · [Weapon Mastery and Barbarian paths](#weapon-mastery-and-barbarian-paths) · [Psionic combat](#psionic-combat) · [Hostile adventurers](#hostile-adventurers)

## Where is Armor Class?

RimWorld resolves weapon accuracy, cover, melee dodge, hit locations and armor. There is no extra d20 attack roll. A shot can miss the target, then a hit can still be stopped by armor. A ward absorbs damage from its own pool. The Shield spell is a temporary barrier. Shield Master and Protection require a usable physical shield.

- **Ranged evasion** applies to hostile, direct sharp and blunt bullets and arrows. Each positive Dexterity modifier above the species baseline adds 5 percentage points. A human at Dexterity 20 gets 25%. A prone, incapacitated, held, restrained or immobile pawn loses physical evasion. Magic can still obscure the target. An evaded projectile can hit someone behind you.
- **Haste** adds 5 melee dodge rating and 10 percentage points of ranged evasion. **Bladesong** adds one rating and two percentage points per Intelligence modifier, counting at least one. **Blur** and **Foresight** add 25 and 35 points of direct attack avoidance respectively, including melee. The ranged evasion switch leaves magical avoidance and melee dodge intact.
- **Accuracy** counters evasion after the 60% cap. Every Shooting level above 10 removes one percentage point, up to 10. For example, a Shooting 18 attacker reduces the 25% above to 17%. RimWorld still decides whether the shot reaches the pawn. Explosions and spell saves use separate rules.
- **Unarmored Defense** requires a bare or lightly clothed torso. Monks add 2 plus their positive Wisdom modifier to melee dodge and twice that to ranged evasion. Barbarians reduce direct physical damage by 10% plus 5 points per positive Constitution modifier, capped at 45%. If you have both, the Monk defense applies when Wisdom’s modifier exceeds Constitution’s. Otherwise the Barbarian defense applies.
- **Defense fighting style** reduces direct physical damage by 5% while wearing torso armor. **Mage Armor** uses the better of steel plate and worn protection at the hit location. **Barkskin** uses armorskin gland ratings. **Draconic Resilience** starts at 70% of those ratings and adds 10 points per positive Charisma modifier, up to 140%. Only the stronger skin applies. Clothing and armor count toward that protection. Penetration still matters.
- **Shield of Faith** blocks 10 damage plus twice the caster’s positive spellcasting modifier from a direct physical blow worth at least 8 damage. The shield reforms after six seconds while concentration lasts.
- **Basic critical hits** double the physical hit on a 5% roll before class riders. Champions keep their own 10% or 15% roll and momentum. Turning baseline crits off leaves Champion features intact. Critical hits bypass RimRealms evasion, Blur and Foresight. Cover, shields and armor still work. With Combat Extended, CE decides melee criticals, and Champions add 5 or 10 percentage points to its roll. CE projectiles use CE collision checks.

## What does DC mean?

A spell's usual difficulty class is 8 + proficiency + casting ability modifier, before feature bonuses. A level 5 Wizard with Intelligence 18 sets DC 15. A target rolling 11 with +4 succeeds because ties pass. Check **Character sheet → Saving throws** for actual rolls. Result text and the last 200 rolls can be switched independently under **Display**.

For a 34-damage Fireball, the normal Dexterity save gives 17 damage on a success or 34 on a failure, before other defenses. An able level 7 Monk or Rogue with Evasion takes 0 or 17 instead. Evasion does not improve a spell that already deals no damage on a successful save. It cannot prevent a fire on the ground.

## Saving throws in the colony

New colonies enable these saves by default. In the combat rules, you can turn off individual groups or enable them for colonies started before the update. The older-colony switch applies globally. Eligible flesh pawns on either side can resist. The result appears over the pawn and the saving throw history shows the roll and DC. Both displays have their own switches.

| Threat | Save | Success |
| --- | --- | --- |
| Explosive damage | Dexterity, DC 12 plus half the square root of incoming damage rounded down, up to 24 | Half blast damage. CE fragments still resolve separately. |
| Spike trap | Dexterity, DC 14 | Half damage from all five hits. The trap still springs. |
| Psychic shock lance | Wisdom, DC 16 | Prevent shock and collateral brain injury. The shooter spends a charge. |
| Psychic insanity lance | Charisma, DC 16 | Prevent berserk and collateral brain injury. The shooter spends a charge. |
| Push, Forceful or Hill’s Tumble | Strength, DC 8 + attacker’s Strength modifier + proficiency (minimum proficiency 2) | Resist the added displacement or stun. The weapon hit still lands. |

An incapacitated or immobile pawn cannot dodge a blast or a trap. The Evasion class feature lets a pawn avoid all damage from these hazards on success and take half on failure. A blast dealing 64 damage calls for DC 16.

**Cosmic Omen** lets a sixth-level Stars Druid spend a reaction to add 1d6 to a save missed by up to six points, for themselves or a visible ally within ten cells. **Stroke of Luck** lets a level 20 Rogue turn a failed saving die into a 20 once per day when that would succeed. Both can be switched off in Reactions.

## Illness and Constitution

Food, wounds and outbreaks still use RimWorld’s normal risk checks. A pawn gets a saving throw only when a new illness would otherwise take hold. A pawn with a +0 save bonus and no special abilities has the following chances to resist.

| Exposure | Constitution DC | Chance to resist |
| --- | --- | --- |
| Food poisoning | 12 | 45% |
| Wound infection | 14 | 35% |
| Disease outbreak | 16 | 25% |

One meal gets one save, even if both the food and its preparation pose a risk. A wound gets its save when the infection check comes due. Combat Extended keeps its own infection calculation. An outbreak letter lists who resisted. Nobody takes their place.

These saves cannot cure an existing condition. Scaria, organ decay and directly scripted illnesses keep their original rules. Each group has its own switch in **Combat**. Older colonies also need **Also apply these saves to older colonies**.

## Class features in play

- **Thief** can use a worn psychic lance once per day without losing an item charge. Even a resisted shot uses that daily power. Switch off Use Magic Device to save it for later. At Thief 13, **Use Magic Device** also lets you borrow biocoded and persona weapons without taking ownership. Your own persona bond and role restrictions still apply. Disabling the daily lance benefit leaves borrowing available.
- **Warlock** can choose Tome rituals in the Martial tray while undrafted. They remain prepared for free. Chain grants Find Familiar. Blade can bind and recall a weapon, and Lifedrinker heals fresh injuries on a damaging melee hit with that weapon every six seconds.
- **Draconic Sorcerer** adds positive Charisma to every spell hit of the ancestral element. **Celestial Warlock** does the same with fire and radiant spell hits. Each ray and each pulse of ongoing damage qualifies.
- **Open Hand Monk** can set the first hit of Flurry to push or stagger. **Shadow Monk** can create smoke and use it for Shadow Step. **Eldritch Knight** can choose a destination within eight cells for six seconds after Action Surge.

See the [class guide](../CLASS_GUIDE.md) for level requirements, resource costs and the complete list.

## Experimental health

Choose **Experimental body HP for new colonies** before starting a colony. The save records the choice. Changing the default later leaves existing colonies alone.

| Model | Example with 116 base vitality |
| --- | --- |
| Standard | Incoming damage × 50/116, about 57% reduction. Body-part HP stays unchanged. |
| Experimental | Body-part HP and healing scale by 116/50 = 2.32. A 40 HP torso reaches 93 HP. There is no additional vitality damage reduction. |

Both models use the same [vitality calculation](Characters.md#base-damage-resistance), including Constitution and feats. Power Word thresholds count the bonus once. Transformed bodies keep their separate pools.

**Upgrading to v0.4.6** restores the experimental model for saves that still have the opt-in flag. Saves without it use standard reduction, including colonies resaved while the option was absent. To recover a lost flag, use a backup that still has it.

When rebuilding a class or losing levels, wounds scale to preserve the injured fraction of each remaining part, allowing for rounding. A limb at 80% damage stays roughly 80% damaged. Lost limbs stay lost. Back up before changing health mods, which may also adjust healing or maximum HP.

## Combat trays

Select a classed colonist and open **Martial**, **Spells** or **Reactions** beside the draft command. Only available categories appear. **Details** expands the compact controls into a decorated panel with descriptions. Neither view pauses combat. With multiple pawns selected, click the name to switch the acting pawn.

- Left-click an ability to use it. Right-click to choose Off, Cautious, Balanced or Eager. Each menu explains the trigger. **Reserve last** protects the last charge or eligible slot from automatic use.
- Automation starts off per ability and requires a drafted pawn. The **Auto** command pauses or resumes all automatic actions without changing individual preferences. Manual orders stay available. Reactions never open a prompt.
- Action Surge grants the Fighter self haste for six seconds: movement and work twice as fast, faster aiming and weapon recovery, and a dodge bonus. It can be used without a target and does not interrupt an ongoing action. War Priest still makes an extra attack during recovery. Battle Masters choose their first maneuver during leveling and learn two more from Martial. Choices include Parry, Precision Attack, Quick Toss and Lunging Attack.
- Automatic fire considers engaged hostiles and wild animals under a direct player attack order. Casters stand still to cast and can begin a projectile during weapon recovery. Aiming and firing bursts take priority. Cautious, Balanced and Eager reach 8, 16 and 24 cells. Bystanders and structures can block automatic fire. Grass is allowed and can ignite.
- Arcane options include Fire Bolt, Mage Armor, Shield, Scorching Ray and self-targeted Haste. The spell tray shows shared slots by rank. Fire can hit allies and start fires. Automated attacks check the lane and target area again at release. Moving targets and spreading fire remain dangerous. Mage Armor protects the same body parts as normal steel plate for six colony hours. It has no damage limit or movement penalty. For each hit, compare the relevant armor rating with the best garment covering that part. If magic wins, only the spell rolls and apparel takes no wear. Otherwise the worn layers work normally. Helmets, shields and natural armor keep their usual roles.

[Quick spells](../Screenshots/QuickSpells.png) · [Martial](../Screenshots/MartialTray.png) · [Spell details](../Screenshots/SpellTray.png) · [Shield settings](../Screenshots/ReactionTray.png)

See the [weapon comparisons and feedback guide](../Design/CombatFeedback.md) for damage values and how abilities signal a hit. See the [class guide](../CLASS_GUIDE.md) for current mechanics. The [interactive prototype](../Design/AbilityTray.html), [magic design](../Design/Abilities.md) and [class conversions](../Design/ClassActions.md) also cover planned content.

## Passives and combat orders

In **Martial**, click a passive to switch it on or off. Free effects such as Sneak Attack, Frenzy, Assassinate, Battle Magic, Beguiling Magic, Eldritch Strike, Share Spells and Radiant Strikes start on. Reckless Attack starts off because the extra 35% melee damage comes with 20% more incoming attack damage. The passive switches are independent of the Auto pause.

Radiant Strikes adds an 8-damage radiant hit after a damaging melee weapon attack. Paladin’s Smite spends a rank 1 slot for another 18 radiant damage. Its automation can wait for at least three, two or one available slot. Sneak Attack works with ranged and melee hits against a distracted or unsuspecting foe once every six seconds.

For Trance of Order, an automatic caster checks the required roll **before** rolling. Trance raises rolls below 10 to 10. Cautious triggers if a natural roll of 8–10 is needed, Balanced covers 5–10 and Eager covers 2–10. An already certain success or a required roll of 11 or higher leaves the charge intact. Reserving the last use keeps this single-use ability manual.

## Combat reactions

Draft a classed colonist and open **Reactions**. Opportunity Attack uses the pawn’s normal melee attack when a visible enemy walks out of adjacency. It shares the six-second reaction timer. The fighter must be free to attack. Pause automation or disable the toggle to save your reaction.

* **Polearm Master** also reacts on entry with a melee weapon. **Sentinel** halts movement for two seconds on a damaging opportunity hit and catches enemies using Withdraw or Step of the Wind. Direct teleports do not provoke.
* **Shield Master** and **Protection** require a usable VEF off-hand shield or an equipped Combat Extended shield compatible with the current weapon. **Interception** also works with an equipped weapon. Shield belts, spell barriers and temporary HP never qualify.
* **Death Ward**, **Rage of the Gods** and **Undying Sentinel** check a combat wound after armor and storyteller protection, in that order. Earlier wounds remain. Death Ward also stops an instant Power Word Kill. Disease, bleeding out and direct kills from other mods bypass the injury check.
* **Searing Vengeance** heals up to 40 fresh injury points after you or an ally falls in combat within 12 cells. Self-recovery takes priority. RimWorld determines whether the patient can stand again.

## Temporary HP and wards

A [green bubble](../Screenshots/TemporaryHP.png) shows temporary HP. The eight gold lights show how much remains. Select the pawn for the exact amount, source and duration. Depletion breaks the bubble with a sound and a short message.

Each pawn has one pool. A larger grant replaces the **remaining** amount and its duration. A smaller or equal grant leaves both unchanged. For example, if 6 of 16 points remain, a new grant of 8 leaves 8. When it breaks, the old 6 never return.

| Source | Temporary HP | Duration |
| --- | --- | --- |
| False Life | 16 | 30 seconds. Automatic casting waits for an empty pool. |
| Steps of the Fey | 8 after Misty Step | 30 seconds |
| Celestial Resilience | Warlock level after a ranked Warlock spell | 30 seconds |
| Dark One’s Blessing | Warlock level plus Charisma modifier, minimum bonus 1 | 30 seconds |
| Inspiring Leader | Character level plus the higher Wisdom or Charisma modifier, minimum total 1 | 30 seconds |
| Mantle of Inspiration | Twice the Bard’s Inspiration die size | 6 seconds |
| Vitality of the Tree | 12 plus twice Barbarian level for the user, half for adjacent allies | Until Rage ends for the user, 6 seconds for allies |

Bastion of Law, the draconic ward, Arcane Ward and an active Shield spell absorb eligible hits before temporary HP. Projected Ward draws on the protecting wizard’s Arcane Ward. Death Ward, magical armor, resistances and transformation vitality retain their own rules.

## Combat conditions

[See the combat markers in game](../Screenshots/Conditions.png). Select a pawn to see remaining time on the inspection panel. These effects work on ordinary raiders and wildlife as well as classed pawns.

| Condition | What happens in combat |
| --- | --- |
| Frightened | The pawn flees its source or waits if it cannot escape. Intimidating Presence lasts 3 seconds and Abjure Foes lasts 5. |
| Charmed | The pawn stops fighting and waits for 2 seconds. Beguiling Magic and Mantle of Majesty cannot change allegiance or overwrite an existing mental break. |
| Restrained | The pawn cannot walk. Attacks still work at −4 melee and shooting accuracy rating. Dexterity saves have disadvantage. Nature’s Wrath and Branches of the Tree apply this effect. |
| Prone | Trip, Topple and Battering Roots interrupt aim and briefly stop movement. The −4 accuracy penalty is shared with restraint. This represents lost footing without downing the pawn. |
| Grappled | A Grappler’s unarmed hit holds a target for up to 3 seconds. Separation, losing consciousness or equipping a weapon breaks the grip. |

A shorter overlapping control cannot end a longer one. Advantage and disadvantage cancel. Mindless Rage protects against fear and charm. Aura of Courage prevents fear and Aura of Devotion prevents charm. A drafted Fey Wanderer with Beguiling Twist enabled can use a reaction when a nearby creature saves against fear or charm. The closest eligible second foe must save against fear. This reaction respects the automation pause and cannot trigger another Twist.

Sneak Attack checks for disabled, distracted or idle targets and adjacent combat-capable allies. Truesight dispels Nature’s Veil as well as revealing native invisibility. Other mods’ custom states need explicit support. Let active effects expire before removing the mod from a save.

## Weapon Mastery and Barbarian paths

Open **Martial → Weapon Mastery** on a Fighter, Barbarian, Paladin, Ranger or Rogue. Choose Slow, Topple, Push, Vex or Off. The choice applies to melee and ranged weapons and shares one six-second cooldown across classes. Slow is the default. You can change weapons without changing the effect.

Barbarians can wear clothes, helmets and shield belts while using Unarmored Defense. Torso gear in RimWorld’s armor category disables it. At level 9 choose a Brutal Strike effect in Martial and enable Reckless Attack to use it. At level 13 the list expands. At level 17 a second choice lets you combine effects. Primal Champion adds four Strength and Constitution at level 20. Unspent points still use the normal pre-bonus limit.

- Berserkers can switch Retaliation and Intimidating Presence on or off.
- Wild Hearts can change both animal spirits between Rages. Their level choices set the initial spirits.
- World Tree Barbarians grant temporary HP to themselves and adjacent allies when Rage begins. Branches pulls foes and Travel Along the Tree moves the Barbarian.
- Zealots have a personal healing pool, a party buff and divine attacks. Fanatical Focus and Rage of the Gods are in Reactions.

Relentless Rage attempts to heal fresh wounds after a Barbarian is downed. A successful save cannot undo death, restore a limb or guarantee the pawn can stand. Auto pause suspends this reaction.

## Psionic combat

Psi Warrior and Soulknife share a resource. With Royalty, eligible colonists gain a level-one psylink if they lack one. Existing psylinks keep their level. Native neural heat, gain modifiers and cooling apply. Without a native tracker, each pawn has twice their proficiency bonus in shared psionic dice. Each spent die returns separately after six colony hours once recovery requirements are met. Psychically deaf pawns cannot use these attacks or reactions.

| Ability | Trigger | Base cost |
| --- | --- | --- |
| Protective Field · Fighter 3 | Block a physical hit against yourself or one ally in sight within 10 cells, increasing to 20 at Fighter 15. One field can protect each hit. | 8 heat or 1 die |
| Psionic Strike · Fighter 3 | Add force damage to a damaging weapon hit within 12 cells. | 6 heat or 1 die |
| Guarded Mind · Fighter 10 | Halve incoming psychic damage. | Passive |
| Bulwark of Force · Fighter 15 | Place a one-way shield on visible ground within 20 cells. It lasts 12 seconds and recharges in 30 seconds. | 24 heat or 1 die |
| Psychic Blades · Rogue 3 | Add psychic damage to empty-handed melee hits up to once per second. Toggle in Martial. | Free |
| Rend Mind · Rogue 17 | A damaging psychic blade forces an Intelligence save against a three-second stun. | 12 heat or 1 die |

Select the field in **Reactions** or an attack in **Martial** to watch for the next qualifying hit for six seconds. A missed opportunity costs nothing. Right-click to automate or reserve the last use. Field thresholds are 24, 14 and 8 incoming damage. Attack thresholds are 70%, 35% and any remaining health. Pausing automation retains the settings.

## Healing and condition removal

- **Life Cleric** gains Blessed Healer at 6. Healing another creature’s wounds with a ranked spell heals your own injuries by 2 plus the base spell rank, once per cast. At 17, Supreme Healing adds twice the base rank to direct healing for each recipient.
- **Paladin** gains Restoring Touch at 14. Use the Martial tray to spend five Lay on Hands points on yourself or an adjacent ally. It ends one magical effect, checking fear or charm first, then blindness, then deafness. Purify remains available separately.
- **Mercy Monk** gains Physician’s Touch at 6. Hand of Healing can treat an ally even without wounds. It clears magical blindness first, then deafness, then the usual antidote effects. Hand of Harm halves the next attack within six seconds unless the target is immune to poison.

These changes follow existing class levels. Previously spent resources keep their recovery timers. An ongoing area effect can reapply a condition after treatment.

## Area protection

**Bulwark of Force** appears under Martial. Place the blue shield over a firing position. Like a low-shield pack, it intercepts incoming direct projectiles from either side. Keep allied shooters inside its roughly five-cell radius. Anyone inside can fire out, including an enemy who rushes through. Mortar shells, melee attacks and effects that bypass projectile travel still work. Automatic use centers the shield on the Fighter when three, two or one visible ranged enemies are outside the shield within 30 cells, depending on sensitivity.

**Nature’s Sanctuary** appears under Martial at Land Druid 14. Spend one Wild Shape to shelter an area within 12 cells. For 30 seconds, allies within four cells of the center take half piercing damage and share Nature’s Ward. Walls block the effect. Leaving the area ends protection immediately. Multiple groves grant the same resistance once. Automatic use centers the grove on the Druid. Land’s Aid remains a separate heal.

| Biome | Additional resistance |
| --- | --- |
| Ice, tundra or boreal | Cold |
| Desert or arid | Fire |
| Swamp or tropical | Acid |
| Other | Lightning |

## Hostile adventurers

**Core 0.5.0 preview.** Full casters cost more raid points and take roughly one in three specialist slots. Enemy support casters can heal without a visible foe. Eligible Clerics and Druids can spend a spell slot and 300 carried silver on **Revivify**. They use their own supplies.

Scout with **Know Your Enemy**, **Clairvoyance**, **Arcane Eye**, **Scrying** or **Legend Lore**, then select the target → **Attributes → Class details** to inspect subclasses, feats and prepared spells.

**Psychic damage** builds up as brain trauma. At 100% it can knock a pawn unconscious. The trauma fades naturally. Check the Health tab after a psychic attack.

Under **World rules → World & creatures**, choose the share of eligible raiders who gain classes. The default is **1 in 5**. You can also choose Off, 1 in 10 or Half. Small attacks below 400 adjusted points, quest raids and age-restricted groups are exempt. The standard raid letter identifies the strongest specialist and lists the other classes.

At the default level setting, the leader can match the highest level among free classed adult colonists present on the map. The other adventurers can reach the rounded average of the top three, or all classed adults if fewer are present. For example, levels 16, 9 and 5 allow a level 16 leader and companions up to level 10. At this setting, a colony with no eligible classed adults faces level 1 specialists. RimWorld’s raid budget can reduce either levels or numbers. An elite group may bring fewer ordinary troops.

The party draws from four roles, rotating through classes and matching equipment and skills. Raiders keep their original faction, weapons and orders. From level 3, members of the same class cycle through different subclasses before repeating. All player subclasses except Beast Master are available to raiders. A companion needs its own raid cost and departure rules first.

| Role | Classes | Examples |
| --- | --- | --- |
| Front line | Barbarian, Monk, Paladin | Rage, Stunning Strike, healing by touch, protective auras |
| Support | Bard, Cleric, Druid | Inspiration, group healing, Holy Aura, battlefield control |
| Spellcasters | Sorcerer, Warlock, Wizard | Draconic defenses, weakening rays, Ice Storm |
| Skirmishers | Fighter, Ranger, Rogue | Action Surge, Hunter’s Mark, Cunning Action |

A Battle Master can parry a heavy blow, a War Cleric can guide an ally’s attack, and a Shadow Monk can close the gap. A foe who sees a spellcaster maintaining Hold Person on an ally can attack that caster to force concentration saves.

### Adjusting raid difficulty

The following **World & creatures** settings are independent. For example, keep matched opponents and cap their spells at rank 6 to exclude Power Word Kill.

| Setting | Choices | Effect |
| --- | --- | --- |
| Adventurer level relative to the party | 75%, **100%**, 125%, 150% | Scales the leader and party level targets before costs. The result stays within levels 1–20. Bestiary camps use the scaled party target. |
| Hostile ability activity | Measured, **Standard**, Aggressive | Changes how often enemies reconsider abilities and pause after a cast. Warmups, cooldowns and slots still apply. |
| Highest spell rank hostile adventurers may use | Cantrips only, 1–3, 1–6, **All ranks** | Limits preparation and checks the spell and slot again at release. The default permits rank 9, including Power Word Kill. |

Enemies spend ability points on their class priorities and prefer eligible leveled attacks over fallback cantrips. They keep their generated equipment. They recheck blast areas before release and cancel unsafe attacks. Spreading fire can still cause collateral damage. Hostile priests supply their own reusable holy symbol. They cannot spend colony silver. These settings do not limit player spellbooks or automatic casting.

Recruit a specialist to keep the build or open **Class features** to rebuild once before taking another level. Undraft them and let combat subside. Review each level in order and confirm at the end. Canceling leaves the original build intact. The rebuild preserves level, banked XP and base attributes.

See the [earlier combat tests](../Design/AdventurerBalance.md) for four-on-four fights and ten-pirate raids.

The **Bestiary** add-on adds wildlife, passing monsters, guarded treasure sites and caravan ambushes. Other mods still control their own creatures and events.
