# Ancestries

[RimRealms](../README.md) / [All guides](README.md) · **[简体中文指南](Ancestries.zh-Hans.md)**

Optional content pack for Biotech. See the [Core compatibility guide](Compatibility.md) if you use an existing race mod.

[Playable ancestries](#playable-ancestries) · [Lineages and abilities](#lineages-and-abilities)

<a id="workshop-ancestries-in-core-development-branch"></a>

## Workshop ancestries in Core

Install a race mod with its own dependencies. Core recognizes the actual race definition on existing and newly generated pawns. You can play these eleven homebrew traditions without RimRealms Ancestries or Bestiary. The original mods handle their bodies, visuals, factions, reproduction and existing abilities.

| Provider | Colony trait | Martial power |
|---|---|---|
| [NewRatkinPlus](https://steamcommunity.com/sharedfiles/filedetails/?id=1578693166) | Warren Keeper speeds mining and plant work by 20%. | **Warren Run** gives 75% faster movement and 35% less incoming damage for 6 seconds. |
| [Milira Race](https://steamcommunity.com/sharedfiles/filedetails/?id=3256974620) | Celestial Scholar speeds research by 20%. | **Dawn Mantle** grants 8 temporary HP per proficiency point for 30 seconds. Only the higher temporary HP pool applies. Milian machines are excluded. |
| [Wolfein Race](https://steamcommunity.com/sharedfiles/filedetails/?id=3473140562) | Long Stride increases movement speed by 8%. | **Pack Howl** gives the caller and standing, visible allies of their faction within 8 cells 35% more melee damage for 12 seconds. Multiple howls refresh the effect. |
| [Kiiro Race](https://steamcommunity.com/sharedfiles/filedetails/?id=2988200143) | Green Paw speeds plant work by 20%. | **Cat’s Flurry** cuts melee cooldowns by 40% and stagger duration by 75% for 8 seconds. |
| [Rabbie the Moonrabbit](https://steamcommunity.com/sharedfiles/filedetails/?id=1837246563) | Arcology Builder speeds construction by 20%. | **Moonlit Volley** halves aim time and shortens ranged cooldowns by 30% for 10 seconds. Automatic use requires a ranged weapon and a visible enemy. |
| [Kurin HAR Edition](https://steamcommunity.com/sharedfiles/filedetails/?id=2326430787) | Silver Tongue raises negotiation ability by 20%. | **Foxfire Veil** reveals hidden enemies within 9 cells through walls and reduces incoming damage by 35% for 8 seconds. Automatic use waits for a hidden enemy. |
| [Bun Race](https://steamcommunity.com/sharedfiles/filedetails/?id=2108324996) | Trail Forager increases caravan foraging by 25%. | **Spring Step** doubles speed and reduces trap spring chance by 90% for 6 seconds. The automatic trigger requires movement. |
| [MoeLotl](https://steamcommunity.com/sharedfiles/filedetails/?id=3292351432) | Hardy Constitution speeds immunity gain by 15%. | **Second Spring** heals your own fresh injuries for up to 6 points per proficiency point. |
| [Miho](https://steamcommunity.com/sharedfiles/filedetails/?id=2816826107) | Gentle Hands raises medical tend quality by 15%. | **Spirit Balm** heals up to 4 points per proficiency point. It picks the ally with the worst single eligible wound within 6 cells and in sight. The caster and downed allies qualify. |
| [Revia HAR](https://steamcommunity.com/sharedfiles/filedetails/?id=2020041005) or [Revia Biotech](https://steamcommunity.com/sharedfiles/filedetails/?id=2893157989) | Hunting stealth increases by 20%. | **Blood Hunt** increases movement speed by 25% and reduces melee cooldown by 30% for 12 seconds. Automatic use looks for wounded enemies. |
| [Monolyn](https://steamcommunity.com/sharedfiles/filedetails/?id=3742031864) | Social impact increases by 20%. | **Guardian Lantern** lights the way for 12 seconds. On activation, you and visible members of your faction within 6 cells gain 5 temporary HP per proficiency point for 12 seconds. Only the strongest temporary HP pool applies. |

**Ratkin voices** · With [Squeaky Ratkin](https://steamcommunity.com/sharedfiles/filedetails/?id=3758115669), Warren Run requests a combat squeak when the dash starts. The voice mod controls playback. The dash works without it.

**Revia** · Choose one edition. Both list support through 1.6. Each passed a separate 1.7.5041 colony and reload check. Loading both together caused errors during world generation. Biotech recognition requires the original Revian xenotype.

鼠族安装 Squeaky Ratkin 后，发动「鼠巢疾奔」时可发出战斗叫声，播放规则由语音模组控制。血狐的 HAR 版和生物科技版请二选一，同时加载会导致世界生成出错。血狐可用「血猎」追击受伤的敌人，墨诺灵可点亮「守护灯笼」，为自己和附近友军提供临时生命值。

**MoeLotl and Miho on 1.7** · Both Workshop downloads still list 1.6. Core recognizes the original playable races when loaded. We tested with [Miho Fix](https://steamcommunity.com/sharedfiles/filedetails/?id=3763119008) after reproducing the RemoteRepairer implant error during pawn generation. Core skips stale MoeLotl vacsuit art references when the corresponding items are missing. Neither integration upgrades the underlying mod. Test your mod list on a copy of your colony.

Both healing powers have a 6-second cooldown. A cast spends a charge only if an injury heals. Automatic use waits for a single wound of severity 16 (Cautious), 10 (Balanced) or 5 (Eager). Neither ability removes implants or heals scars, disease or missing limbs.

Open **Attributes → Ancestry** to inspect your tradition. Use the **Martial** tray to activate a power or right-click to configure automatic use. Each power has uses equal to proficiency (minimum two). Each use recovers separately after 24 colony hours.

**中文说明**　安装相应种族及其前置后，核心模组会识别现有和新生成的角色，无需安装血脉或图鉴扩展。鼠族擅长采矿和种植，可用「鼠巢疾奔」脱险。米莉拉研究速度更快，可用「破晓护幕」保护自己。沃芬族跑得更快，可用「群狼长啸」强化附近友军的近战伤害。绮罗族擅长种植，用「猫之连击」缩短近战冷却。月兔擅长建造，用「月光齐射」加快瞄准和射击。魅狐擅长谈判，用「狐火护幕」识破隐形并减伤。兔族擅长远行觅食，用「轻盈跃步」快速通过陷阱区。萌螈用「回春」治疗自身新伤，美狐用「灵狐抚愈」治疗附近友军。两者的原模组仍标注支持到 1.6，建议美狐搭配上文的 Miho Fix。打开属性页查看血脉，在武技栏右键设置自动使用。

## Playable ancestries

**RimRealms – Ancestries** is an optional Biotech add-on. Install the [RimRealmsAncestors folder](../Addons/RimRealmsAncestors) beside the main mod in the game's Mods directory and enable it after RimRealms. Select a xenotype marked **(RimRealms)** while choosing starting colonists. Keep the module enabled for saves using it. Humans use the standard **Baseliner** option.

![RimRealms ancestry portraits](../Screenshots/Ancestries.png)

[View the same ten pawns from the side](../Screenshots/AncestriesEast.png)

- **Aasimar** bear golden halos, see in darkness and resist radiant and necrotic attacks.
- **Dwarves** have broad frames, heavy brows, dark vision and partial toxin resistance.
- **Gnomes** are small, with pointed ears, delicate fingers, dark vision and reduced psychic sensitivity.
- **Goliaths** have stone markings, a towering build and strong defenses against cold and injury. Watch for overheating.
- **Halflings** are small and cheerful, with stomachs that resist food poisoning.
- **Orcs** have powerful builds, tusks and dark vision. Impacts cannot stagger them.

- **Dragonborn** inherit Fire Spew and ember scales. Both adapt to their chosen element. Protect them from the cold.
- **Tieflings** inherit ember scales, dark vision, horns and a dexterous tail.
- **Elves** have pointed ears, dark vision and reduced sleep needs. Their delicate bodies take more damage.

## Faction generation

Open **World rules → World & creatures → Include ancestries in factions**. Each eligible new adult Baseliner has a 20% chance of an extra ancestry roll. This applies to ordinary pirate, outlander and tribal factions. A family gets one share regardless of how many variants it has.

| Source | What the extra roll can choose |
| --- | --- |
| Auto | RimRealms fills gaps and leaves families covered by supported mods to those mods. |
| RimRealms | Only the RimRealms version. |
| External | Only recognized external xenotypes. With no matching provider the family is omitted. |
| Both | The RimRealms version and recognized external xenotypes share one family slot. |
| Off | Skip this family. |

Starting choices, existing pawns, children and other mods’ own generation stay intact. Faction and ideology weights already assigned to a xenotype take precedence. Turning off the master switch preserves your family choices.

## Lineages and abilities

Open **Attributes → Ancestry** to compare powers and commit to a lineage. Use **Creature details** on the same page for anatomy, genes and damage defenses. A single-ancestry pawn starts with a working default. You can confirm it or choose a different path once, while undrafted and out of combat. Commitment is permanent. Gaining a class is optional for starting powers. Later unlocks use total character level across all classes.

Committing a native Elf, Tiefling or Dragonborn changes its colors. Drow have dusky skin and pale hair. Switch back to original colors at the bottom of the active lineage page. Hybrids and other providers keep their own palettes. Active ember scales extend heat tolerance by 15°C for fire Dragonborn or 10°C for Infernal Tieflings. Cold Dragonborn gain 20°C of cold tolerance.

Adult aging slows from biological age 18. One adult biological year takes 6 normal years for an Elf, 4 for a Gnome, 3.5 for a Dwarf, 1.75 for a Halfling or Aasimar and 1.25 for a Tiefling. Hybrid children average the two genetic parents. The native roster has neutral metabolism except for Orcs and Goliaths at −1. Hybrid metabolism depends on the inherited genes.

![Goliath lineage selection](../Screenshots/LineageChoices.png)

| Ancestry | Choices and powers |
| --- | --- |
| Human | Choose Artisan, Scholar or Scout for work bonuses. Resourceful retries one failed save per day. |
| Dwarf | Dwarven Toughness reduces incoming damage. Stonecunning doubles mining speed and reveals nearby hidden threats. |
| Halfling | Luck rerolls a natural 1 on saves. Brave helps with fear. Nimbleness halves trap spring chance. |
| Orc | Adrenaline Rush grants speed and temporary protection. Relentless Endurance can mend fresh wounds on collapse. It cannot undo instant death. |
| Aasimar | Light and Healing Hands. Toggle an inherited halo in the Martial tray for a moving 5-cell light that dims during invisibility. At level 3, reveal Heavenly Wings, Inner Radiance or Necrotic Shroud. |
| Goliath | Choose Cloud, Fire, Frost, Hill, Stone or Storm. Large Form unlocks at level 5. |
| Dragonborn | Choose among ten dragon lineages and five damage types. Red retains Biotech’s Fire Spew. Other native lineages use one matching breath in the Martial tray. Flight unlocks at level 5. |
| Elf | High, Wood or Drow spell progression, charm save advantage and protection from magical sleep. Trance doubles rest recovery. Low Sleep separately reduces how quickly rest drains. |
| Gnome | Forest or Rock magic and advantage on Intelligence, Wisdom and Charisma saves. Forest increases taming chance by 25%. Rock increases construction speed by 25%. |
| Tiefling | Infernal, Abyssal or Chthonic magic, with fire, poison or necrotic resistance respectively when ember scales are active. |

**Dragonborn breath** requires the active breath gene. Blue, Black, Silver and Brass breathe in a 12-cell line. Bronze, Copper, White, Green and Gold breathe in a 9-cell cone. Each foe caught in these lines and cones makes a Dexterity save against 8 + your proficiency bonus + your Constitution modifier. Success halves damage or poison buildup. Evasion applies. Red uses Biotech’s own Fire Spew rules. The line favors enemies in a corridor. The cone reaches groups spread across a room. Automatic targeting uses the same shape as a manual attack. Joe’s Dragonborn keep their own abilities.

Use the regular **Martial**, **Reactions** and **Spells** trays. Right-click supported powers to configure automatic use. Innate spells stay prepared and draw on their free casts before class slots. Most charges recover individually after 24 colony hours. Adrenaline Rush uses six hours. Recovery waits for the usual rest and consciousness checks.

Ancestry follows the genetic parents, including for surrogate and growth-vat births. If one parent is a RimRealms Elf and the other is a Wood Elf from Joe’s, the child has one Elf ancestry. A grandchild can inherit family ties to three or more ancestries.

Biotech normally excludes implanted genes from inheritance. If you use Better Gene Inheritance, its xenogene setting decides whether those genes can pass to children. Implanting a gene alone never changes a pawn’s family.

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
