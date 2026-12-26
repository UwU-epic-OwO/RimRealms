# RimRealms · 地下城与空投舱

**[English](README.md)** · [创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3860218979) · [GitHub 下载](https://github.com/UwU-epic-OwO/RimRealms/releases/latest) · [中文入门](Guides/QuickStart.zh-Hans.md) · [模组兼容表](Guides/Compatibility.zh-Hans.md) · 交流 QQ 群 177795546

[![点击观看《第一缕火花》预告片](About/Preview.png)](https://youtu.be/KJo929rToOY)

如果殖民地里的小人也是一支《龙与地下城》冒险队，会发生什么？厨师学会了火球术，矿工变成熊守住大门。等你打退袭击才发现，对面的牧师还活着，正好招进来当医生。

## 主分支预览 · 核心 0.5.0

**一次给整队安排升级。** 选中一人或多人 →「套用预设」→ 选择殖民地预设。第一级免费，之后每一级都得靠经验。[创建预设](Guides/QuickStart.zh-Hans.md#成长规划与套用预设)

![为两名工人套用战法师预设](Design/Workshop/Showcase/Assign-ZH.gif)

**接下第一份委托。** 花 25 木材建造公会公告板，攻入废堡，救出囚犯，带队回家。[冒险者公会](Guides/Guild.zh-Hans.md)内置于核心，无需「怪物图鉴」。

![公告板上的堕落勇士委托](Design/Workshop/Gallery-ZH/05b-Guild.jpg)

以上内容已合入开发版。下载时请核对[发行版本](https://github.com/UwU-epic-OwO/RimRealms/releases/latest)。游戏内可在「RimRealms 游戏指南」搜索指令、法术或委托。

## [GitHub 发行版 v0.4.7](https://github.com/UwU-epic-OwO/RimRealms/releases/tag/v0.4.7)

v0.4.7 让手动法术更自由：可以补刀倒地敌人或治疗倒地友军，对自愿盟友施放法师护甲，向墙、建筑、树木和杂物倾泻爆破法术。动作如潮改为持续 6 秒的自身加速，自动施法与敌方 AI 仍会避开倒地目标。火焰和强力闪电会根据各格的可燃性引发火灾。灼热金属与弱电击不再点燃周围环境。

从旧版回来的玩家可以先看[存档与战斗设置](Guides/QuickStart.zh-Hans.md#旧档与战斗设置)。敌方法师默认能用「律令：死亡」，把敌方法术上限调到 6 环即可排除。关闭奴隶职业会永久清除其职业进度，切换前请备份。

## 选哪个模组？

| 工坊页面 | 需要什么 | 加入哪些内容 |
| --- | --- | --- |
| [核心](https://steamcommunity.com/sharedfiles/filedetails/?id=3860218979) | 环世界 1.7 和 [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)，无需 DLC | 六项属性、12 个职业、70 个子职、最高 20 级。工作和战斗都能获得经验。 |
| [族裔](https://steamcommunity.com/sharedfiles/filedetails/?id=3860654172) | 核心和生物科技 | 九种可遗传异种、家族传承与混血后代。[族裔指南](Guides/Ancestries.zh-Hans.md) |
| [怪物图鉴](https://steamcommunity.com/sharedfiles/filedetails/?id=3860654502) | 核心，无需 DLC | 八种怪物、四种野生天穹龙、远行队遭遇和寻宝任务。[图鉴指南](Guides/Bestiary.zh-Hans.md) |

两个扩展可以分别安装。GitHub 发布页提供三个独立压缩包，下载所需的包，解压到游戏的 Mods 目录。每个模组文件夹下都应能直接找到 `About/About.xml`。同一个模组只启用一份。

## 第一次开局

1. 按 Harmony → 游戏本体与已启用的 DLC → RimRealms 核心 → 可选扩展的顺序加载，重启游戏。从 v0.3.2 起，VEF 可选，使用时排在 RimRealms 前。
2. 在地图上选中小人，点击「选择职业」。第一级免费。升级时可以继续原职业，也能兼职。
3. 解除征召后打开法术书备法。战斗时在「武技」「法术」「反应」栏下达指令，右键设置自动使用。

**老档先备份。** 加入核心后检查小人的属性，另存新档并重新读取。要卸载请恢复安装前的备份。[旧档与常见问题](Guides/Compatibility.zh-Hans.md#常见问题)

![法师施放时间停止，绕过袭击者后让子弹同时飞出](Design/Workshop/Showcase/Time-Stop.gif)

## 和其他模组一起玩

核心会读取其他模组的背景故事与动物数据，自动推算属性。已有种族模组的玩家可以先查[种族能力表](Guides/Compatibility.zh-Hans.md#种族能力)。这些联动由核心提供，无需额外安装族裔。工坊版本请核对[更新日志](https://github.com/UwU-epic-OwO/RimRealms/releases)。

[战斗与装备](Guides/Compatibility.zh-Hans.md#战斗与装备) · [生物与骑乘](Guides/Compatibility.zh-Hans.md#生物与骑乘) · [外观与动画](Guides/Compatibility.zh-Hans.md#外观与动画) · [反馈问题](https://github.com/UwU-epic-OwO/RimRealms/issues)

## 开发方向

[开发路线图](Design/Compatibility.md#core-roadmap) · [公会委托与魔法物品](Guides/Guild.zh-Hans.md) · [怪物图鉴的远行任务](Guides/Bestiary.zh-Hans.md#远行与寻宝)

## 更多资料

[英文指南目录](Guides/README.md) · [职业与子职](CLASS_GUIDE.md) · [法术目录](Design/SpellCoverage.md) · [开发与测试](Guides/Development.md)

本项目为免费、非官方的社区作品。原创部分使用 [CC BY-NC-SA 4.0](LICENSE) 许可。游戏素材及 SRD 的授权与署名见[版权声明](NOTICE.md)。
