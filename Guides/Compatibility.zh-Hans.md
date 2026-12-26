# 模组兼容一览

**[English](Compatibility.md)** · [中文入门](QuickStart.zh-Hans.md) · [下载](https://github.com/UwU-epic-OwO/RimRealms/releases/latest)

[战斗与装备](#战斗与装备) · [种族与异种](#种族与异种) · [生物与骑乘](#生物与骑乘) · [外观与动画](#外观与动画) · [自动适配](#自动适配) · [常见问题](#常见问题)

**环世界 1.7** · 核心只需要 Harmony，无需 DLC。按需安装下表中的模组及其前置即可。联动功能内置于核心，「族裔」和「怪物图鉴」是可选内容包。

**[核心 v0.4.7](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.4.7)** 已包含下列种族能力、鼠族语音联动及装备栏适配。实验性兼容和部分适配均在表中单独标注。

## 战斗与装备

| 模组 | 联动内容 | 条件与限制 |
| --- | --- | --- |
| [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) | 加载核心的游戏补丁。 | **必需**，排在游戏本体之前。 |
| [Vanilla Expanded Framework (VEF)](https://steamcommunity.com/sharedfiles/filedetails/?id=2023507013) | 识别实体盾和能量护盾。盾牌大师与防护战斗风格可使用副手实体盾。 | 从 v0.3.2 起可选，排在 RimRealms 前。能量护盾不能代替实体盾。 |
| [Combat Extended (CE)](https://steamcommunity.com/sharedfiles/filedetails/?id=2890901044) | 快速投掷使用 CE 弹道，精准攻击识别枪械，战争祭司检查弹药。勇士沿用 CE 近战暴击，法师护甲采用 CE 板甲数值，也支持伤口感染检定。 | **实验性**。建议保留默认活力减伤。弹药和弹道由 CE 处理。0.5.0 中先装弹再查看[符文伤害](Guild.zh-Hans.md#把魔法带回家)。 |
| [Nice Health Tab](https://steamcommunity.com/sharedfiles/filedetails/?id=3328729902) | **0.5.0 预览。** 在医疗栏内为核心的效果面板保留空间。 | [已核对中英文界面](../Design/CoreReleaseChecks.md#v050-health-tab-compatibility)，无需 VEF。 |
| [RPG Style Inventory Revamped](https://steamcommunity.com/sharedfiles/filedetails/?id=2478833213) | 装备栏的综合护甲显示计入法师护甲。 | 只改显示。启用 CE 时关闭此项联动。 |
| [Giddy-Up 2 Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3674332861) | 可骑乘召唤的忠诚坐骑。符合条件的坐骑可随骑手使用迷踪步和奥术之门。[骑龙操作](#骑龙操作)。 | 能否骑乘以及禁骑区由 Giddy-Up 决定。 |

**还装了 Tasty Armory？** 请将 CE 排在它前面。High Medieval 的武装剑通过了剑咏测试，该模组另有头巾补丁报错。[测试记录](../Design/SubclassBacklog.md)

![龙裔圣武士召唤并骑上忠诚坐骑](../Design/Workshop/Compatibility/Faithful-Steed.gif)

## 种族与异种

| 模组 | 联动内容 | 条件与限制 |
| --- | --- | --- |
| [Joe’s DnD Xenotypes](https://steamcommunity.com/sharedfiles/filedetails/?id=3568994651) | 提供血脉能力、猫人疾跑、战铸体维修和不死生物规则。不死生物复活由原模组的 Returning Soul 处理。 | 需要生物科技。与族裔共用时，自动模式将重叠族裔交给原模组生成。 |
| [Humanoid Alien Races (HAR)](https://steamcommunity.com/sharedfiles/filedetails/?id=839005762) | 核心可识别下表中已适配的种族，现有小人和新角色均可。 | 按种族模组要求安装 HAR。未单独适配的种族不会自动获得专属能力。 |
| [Squeaky Ratkin](https://steamcommunity.com/sharedfiles/filedetails/?id=3758115669) | 鼠巢疾奔可触发战斗叫声。 | 由语音模组控制播放。未安装时仍可疾奔。 |

<a id="开发版种族能力"></a>

### 种族能力

以下能力适用于对应模组的原始种族或异种。外观、生育和原有能力仍由种族模组控制。

在「属性 → 血统」查看特性，在「武技」栏使用能力，右键可设置自动使用。每次使用后单独计时，24 个游戏小时后恢复一次。[详细数值与触发条件](Ancestries.md#workshop-ancestries-in-core)

**血狐两个版本只能选一个。** 同时安装会导致世界生成出错。两版血狐、萌螈和美狐在测试时均只标注支持到 1.6。请先用存档副本测试。

| 种族模组 | 常驻加成 | 主动能力 |
| --- | --- | --- |
| [NewRatkinPlus · 鼠族](https://steamcommunity.com/sharedfiles/filedetails/?id=1578693166) | 采矿和植物工作速度 +20% | **鼠巢疾奔** · 加速并减伤，持续 6 秒。 |
| [Milira Race · 米莉拉](https://steamcommunity.com/sharedfiles/filedetails/?id=3256974620) | 研究速度 +20% | **破晓护幕** · 获得临时生命值，持续 30 秒。机械单位不适用。 |
| [Wolfein Race · 沃芬族](https://steamcommunity.com/sharedfiles/filedetails/?id=3473140562) | 移速 +8% | **群狼长啸** · 自己与附近友军近战伤害 +35%，持续 12 秒。 |
| [Kiiro Race · 绮罗族](https://steamcommunity.com/sharedfiles/filedetails/?id=2988200143) | 植物工作速度 +20% | **猫之连击** · 缩短近战冷却和踉跄时间，持续 8 秒。 |
| [Rabbie the Moonrabbit · 月兔](https://steamcommunity.com/sharedfiles/filedetails/?id=1837246563) | 建造速度 +20% | **月光齐射** · 加快瞄准与射击，持续 10 秒。 |
| [Kurin HAR Edition · 魅狐](https://steamcommunity.com/sharedfiles/filedetails/?id=2326430787) | 谈判能力 +20% | **狐火护幕** · 揭示 9 格内的隐形敌人，自身减伤 8 秒。 |
| [Bun Race · 兔族](https://steamcommunity.com/sharedfiles/filedetails/?id=2108324996) | 远行队觅食量 +25% | **轻盈跃步** · 移速翻倍，触发陷阱的概率降低 90%，持续 6 秒。 |
| [MoeLotl · 萌螈](https://steamcommunity.com/sharedfiles/filedetails/?id=3292351432) | 免疫增长速度 +15% | **回春** · 治疗自身新伤。核心还会跳过缺失的太空服贴图引用。 |
| [Miho · 美狐](https://steamcommunity.com/sharedfiles/filedetails/?id=2816826107) | 包扎质量 +15% | **灵狐抚愈** · 治疗 6 格内视野中伤口最严重的友军，自己也可成为目标。 |
| [Revia HAR · 血狐 HAR 版](https://steamcommunity.com/sharedfiles/filedetails/?id=2020041005) | 狩猎隐蔽性 +20% | **血猎** · 提高移速与近战攻速，持续 12 秒。与生物科技版二选一。 |
| [Revia Biotech · 血狐生物科技版](https://steamcommunity.com/sharedfiles/filedetails/?id=2893157989) | 狩猎隐蔽性 +20% | **血猎** · 同样加速 12 秒。必须是原版血狐异种，单独植入基因无效。 |
| [Monolyn · 墨诺灵](https://steamcommunity.com/sharedfiles/filedetails/?id=3742031864) | 社交影响力 +20% | **守护灯笼** · 照亮周围，自己与附近友军获得临时生命值，持续 12 秒。 |

**美狐与 1.7**　测试中生成角色时出现 RemoteRepairer 植入物报错，后续测试使用了 [Miho Fix](https://steamcommunity.com/sharedfiles/filedetails/?id=3763119008)。两版血狐分别通过了 1.7.5041 的殖民地与读档测试。

![鼠族法师在中世纪大修的大厅中向眼魔施放灼热射线](../Design/Workshop/Compatibility/Ratkin-Wizard.gif)

## 生物与骑乘

| 模组 | 联动内容 | 条件与限制 |
| --- | --- | --- |
| [Mooloh’s DnD Menagerie](https://steamcommunity.com/sharedfiles/filedetails/?id=2751849453) | 识别 17 种生物，类型影响法术、治疗和经验。部分变形可用专属能力，例如移位兽的模糊术。 | 原生生物保留眼魔射线等原有攻击。 |
| [Alpha Animals](https://steamcommunity.com/sharedfiles/filedetails/?id=1541721856) | 识别 10 种生物。部分形态可用专属能力，例如 Forsaken Behemoth 的火焰吐息。 | 原生动物的吐息仍由 Alpha Animals 控制。 |
| [Medieval Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3219596926) | **部分适配** · 法术将远古巨魔视为巨人，两种拟形怪均视为怪兽。 | 三者均不可变形。怪物图鉴也可使用远古巨魔和木箱拟形怪。 |
| [Dragons Descent](https://steamcommunity.com/sharedfiles/filedetails/?id=2026992161) | 为 11 种龙、drake 和 talbuk 建立了初步配置。 | **尚未在 1.7 实测**，配置依据为 1.6 版。 |

**能变成这些生物吗？** 打开「生物」查看类型、来源、能力和击败经验。在「形体变化」或「完全变形术」中按模组、物种或能力搜索。识别了物种也不一定能变成它。荒野变形和普通变形术只能选择符合条件的野兽。

<details>
<summary>生物分类、经验与重复生成</summary>

- 龙可以训练，但不能成为动物友谊、启蒙术、动物信使或游侠羁绊的目标。已获得语言能力的宠物仍能说话。未识别的动物通常按野兽处理。
- 钢铁魔像和石魔像不接受普通治疗，血肉魔像可以治疗伤口。真菌躯壳按不死生物处理。
- 击败经验随成长阶段的生命和近战系数平均值调整，范围为 10% 至 200%。袭击点数不变，殖民地动物不提供击败经验。
- [怪物图鉴](Bestiary.zh-Hans.md)可使用 Menagerie 的枭熊或中世纪大修的远古巨魔和木箱拟形怪。在「世界规则 → 世界与生物」中，自动模式优先选择兼容物种。关闭某物种只影响图鉴今后的遭遇，其他模组仍可生成它。
- 地图上有已识别的野生龙时，默认暂停新的龙类来访。可在设置中允许多条野生龙同时来访。驯服的龙不占名额。

</details>

## 外观与动画

| 模组 | 联动内容 | 条件与限制 |
| --- | --- | --- |
| [Facial Animation](https://steamcommunity.com/sharedfiles/filedetails/?id=1635901197) | 变形或伪装替换身体时隐藏原来的脸。 | 变回原形后恢复。 |
| [Show Me Your Hands](https://steamcommunity.com/sharedfiles/filedetails/?id=2475965842) | 变形、模糊或隐形时隐藏单独绘制的手。 | 保留原有手部设置。 |
| [Melee Animation](https://steamcommunity.com/sharedfiles/filedetails/?id=2944488802) | 隐藏原角色时，同时隐藏该模组单独绘制的手。 | **部分适配**。决斗中途变形尚未实测。 |

**一同测试过的外观模组**　Facial Animation Experimentals、UNAGI Facial Animation 及其 Biotech 扩展、Pumpkin Hairstyles 和 Nice Hands Retexture 参与过画面测试。测试结果只涵盖当时的组合。

## 自动适配

**没有专门的补丁？** 核心启动时会读取其他模组的种族和背景定义，在本地计算数据，原模组文件保持不变。已有专属配置时优先使用。

| 内容 | 默认处理方式 |
| --- | --- |
| 背景故事 | 优先根据技能加成推算属性。没有可识别的正向加成时，同一背景会稳定获得两项 +1。 |
| 动物 | 根据体型、生命、移速、捕食习性、可训练性和亲人程度计算基础属性。符合条件的野兽会出现在荒野变形中。 |
| 其他种族 | 未适配的非动物种族（包括机械族）不会自动获得物种加值。替换角色或属性系统的模组可能需要单独适配。 |
| [Better Gene Inheritance](https://steamcommunity.com/sharedfiles/filedetails/?id=3046776238) | 植入基因能否遗传取决于该模组的设置。单独植入基因不会改变家族归属。 |

<details>
<summary>调整自动推算和动物属性</summary>

- 默认开启动物模板与背景加值推算。关闭后保留已有数值。开启时，老档中没有模板的动物也能补上模板。
- 可限制变形列表，只显示有专属配置的模组生物。按种族排除时使用 ThingDef 名称。
- 默认以同种动物为基准。灰熊的标准力量为 19，此时没有额外近战伤害。力量 20 时加成 28%。若改用人类属性曲线并扣除物种基础倍率，加成约为 16.3%。鼠标悬停在属性上可查看计算过程。

</details>

## 骑龙操作

安装[怪物图鉴](Bestiary.zh-Hans.md#野生天穹龙)和 Giddy-Up，驯服成年天穹龙，完成攻击和守卫训练，再下达骑乘指令。默认设置下四种天穹龙均可骑乘。

| 操作 | 检查条件 |
| --- | --- |
| 飞行 | 征召骑手，选择 15 格内的室外空地，沿途保持畅通，避开禁骑区。双翼生命值均须达到一半。 |
| 吐息 | 选中骑手瞄准。下颌和吐息囊的生命值都要达到一半。骑手与坐骑共用冷却和自动吐息开关，优先攻击骑手的目标，跳过友军。 |
| 传送 | 目的地禁止骑乘时，骑手会先下马。倒地后失去控制。使用骑手自己的翅膀前也要先下马。 |

在「生物」页查看伤势。不能飞行的天穹龙仍可按 Giddy-Up 的规则载人。默认设置下 Forsaken Behemoth 可以骑乘，腐朽龙和精灵龙不可骑乘。

<a id="compatibility-faq"></a>

## 常见问题

**老档能加吗？** 可以。先备份，按 Harmony → 游戏本体和已启用的 DLC → 可选框架 → RimRealms 核心 → 可选内容包的顺序加载。重启后检查「属性」，另存新档并重新读取。原有技能、热情和背景保留，属性加值会立即影响部分数值。卸载请恢复安装前的备份。

**旧版存档要改什么？** v0.4.6 恢复了实验性部位生命值。保留启用标记的旧档继续使用该模式，无标记的存档采用活力减伤。[存档说明](QuickStart.zh-Hans.md#旧档与战斗设置)旧档可在「世界规则」中启用战斗和疾病豁免，法术豁免独立生效。原地更新时沿用原有 RimDND 包名和存档键名。

**需要哪些扩展？** [族裔](Ancestries.zh-Hans.md)加入可遗传异种，需要生物科技。[怪物图鉴](Bestiary.md)增加生物与遭遇，无需 DLC。存档用到扩展内容后请保持启用。旧版怪物图鉴请与核心一同更新。

**攻击要判定两次吗？** 命中、掩体和护甲仍由游戏处理。部分法术会额外进行 d20 豁免，可在「豁免检定」里查看结果。[战斗指南](Combat.md)

**找不到我用的模组？** 多个角色成长系统的加成可能叠加。RPG成长系统、边缘仙路、华夏、联合轻工、长征文化和边缘星际尚未验证。Vanilla Expanded 各模块也需单独确认。[反馈冲突](https://github.com/UwU-epic-OwO/RimRealms/issues)时请附版本、工坊链接、DLC、加载顺序、复现步骤和已去除个人信息的日志。[测试范围](../Design/CoreReleaseChecks.md)
