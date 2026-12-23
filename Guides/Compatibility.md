# Mod compatibility

[RimRealms](../README.md) / [All guides](README.md)

Core includes the shared compatibility rules. The optional content packs are documented separately.

The former RimDND package ID, assembly and save keys are unchanged. Replace any previous installation in place. Back up the colony first.

[Optional mod support in Core](#optional-mod-support-in-core) · [Creatures and mod compatibility](#creatures-and-mod-compatibility) · [Dragons and monster packs](#dragons-and-monster-packs) · [Riding dragons](#riding-dragons)

## Compatibility FAQ

**Where do I download it?** [RimRealms Core on Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3860218979) · [GitHub releases](https://github.com/UwU-epic-OwO/RimRealms/releases). Core needs Harmony. Vanilla Expanded Framework (VEF) is optional starting with v0.3.2. Keep VEF if another mod requires it or your save uses its content. Load it before RimRealms when present. The official content packs are optional.

**Can I add RimRealms mid-save?** Yes. Back up the colony, enable [Core and its dependencies](../README.md#your-first-colony), then restart. Existing eligible pawns gain ability scores, which can change their stats even before you choose a class. Their skills, passions and backstories stay intact. Open **Attributes** on a colonist, save under a new name and reload to check your mod list. Keep the original backup for removal.

- Existing colonies use level-based damage resistance. Experimental body-part HP is a new-game choice. If your colony predates the extra combat and illness saving throws, enable **Also apply these saves to older colonies** in World rules along with the groups you want. Spell saves work independently.
- [Ancestries](Ancestries.md) needs Biotech. It leaves existing pawns alone and can introduce ancestries through new arrivals and children. [Bestiary](Bestiary.md) adds future wildlife and encounters without replacing existing animals. Keep each pack enabled once its content enters the save.

| Status | What to expect |
| --- | --- |
| Tested features | Mooloh’s DnD Menagerie (17 species), Alpha Animals (10 species), Joe’s DnD Xenotypes, Giddy-Up 2 Continued, Facial Animation and Show Me Your Hands. See the specific features below. |
| Experimental | Combat Extended handles its own projectiles, ammunition and melee criticals. Core contains the integration. Start with the default health model. |
| Partial | Medieval Overhaul has creature mappings. These do not cover every medieval mod or weapon. Load CE before Tasty Armory when using both. The High Medieval arming sword passed our equipment check, but that pack logged a separate headscarf patch error. |
| Unverified | Dragons Descent on 1.7, RPG成长系统, 边缘仙路, 华夏, 联合轻工, 长征文化, 边缘星际 and individual Vanilla Expanded modules unless explicitly listed. Other leveling systems may multiply work speed, damage or health bonuses. |

**Can I turn into a monster from another mod?** Yes. Search the form picker by creature or mod name. Wild Shape and Polymorph use beasts. Shapechange and True Polymorph also accept mapped monsters. Core can discover ordinary modded animals automatically. Enable **Limit modded forms to mapped creatures** to narrow the list. Search by power as well as species. Examples include the Forsaken Behemoth’s fire breath, the Displacer Beast’s Blur effect and the Faerie Dragon’s flight and euphoric haze. These powers come with Shapechange and True Polymorph. Individual forms receive selected abilities. 天慧龙 remains unverified. [How forms work](../Design/Transformations.md#modded-forms)

**Does this mod add AC or a second hit roll?** RimWorld handles weapon accuracy, cover and armor. RimRealms spells can call for a d20 save. A roll of 11 with +4 meets DC 15. Open the character sheet’s **Saving throws** page to see the roll. [Combat conversion details](Combat.md)

## 常见问题

**下载地址**　[核心模组创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3860218979) · [GitHub 离线包](https://github.com/UwU-epic-OwO/RimRealms/releases)。核心需要 Harmony。从 v0.3.2 起，VEF 为选装。其他模组或存档用到 VEF 时请保留，并排在 RimRealms 前。两个官方扩展均为选装。

**可以中途加入吗？** 可以。先备份存档，启用核心和前置模组，重启游戏。符合条件的小人会获得属性，即使没选职业也可能影响数值。技能、热情和背景保留。检查殖民者的「属性」，另存新档再读档确认。卸载时请恢复原备份。

- 旧档沿用等级减伤，实验性部位生命值只能在开局选择。早于战斗和疾病豁免功能的存档，可在世界规则中勾选「对旧存档也启用以上豁免」及所需分组。法术豁免独立生效。
- 族裔需要 Biotech，新来者和后代可能拥有新族裔。怪物图鉴会在后续加入野生生物和遭遇。两个扩展都不会替换已有小人或动物。存档用到扩展内容后请保持启用。

- **实测联动**　Mooloh’s DnD Menagerie（17 种）、Alpha Animals（10 种）、Joe’s DnD Xenotypes、Giddy-Up 2 Continued、Facial Animation、Show Me Your Hands。只装核心也能使用这些联动。
- **实验性兼容**　核心内置 CE 支持。弹药、弹道和近战暴击由 CE 处理。建议保留默认的等级减伤。
- **部分支持**　Medieval Overhaul 已适配远古巨魔和两种拟形怪的法术分类。其他中世纪模组需要逐个确认。原版拓展系列各模组仍须单独验证。
- **尚未验证**　Dragons Descent（1.7）、RPG成长系统、边缘仙路、华夏、联合轻工、长征文化、边缘星际。多个成长系统可能叠加伤害、工作速度和生命值。请附具体工坊链接或包 ID，方便复现。
- **能变天慧龙吗？**　暂未验证。识别物种、骑乘、变形和使用招牌技能是四件事。可变形态请以游戏内列表为准。
- **护甲、难度等级和豁免怎么算？**　武器命中、掩体和护甲沿用环世界机制。法术豁免掷一枚 20 面骰，加上修正值，达到难度等级就算成功。例如掷出 11，加 4，刚好通过 DC 15。打开人物卡的「豁免检定」可查看记录。

## Optional mod support in Core

**Development build** · [NewRatkinPlus, Milira, Wolfein, Kiiro, Rabbie, Kurin HAR, Bun, MoeLotl, Miho, Revia and Monolyn](Ancestries.md#workshop-ancestries-in-core-development-branch) get their own homebrew traits, martial powers and automatic-use settings. Requires the relevant race and its dependencies. MoeLotl and Miho still list 1.6. Choose only one Revia edition. See the guide for the tested Miho fix and optional Squeaky Ratkin voices. 核心开发版已支持鼠族、米莉拉、沃芬族、绮罗族、月兔、魅狐、兔族、萌螈、美狐、血狐和墨诺灵，详见[血脉指南](Ancestries.md)。

Keep the official add-ons optional. **Core** supplies shared rules and compatibility for supported content from other mods. **Ancestries** and **Bestiary** supply new creatures, genes, artwork and encounters. Upgrade an older Bestiary alongside Core because the Medieval Overhaul profiles have moved to Core.

* [Joe’s DnD Xenotypes](https://steamcommunity.com/sharedfiles/filedetails/?id=3568994651) supports lineage abilities, [Warforged repairs and Undead rules](Ancestries.md) without Ancestries. Ordinary baseliners retain their normal rules. Medieval Overhaul’s ancient troll and both mimic bodies receive spell classifications even without Bestiary.
* Facial Animation and Show Me Your Hands keep their normal human graphics. While a form or disguise replaces the pawn’s body, Core hides the original face and hands. Blur and invisibility also hide separately drawn hands so they cannot give away the pawn. Reverting restores the original appearance settings. The visual test also included Facial Animation Experimentals, UNAGI Facial Animation and its Biotech pack, Pumpkin hair and Nice Hands Retexture.
* **Melee Animation** has a separate hand renderer. Core filters that renderer when the original pawn is hidden. Changing form during an active duel still needs testing.
* Combat Extended support is experimental. Quick Toss uses CE ballistics, Precision Attack recognizes CE firearm verbs, and War Priest checks the magazine. CE retains control of ammunition. Champion uses CE’s melee critical roll. Mage Armor and physical spell penetration use CE’s steel plate ratings. [Test coverage and known gaps](../Design/CoreReleaseChecks.md) are tracked separately.

See the [Core release checks](../Design/CoreReleaseChecks.md) for test scope and limitations.

## Creatures and mod compatibility

Humanlike pawns use the same starting distribution regardless of faction. At startup, RimRealms reads the loaded race and backstory definitions, including those added by other mods. It builds a local lookup table without editing another mod's files. Hand-authored profiles take precedence.

- **Infer missing animal templates and backstory bonuses** defaults on. Missing animal profiles use adult size, health scale, movement speed, predation, trainability and petness. Non-animal races without a profile, including mechs, stay neutral. This works from ordinary pawn definitions. A mod that replaces the pawn or stat system may need a dedicated integration.
- Backstories without an authored profile favor their strongest positive skill gains. A story with no recognized positive skills gets a stable pair of +1 bonuses based on its definition name. Disabling inference uses only authored profiles for future generation. Existing rolled abilities and background bonuses persist. A saved animal with no profile can acquire one when inference is enabled.
- **Species baseline** is the default. A typical grizzly with Strength 19 already has the game's bear stats. Only the difference from 19 affects melee damage.
- **Normalize animal effects against the human score curve** computes the human-scale bonus and factors out the species' expected bonus. Factors are divided, and offsets are subtracted. For example, Strength 20 gives a bear about +16.3% melee damage under this option (2.00 ÷ 1.72), versus +28% under the default. At Strength 19 both give zero net change. Hover a stat for the breakdown. No race definitions or weapon values are rewritten.
- Per-race exclusions use ThingDef names. The interface uses English labels alongside localized vanilla names.

## Dragons and monster packs

RimRealms recognizes all 17 creatures in [Mooloh’s DnD Menagerie](https://steamcommunity.com/sharedfiles/filedetails/?id=2751849453) and 10 selected species in [Alpha Animals](https://steamcommunity.com/sharedfiles/filedetails/?id=1541721856). Both packs are optional. Select a creature and open **Creature** to see its type, source, innate abilities and defeat reward.

- **Dragons** include the faerie dragon, decay drake and Forsaken behemoth. Their own mods control breath, movement, defenses, taming and reproduction. The sheet shows wing health where the body actually has wings. The decay drake remains flightless. The frostbound behemoth is a separate arthropod.
- **Beast spells** follow creature type. A dragon can be trained normally but is ineligible for Animal Friendship, Awaken, Animal Messenger and ranger bonds. Previously awakened pets keep their voice. Unknown animals keep the usual Beast rules.
- **Growth** scales the power used for defeat XP by the average of the dragon’s health and melee life-stage factors, bounded from 10% to 200%. The pack’s raid costs stay unchanged. Colony animals award no defeat XP.
- **Visits** pause while a supported wild dragon is on the map. Enable **World & creatures → Allow visits alongside other wild dragons** for simultaneous visits. Tamed dragons never block visitors.
- **Other monsters** keep their own attacks, including beholder rays and rust monster corrosion. Steel and stone golems reject ordinary healing. The flesh golem can receive wound healing. Fungal husks count as undead.

[Dragons Descent](https://steamcommunity.com/sharedfiles/filedetails/?id=2026992161) has preliminary mappings for 11 dragons, the drake and the talbuk. The tested definitions are from its 1.6 release. Live compatibility on RimWorld 1.7 remains unverified.

## Riding dragons

When a mounted rider uses Misty Step or crosses an Arcane Gate, the mount travels with them if the destination allows riding. Otherwise the rider dismounts before teleporting. A downed rider loses control of the mount immediately.

[Giddy-Up 2 Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3674332861) is optional. Tame an adult skywyrm, teach it Attack, then use Giddy-Up’s mount order. All four elemental variants qualify under the default settings. The rider’s equipment, the mount’s condition and Giddy-Up settings still matter.

Select the rider to aim a breath or toggle **Auto breath**. The rider and dragon share one cooldown and one toggle. Automatic breath checks the rider’s target first. Breath ignores allies. Draft the rider and choose **Soar** to fly together up to 15 cells. The dragon needs Guard training, two functional wings and a clear outdoor route. Choose an empty landing spot outside Giddy-Up’s forbidden riding areas. If the destination becomes unsafe or the pair is interrupted, they stop on safe ground along the route. The rider’s own wing powers still require dismounting.

The Creature tab shows each skywyrm wing, the jaw and the breath sac. A wing below half health grounds the dragon. An injured jaw or breath sac below half health prevents breath. Healing above the threshold restores that ability. A grounded dragon can still carry a rider if Giddy-Up allows it.

Alpha Animals’ Forsaken behemoth is eligible under default mount settings. Its breath remains under Alpha Animals’ control. The decay drake and faerie dragon are excluded by Giddy-Up’s default settings. Menagerie’s faerie dragon gives euphoric haze to its master, even after losing a wing.
