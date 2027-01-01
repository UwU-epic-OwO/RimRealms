# 0.7 职业赠法与实机结算核查

## 本轮实现

37 个子职的 316 个固定位置中，303 个有独立法术页。按职业等级逐项授予并始终准备。剩余 13 个位置共缺十种独立法术，未拿其他法术代替。治疗祷言、灼光术保留在牧师普通列表。职业通用赠法、法师之手和下列选择另计。

- 大地结社四选一，每套六项。解除征召后可在武技栏切换，每 24 小时一次。自然恢复跟随当前地貌，更换不会刷新次数。神祇残响在生命、光明、诡术、战争中选择一个领域，按邪术师等级取得该领域十项赠法。
- 逸闻学院在 6 级从法师、德鲁伊、牧师表选两个不同法术。奥秘领域选两个法师戏法，明月学院选一个德鲁伊戏法。书之契约选三个戏法、两个一环仪式。武技栏可换第一项仪式，远古秘密另给一项。其余选项通过职业选择界面调整。
- 八个法师学派在 3 级免费抄录两个一至二环本学派法术，5 至 17 级每逢奇数级再抄录一个。仍需正常准备。星图和指引低语的免费施放分别按来源计次。圣武士 5 级始终准备寻获坐骑。
- 敌军在原有职业战术之外读取自己的赠法，只允许已有敌方选点和结算逻辑的行动。法术上限、禁用表、区域安全和释放复查仍然生效。不能从常备数量推断敌人会用每一个法术。
- 复测使用 -rrimpacts 的 grants.tsv、choices.txt 和 impacts.txt，-rrspellcards 的 Land、Lore、Life 截图，-rimdndclass -rrraids 的 classes.txt，以及 -rrguide 的 Book 截图。中文另加 -rrchinese 和简体中文偏好。公告和公开指南维护者需同步新增的升级步骤与武技栏入口。

|尚缺独立页|受影响子职|
|---|---|
|Yolande’s Regal Presence|荣耀之誓|
|Hunter’s Mark|复仇之誓。游侠已有职业动作|
|Thunderous Smite|高贵巨灵之誓|
|Banishing Smite|高贵巨灵之誓、战地铁匠|
|Fount of Moonlight|月亮结社|
|Wrathful Smite|空壳守望者|
|Arms of Hadar|异怪心智|
|Hunger of Hadar|异怪心智、暗影、旧日支配者|
|Summon Undead|亡灵宗主|
|Conjure Barrage|战地铁匠|

## 改动前的核查记录

以下差异和旧表数量保留作对照。核查基线为 1e8c3a4。采用 2024 核心规则和对应新版扩展，比较固定赠法的名称、职业等级、始终准备状态。以 [D&D Beyond 免费职业规则](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes) 为起点，各行链接指向核对的规则或社区整理表。与旧版规则、模组主动改编有差异的条目需要设计复核。

## 核查口径

- 40 个子职在 SpellLists.bonus 或逸闻学院特殊分支中配置了 122 项固定赠法。用实机角色检查每项首次满足条件时的 Prepared 和 AlwaysReady，122 项均已准备且不占普通准备名额。
- 37 个子职可按固定项目比较。316 个应授予位置中，53 个法术和等级都吻合，3 个等级不同，247 个已有对应法术页却未在该子职的固定赠法中找到，13 个位置涉及 10 种尚无独立法术页的效果。跨子职重复计数。普通职业表可选、依靠专长获取、职业专属动作均不视为该子职自动赠法。
- 这是固定赠法表的差异清单。它不评价全部 74 个子职的战力，也不把独立的免费施放次数、额外自选法术、材料豁免或换法机制计入固定表。不能把所有差异直接当成缺陷。
- 下表按职业等级列出缺口，＊表示无独立法术页。猎人印记已有游侠专属动作。旧表额外项需要追踪依赖，不能直接删除。

## 固定项目

