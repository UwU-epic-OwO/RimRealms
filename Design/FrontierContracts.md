# F5 · Frontier contract proposals / 远征委托候选

The five starred encounters are playable in the 0.7 development build. Unstarred entries are proposals. Keep a single visible win condition per offer. The board can rotate encounters through existing difficulty bands. All enemies including escorts draw from the same total. Raise the minimum tier if the featured creature and essential guards do not fit. Do not add an unpriced boss or silently swap a required target. Reuse the [current opposition planner](FrontierForces.md), habitat and compatible creature provider. Skip unavailable encounters before posting. A world without Biotech keeps the professions, ordinary human opponents and eligible animals. Omit disabled monster content.

探险一律允许撤回。击倒指定目标即可离开，非指定敌人和宝箱均可跳过。整队讨伐则按接取时列出的敌人结算。守家委托须主动接取，预告来袭方向和时间，只追踪这次来袭的部队，击退或击倒即可结算。关闭暴力任务时不投放。奖励沿用公会现有结算，不要求收集尸体或掉落物。

★ First playable batch / 已实装首批

H1, H4 and C1 use 61 × 61 outdoor pockets with a return gate. These temporary sites have open sky, weather and local cover. They do not occupy permanent world tiles. H1 and H4 lock a single creature from the selected provider. Their suggested level sets rewards. Threat scaling applies to groups. M1 locks the mimic provider and offers two genuine chests. The optional trap stays outside the mandatory roster. D1 uses the board's home map, warns for one game hour and tracks only its own attack group. Surviving free colonists on this map qualify at victory. Check the board to claim.

| Contract | Kit by role | Visual identity |
| --- | --- | --- |
| C1 | Rifle fighters wear a flak vest under the jacket. Engineers use a heavy SMG. Both wear simple helmets. | Blue-grey cloth |
| M1 | Short bow, spear or knife. The chief wears a coat and helmet. | Muted violet |
| D1 | Bow or ikwa. The warlord has a gladius, coat and helmet. | Rust-red tribal wear |

Use ordinary cloth and steel at normal quality with a good weapon for the leader. CE keeps its own weapon and ammunition. Contract uniforms apply once before first spawn. Ordinary raids and traders keep existing generation. New communities use the vanilla culture and one required meme with Ideology. Silver Chorus uses Rustican and Individualist, Verdant Compact uses Corunan and NaturePrimacy, Iron Tusk uses Kriminul and Supremacist, Black Ledger uses Rustican and Collectivist. Existing beliefs stay intact.

实机复查用独立开局，参数为 `-rrfrontier -rrexpedition -rrdeploy -rrenablelineages -rrfieldbattle -rrkit`，另选 -rrapiary、-rrbridgetoll、-rrgunposts、-rrhungryvault、-rrgreentide。加 -rrsolo 只派战士。战斗从测试队入场开始记录，60 刻为一秒。固定目标倒地即可结束，绿潮须持续到整队被击退。记录目标伤害和全队健康度，限时 2400 刻。队伍生成与战斗随机性会影响结果，不能用单次战报估算胜率。

| ID | Contract / 委托 | Band / 难度 | Opposition and terrain / 敌军与地形 | Sole objective / 唯一目标 |
| --- | --- | --- | --- | --- |
| H1 ★ | Splintered Apiary / 蜂场失守 | 普通 | 枭熊穿过倒塌木栅，蜂箱留出两条射线 | 击倒枭熊 |
| H2 | Howls on the Pass / 雪隘狼嚎 | 困难 | 冬狼群分占冰坡两侧 | 击倒标记的头狼 |
| H3 | Stonecutters’ Folly / 石工的凝视 | 困难 | 蛇蜥盘踞采石场，石柱可以隔断视线 | 击倒蛇蜥 |
| H4 ★ | Bridge Toll / 巨魔过路费 | 精英 | 巨魔堵住桥面，浅滩可以绕后 | 击倒桥上的巨魔 |
| H5 | Reeds and Fangs / 芦苇荡里的多头蛇 | 英雄 | 多头蛇出没于浅水和碎岛间 | 击倒多头蛇 |
| H6 | Double Tracks / 林间重影 | 精英 | 移位兽从两片林间两路夹击 | 消灭标记的移位兽群 |
| C1 ★ | Two Gunposts / 双哨火线 | 精英 | 矮人战士、侏儒奇械师把守交错沙袋阵 | 击倒佣兵队长 |
| C2 | Broken Bow / 折弓林地 | 困难 | 精灵游侠、半身人游荡者守住林间高地 | 击倒猎团首领 |
| C3 | The Quarry Ring / 采石场角斗会 | 英雄 | 歌利亚野蛮人和兽人武僧占据开放石坑 | 击倒擂主 |
| C4 | Spent Candles / 残烛礼拜堂 | 英雄 | 提夫林邪术师、牧师与近卫分驻祭台和侧廊 | 击倒主祭 |
| C5 | Fallen Standard / 堕旗营 | 精英 | 阿斯莫圣武士、龙裔战士守在相邻战旗旁 | 击倒叛军旗手 |
| C6 | Rival Company / 另一支冒险队 | 传奇 | 人类、精灵、矮人和半身人组成紧凑的战法牧游小队 | 击倒整支冒险队 |
| M1 ★ | The Hungry Vault / 会吃人的金库 | 困难 | 地精盗匪藏身真假宝箱之间，拟形怪沿用开箱伏击 | 击倒地精盗首，无须开箱 |
| M2 | Clear the Drains / 下水道清淤 | 普通 | 凝胶怪占据十字通道，狗头人弓手隔渠射击 | 清除标记的凝胶怪 |
| M3 | Storm Roost / 雷峰龙巢 | 英雄 | 风暴飞龙和龙裔术士分守露天高台，狗头人把守坡道 | 击倒风暴飞龙 |
| M4 | Winter Hunt / 白猎团 | 英雄 | 精灵德鲁伊在后方施法，冬狼沿林缘前压 | 击倒驭狼师 |
| M5 | The Bone Mill / 白骨磨坊 | 精英 | 骷髅堵住磨坊正门，亡灵法师在侧屋施法 | 击倒亡灵法师 |
| M6 | Warg Pens / 座狼兽栏 | 困难 | 地精与座狼和兽人驯兽人从两道门杀出 | 击倒驯兽人 |
| D1 ★ | Green Tide / 绿潮压境 | 困难 | 地精、兽人和座狼从预告方向冲锋 | 击退战帮 |
| D2 | Long Winter / 寒夜狼群 | 精英 | 冬狼和普通狼从相邻两侧逼近 | 击退狼群 |
| D3 | Hired Guns / 雇佣枪手 | 精英 | 侏儒和矮人枪手在射程边缘展开 | 击退佣兵 |
| D4 | The Unburied / 无眠者行军 | 英雄 | 骷髅步兵缓慢推进，后排弓手跟进 | 击退亡灵军团 |
| D5 | Emberfall / 焚风来客 | 英雄 | 野生天穹龙和少量龙裔护卫形成空地夹击 | 击退龙群 |
| D6 | Last Contract / 最后的委托 | 传奇 | 叛逃的精英冒险者带着治疗、反制与重装前排来袭 | 击退冒险团 |

Before implementation, validate objective feasibility against each actual variant. First test five starred contracts across the four entry paths, then reuse those paths for the remainder. Do not create new monster definitions or a stealth system for this list.
