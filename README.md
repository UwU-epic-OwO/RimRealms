# RimRealms – Dungeons & Drop Pods

[Watch The First Spark on YouTube](https://youtu.be/KJo929rToOY) · [Trailer credits](Design/Trailer/Credits.md)

RimWorld 1.7.5041. Load [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077), Core, [Vanilla Expanded Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=2023507013), then RimRealms. DLC remains optional. Enable **RimRealms – Dungeons & Drop Pods** in Mods, restart, then select a pawn on a map and open **Attributes**. The former RimDND package ID, internal assembly and save keys are unchanged. Replace any previous installation in place. Make a backup before testing on a long-running save.

Free, unofficial development project. Original contributions are licensed under [CC BY-NC-SA 4.0](LICENSE). See [rights and attribution](NOTICE.md) for the RimWorld and SRD terms.

## Optional mod support in Core

Keep the official add-ons optional. **Core** supplies shared rules and compatibility for supported content from other mods. **Ancestries** and **Bestiary** supply new creatures, genes, artwork and encounters. Upgrade an older Bestiary alongside Core because the Medieval Overhaul profiles have moved to Core.

* Joe’s xenotypes can use their supported lineage abilities without Ancestries. Ordinary baseliners retain their normal rules. Medieval Overhaul’s ancient troll and both mimic bodies receive spell classifications even without Bestiary.
* Facial Animation and Show Me Your Hands keep their normal human graphics. While a form or disguise replaces the pawn’s body, Core hides the original face and hands.
* Combat Extended support is experimental. Quick Toss uses CE ballistics, Precision Attack recognizes CE firearm verbs, and War Priest checks the magazine. CE retains control of ammunition. Champion uses CE’s melee critical roll. Mage Armor and physical spell penetration use CE’s steel plate ratings. [Test coverage and known gaps](Design/CoreReleaseChecks.md) are tracked separately.

See the [Core release checks](Design/CoreReleaseChecks.md) for test scope and limitations.

## Hostile adventurers

Under **World rules → World & creatures**, choose the share of eligible raiders who gain classes. The default is **1 in 5**. You can also choose Off, 1 in 10 or Half. Small attacks below 400 adjusted points, quest raids and age-restricted groups are exempt. The standard raid letter identifies the strongest specialist and lists the other classes.

The leader can match the highest level among classed adult colonists present on the map. The other adventurers can reach the rounded average of the top three, or all classed adults if fewer are present. For example, levels 16, 9 and 5 allow a level 16 leader and companions up to level 10. Unclassed colonies face level 1 specialists. RimWorld’s raid budget can reduce either levels or numbers. An elite group may bring fewer ordinary troops.

The party draws from four roles, rotating through classes and matching equipment and skills. Raiders keep their original faction, weapons and orders. From level 3, members of the same class cycle through different subclasses before repeating. All player subclasses except Beast Master are available to raiders. A companion needs its own raid cost and departure rules first.

| Role | Classes | Examples |
| --- | --- | --- |
| Front line | Barbarian, Monk, Paladin | Rage, Stunning Strike, healing by touch, protective auras |
| Support | Bard, Cleric, Druid | Inspiration, group healing, Holy Aura, battlefield control |
| Spellcasters | Sorcerer, Warlock, Wizard | Draconic defenses, weakening rays, Ice Storm |
| Skirmishers | Fighter, Ranger, Rogue | Action Surge, Hunter’s Mark, Cunning Action |

A Battle Master can parry a heavy blow, a War Cleric can guide an ally’s attack, and a Shadow Monk can close the gap. A foe who sees a spellcaster maintaining Hold Person on an ally can attack that caster to force concentration saves.

Enemy casters spend spell slots and observe each spell’s normal cooldown. After a successful cast they can switch spells after 1.5 seconds, with a six-second pause after Shatter or Ice Storm. Shatter and Ice Storm require at least two visible targets. If a friendly pawn, prisoner or bystander moves into the blast during casting, the caster cancels without spending a slot. Hostile priests supply their own reusable holy symbol for Bless and Holy Aura. They cannot spend colony silver, cast Power Word Kill or permanently take control of colonists.

Recruit a specialist to keep the build or open **Class features** to rebuild once before taking another level. Undraft them and let combat subside. Review each level in order and confirm at the end. Canceling leaves the original build intact. The rebuild preserves level, banked XP and base attributes.

See the [live combat tests](Design/AdventurerBalance.md) for four-on-four fights and ten-pirate raids.

The **Bestiary** add-on adds wildlife, passing monsters, guarded treasure sites and caravan ambushes. Other mods still control their own creatures and events.

## Combat reactions

Draft a classed colonist and open **Reactions**. Opportunity Attack uses the pawn’s normal melee attack when a visible enemy walks out of adjacency. It shares the six-second reaction timer. The fighter must be free to attack. Pause automation or disable the toggle to save your reaction.

* **Polearm Master** also reacts on entry with a melee weapon. **Sentinel** halts movement for two seconds on a damaging opportunity hit and catches enemies using Withdraw or Step of the Wind. Direct teleports do not provoke.
* **Shield Master** and **Protection** require a usable VEF off-hand shield or an equipped Combat Extended shield compatible with the current weapon. **Interception** also works with an equipped weapon. Shield belts, spell barriers and temporary HP never qualify.
* **Death Ward**, **Rage of the Gods** and **Undying Sentinel** check a combat wound after armor and storyteller protection, in that order. Earlier wounds remain. Death Ward also stops an instant Power Word Kill. Disease, bleeding out and direct kills from other mods bypass the injury check.
* **Searing Vengeance** heals up to 40 fresh injury points after you or an ally falls in combat within 12 cells. Self-recovery takes priority. RimWorld determines whether the patient can stand again.

## Beast Master companions

At Ranger level 3, choose **Beast Master** and open **Attributes → Companion** while undrafted. Search by species or name, then select **Bond**. Any eligible player animal on the map can be chosen, including animals supplied by other mods. The list puts the Ranger’s existing social bonds first. Releasing the Ranger bond preserves the animal, equipment, native training, job settings and social relationships.

[Companion sheet](Screenshots/PrimalCompanion.png) · [Choosing an animal](Screenshots/ChooseCompanion.png)

Alternatively, **Call spirit wolf** grants a permanent companion. The first call is free. The spirit uses the wolf body, hauls and can be drafted separately. It vanishes when downed or dismissed. Subsequent calls spend the lowest available shared spell slot once. No slot is held. A timed Summon Beast is separate. One Ranger can have one active companion, and two Rangers cannot claim the same companion.

- **Attack** and **Heel** in Martial issue orders to the animal. A manual order takes priority over Assist. Attack targets reachable hostile pawns and stops on downing.
- **Assist** follows a drafted Ranger and engages nearby threats or the Ranger’s hostile target. It works within 30 cells of the Ranger and respects global automation pause, separate drafting, queued orders and caravan duties. Outside combat the animal uses its own work and behavior rules.
- **Revive** appears for a fallen colony companion. Stand beside the fresh body and use the displayed shared slot. The original animal returns. Missing natural parts stay missing. The same anatomy checks used by resurrection protect implants and reject a body that cannot sustain life. If no body remains, choose another companion.
- **Travel** uses the normal caravan system. Take the companion with the Ranger or leave it at home. The bond persists across maps. Teleportation circles still exclude summoned passengers.

| Ranger level | Companion benefit |
| --- | --- |
| 3 | Gain 3% melee damage per Ranger level. Take 20% less attack damage within 12 cells of a ready Ranger. |
| 7 | Move 25% faster. The Ranger also gains animal training skill bonuses. |
| 11 | Halve melee recovery time. |
| 15 | Share self-cast Cure Wounds, Healing Word, Heal and Death Ward within 12 cells and line of sight. Toggle Share Spells in Martial. |

## Temporary HP and wards

A [green bubble](Screenshots/TemporaryHP.png) shows temporary HP. The eight gold lights show how much remains. Select the pawn for the exact amount, source and duration. Depletion breaks the bubble with a sound and a short message.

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

## Character controls

Open **Attributes** for a pawn's abilities and theme. Classed colonists get a larger sheet with in-place pages for class features, proficiencies, spells and all effects. When points are available, use + and − beside the scores on **Abilities**. Preview the effects, then apply one or more points. Unspent points carry over. Origins sits beneath the theme selector. The button beside the level crest opens the separate planner. The **Classes** command on the map opens the planner even between levels. **Level up** replaces it when enough XP is banked.

**Modify Memory** lets you select one temporary painful memory. On a secure prisoner, choose **Break unwavering loyalty** to make recruitment possible. Existing resistance stays intact. Separate casts can remove up to 8 resistance or recruit an eligible prisoner at zero. With Ideology you can remove up to 5 will from a prisoner or increase a slave’s suppression by 50 percentage points. The menu previews the change. Prisoners and slaves get a Wisdom save.

**Awaken** gives a tame animal a permanent voice and temperament. Select the animal to ask what it sees or toggle idle hauling and rescue. **Simulacrum** copies skills, enabled Sneak Attack and Radiant Strike, and eligible prepared single-target attacks through rank 3. Draft the copy to open **Echo spells**. Each cast spends its rank from six lifetime points. Cantrips are free.

**Domination and Magic Jar** add a **Direct** command to the caster. Choose movement, hold position, attack or hunt. Humanlike hosts can equip weapons and clothing. The host keeps its faction. Magic Jar leaves the caster helpless until the bond ends.

**Time Stop** suspends other spawned objects and creatures on the map for six seconds. Attacks and hostile spells resume time. World clocks, quests and map services continue. **Sequester** can suspend a bleeding ally. **Imprisonment** seals a foe. Release concentration to end either seal.

**Illusions** can distract enemies, impede pathfinding or reveal distant ground. Select a Magic Mouth rune to write a message and choose its trigger. **Jump**, **Fly** and **Spider Climb** give a drafted recipient a movement command. **Dragon’s Breath** adds a reusable cone attack that can hit allies.

**Counterspell** has three automatic threat presets. **Glyph of Warding** and **Symbol** can trigger on one enemy, a group or an enemy casting. You can store Magic Missile or Thunderwave for an additional rank 1 slot. **Contingency** can grant temporary HP or store Shield.

**Fabricate** works on a production bench with an active bill. Undraft the caster and target the bench. The caster collects ingredients, then completes one work phase immediately. Vanilla recipe unlocks, skill, quality, restrictions and storage apply. Interrupted work can resume on the same bill within a colony day. A loose stone chunk alone is no longer a valid target.

**Creation** produces permanent goods. Right-click to choose a higher slot for more materials, including steel at rank 6, chemfuel at 7, plasteel at 8 and uranium at 9. **Control Weather** offers choices appropriate to the biome and temperature, with dangerous weather listed separately. Target open sky to override that map’s weather for eight colony hours. The source of forced weather continues to run.

**Wish** can now grant goods, youth, knowledge or a legendary weapon. A newly generated hostile ancient appears 4–8 cells from the caster wielding the legendary weapon. Ordinary item wishes support eligible tradeable vanilla and modded items up to Masterwork. Existing quest artifacts and their owners are untouched.

**Augury** reads the coming day. **Divination**, **Commune** and **Contact Other Plane** look a week ahead. The reading distinguishes scheduled attempts from possible storyteller windows. Select a point for the local reading, then use the lower left button to inspect it. Foresight warns of queued threats within its duration. See the [audit and design decisions](Design/SpellAudit.md).

The [spell catalog](Design/SpellCoverage.md) lists 362 spells by school and rank, including the colony-specific uses of Wish, Clone, Gate and other high-level magic. To narrow a large tray, filter the book and choose **Manage** to store or prepare the matching learned spells.

All spellcasting classes have a **Spellbook** in Attributes and at the top of Spells. For arcane casters, Fire Bolt, Mage Armor and Shield arrive prepared. New Scorching Ray and Haste unlocks appear with a plus sign. Click **Learn & prepare** once. Learn, prepare or store as many spells as you like while undrafted and between casts. Drafted pawns can still read the spellbook. Storing a spell hides its ranks and disables automation while preserving the policies. Existing saves keep all previously available spells prepared.

Each use of a short-rest resource returns after **six colony hours**. Long-rest resources take **24 hours**. Each use has its own timer and waits for the same recovery conditions as spell slots. Older saves use the first recorded spend time for charges in the old shared pool. New charges track time individually. Brief combat cooldowns run separately.

Warlocks have separate Pact slots and Mystic Arcana. Sorcerers can spend points on Font of Magic and Metamagic. Open **Martial** for class powers, **Spells** for prepared magic and **Reactions** for triggered defenses. See the [class guide](CLASS_GUIDE.md) for the full catalog and the [class implementation notes](Design/ClassCompletion.md) for current limitations and release checks. See the [design questions](Design/Decisions.md) or open [the questionnaire](Design/Questionnaire.html) locally.

Ordinary shared slots return **24 colony hours after casting**. Pact slots take six hours. For [long-term summons](#long-term-summons), the timer starts when the creature leaves. A slot spent at 9 AM comes back the next morning at 9 AM, even if another slot was spent at noon. A due slot waits for the caster to be awake, not downed, at least 50% conscious and in RimWorld’s Rested category. Pawns without a Rest need skip the fatigue check. Eligibility is checked about every six game minutes, including in caravans. Hover over the slot counts in the spellbook or tray for individual timers. Arcane Recovery restores the most recently spent slot of the highest eligible rank and has its own 24-hour timer. Old saves retain their existing refill deadline for previously spent slots.

[Character controls](Screenshots/CharacterHub.png) · [Spellbook](Screenshots/LiveSpellbook.png) · [Mage Armor, Shield and Haste](Screenshots/Magic.png)

## Saving throws

Open **Attributes → Saving throws** on a classed pawn to see its six bonuses and retry interval. **This pawn** includes rolls it made and rolls against its spells. **All** includes other creatures. The [roll history](Screenshots/SavingThrows.png) retains the latest 200 results in the colony save. RimRealms settings let you turn off floating results and recording independently. Pausing recording hides the existing history and leaves gameplay unchanged.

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

[**Hold Person**](Screenshots/HoldPerson.png) is a rank 2 enchantment available at Wizard or Cleric level 3. A humanlike foe that fails the save cannot move or act for up to 24 seconds while the caster concentrates. The caster can release it from the Spells tray.

Hold Person, Ray of Enfeeblement, Web, Grease and Black Tentacles allow repeat saves after a failure. The base interval is 6 seconds. Each positive Constitution or Wisdom modifier point shortens it by 0.25 seconds, down to 3 seconds. A pawn with Constitution 16 and Wisdom 14 retries after 4.75 seconds. Persistent areas check on their next pulse and keep successful results for that casting. Repeated damage alone never triggers another area save. Physical weapon accuracy and armor still use RimWorld’s rules.

## Casting and rituals

Open **Spells** on a drafted or undrafted caster. For a manual pawn or corpse order outside reach or line of sight, the pawn walks to a reachable casting position. Another order cancels the approach. The pawn checks the target again before starting and at release. Auto-casting never starts a chase.

* **V** requires at least 25% Talking. **S** requires at least 25% Manipulation. The lower required capacity sets casting speed, up to 150%. Healing Word, Mass Healing Word, Prayer of Healing, Misty Step and Dimension Door only require speech. Steel Wind Strike uses Manipulation alone and can be cast while silenced. At 50% Talking, a verbal spell takes twice as long. Losing a required capacity interrupts the cast.
* **M** uses reachable, permitted, unreserved colony stockpiles and shelves on the same map. One gold covers ten silver. Greater Restoration costs 100 silver, Revivify 300, Raise Dead 500, Resurrection 1,000 and True Resurrection 25,000. Successful casts consume those amounts. Bless and Holy Aura require reusable foci represented by 5 and 1,000 silver of stored value respectively. No currency is spent on them. Unpriced materials and copper are ignored.
* **Rituals** take ten seconds at normal capacity and spend no slot. Right-click Gentle Repose or Silence for their ritual versions. Left-click for a fast cast using a slot. Wizard 1 gets Unseen Servant as a ritual. One servant per caster fights fires, handles basic tasks, hauls and cleans indefinitely. It cannot fight or equip gear. Select it and choose Dismiss to release it.
* **Targets** for manual medical spells include eligible living creatures of any faction. Secondary healing targets and automatic triage remain in your faction. Healing can get an enemy back on their feet. Spare the Dying tends bleeding without closing wounds. Buffs and resurrection stay faction-restricted. Fire Bolt and Scorching Ray allow deliberate friendly fire. Targeted offensive prayers and necromancy require a hostile or explicitly attacked wild animal.

[Typed resistances and immunities](Design/TypedResistance.md) apply to matching damage. Resistance halves the hit once, even with overlapping sources. Immunity takes precedence.

## Area evocations

Choose a point on the map from **Spells**. The preview shows the cells the spell can reach. A red outline warns of direct hits on allies or neutral creatures. Position your caster before aiming. These five spells are manual, require speech and manipulation, and have individual six-second cooldowns. Right-click to use a higher slot for 4 more damage per rank.

| Spell | Rank | Area | Failed save | Successful save |
| --- | --- | --- | --- | --- |
| Thunderwave | 1 | 4-cell cone from caster | 16 thunder and push up to 2 cells | CON halves and prevents push |
| Shatter | 2 | 2.5-cell radius | 22 thunder | CON halves |
| Fireball | 3 | 4-cell radius | 34 fire | DEX halves |
| Lightning Bolt | 3 | Line to the chosen cell | 38 lightning | DEX halves |
| Ice Storm | 4 | 5-cell radius | 32 cold and 3 seconds of stagger | DEX halves and prevents stagger |

**Shatter** also deals twice its listed damage as blunt damage to each affected edifice, once per structure. **Fireball** can ignite the area even when every creature saves. Sculpt Spells at Evocation Wizard 6 protects same-faction pawns from the direct blast. It cannot protect buildings, neutral visitors or anyone caught in a spreading fire.

Wizards and Sorcerers learn all five. Bards learn Thunderwave and Shatter. Druids learn Thunderwave and Ice Storm. Light Clerics and Fiend Warlocks gain Fireball.

## Wizard conjuration

[Conjuration in the spellbook](Screenshots/Conjuration.png)

Combine School, Rank, Class and Action to narrow the book. Each menu shows choices that match the other filters. Shared spells appear under each applicable class, and optional rituals appear under both Regular and Ritual. Clear filters restores the full list. Each entry lists the casting time for the selected pawn, range, components, duration and cooldown. Look below the description for special rules and higher-rank effects. The combat tray keeps its slot rank controls.

| Wizard level | What becomes available |
| --- | --- |
| 1 | **Mage Hand** brings up to 5 kg from a visible stack within 12 cells. It leaves forbidden, reserved and burning items alone. **Find Familiar** consumes 10 silver in a slot-free ritual. One persistent spirit cat follows the Wizard and grants +10% Sight within five cells. It can coexist with **Unseen Servant**. **Grease** slows movement for 15 seconds. **Fog Cloud** creates a bank of ordinary blinding smoke that disperses naturally. |
| 3 | **Misty Step** jumps up to 12 cells in sight. **Web** slows movement by 90%. **Cloud of Daggers** deals 14 cutting damage on arrival and every second. Right-click to spend a higher slot for 7 more damage per rank. Use **Move Daggers** every two seconds to shift the cloud up to 12 cells without extending the spell or adding extra hits. |
| 5 | **Summon Fey** calls a draftable briar fox for 24 colony hours by default. It hauls and uses its flowering antlers to tend crops and cut plants with Plants 12. Each Wizard may maintain one. |
| 7 | **Dimension Door** travels up to 36 cells through walls to explored ground. You can bring an adjacent ally, even if downed. Both landing cells must remain clear until the spell resolves. **Black Tentacles** slows and crushes targets. **Summon Elemental** calls one draftable earth elemental for 24 colony hours by default. It mines designated rock and hauls cargo. Keep 400 silver or its equivalent in reachable storage as a reusable focus. |
| 9 | [**Teleportation Circle**](Screenshots/CircleBook.png) links your colony to a permanent faction base. **Cloudkill** inflicts toxic buildup on flesh and drifts away from the caster until obstructed. Toxic resistance reduces exposure. **Steel Wind Strike** hits up to five visible enemies for 32 cutting damage each and moves you to the empty cell you chose beside a foe. |
| 11 | [**Arcane Gate**](Screenshots/ArcaneGate.png) links your starting cell to a visible point up to 36 cells away for up to 60 seconds of concentration. Right-click an endpoint to walk through it with a carried item or rescued pawn. Use **Traverse Gate** in the spell tray to send yourself or an ally within 1.5 cells of either portal through for free. |
| 13 | **Teleport** offers local and world travel. Locally, choose any explored landing on the map. Travel alone or bring up to eight visible, drafted or downed allies within four cells. The menu lists the passengers, prioritizing downed allies and then the nearest. If someone becomes ineligible or the party cannot land together, the spell fails without spending the slot. |

Choose ground within range directly. These spells never walk the caster into a hazard. Teleports require an empty landing at release. Hazardous fields affect allies, animals and the caster. Walls block their pulses. You can concentrate on only one spell at a time. Starting another concentration effect ends the first. Use **End** in the tray to clear it early. Each caster can maintain one Grease slick independently.

### Travel between settlements

**Teleportation Circle** costs a rank 5 slot and 50 silver. Choose a permanent settlement of any faction, then place the [circle](Screenshots/TeleportationCircle.png) within six cells. Its [placement preview](Screenshots/CirclePlacement.png) shows the full 3×3 area in green or red. All nine cells must be clear of structures, construction plans, loose items, corpses, trees and fire. The center remains a single walkable building tile. The route is always accurate. Wilderness, temporary camps and quest sites cannot receive a circle. You can change the destination before sending.

Select **Load** to [assign passengers and supplies](Screenshots/LoadCircle.png) using the transport pod dialog. Wait for loading to finish and choose **Send**. The limit is 500 kg including passengers. Send at least one mobile colonist to lead a caravan. The Wizard may stay behind. Cargo alone goes into your receiving colony or can be given to a foreign base as a confirmed gift. Arriving with a party leaves you in control of whether to trade or attack.

An ordinary circle vanishes after one trip. **Bind circle** assigns a Wizard four colony hours of work and costs 500 silver. A bound circle remains as an arrival point. **Recharge** it for each subsequent departure with a rank 5 slot and 50 silver. **Unload** releases passengers and supplies without using the passage.

### World Teleport

Choose **World teleport** and a passable tile on the same world layer. Place the gathering point near your Wizard and use **Load** to board the caster, up to eight companions including animals, and supplies. Watch **Caravan mass** in the loading dialog. The group's actual carrying capacity determines whether it can depart. **Cast Teleport** spends a rank 7 slot on successful departure. An existing caravan with a prepared Wizard can cast directly from the world map.

[Landing odds](Screenshots/TeleportOdds.png) appear while targeting and before confirmation. Own settlements and familiar tiles are guaranteed. Other settlements and quest sites start at 95%, wilderness at 80%. A miss moves the party to an empty passable tile within three tiles when one is available. Visits include earlier recorded settlement trades, successful landings and places where your caravan stops. Travel cannot cross between planetary layers.

## Wizard necromancy

[Death spellbook](Screenshots/Necromancy.png) · [Summoned worker](Screenshots/Servant.png)

Learn advanced spells in **Spellbook** and cast manually from **Spells**. Wizard and Cleric levels can both unlock the same Gentle Repose page.

| Wizard level | Spells |
|---|---|
| 1 | Chill Touch deals 8 necrotic damage at touch range and suppresses RimRealms wound healing for 6 seconds. False Life grants 16 temporary HP for 30 seconds. |
| 3 | Ray of Enfeeblement halves an enemy’s direct melee damage for up to 12 seconds on a failed Constitution save. Gentle Repose protects a body for ten colony days. |
| 5 | Animate Dead binds a mobile servant for one colony day by default. Vampiric Touch deals 24 necrotic damage and heals recoverable wounds for half the damage dealt. |
| 7 | Blight deals 44 necrotic damage to a flesh target within 18 cells. |

**Animate Dead** takes three seconds at touch range. Choose an exposed humanlike corpse or skeleton. The body remains where it is, with all implants and apparel intact. It still decays and normal corpse reactions still apply to it. A separate thrall appears for one colony day by default. It shares the [servant work priorities](Design/SummonWork.md), including firefighting and basic tasks. Draft it to fight, select **Equip gear** to give it a weapon or clothing from the ground, or use **Dismiss** to end the binding. The spell also ends if the master dies or leaves the player faction, the body is destroyed or revived, or Gentle Repose is cast on it.

A thrall has no mood or hunger. With Anomaly inactive, it uses guest status under the Ancients internally to stay out of Core’s free-colonist count. It dissolves when defeated, leaving no new corpse, funeral obligation or colonist death. It drops its gear in place. Clean apparel stays clean and tainted gear stays tainted. Successful Cleric revival clears taint from apparel still worn by the returning pawn. Loose equipment is unaffected.

**Damage types** use existing RimWorld injuries where they fit. Radiant attacks use beam wounds and heat armor. Necrotic attacks bypass armor and cause nonbleeding wounds that can be tended and healed. The new damage type applies to Chill Touch, Vampiric Touch, Blight and Inflict Wounds.

## Cleric magic

[Cleric spellbook and resurrection tiers](Screenshots/ClericReturns.png) · [Inline ability points](Screenshots/SpendPoints.png)

At Cleric 1, select a pawn and open **Spells**. Use **Spare the Dying** to tend a bleeding wound without erasing the injury. **Healing Word** takes a quarter second from up to 18 cells away. **Cure Wounds** takes 1.5 seconds at touch range and heals four more damage. All three can target wounded enemies, neutrals and allies. The caster needs line of sight. Moving out of range or finishing treatment before release returns the reserved slot.

Healing uses natural injuries, starting with the worst. Add the Wisdom modifier and another 3 for Life Clerics to each listed healing amount, once per patient. Ordinary healing, automatic triage, stabilization and martial self-healing only consider naturally recoverable injury records on present, natural parts. They leave implants, missing parts, scars, diseases and other status effects alone. Heal and Mass Heal also have explicit curative effects, described below. Regenerate can also regrow one unoccupied limb or digit. The spell skips replacements and hidden missing parts under them. Remove an unwanted prosthesis through surgery before regrowing the limb.

| Cleric level | Spell | Effect |
|---|---|---|
| 1 | Spare the Dying | Free. Tend eligible bleeding injuries within 6 cells. |
| 1 | Sacred Flame | Free. Focused radiant beam damage within 24 cells, scaling at character levels 5, 11 and 17. |
| 1 | Healing Word / Cure Wounds | Heal 5 / 9 injury damage. |
| 1 | Bless | Three allies gain +3 shooting and melee ratings for 30 seconds. |
| 3 | Lesser Restoration | Touch to cure one eligible acute condition. |
| 3 | Protection from Poison | Clear food poisoning and toxic buildup, then halve remaining toxin exposure for one colony hour. |
| 3 | Gentle Repose | Pause natural decay and revival deadlines for ten colony days. |
| 5 | Mass Healing Word | Heal 7 damage each on up to six allies within 6 cells of the target. |
| 7 | Death Ward | Negate one external hit of at least 20 damage over six colony hours. |
| 9 | Mass Cure Wounds | Heal 16 each on up to six allies within 6 cells of the target. |
| 9 | Greater Restoration | Touch to remove one natural scar, chronic ailment, hypothermia or heatstroke. |
| 11 | Heal | Heal 40 damage on one ally and clear blood loss and eligible acute conditions. |
| 13 | Regenerate | Regrow one eligible limb or digit, heal 18 damage and heal one per second for 30 seconds. |
| 15 | Holy Aura | Allies within 9 cells of the target at release take half external damage for 30 seconds. |
| 17 | Power Word Heal | Close all eligible injuries on one creature, clear blood loss and end Power Word Stun. |
| 17 | Mass Heal | Heal 55 per eligible ally within 16 cells of the target and clear blood loss and eligible acute conditions. |

All cantrips and rank 1 spells arrive prepared. Learn later prayers in the spellbook. Each uses its own rank in the shared slot pool and has a six-second cooldown. Right-click Spare the Dying, Healing Word, Cure Wounds or Heal to enable triage. Cautious covers downed patients and those below 35% health. Balanced adds bleeding and health below 70%. Eager includes any eligible injury. Sacred Flame also supports Auto against engaged enemies and ordered wildlife. Group spells, wards, restoration and regeneration are manual.

### Treating conditions

Use **Spells** and choose a restoration spell. Hover over the patient to preview the treatment. Press **Tab** to cycle if several conditions qualify, then click to cast. Each cast treats the chosen condition only. If the condition resolves during the warmup, the spell releases its reservation.

* **Lesser Restoration** covers Core wound infection, flu, plague, malaria, sleeping sickness, gut worms, muscle parasites, lung rot, food poisoning, toxic buildup, blindness and hearing loss. It includes animal flu and plague. It cannot replace a missing sense organ.
* **Heal** and **Mass Heal** clear those conditions and restore lost blood. Auto triage still requires an injury, so use manual casting for an otherwise unwounded patient. Treat a serious bleed first to prevent more blood loss.
* **Greater Restoration** covers one permanent natural injury, bad back, frailty, cataract, dementia, Alzheimer’s, asthma, heart artery blockage, carcinoma, hypothermia or heatstroke. Biological age stays the same. A condition can develop again, especially in continued heat or cold.
* **Protection from Poison** applies to vanilla toxic resistance. It stacks with equipment by halving remaining exposure and leaves fallout on the map. The spell does not remove unrelated mod effects.

These are RimWorld adaptations. Disease treatment follows the [2014 Basic Rules](https://www.dndbeyond.com/sources/dnd/basic-rules-2014/spells). The poison, sensory and preservation effects draw on the [2024 spell descriptions](https://www.dndbeyond.com/sources/dnd/br-2024/spell-descriptions). The blood-loss, temperature, scar and chronic-condition rules are specific to this mod. Only recognized Core conditions receive these cures.

### Bringing allies back

Select **Spellbook → Death** to compare the four tiers. Cast manually from **Spells** on an exposed same-faction corpse in sight. Bodies in graves or being carried must be placed on the map first. These prayers spend a shared spell slot. They require no serum. A failed eligibility check at release refunds the reservation.

**Gentle Repose** is a rank 2 touch spell in **Death**. A fresh or rotting corpse stays at its current decay level for ten colony days. Time spent preserved does not count toward any revival deadline. Recasting refreshes the duration. Refrigeration alone still counts against the deadline. Preservation never reverses existing decay or resets an expired window. Check the corpse inspector for remaining time and effective age. Gentle Repose blocks Animate Dead, dismisses an existing servant and protects against Anomaly deadlife dust. A ward applied during the three-second cast cancels animation without spending the slot. Voluntary resurrection remains available. Other mods that bypass the vanilla shambler check may still reanimate the body.

| Spell | Cleric level | Cast | Eligible body |
|---|---|---|---|
| Revivify | 5 | 1.5 s | Fresh, dead for at most 60 seconds of simulation time. Range 6 cells. |
| Raise Dead | 9 | 4 s | Fresh, at most 10 colony days old. Touch. |
| Resurrection | 13 | 6 s | Fresh or rotting, at most 60 colony days old. Touch. |
| True Resurrection | 17 | 8 s | Any age, including a skeleton. Touch. |

The first two require viable organs and preserve amputations. The last two can rebuild missing natural parts including a lost brain. All tiers keep installed replacements. The game handles resurrection, including its normal resolution of lethal conditions and effects specifically marked for removal on resurrection. Third-party resurrection callbacks can change that behavior. A destroyed corpse cannot be targeted.

### Battle and colony prayers

The book groups spells under **All**, **Support**, **Combat** and **Death**. Each domain gets one exclusive spell alongside the 29 common Cleric spells. Additional prayers are manual.

| Cleric level | Spell | Effect |
|---|---|---|
| 1 | Guidance | Touch a worker for +25% global work speed for one colony hour. |
| 1 | Guiding Bolt | 18 radiant beam damage. The next direct hit within 10 seconds deals 50% extra. |
| 1 | Inflict Wounds | 28 necrotic damage at touch range, bypassing armor. |
| 3 | Hold Person | A humanlike foe makes a Wisdom save against paralysis. Concentration, up to 24 seconds. |
| 3 | Silence | Interrupt nearby enemy RimRealms casts and prevent new casts for 12 seconds. |
| 3, Life | Prayer of Healing | Heal 11 plus Wisdom modifier and Life bonus on up to six allies. |
| 3, Light | Scorching Light | 22 radiant beam damage in a three-cell radius. |
| 3, Trickery | Mirror Image | Three images each intercept one direct hit. Lasts 20 seconds. |
| 3, War | Spiritual Weapon | Strike the nearest enemy within eight cells each second for ten seconds. |
| 5 | Spirit Guardians | Burn nearby enemies for 5 damage per second for ten seconds. |
| 5 | Create Food and Water | Place three ordinary simple meals near the caster. |
| 9 | Flame Strike | 36 burn damage in a four-cell radius. |
| 11 | Blade Barrier | A moving barrier cuts nearby enemies for 12 damage per second for ten seconds. |
| 15 | Sunburst | 54 radiant beam damage and three seconds of stun in an eight-cell radius. |

## Combat trays

### Summoned allies

Each caster can call one of each spirit. The focus must be in reachable storage and stays there after casting. Select an active spell again to locate the spirit. Draft it for battle or leave it to work. Humanoid spirits can equip gear and drop it on departure.

| Spell | Rank | Main classes | Focus in silver | Colony role |
| --- | --- | --- | ---: | --- |
| Summon Beast | 2 | Druid, Ranger | 200 | A swift wolf hauls supplies and fights with its fangs. |
| Summon Construct | 4 | Wizard | 400 | A brass sentinel intercepts attacks and hauls with its hammer arms. |
| Summon Aberration | 4 | Warlock, Wizard | 400 | A scholar researches with Intellectual 16. |
| Summon Celestial | 5 | Cleric, Paladin | 500 | A winged lion mends nearby allies and fights with teeth and claws. |
| Summon Fiend | 6 | Warlock, Wizard | 600 | A hellhound fights home-area fires and carries supplies in its jaws. |

### Spirit powers

![Briar fox, hellhound, celestial lion, brass sentinel, earth elemental and skywyrm](Screenshots/SpiritBodies.png)

[All four directions](Screenshots/SpiritDirections.png) · [The same summons after part loss](Screenshots/SpiritLoss.png)

Select a spirit to toggle its automatic power. Its inspection panel shows the remaining cooldown. Healing Light recovers in 12 seconds. The other powers recover in 6 seconds.

| Spirit | Power | Effect |
| --- | --- | --- |
| Wolf | Pack tactics | A melee hit stuns for 1.5 seconds when another ally is adjacent to the target. |
| Guardian | Interpose | Block up to 24 damage from a hostile pawn's hit of at least 10 against an adjacent ally. |
| Watcher | Mind lash | A hit deals 12 extra psychic damage. A failed DC 15 Wisdom save stuns for 2 seconds. |
| Seraph | Healing light | Mend up to 10 fresh injury points on a visible ally within 6 cells, prioritizing downed allies. |
| Fiend | Hellfire claws | A melee hit deals 14 extra fire damage without starting a fire. |
| Earth elemental | Stone fist | Stun a foe for 2 seconds on a melee hit. |
| Fey | Briar sting | A hit deals 10 extra piercing damage. |
| Skywyrm | Dragon breath | While drafted, breathe a 9-cell cone at the nearest visible foe every 6 seconds, dealing 24 fire damage to each enemy caught in it. |

### Playable ancestries

**RimRealms – Ancestries** is an optional Biotech add-on. Install the [RimRealmsAncestors folder](Addons/RimRealmsAncestors) beside the main mod in the game's Mods directory and enable it after RimRealms. Select a xenotype marked **(RimRealms)** while choosing starting colonists. Keep the module enabled for saves using it. Humans use the standard **Baseliner** option.

![RimRealms ancestry portraits](Screenshots/Ancestries.png)

[View the same ten pawns from the side](Screenshots/AncestriesEast.png)

- **Aasimar** bear golden halos, see in darkness and resist radiant and necrotic attacks.
- **Dwarves** have broad frames, heavy brows, dark vision and partial toxin resistance.
- **Gnomes** are small, with pointed ears, delicate fingers, dark vision and reduced psychic sensitivity.
- **Goliaths** have stone markings, a towering build and strong defenses against cold and injury. Watch for overheating.
- **Halflings** are small and cheerful, with stomachs that resist food poisoning.
- **Orcs** have powerful builds, tusks and dark vision. Impacts cannot stagger them.

- **Dragonborn** inherit Fire Spew and ember scales. Both adapt to their chosen element. Protect them from the cold.
- **Tieflings** inherit ember scales, dark vision, horns and a dexterous tail.
- **Elves** have pointed ears, dark vision and reduced sleep needs. Their delicate bodies take more damage.

#### Lineages and abilities

Open **Attributes → Ancestry** to compare powers and commit to a lineage. Use **Creature details** on the same page for anatomy, genes and damage defenses. A single-ancestry pawn starts with a working default. You can confirm it or choose a different path once, while undrafted and out of combat. Commitment is permanent. Gaining a class is optional for starting powers. Later unlocks use total character level across all classes.

![Goliath lineage selection](Screenshots/LineageChoices.png)

| Ancestry | Choices and powers |
| --- | --- |
| Human | Choose Artisan, Scholar or Scout for work bonuses. Resourceful retries one failed save per day. |
| Dwarf | Dwarven Toughness reduces incoming damage. Stonecunning doubles mining speed and reveals nearby hidden threats. |
| Halfling | Luck rerolls a natural 1 on saves. Brave helps with fear. Nimbleness halves trap spring chance. |
| Orc | Adrenaline Rush grants speed and temporary protection. Relentless Endurance can mend fresh wounds on collapse. It cannot undo instant death. |
| Aasimar | Light and Healing Hands. At level 3, reveal Heavenly Wings, Inner Radiance or Necrotic Shroud. |
| Goliath | Choose Cloud, Fire, Frost, Hill, Stone or Storm. Large Form unlocks at level 5. |
| Dragonborn | Choose among ten dragon lineages and five damage types. Non-fire breath replaces the Fire Spew command. Flight unlocks at level 5. |
| Elf | High, Wood or Drow spell progression, charm save advantage and protection from magical sleep. The Low Sleep gene represents trance. |
| Gnome | Forest or Rock magic and advantage on Intelligence, Wisdom and Charisma saves. |
| Tiefling | Infernal, Abyssal or Chthonic magic, with fire, poison or necrotic resistance respectively when ember scales are active. |

Use the regular **Martial**, **Reactions** and **Spells** trays. Right-click supported powers to configure automatic use. Innate spells stay prepared and draw on their free casts before class slots. Most charges recover individually after 24 colony hours. Adrenaline Rush uses six hours. Recovery waits for the usual rest and consciousness checks.

A mixed family chooses **one** tradition from its recognized origins. Before that choice the child has inherited biology but no bonus tradition. A breath weapon still requires the active breath gene. A lineage can change the element of inherited ember scales but cannot grant absent scales. Recognition does not copy spells, defenses or abilities from either parent.

Core recognizes Joe’s xenotypes without Ancestries. Joe’s Wood Elf and Dark Elf use Wood and Drow magic respectively. Joe’s Dragonborn keep their provider’s own breath and defenses. Recognized dwarves and orcs use the corresponding RimRealms powers. Other xenotypes do not acquire a tradition through a similar name or an implanted gene.

Joe’s Loxodons gain 25% carrying capacity while their trunk gene is active. Keen Smell reveals hidden foes within 12 cells, or 16 for Tordune. Tabaxi can sprint at double speed for six seconds and recharge by standing still for six seconds. Shifters gain temporary HP and 25% shorter melee recovery for a minute. Joe’s original gene abilities remain available.

**Warforged and Undead** use the following rules in Core even without Ancestries.

| Interaction | Joe’s Warforged | Joe’s Undead |
| --- | --- | --- |
| Wounds | Ordinary healing magic or a crafter’s field repair | Negative Energy Flood mends up to 24 injury points on an ally and grants 48 temporary HP |
| Turn Undead | Unaffected | Hostile undead make a Wisdom save |
| Death | Standard resurrection rules, including Gentle Repose | Joe’s Returning Soul handles revival. RimRealms blocks resurrection, Clone and Gentle Repose |
| Animate Dead and Create Undead | Ineligible | Ineligible |

Select an undrafted Warforged and choose **Repair** to assign a crafter or allow automatic repairs under Crafting. Five steel mend up to 25 points of fresh injuries. Repairs leave missing limbs, prosthetics, scars, diseases and chronic conditions alone. These rules follow the pawn’s current body. A shared gene or hybrid family name alone never makes a pawn a construct or undead.

**Faction generation** is on by default. Under **World rules → World & creatures**, turn off **Include ancestries in factions** to stop new RimRealms arrivals. For ordinary adult pirates, outlanders and tribal pawns, each eligible Baseliner roll has a 20% chance of drawing from the new roster. Forced xenotypes, player selections and existing pawns are preserved. Other factions keep their own rules. Where Joe’s supplies an ancestry, RimRealms leaves its faction odds to Joe’s. Players can still select either version.

**Families** use Biotech's own gene inheritance, including its metabolic limits. Only one frame size is expressed at a time, even if a child inherits two competing genes. Height changes the appearance of the pawn and clothing without changing body-part health or hit chance. The sheet records recognized genetic origins at birth, so a child can carry both family names even if it inherits few of one parent’s traits. Implanted xenogenes do not count as inherited powers. Birth records are prospective and do not reconstruct older family trees.

The creature sheet distinguishes ancestry from current form. Powers and defenses belong to active genes. A hybrid can inherit the scales without the breath, and a new class never rewrites a colonist’s genes.

Core recognizes Joe’s DnD Xenotypes without requiring this add-on. With both installed you can choose either provider’s xenotypes. Recognition adds no duplicate powers or resistances. Unrecognized humanlike races keep their own bodies and game labels.

### Dragons and monster packs

RimRealms recognizes all 17 creatures in [Mooloh’s DnD Menagerie](https://steamcommunity.com/sharedfiles/filedetails/?id=2751849453) and 10 selected species in [Alpha Animals](https://steamcommunity.com/sharedfiles/filedetails/?id=1541721856). Both packs are optional. Select a creature and open **Creature** to see its type, source, innate abilities and defeat reward.

- **Dragons** include the faerie dragon, decay drake and Forsaken behemoth. Their own mods control breath, movement, defenses, taming and reproduction. The sheet shows wing health where the body actually has wings. The decay drake remains flightless. The frostbound behemoth is a separate arthropod.
- **Beast spells** follow creature type. A dragon can be trained normally but is ineligible for Animal Friendship, Awaken, Animal Messenger and ranger bonds. Previously awakened pets keep their voice. Unknown animals keep the usual Beast rules.
- **Growth** scales the power used for defeat XP by the average of the dragon’s health and melee life-stage factors, bounded from 10% to 200%. The pack’s raid costs stay unchanged. Colony animals award no defeat XP.
- **Visits** pause while a supported wild dragon is on the map. Enable **World & creatures → Allow visits alongside other wild dragons** for simultaneous visits. Tamed dragons never block visitors.
- **Other monsters** keep their own attacks, including beholder rays and rust monster corrosion. Steel and stone golems reject ordinary healing. The flesh golem can receive wound healing. Fungal husks count as undead.

[Dragons Descent](https://steamcommunity.com/sharedfiles/filedetails/?id=2026992161) has preliminary mappings for 11 dragons, the drake and the talbuk. The tested definitions are from its 1.6 release. Live compatibility on RimWorld 1.7 remains unverified.

## RimRealms – Bestiary

![Owlbear, winter wolf and basilisk](Screenshots/Bestiary.png)

Load [Bestiary](Addons/RimRealmsBestiary) after Core. Keep it enabled in saves with its animals or active quests.

| Creature | Where to look | What to watch for |
| --- | --- | --- |
| Owlbear | Forest wildlife | A powerful grapple can pin prey in place. |
| Winter wolf | Packs of two or three passing through cool regions | Its icy breath strikes enemies in a short cone. |
| Basilisk | Solitary visitors in deserts, swamps and tropical regions | Meeting its gaze can briefly immobilize a pawn. |

Passing monsters usually leave in a day or two. All three RimRealms species can be tamed. Train them to attack to use their powers in battle.

### Beyond the forest

![Troll, mimic, gelatinous cube, displacer beast and hydra](Screenshots/Dungeons.png)

| Creature | Where to look | How to fight it |
| --- | --- | --- |
| Troll | Woods, marshes and highlands | Fire and acid interrupt healing and limb regrowth for 10 seconds. |
| Mimic | Vaults | An old chest can spring to life. True Seeing reveals it at up to 16 cells. Shooting the chest wounds the mimic inside. |
| Gelatinous cube | Vaults | Break contact to escape digestion. A failed Dexterity save lets it hold you and corrode equipment for up to three seconds. Corrosion leaves at least one durability. |
| Displacer beast | Forest and jungle wildlife | It evades one direct hit every six seconds. Explosions and Truesight bypass displacement. |
| Hydra | Wetlands and tropical regions | Sever heads to reduce its bite attacks. Fire delays regrowth. Losing all five heads kills it. |

These abilities describe the RimRealms variants. Menagerie supplies its own displacer beast when available. Medieval Overhaul can supply its ancient troll and rustic chest mimic.

### Caravan expeditions

The **Lantern Vault** has torchlit galleries, a flanking route and a guarded strongroom. **The Broken Keep** has a breached curtain wall, an exposed courtyard and classed outlaws. These quests enter the pool from day 16 at 650 threat points. Both use single-level surface maps. Where rough terrain leaves no safe footprint, the guards and loot appear outdoors.

Guarded treasure quests give you 18 days to reach the site. Expect local monsters or a band of classed outlaws. Bring enough carrying capacity to take the loot home. Caravans can also run into hostile monsters on the trail.

Under **World rules**, toggle wildlife, visitors, quest sites and caravan encounters independently. **Auto** prefers supported alternatives such as D&D Menagerie’s owlbear and basilisk, with their original powers and ecology. Ambiguous matches are skipped. **RimRealms** forces our version for our encounters. **Off** excludes a species from future Bestiary encounters. These choices leave existing animals and other mods’ spawns alone.

### Wild skywyrms

Install **RimRealms – Bestiary** as a separate mod after Core to enable wild visits. From a checkout, use the folder [Addons/RimRealmsBestiary](Addons/RimRealmsBestiary). When upgrading, replace the old Core folder so no obsolete incident XML remains. Core retains the bodies and graphics for existing saves, tamed dragons and magic.

![Adult skywyrms from left to right — sapphire, frost, storm and venom. The lower row shows storm skywyrms at three ages.](Screenshots/ElementalSkywyrms.png)

From day 15, a lone adult can visit a surface colony when local conditions suit it and no active threats are present. Visits are at least 30 days apart. The skywyrm hunts for food and usually moves on after a day or two. Protect livestock and send a skilled handler. Each failed taming attempt carries a 15% chance of retaliation.

All four variants share one visit timer. Temperature and biome influence which can arrive. Modded biomes use temperature and any recognizable terrain names. Each dragon takes half damage from its own element.

| Variant | Favored habitats | Adult breath |
| --- | --- | --- |
| Sapphire | Desert, arid shrubland | 24 fire damage in a 9-cell cone |
| Frost | Tundra, ice, boreal forest | 24 cold damage in a 9-cell cone. Wounded targets slow for 2 seconds, adjusted by their stagger duration. |
| Storm | Temperate woodland | 24 lightning damage in a 12-cell line |
| Venom | Tropical forest and swamp | Up to 24% toxic buildup in a 9-cell cone, reduced by poison and toxic resistance |

Taming stops the migration. Skywyrms eat meat and eggs, bear live young and learn through RimWorld’s animal training system. They cost no spell slot. To stop future visits, turn off **Allow rare visits from wild skywyrms** under **World rules → World & creatures**. Existing animals stay.

| Age | What the dragon can do |
| --- | --- |
| Under 1 | A calf fights in melee. |
| 1 to 3 | A juvenile breathes at half strength over 6 cells (8 for storm). Train **Attack** to unlock the command and **Auto breath**. |
| 3 and up | Adult breath reaches full strength. Train **Guard** to unlock **Soar** for outdoor flights up to 15 cells. |

Auto breath follows the dragon’s current enemy. Breath only affects visible hostiles. Flight and breath each recharge in six seconds. Both wings need at least half health for flight. Breath requires the same of the jaw and breath sac.

### Riding dragons

[Giddy-Up 2 Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3674332861) is optional. Tame an adult skywyrm, teach it Attack, then use Giddy-Up’s mount order. All four elemental variants qualify under the default settings. The rider’s equipment, the mount’s condition and Giddy-Up settings still matter.

Select the rider to aim a breath or toggle **Auto breath**. The rider and dragon share one cooldown and one toggle. Automatic breath checks the rider’s target first. Breath ignores allies. Draft the rider and choose **Soar** to fly together up to 15 cells. The dragon needs Guard training, two functional wings and a clear outdoor route. Choose an empty landing spot outside Giddy-Up’s forbidden riding areas. If the destination becomes unsafe or the pair is interrupted, they stop on safe ground along the route. The rider’s own wing powers still require dismounting.

The Creature tab shows each skywyrm wing, the jaw and the breath sac. A wing below half health grounds the dragon. An injured jaw or breath sac below half health prevents breath. Healing above the threshold restores that ability. A grounded dragon can still carry a rider if Giddy-Up allows it.

Alpha Animals’ Forsaken behemoth is eligible under default mount settings. Its breath remains under Alpha Animals’ control. The decay drake and faerie dragon are excluded by Giddy-Up’s default settings. Menagerie’s faerie dragon gives euphoric haze to its master, even after losing a wing.

### Spirit horses and caravans

- **Faithful Steed** becomes a free summon at Paladin 5 with Giddy-Up enabled. It calls the same horse as Find Steed once per colony day, without spending a spell slot. You can keep one spirit horse until dismissed or lost. There is no extra rider speed or carrying bonus. Without Giddy-Up the paladin keeps the 24-hour movement and hauling effect.
- **Find Steed** summons a spirit horse with 210 kg of carrying capacity. **Phantom Steed** summons a faster, more fragile horse with 125 kg of capacity for 24 colony hours. Both arrive tame. Select a rider and right-click the horse to mount with Giddy-Up. Dismount before drafting the horse separately.
- Skywyrms and both horses contribute to vanilla caravan riding speed. Include the rider and mount in the same caravan to restore the pairing on arrival. Splitting them between caravans clears the old pairing when entering a map. If a phantom expires en route, its cargo transfers to the remaining caravan and can leave it overloaded.

### Summoned skywyrms

**Summon Dragon** calls a sapphire skywyrm. Each wing needs at least half health to **Soar** outdoors. Its breath sac and jaw power its breath. A healthy jaw also lets it haul. The skywyrm resists fire. Older draconic spirits keep their original anatomy until dismissed.

### Field repairs

Select an undrafted brass sentinel or earth elemental and choose **Repair**. Choose a crafter for one job, or enable automatic repairs for that summon. Automatic repairs use the colony’s **Crafting** work priority. The crafter collects the material and works beside the spirit. Higher Crafting shortens the job. Drafting the spirit interrupts repairs. Materials are consumed on completion.

| Body | Mend up to 25 injury points | Rebuild one missing part |
| --- | --- | --- |
| Brass sentinel | 5 steel | 1 industrial component |
| Earth elemental | 1 stone chunk | 1 stone chunk |

Missing parts take priority. Keep the required amount in one accessible stack. Automatic repairs are disabled by default. Once enabled, crafters can spend more materials until the body is whole. A destroyed or dismissed summon cannot be repaired.

New wolves use the vanilla wolf body and can haul without training. Dismiss and recast a wolf from an older save to get the new anatomy. New lions, briar foxes, hellhounds, brass sentinels, skywyrms and earth elementals fight without gear. Existing summons retain their former bodies until dismissed. Each specialist part needs at least half health. Inspect the Creature tab for current limits.

With Biotech, three optional genes share the spirits’ innate resistances. **Infernal blood** halves fire damage, **Celestial blood** halves radiant and necrotic damage, and **Far realm mind** halves psychic damage. Matching class defenses apply only once. Summoning works without Biotech. The genes are excluded from random gene sets.

### Long-term summons

In the [spellbook](Screenshots/LongTerm.png), select any of the five spells above, **Summon Fey**, **Summon Elemental** or **Animate Dead**. Click **Timed · 24 hours** and choose **Long-term**. You can also right-click the spell in the tray. Each caster remembers the setting separately for each spell. Changing it affects future casts.

Timed summons use normal recovery. A long-term summon keeps one actual slot occupied, even while the spell is unprepared. Hover over the slot summary to see which creature holds each slot. Dismissal or loss starts a full recovery period of 24 colony hours for a shared slot or Mystic Arcanum, or 6 for a Pact slot. Rest and consciousness checks still apply. Arcane Recovery and similar abilities cannot reclaim an occupied slot.

There is no daily recast or repeated material cost. Free class casts are available in timed mode. A long-term elemental still requires its reusable focus at casting. Gentle Repose, revival or destruction of the original body also ends a sustained undead binding. Find Familiar and Unseen Servant already last until dismissed or lost.

### Power words

- **Power Word Heal** (rank 9, Bard and Cleric) closes eligible injuries, clears blood loss and ends Power Word Stun. Scars, implants, missing limbs and unrelated conditions remain.
- **Power Word Stun** (rank 8, Bard, Sorcerer, Warlock and Wizard) stuns a foe for up to 24 seconds at 150 vitality or less, or 6 seconds above that. Constitution saves can end it early.
- **Power Word Kill** (rank 9) is manual and player-only. At 100 vitality or less it kills outright. Above that it deals 45 base necrotic damage. Death Ward can stop it. Aim to see the current outcome. [How vitality works](Design/Transformations.md#spells).

### Transformations

From Druid 2, choose **Martial → Wild Shape**. The [body picker](Screenshots/WildShape.png) shows each beast’s physical scores, base speed and vitality. [The character sheet](Screenshots/BearSheet.png) follows the current body. Origins keeps the original scores. **Revert** ends a voluntary transformation.

The spellbook includes Alter Self, Gaseous Form, Polymorph, Shapechange, True Polymorph and Power Word Kill. A form absorbs injuries until its vitality runs out. Excess damage carries over. The killing word checks the current body and can kill the original creature outright. [Full rules, limitations and adding creature profiles](Design/Transformations.md).

### Weapon Mastery and Barbarian paths

Open **Martial → Weapon Mastery** on a Fighter, Barbarian, Paladin, Ranger or Rogue. Choose Slow, Topple, Push, Vex or Off. The choice applies to melee and ranged weapons and shares one six-second cooldown across classes. Slow is the default. You can change weapons without changing the effect.

Barbarians can wear clothes, helmets and shield belts while using Unarmored Defense. Torso gear in RimWorld’s armor category disables it. At level 9 choose a Brutal Strike effect in Martial and enable Reckless Attack to use it. At level 13 the list expands. At level 17 a second choice lets you combine effects. Primal Champion adds four Strength and Constitution at level 20. Unspent points still use the normal pre-bonus limit.

- Berserkers can switch Retaliation and Intimidating Presence on or off.
- Wild Hearts can change both animal spirits between Rages. Their level choices set the initial spirits.
- World Tree Barbarians grant temporary HP to themselves and adjacent allies when Rage begins. Branches pulls foes and Travel Along the Tree moves the Barbarian.
- Zealots have a personal healing pool, a party buff and divine attacks. Fanatical Focus and Rage of the Gods are in Reactions.

Relentless Rage attempts to heal fresh wounds after a Barbarian is downed. A successful save cannot undo death, restore a limb or guarantee the pawn can stand. Auto pause suspends this reaction.

### Passives and combat orders

In **Martial**, click a passive to switch it on or off. Free effects such as Sneak Attack, Frenzy, Assassinate, Battle Magic, Beguiling Magic, Eldritch Strike, Share Spells and Radiant Strikes start on. Reckless Attack starts off because the extra 35% melee damage comes with 20% more incoming attack damage. The passive switches are independent of the Auto pause.

Radiant Strikes adds an 8-damage radiant hit after a damaging melee weapon attack. Paladin’s Smite spends a rank 1 slot for another 18 radiant damage. Its automation can wait for at least three, two or one available slot. Sneak Attack works with ranged and melee hits against a distracted or unsuspecting foe once every six seconds.

For Trance of Order, an automatic caster checks the required roll **before** rolling. Trance raises rolls below 10 to 10. Cautious triggers if a natural roll of 8–10 is needed, Balanced covers 5–10 and Eager covers 2–10. An already certain success or a required roll of 11 or higher leaves the charge intact. Reserving the last use keeps this single-use ability manual.

### Metamagic

Choose two techniques at Sorcerer 2. At level 7 you can combine both on a suitable spell. At level 10 you learn the remaining technique. Changing your selection outside combat preserves standing orders, but only known techniques can trigger.

[Right-click a spell in the Spells tray](Screenshots/Metamagic.png) from Sorcerer level 2. Pick **Next cast** for a manual order or **Always** for both manual and automatic casts of that spell. You can cast from the panel. To change automatic targeting, use its **Auto** button. Unavailable effects are skipped. Canceling a cast keeps the points and the one-shot request.

Each effect costs two sorcery points on release. Select one effect, or two from Sorcerer level 7. When short of points, the caster tries Twinned, Heightened and Quickened in that order. At level 20, Innate Sorcery waives the cost.

- **Twinned** adds the nearest eligible hostile to the first target, within the caster’s range and line of sight. Hold Person, Ray of Enfeeblement, Blight, Sacred Flame, Guiding Bolt and Inflict Wounds qualify. Both Hold Person targets share concentration and roll separate saves and retries. If the second target becomes invalid, only the first is affected and Twinned costs nothing.
- **Heightened** raises the save DC by 2, increasing to 4 at Sorcerer 17. It applies to spells with saving throws.
- **Quickened** doubles casting speed, increasing to triple speed at Sorcerer 10. Reactions, ritual casts and world travel use their usual timing.

The [development backlog](Design/Compatibility.md) tracks monster packs, ancestries, the bestiary, adventures and optional integrations.

### Combat trays

Select a classed colonist and open **Martial**, **Spells** or **Reactions** beside the draft command. Only available categories appear. **Details** expands the compact controls into a decorated panel with descriptions. Neither view pauses combat. With multiple pawns selected, click the name to switch the acting pawn.

- Left-click an ability to use it. Right-click to choose Off, Cautious, Balanced or Eager. Each menu explains the trigger. **Reserve last** protects the last charge or eligible slot from automatic use.
- Automation starts off per ability and requires a drafted pawn. The **Auto** command pauses or resumes all automatic actions without changing individual preferences. Manual orders stay available. Reactions never open a prompt.
- Action Surge and War Priest make an extra adjacent melee strike during recovery. Battle Masters choose their first maneuver during leveling and learn two more from Martial. Choices include Parry, Precision Attack, Quick Toss and Lunging Attack.
- Automatic fire considers engaged hostiles and wild animals under a direct player attack order. Casters stand still to cast and can begin a projectile during weapon recovery. Aiming and firing bursts take priority. Cautious, Balanced and Eager reach 8, 16 and 24 cells. Bystanders and structures can block automatic fire. Grass is allowed and can ignite.
- The first arcane spells are Fire Bolt, Mage Armor, Shield, Scorching Ray and self-targeted Haste. The spell tray shows shared slots by rank. Fire can hit allies and start fires. Automated attacks check the lane and target area again at release. Moving targets and spreading fire remain dangerous. Mage Armor protects the same body parts as normal steel plate for six colony hours. It has no damage limit or movement penalty. For each hit, compare the relevant armor rating with the best garment covering that part. If magic wins, only the spell rolls and apparel takes no wear. Otherwise the worn layers work normally. Helmets, shields and natural armor keep their usual roles.

[Quick spells](Screenshots/QuickSpells.png) · [Martial](Screenshots/MartialTray.png) · [Spell details](Screenshots/SpellTray.png) · [Shield settings](Screenshots/ReactionTray.png)

See the [weapon comparisons and feedback guide](Design/CombatFeedback.md) for damage values and how abilities signal a hit. See the [class guide](CLASS_GUIDE.md) for current mechanics. The [interactive prototype](Design/AbilityTray.html), [magic design](Design/Abilities.md) and [class conversions](Design/ClassActions.md) also cover planned content.

## Developer testing

Enable **Development mode** in RimWorld options. Select one or more classed colonists and press **DEV: Add XP**. Grant the missing XP for the next level or for level 20, choose a preset, or enter a positive whole number per pawn. Above-cap XP is discarded. Use the planner to choose classes and features. Give an unclassed pawn its free first level before granting XP.

## Class progression

Select a free humanlike colonist on a map and use **Choose class**. The first level is free. Choose training and any class-specific options. Confirm to keep the level permanently. Later levels default to the last class. Use **Change class** to multiclass. A new class gains its own training at rank 3.

- All twelve classes share a 20-level limit. Each class offers four subclasses at its own rank 3. See the [weapon comparisons and feedback guide](Design/CombatFeedback.md) for damage values and how abilities signal a hit. See the [class guide](CLASS_GUIDE.md) for individual benefits and decisions. Native skills, passions and origins stay intact.
- Click a named feature to inspect its effects. **Compare classes** shows independent ranks. Click future classes on the timeline to test a different route. Predictions do not spend XP.
- All learned proficiency bonuses grow together at character levels 5, 9, 13 and 17. Extra Attack divides melee and ranged cooldowns by the best unlocked multiplier. Multiple classes granting Extra Attack do not multiply it again.
- Choose a [free origin feat](Screenshots/OriginFeat.png) with your first class. Existing characters can claim it in **Class features**. A character receives only one across all classes.
- At ranks 4, 8, 12 and 16, plus Fighter 6 and 14 and Rogue 10, choose a feat or take two free ability points. Find feats by name, effect or score. If a feat grants a [restricted point](Screenshots/RestrictedFeat.png), choose an eligible score before committing. A fixed increase applies directly. At class rank 19 choose an epic boon.
- Open **Class features → [Feats, styles & retraining](Screenshots/Retraining.png)** to change training, styles, individual feature choices, feats and boons for free while undrafted and out of combat for 60 seconds. You can refund ordinary ASI points and reallocate them on the attribute sheet. Class ranks and subclasses stay fixed.
- Battle Medic tends one fresh injury using one carried dose allowed by the patient's care policy. Durable improves natural healing. Neither uses Hit Dice. No furniture or special rest job is required.
- See [all feat effects](CLASS_GUIDE.md#feats-and-epic-boons) and the [revisit list](Design/FeatReview.md) for adaptations awaiting further work.
- Every 250 ticks, qualifying work grants 20 XP up to 2,000 per day. Recent hostile combat grants 50 XP instead, without a daily limit. Defeat XP is also uncapped. Hover the level crest for daily totals and the latest split. The [advancement table](CLASS_GUIDE.md#experience) reaches level 20 at 355,000 XP. In developer mode use **DEV +level XP** for accelerated testing.
- Active powers appear as pawn commands. Wild Shape replaces the visible body, portrait, physical scores and attacks. [Transformation rules and available bodies](Design/Transformations.md). Most passive features translate directly into vanilla stat modifiers. [Hostile adventurers](#hostile-adventurers) can use class powers in eligible raids.

[First class](Screenshots/ChooseClass.png) · [Subclass](Screenshots/Subclass.png) · [Maneuver](Screenshots/Maneuver.png) · [Spend points](Screenshots/SpendPoints.png) · [Overview](Screenshots/ClassOverview.png) · [Level 20](Screenshots/Level20.png) · [Compare classes](Screenshots/ClassPaths.png)

## Base damage resistance

The overview combines Constitution and class levels into one resistance percentage. The planner previews how each class changes it. Armor, class features and temporary powers apply separately. RimWorld still handles injuries and body parts. See the [resistance guide](CLASS_GUIDE.md#base-damage-resistance).

## Proficiencies and expertise

Open **Attributes → Proficiencies** to review all eleven proficiencies, live bonuses and next tier. Each can be learned once. Total character level sets every tier, including new proficiencies. Rogue 1 and 6, Bard 2 and 9, and Ranger 9 can double one existing proficiency, including future increases. If every known proficiency is already expert, the opportunity passes without another bonus. A first-level Rogue can upgrade the training selected on the same level.

Older saves retain levels, banked full levels and fractional progress to the next level. Legacy duplicate training is replaced by the first unused option for that class where possible. Old expertise picks convert to the first eligible learned proficiency. Keep a backup before migrating.

[Proficiencies](Screenshots/Proficiencies.png) · [Expertise](Screenshots/Expertise.png) · [XP and Cassandra estimates](DESIGN.md#combat-xp-and-cassandra-classic)

## Combat conditions

[See the combat markers in game](Screenshots/Conditions.png). Select a pawn to see remaining time on the inspection panel. These effects work on ordinary raiders and wildlife as well as classed pawns.

| Condition | What happens in combat |
| --- | --- |
| Frightened | The pawn flees its source or waits if it cannot escape. Intimidating Presence lasts 3 seconds and Abjure Foes lasts 5. |
| Charmed | The pawn stops fighting and waits for 2 seconds. Beguiling Magic and Mantle of Majesty cannot change allegiance or overwrite an existing mental break. |
| Restrained | The pawn cannot walk. Attacks still work at −4 melee and shooting accuracy rating. Dexterity saves have disadvantage. Nature’s Wrath and Branches of the Tree apply this effect. |
| Prone | Trip, Topple and Battering Roots interrupt aim and briefly stop movement. The −4 accuracy penalty is shared with restraint. This represents lost footing without downing the pawn. |
| Grappled | A Grappler’s unarmed hit holds a target for up to 3 seconds. Separation, losing consciousness or equipping a weapon breaks the grip. |

A shorter overlapping control cannot end a longer one. Advantage and disadvantage cancel. Mindless Rage protects against fear and charm. Aura of Courage prevents fear and Aura of Devotion prevents charm. A drafted Fey Wanderer with Beguiling Twist enabled can use a reaction when a nearby creature saves against fear or charm. The closest eligible second foe must save against fear. This reaction respects the automation pause and cannot trigger another Twist.

Sneak Attack checks for disabled, distracted or idle targets and adjacent combat-capable allies. Truesight dispels Nature’s Veil as well as revealing native invisibility. Other mods’ custom states need explicit support. Let active effects expire before removing the mod from a save.

## Psionic combat

Psi Warrior and Soulknife share a resource. With Royalty, eligible colonists gain a level-one psylink if they lack one. Existing psylinks keep their level. Native neural heat, gain modifiers and cooling apply. Without a native tracker, each pawn has twice their proficiency bonus in shared psionic dice. Each spent die returns separately after six colony hours once recovery requirements are met. Psychically deaf pawns cannot use these attacks or reactions.

| Ability | Trigger | Base cost |
| --- | --- | --- |
| Protective Field · Fighter 3 | Block a physical hit against yourself or one ally in sight within 10 cells. One field can protect each hit. | 8 heat or 1 die |
| Psionic Strike · Fighter 3 | Add force damage to a damaging weapon hit within 12 cells. | 6 heat or 1 die |
| Guarded Mind · Fighter 10 | Halve incoming psychic damage. | Passive |
| Psychic Blades · Rogue 3 | Add psychic damage to empty-handed melee hits up to once per second. Toggle in Martial. | Free |
| Rend Mind · Rogue 17 | A damaging psychic blade forces an Intelligence save against a three-second stun. | 12 heat or 1 die |

Select the field in **Reactions** or an attack in **Martial** to watch for the next qualifying hit for six seconds. A missed opportunity costs nothing. Right-click to automate or reserve the last use. Field thresholds are 24, 14 and 8 incoming damage. Attack thresholds are 70%, 35% and any remaining health. Pausing automation retains the settings.

## Character progression

[Feat selection](Screenshots/FeatChoice.png) · [Epic boon](Screenshots/EpicBoon.png) · [Sorcerer powers](Screenshots/SorcererPowers.png)

## Starting scores and world rules

[Character selection](Screenshots/StartingScores.png) · [World rules](Screenshots/CreationRules.png) · [Reroll and swap](Screenshots/RollScores.png) · [Point buy](Screenshots/BuyScores.png) · [Point buy after landing](Screenshots/JoinScores.png) · [Reroll after landing](Screenshots/LandedRoll.png)

On **Create characters**, select a pawn. The six icons show their scores with backstory bonuses. Click an icon or **Ability scores** to edit. Choose two rows to swap their base values. **Roll new scores** generates another set, and **Roll again** repeats it when unlimited changes are allowed. The tabs keep separate drafts. **Apply scores** commits only the visible tab. Backstory bonuses, classes and earned improvements stay on their original abilities.

Open **RimRealms rules** on that page or **Options → Mod settings → RimRealms** to edit the same global rules. They apply across colonies. Changing generation updates unedited starting candidates and future rolls. Saved rolls and confirmed starting choices remain intact.

- **World rolls** default to 8–12 before backstories for all humanlike factions. The alternative rolls four six-sided dice separately for each ability and drops the lowest die. Animals normally vary by up to one point around their species template. You can also use world rolls for animal variation, centered on 10 or 12 respectively.
- **Starting pawn selection** defaults to Unlimited. **After joining the colony** defaults to Once. Either can be Locked. Locked starting candidates can still be inspected.
- **Once** gives each pawn one random alternative and one confirmed change. You can instead rearrange existing scores or use point buy. Cancel keeps the original scores and the same offered roll. Reloading a colony preserves that offer. A pawn leaving and returning keeps the same allowance.
- **Point buy** starts at 8 in each ability with 27 points by default. Each step through 13 costs one point, then 14 and 15 cost two each. The global budget ranges from 15 to 42. Unspent points do not carry over to level-ups.
- After landing or recruitment, open **Attributes → Edit base scores** while undrafted and out of combat. In Classes only mode, an unclassed pawn gets a separate command. Starting colonists and eligible colonists in older saves also get the joining allowance. It has no time limit. Neutral mode suspends editing.

## Attributes

- Select an ability to see the stat changes it contributes to. Shared effects show the combined adjustment from all relevant abilities. Hover a row for the source and formula. Accuracy ratings feed RimWorld's own probability curves. Percentage points (pp) modify a threshold directly.
- **Origins** shows the natural roll, background contributions capped at +3 per score, and spent ability points in a separate column. The background cap does not consume earned points. Adult backgrounds can be added later. An existing pawn gets an origin on first use. Scores are saved with the pawn.
- **All effects** lists the stats touched by the six abilities. Change shows the combined attribute adjustment before vanilla limits. Current shows the in-game value including other modifiers. Green means beneficial, red means detrimental. For example, less time between attacks is beneficial. Vanilla skills and passions remain on the Bio tab.
- Click an origin row to jump to its ability.
- **Options → Mod settings → RimRealms** offers Living world, Neutral (all 10s, retain class effects) and Classes only. The exclusion field accepts comma-separated race ThingDef names. Mode changes preserve origins.
- Choose a sheet theme in the same settings. **Moonrise** is the default. **Ember** uses a sunset citadel and bronze trim. **Classic** keeps RimWorld's plain dark panels. Change individual pawns from their sheet, overview, planner or spellbook. Default follows the global choice.
- Major effects improve at even scores. STR 14 and 15 both grant +28% melee damage, while STR 16 grants +48%. Minor effects such as carrying capacity improve at every point. Existing saves keep their rolled abilities and use the new effect schedules.

## Creatures and mod compatibility

Humanlike pawns use the same starting distribution regardless of faction. At startup, RimRealms reads the loaded race and backstory definitions, including those added by other mods. It builds a local lookup table without editing another mod's files. Hand-authored profiles take precedence.

- **Infer missing animal templates and backstory bonuses** defaults on. Missing animal profiles use adult size, health scale, movement speed, predation, trainability and petness. Non-animal races without a profile, including mechs, stay neutral. This works from ordinary pawn definitions. A mod that replaces the pawn or stat system may need a dedicated integration.
- Backstories without an authored profile favor their strongest positive skill gains. A story with no recognized positive skills gets a stable pair of +1 bonuses based on its definition name. Disabling inference uses only authored profiles for future generation. Existing rolled abilities and background bonuses persist. A saved animal with no profile can acquire one when inference is enabled.
- **Species baseline** is the default. A typical grizzly with Strength 19 already has the game's bear stats. Only the difference from 19 affects melee damage.
- **Normalize animal effects against the human score curve** computes the human-scale bonus and factors out the species' expected bonus. Factors are divided, and offsets are subtracted. For example, Strength 20 gives a bear about +16.3% melee damage under this option (2.00 ÷ 1.72), versus +28% under the default. At Strength 19 both give zero net change. Hover a stat for the breakdown. No race definitions or weapon values are rewritten.
- Per-race exclusions use ThingDef names. The interface uses English labels alongside localized vanilla names.

## In-game screenshots

![Strength and combined effects](Screenshots/Strength.png)

[Ember](Screenshots/Dexterity.png) · [Classic](Screenshots/Classic.png) · [Origins](Screenshots/Origins.png) · [All effects](Screenshots/AllEffects.png) · [Animal origins](Screenshots/Animal.png) · [Animal curve](Screenshots/AnimalCurve.png) · [Background and earned points](Screenshots/HeroOrigins.png)

The development build supports `-rimdndscreens` with a dedicated test profile containing an autostart colony. It pauses the simulation, selects a colonist, captures four PNGs and an optional animal sheet in the profile directory, then exits. This flag has no effect in the release build.

## Build and verify

Use PowerShell and a .NET SDK (8 or newer). Run `./Build.ps1` to compile the release DLL against the local game. Pass `-GameDir` for another install. Run `./Tests/Check.ps1` in a fresh PowerShell 7.6 process for the assembly and definition checks. Use a new process after rebuilding to avoid reusing the previously loaded DLL.

Deploy **About**, **Assemblies**, **Defs**, **Patches**, **Languages**, **Textures**, **LICENSE** and **NOTICE.md** under one RimRealms mod folder. Keep the project and test profiles outside the game's Mods directory. Build.ps1 accepts -WorkshopDir pointing at the Steam Workshop 294100 folder containing both required frameworks. See the [framework compatibility tests](Design/Frameworks.md). Run `./Tests/Progression.ps1` in a separate PowerShell process for XP, training, saves and all 48 subclasses and mixed builds.

`Build.ps1 -Smoke` writes a separate development DLL to Tests/Probe. The probe is for an isolated test profile only. With the explicit -rimdndprobe argument it opens the sheet, writes a test save and exits. Use `-rrlanding` separately with Core and RimRealms in a clean profile without an autostart save to generate a Crashlanded world, apply point buy and a rearranged roll on separate pawns, check their scores after the pods open, and spend both joining allowances. Adding `-rrpsi` exercises both psionic subclasses in the same disposable colony with or without Royalty. The test writes screenshots and `landing.txt` to the test profile and exits. For combat conditions, run the probe with `-rimdndclass -rrcontrol` on a disposable three-colonist test save, then load its ConditionCheck save with `-rimdndclass -rrcontrol -rimdndreload` to verify expiry and live firing. Include both Defs and Patches when installing. Never ship that DLL. See DESIGN.md for balancing assumptions and planned features.