|子职与依据|现有数量|同级符合 / 应给|应补或改级|现有表外项|
|---|---:|---:|---|---|
|[生命领域](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes)|1|0 / 10|3级 援助术、祝福术、疗伤术、次级复原术。5级 群体治愈真言、回生术。7级 生命灵光、防死结界。9级 高等复原术、群体疗伤术|治疗祷言|
|[光明领域](https://roll20.net/compendium/dnd5e/Subclasses%3ALight%20Domain?expansion=32231)|2|1 / 10|3级 燃烧之手、妖火、灼热射线、识破隐形。5级 昼明术。7级 秘法眼、火墙术。9级 焰击术、探知术|灼光术|
|[诡术领域](https://roll20.net/compendium/dnd5e/Subclasses%3ATrickery%20Domain?expansion=32231)|1|0 / 10|3级 魅惑人类、易容术、隐形术、行动无踪。5级 催眠图纹、回避侦测。7级 困惑术、任意门。9级 支配人类、修改记忆|镜影术|
|[战争领域](https://dnd2024.wikidot.com/cleric%3Awar-domain)|1|1 / 10|3级 曳光弹、魔化武器、虔诚护盾。5级 十字军披风、灵体卫士。7级 火焰护盾、行动自如。9级 怪物定身术、钢风斩|—|
|[知识领域](https://dnd2024.wikidot.com/cleric%3Aknowledge-domain)|3|2 / 15|3级 命令术、通晓语言、侦测魔法、侦测思想、心灵尖刺。5级 解除魔法、回避侦测、巧言术。7级 放逐术、困惑术。9级 通晓传奇、探知术、突触静止|异界探知|
|[坟墓领域](https://dnd2024.wikidot.com/cleric%3Agrave-domain)|4|4 / 11|3级 侦测善恶、遗体防腐、维生术。5级 回生术。7级 防死结界。9级 反制善恶、死者复活|—|
|[奥秘领域](https://dnd2024.wikidot.com/cleric%3Aarcana-domain)|6|0 / 10|3级 侦测魔法、魔法飞弹、魔化武器、魔法灵光。5级 法术反制、解除魔法。7级 秘法眼、秘法箱。9级 奥术之手、传送法阵|护盾术、镜影术、法师之手、加速术、任意门、钢风斩|
|[奉献之誓](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes)|2|0 / 10|3级 防护善恶、虔诚护盾。5级 援助术、诚实之域。9级 希望信标、解除魔法。13级 行动自如、信仰守卫。17级 通神术、焰击术|护盾术、治疗祷言|
|[荣耀之誓](https://dnd2024.wikidot.com/paladin%3Aoath-of-glory)|3|2 / 10|3级 英雄气概。5级 强化属性、魔化武器。9级 防护能量。13级 强迫术、行动自如。17级 通晓传奇、＊RegalPresence|灵体武器|
|[古贤之誓](https://roll20.net/compendium/dnd5e/Subclasses%3AOath%20of%20the%20Ancients?expansion=32231)|3|1 / 10|3级 束缚打击、动物交谈。5级 月华之光。9级 植物滋长、防护能量。13级 冰风暴、石肤术。17级 问道自然、树跃术|云雾术、召唤精类|
|[复仇之誓](https://roll20.net/compendium/dnd5e/Subclasses%3AOath%20of%20Vengeance?expansion=32231)|5|4 / 10|3级 灾祸术、＊HuntersMark。9级 防护能量。13级 放逐术。17级 怪物定身术、探知术|致伤术|
|[高贵巨灵之誓](https://dnd2024.wikidot.com/paladin%3Aoath-of-the-noble-genies)|4|0 / 11|3级 繁彩球、元素伎俩、＊ThunderousSmite。5级 镜影术、魅影之力。9级 飞行术、气化形体。13级 召来次级元素、召唤元素。17级 ＊BanishingSmite、异界探知|雷鸣波、迷踪步、火球术、冰风暴|
|[月亮结社](https://dnd2024.wikidot.com/druid%3Acircle-of-the-moon)|2|0 / 6|3级 疗伤术、月华之光、星光微芒。5级 召来动物。7级 ＊FountOfMoonlight。9级 群体疗伤术|圣火术、迷踪步|
|[海洋结社](https://roll20.net/compendium/dnd5e/Subclasses%3ACircle%20of%20the%20Sea?expansion=32231)|2|0 / 11|3级 云雾术、造风术、冷冻射线、粉碎音波、雷鸣波。5级 闪电束、水下呼吸。7级 操控水体、冰风暴。9级 召来元素、怪物定身术|灼热射线、迷踪步|
|[星辰结社](https://roll20.net/compendium/dnd5e/Subclasses%3ACircle%20of%20the%20Stars?expansion=32231)|1|1 / 2|3级 神导术|—|
|[凛冬行者](https://dnd2024.wikidot.com/ranger%3Awinter-walker)|3|2 / 5|3级 冰刃术。9级 移除诅咒。17级 寒冰锥|法师护甲|
|[空壳守望者](https://dnd2024.wikidot.com/ranger%3Ahollow-warden)|3|0 / 5|3级 ＊WrathfulSmite。5级 变身术。9级 魅影驹。13级 支配野兽。17级 钢风斩|虚假生命、蛛网术、枯萎术|
|[妖精漫游者](https://roll20.net/compendium/dnd5e/Subclasses%3AFey%20Wanderer?expansion=32231)|3|3 / 5|3级 魅惑人类。17级 假象术|—|
|[幽域追猎者](https://dnd2024.wikidot.com/ranger%3Agloom-stalker)|2|0 / 5|3级 易容术。5级 魔绳术。9级 恐惧术。13级 高等隐形术。17级 伪装术|镜影术、加速术|
|[异怪术法](https://roll20.net/compendium/dnd5e/Subclasses%3AAberrant%20Sorcery?expansion=32231)|2|1 / 11|3级 ＊ArmsOfHadar、安定心神、侦测思想、不谐低语、心灵之楔。5级 ＊HungerOfHadar、短讯术。7级 召唤异怪。9级 心灵联结、心灵遥控|隐形仆役|
|[时械术法](https://roll20.net/compendium/dnd5e/Subclasses%3AClockwork%20Sorcery?expansion=32231)|3|2 / 10|3级 援助术、警报术、防护善恶。5级 解除魔法、防护能量。7级 行动自如、召唤构装体。9级 力场墙|防护毒素|
|[龙族术法](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes)|2|0 / 10|3级 变身术、繁彩球、命令术、龙息术。5级 恐惧术、飞行术。7级 秘法眼、魅惑怪物。9级 通晓传奇、召唤龙类|曳光弹、召唤元素|
|[咒火术法](https://dnd2024.wikidot.com/sorcerer%3Aspellfire-sorcery)|3|3 / 10|3级 次级复原术、灼热射线。5级 活力灵光、解除魔法。7级 火焰护盾、火墙术。9级 高等复原术|—|
|[暗影魔法](https://dnd2024.wikidot.com/sorcerer%3Ashadow-sorcery)|3|0 / 10|3级 灾祸术、黑暗术、致伤术、行动无踪。5级 ＊HungerOfHadar、回避侦测。7级 高等隐形术、魅影杀手。9级 疫病术、造物术|召唤野兽、吸血鬼之触、黑触手|
|[至高妖精宗主](https://roll20.net/compendium/dnd5e/Subclasses%3AArchfey%20Patron?expansion=32231)|3|0 / 11|3级 安定心神、妖火、迷踪步、魅影之力、睡眠术。5级 闪现术、植物滋长。7级 支配野兽、高等隐形术。9级 支配人类、伪装术|蛛网术、云雾术、加速术|
|[邪魔宗主](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes)|4|2 / 10|3级 燃烧之手、命令术、暗示术。5级 臭云术。7级 火焰护盾、火墙术。9级 指使术、疫病虫群|致伤术、焰击术|
|[旧日支配者宗主](https://roll20.net/compendium/dnd5e/Subclasses%3AGreat%20Old%20One%20Patron?expansion=32231)|2|0 / 10|3级 侦测思想、不谐低语、魅影之力、塔莎狂笑术。5级 锐耳术／鹰眼术、＊HungerOfHadar。7级 困惑术、召唤异怪。9级 修改记忆、心灵遥控|油腻术、黑触手|
|[天界宗主](https://dnd2024.wikidot.com/warlock%3Acelestial-patron)|7|6 / 12|3级 援助术、光亮术。5级 昼明术。7级 信仰守卫、火墙术。9级 召唤天界生物|焰击术|
|[亡灵宗主](https://dnd2024.wikidot.com/warlock%3Aundead-patron)|3|0 / 10|3级 灾祸术、目盲术／耳聋术、魅影之力、致病射线。5级 死者交谈、＊SummonUndead。7级 高等隐形术、魅影杀手。9级 反生命护罩、死云术|致伤术、操纵死尸、防死结界|
|[炼金师](https://dnd2024.wikidot.com/artificer%3Aalchemist)|5|4 / 10|3级 致病射线。5级 炽焰法球。9级 气化形体。13级 防死结界。17级 死云术、死者复活|群体疗伤术|
|[装甲师](https://dnd2024.wikidot.com/artificer%3Aarmorer)|5|4 / 10|3级 魔法飞弹、雷鸣波。5级 粉碎音波。9级 催眠图纹。13级 高等隐形术。17级 穿墙术|护盾术|
|[炮术师](https://dnd2024.wikidot.com/artificer%3Aartillerist)|5|5 / 10|3级 护盾术。5级 灼热射线。9级 风墙术。13级 冰风暴。17级 力场墙|—|
|[战地铁匠](https://dnd2024.wikidot.com/artificer%3Abattle-smith)|5|3 / 10|3级 护盾术。5级 光耀斩。9级 ＊ConjureBarrage。13级 纯净灵光、火焰护盾。17级 ＊BanishingSmite、群体疗伤术|防死结界、钢风斩|
|[死灵法师](https://dnd2024.wikidot.com/wizard%3Anecromancer)|1|1 / 1|—|—|
|[变化师](https://dnd2024.wikidot.com/wizard%3Atransmuter)|2|0 / 2|3级 变身术（现6级）。10级 变形术（现7级）|—|
|[灵魂学院](https://dnd2024.wikidot.com/bard%3Acollege-of-spirits)|3|1 / 2|6级 灵体卫士（现5级）|维生术|
|[明月学院](https://dnd2024.wikidot.com/bard%3Acollege-of-the-moon)|3|0 / 1|6级 月华之光|曳光弹、迷踪步、云雾术|

## 另三项必须保留选择权

- [大地结社](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes)目前固定四个。应为干旱、极地、温带、热带四套可切换的地貌，每套六项，3 级三项，5、7、9 级各一项。24 个位置都有对应页。不可把四套同时常备。自然恢复目前单独判断 ray、web、haste、cloudkill，必须随地貌改变。
- [逸闻学院](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes)6 级的两项被写死为护盾术和灵体卫士。规则允许从牧师、德鲁伊、法师的合法法术中选两项，包括戏法。数量刚好无法说明机制正确。
- [Vestige 宗主](https://dnd2024.wikidot.com/warlock%3Avestige-patron)固定四项，规则让玩家选四个牧师领域之一，按邪术师等级获取所选领域的十项。应引用同一份领域数据。

## 不能用固定赠法表解决的差异

按 [2024 职业规则](https://www.dndbeyond.com/sources/dnd/br-2024/character-classes)及上表的扩展来源核查。以下是代码审查结果，未逐一施法。

- 书之契约只先给一项仪式，另有高等级祈唤解锁第二项。规则中的起始选择包括三个戏法和两个一环仪式。链之契约已有寻获魔宠。奥秘领域、明月学院额外自选戏法仍需独立处理。
- 塑能学者等能力目前主要缩短施法时间。规则中的免费抄录有选择和成长条件，学会后仍需准备。不可按永久准备处理。
- 圣骑士 5 级有免费召唤坐骑的独立入口。法术页属于普通列表，未见 Find Steed 的常备豁免。游侠的猎人印记是独立动作，复仇之誓不能仅靠增加一个字符串获得相同能力。
- 星辰结社还要区分星图给的戏法、曳光弹常备和按感知调整值计算的免费次数。知识领域的引导神力、灵魂学院的灵体卫士免费施放也需要独立核查。
- 龙族术法 18 级能力仍绑定召唤元素。补齐召唤龙类时要同步检查触发条件、随从、法术位、说明和敌人选法。
- ClassPaths 和 SubclassPreview 目前把所有戏法都当作始终准备，并以最早入表等级分组。普通列表较早开放、子职后来把同一法术变成常备时，预览可能漏掉后一次变化。获取等级和常备等级应分开记录。
- 施法者的背景专长、魔法学徒、妖精触碰、暗影触碰、法术精通、招牌法术、秘法奥秘等有单独的选择和资源逻辑，未混进固定赠法计数。

## 血统与天生法术

按 [角色起源](https://www.dndbeyond.com/sources/dnd/br-2024/character-origins)核对。实机使用无施法职业的战士，在 1、2、3、4、5、20 级检查 11 种分支，共 66 行。中英文导出的稳定 ID 一致。

- 高等、木、卓尔精灵和炼狱、深渊、冥府提夫林的初始法术及 3、5 级赠法对应。提夫林另有共通奇术。森林侏儒有次级幻影和动物交谈，岩侏儒有修复术和魔法伎俩。阿斯莫三种形态都有光亮术。
- 高等精灵的初始戏法尚未实现长休替换。血统施法属性采用三个心智属性最高值。不要把法术名一致解释为所有种族机制都与纸面相同。
- 同一名炼狱提夫林邪术师先使用血统免费次数，1 环炼狱叱喝造成 62 点，契约位 4 → 4。反应和冷却恢复后再次请求 1 环，自动升至 5 环，造成 151 点，契约位 4 → 3。测试保留血统次数和反应计时，第二次施放前重建职业和法术位状态。

## 伤害与目标复现

使用带 Biotech 的独立中英文快速测试世界，运行烟雾构建并加 -quicktest -rrimpacts。依次查看 impacts.txt、grants.tsv、innate.tsv、catalog.tsv。伤害测试用游戏内施法、资源扣除、伤害管线和临时生命值吸收，手动推进游戏时钟并调用持续效果更新。炼狱叱喝通过记录攻击者进入反应窗口。未模拟正常速度的整场战斗或肢体伤害。

|法术|观测|
|---|---|
|魔法飞弹|1 环 3 × 20，5 环 7 × 20。各段同一刻结算，分别共 60、140。|
|匕首之云|0 到 7 秒每秒一次，共八次。2 环 8 × 32，3 环 8 × 48，分别共 256、384。|
|月华之光|0、3、6、9 秒共四次，12 秒到期。2 环每次 32 或豁免后 16，5 环每次 53 或 25。5 环原始值 23 先整除为 11，再乘 2.3 并取整。界面只写减半，容易误以为是 26 或 27。|
|炼狱叱喝|5 环普通命中 151，成功豁免 76。1 环请求在没有免费次数时使用一个 5 环契约位。|

工会通过 GuildEncounter.Populate 生成永久猎杀狂暴的无阵营座狼首领与敌对悬赏首领。对两者分别执行 OrderCast 和 TryAutoAttack，魔法飞弹均打出三段 20，并花费一个法术位。无阵营且无敌意的测试人形会被魔法飞弹拒绝。其他攻击、地面选点和友善法术有各自的筛选条件。此项没有测试整条任务流程、托管寻敌或所有任务模板。
