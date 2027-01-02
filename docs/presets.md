# Project Zenith v2.2.0 presets / 天顶计划 v2.2.0 四套预设

[Project Zenith](../README.md) / [Player guide / 玩家指南](guide.md) / [Reforging / 天顶重铸](reforging.md)

[Returning from v1.4 / 旧档升级](guide.md#upgrade) / [Boss shields and dodge / Boss 护盾与闪避](trials.md)

The server keeps a separate set of values for each profile. On first use, the game looks for Fargo's Souls, then Calamity, then falls back to Vanilla. Custom starts with Calamity values. Reforging settings are shared. Local appearance choices never change damage.

每套预设独立保存一组参数。首次配置时，服务端依次检查 Fargo 魂灵和灾厄，均未启用时选择原版。自定义以灾厄数值为起点。四套预设共用重铸设置。客户端外观选项不影响伤害。

| Reading the tables / 读表提示 | English | 简体中文 |
| --- | --- | --- |
| Fargo | 52 defaults differ from Calamity. Their individual percentage increases average 25.82% after rounding the settings. Actual damage depends on the build. | 与灾厄有差异的 52 项默认值，按取整后的数值逐项计算增幅，平均为 25.82%。实际伤害还取决于配装。 |
| Zenith / 天顶剑 | 1150 means 1.15 times Earth's theoretical DPS with the same armor, no Sigil and no echoes on either weapon. Actual fights vary. | 1150 表示天顶剑理论秒伤为无限大地的 1.15 倍。两者穿同一套盔甲、不戴剑印，均不计回响。实战表现会有差异。 |
| Time / 时间 | 1000 ms equals 1 second. Equipment tooltips show effective times in seconds. | 1000 毫秒等于 1 秒。装备提示按实际生效时间换算成秒。 |

## 通用属性 / General stats

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 战盔防御 / Helm defense | 36 | 56 | 70 | 56 | 0 - 150 |
| 胸甲防御 / Chest defense | 48 | 76 | 95 | 76 | 0 - 180 |
| 护胫防御 / Greaves defense | 36 | 56 | 70 | 56 | 0 - 150 |
| 战盔全伤害（%） / Helm damage bonus (%) | 20 | 25 | 31 | 25 | 0 - 100 |
| 胸甲全伤害（%） / Plate damage bonus (%) | 25 | 30 | 38 | 30 | 0 - 100 |
| 护胫全伤害（%） / Greaves damage bonus (%) | 15 | 20 | 25 | 20 | 0 - 100 |
| 三件套额外全伤害（%） / Set damage (%) | 30 | 50 | 62 | 50 | 0 - 200 |
| 战盔暴击率（%） / Helm crit chance (%) | 12 | 16 | 20 | 16 | 0 - 50 |
| 胸甲暴击率（%） / Plate crit chance (%) | 12 | 16 | 20 | 16 | 0 - 50 |
| 护胫暴击率（%） / Greaves crit chance (%) | 12 | 16 | 20 | 16 | 0 - 50 |
| 胸甲生命上限加成 / Life from plate | 80 | 150 | 188 | 150 | 0 - 500 |
| 套装生命上限加成（%） / Set life bonus (%) | 20 | 30 | 38 | 30 | 0 - 100 |
| 护胫疾行移速（%） / Stride speed (%) | 35 | 35 | 35 | 35 | 0 - 150 |
| 护胫疾行加速度（%） / Stride acceleration (%) | 60 | 60 | 60 | 60 | 0 - 200 |

## 天顶护盾与闪避 / Ward and dodge

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 护盾每层充能时间（毫秒） / Ward charge time (ms) | 2500 | 2500 | 2500 | 2500 | 500 - 10000 |
| 一至两层格挡减伤（%） / Block at one or two layers (%) | 35 | 40 | 50 | 40 | 0 - 90 |
| 三层格挡减伤（%） / Block at three layers (%) | 55 | 65 | 81 | 65 | 0 - 95 |
| 第四层闪避冷却（秒） / Dodge cooldown (s) | 30 | 30 | 30 | 30 | 5 - 120 |

## 第一分形回响与天顶剑 / First Fractal echoes and Zenith

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 近战交叉主斩（%） / Primary melee slash (%) | 150 | 225 | 281 | 225 | 1 - 400 |
| 天顶剑专属回响伤害（%） / Zenith echo damage (%) | 85 | 150 | 188 | 150 | 1 - 400 |
| 交叉回斩（%） / Crossing return (%) | 50 | 75 | 94 | 75 | 1 - 200 |
| 其他职业回响伤害（%） / Other classes' echo damage (%) | 100 | 150 | 188 | 150 | 1 - 300 |
| 近战回响间隔（毫秒） / Melee interval (ms) | 200 | 200 | 200 | 200 | 67 - 1500 |
| 近战引导回响间隔（毫秒） / Channeled melee echo delay (ms) | 400 | 400 | 400 | 400 | 100 - 2000 |
| 其他回响间隔（毫秒） / Other interval (ms) | 500 | 500 | 500 | 500 | 100 - 2000 |
| 其他引导回响间隔（毫秒） / Other channeled echo delay (ms) | 667 | 667 | 667 | 667 | 100 - 3000 |
| 仆从与哨兵回响间隔（毫秒） / Minion and sentry echo delay (ms) | 750 | 750 | 750 | 750 | 133 - 3000 |
| 天顶剑全解放加成（%） / Zenith Unbound bonus (%) | 25 | 25 | 25 | 25 | 0 - 100 |
| 天顶回响间隔（毫秒） / Zenith interval (ms) | 100 | 100 | 100 | 100 | 33 - 500 |
| 灾厄天顶回响间隔（毫秒） / Zenith interval with Calamity (ms) | 67 | 67 | 67 | 67 | 33 - 500 |
| 天顶剑秒伤（无限大地为 1000） / Zenith DPS (Earth = 1000) | 1150 | 1150 | 1150 | 1150 | 1000 - 2500 |

## 天顶剑印与攻速 / Zenith Sigil and attack speed

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 剑印的手套加成（%） / Glove bonus increase (%) | 25 | 25 | 25 | 25 | 0 - 100 |
| 其他武器全解放加成（%） / Unbound bonus for other weapons (%) | 25 | 25 | 25 | 25 | 0 - 100 |
| 剑印回响间隔（毫秒） / Sigil echo delay (ms) | 167 | 167 | 167 | 167 | 67 - 750 |
| 灾厄剑印回响间隔（毫秒） / Calamity Sigil echo delay (ms) | 133 | 133 | 133 | 133 | 67 - 750 |
| 回响间隔最多缩短（%） / Max echo delay reduction (%) | 25 | 25 | 25 | 25 | 0 - 45 |
| 天顶剑充能与冷却加速（%） / Zenith recovery speed (%) | 10 | 10 | 10 | 10 | 0 - 30 |

<a id="melee-timing"></a>

## Melee timing and hit detection / 近战挥击与轨迹保护

**Zenith Reforging / Melee timing and hit detection** checks for speed from your Project Zenith gear, set or modifiers. Enable **Include other speed sources** to extend it to other builds. A held weapon above +300% attack speed (over 4× base) can need protection, and a potion can cut its animation short at a lower speed. Only short use times and animations are raised. The host can set each minimum from 1 to 30 game updates (about 17 to 500 ms).

**天顶重铸 / 近战挥击与轨迹保护** 默认检查天顶计划装备、套装或词缀实际提供的加速。开启 **全局保护近战与鞭子** 可覆盖其他来源。面板攻速加成超过 300%（总攻速超过 4 倍）或实际帧数过低时检查挥击。药水也可能让面板未到 4 倍的武器提前收招。仅补足过短的动作和使用间隔。房主可以分别调节下限，范围 1 至 30 帧，约 17 至 500 毫秒。

| Attack / 动作 | Frames (approx. time) / 帧数（约合时间） | Example / 示例 |
| --- | ---: | --- |
| Held swing / 持有型挥击 | 7 (117 ms) | Earth / 无限大地 |
| Direct swing / 普通挥击 | 3 (50 ms) | Gael's Greatsword / 盖尔大剑 |
| Whip / 挥鞭 | 4 (67 ms) | Kaleidoscope / 万花筒 |
| Spear thrust / 长矛突刺 | 3 (50 ms) | Gungnir / 永恒之枪 |

**Protect fast projectiles and whips** checks for missed contact between adjacent whip segments and along supported thrusts, flail launches, boomerangs, axes and hammers. It also covers the Terra Blade beam and Daybreak. Fast shots keep their launch speed. A vanilla spear that would outrun its own hit check stays inside that distance for the affected step. Yoyos and apparition whips keep their own behavior.

**保护高速弹体与鞭子** 会检查相邻鞭节之间的空隙，以及长矛、连枷、回旋镖、飞斧和飞锤本次移动实际经过的路径。泰拉刃剑气和破晓之光也在支持范围内。保留原有发射速度。原版长矛单步伸展超过自身命中判定距离时，只收回该步越界的部分。悠悠球和星尘神影挥鞭保持原样。

Switch off **Protect fast projectiles and whips** to keep only the first two swing minimums. Switching off **Protect melee and whip hits** disables all four minimums and path checks. The separate Unbound speed curve stays in effect.

关闭 **保护高速弹体与鞭子** 后，仅保留前两类挥击的帧数保护。关闭 **保护近战与鞭子命中** 会停用四类帧数保护和轨迹检查。全解放词缀自身的攻速限制独立生效。

## 日耀 / 近战与冲撞 / Solar / Melee and dash

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 胸甲近战攻速（%） / Melee speed (%) | 25 | 35 | 44 | 35 | 0 - 150 |
| 近战武器尺寸（%） / Melee size (%) | 35 | 35 | 44 | 35 | 0 - 150 |
| 冲撞基础伤害 / Base dash damage | 225 | 450 | 563 | 450 | 1 - 3000 |
| 冲刺间隔（毫秒） / Dash cooldown (ms) | 600 | 600 | 600 | 600 | 400 - 3000 |
| 日耀无敌时间（毫秒） / Solar immunity (ms) | 267 | 267 | 267 | 267 | 0 - 400 |

## 星璇 / 远程与穿隙 / Vortex / Ranged and rifts

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 虚化冲刺无敌时间（毫秒） / Phase dash immunity (ms) | 367 | 367 | 367 | 367 | 0 - 600 |
| 星璇穿隙冷却（秒） / Vortex Rift cooldown (s) | 4 | 4 | 4 | 4 | 1 - 60 |
| 护胫节弹概率（%） / Ammo conservation (%) | 30 | 30 | 38 | 30 | 0 - 100 |
| 常态镜射伤害（%） / Mirror damage (%) | 50 | 50 | 63 | 50 | 1 - 100 |
| 虚化镜射伤害（%） / Phased mirror damage (%) | 65 | 65 | 81 | 65 | 1 - 150 |
| 虚化远程伤害（%） / Phased ranged damage (%) | 20 | 25 | 31 | 25 | 0 - 100 |
| 虚化远程暴击率（%） / Ranged crit in phase (%) | 15 | 15 | 19 | 15 | 0 - 60 |
| 虚化弹速加成（%） / Phased shot speed (%) | 20 | 20 | 25 | 20 | 0 - 100 |
| 虚化仇恨降低量 / Phased aggro reduction | 1200 | 1200 | 1200 | 1200 | 0 - 2500 |

## 星云 / 魔法与共振 / Nebula / Magic and resonance

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 战盔魔力上限加成 / Mana from helm | 180 | 300 | 375 | 300 | 0 - 600 |
| 魔法耗魔降低（%） / Magic mana cost reduction (%) | 35 | 45 | 56 | 45 | 0 - 95 |
| 初始魔法增伤（%） / Initial magic damage bonus (%) | 20 | 25 | 31 | 25 | 0 - 150 |
| 三至四层魔法增伤（%） / Magic damage at stacks 3 and 4 (%) | 50 | 50 | 63 | 50 | 0 - 200 |
| 基础魔弹尺寸加成（%） / Initial projectile size bonus (%) | 35 | 35 | 44 | 35 | 0 - 150 |
| 三层魔弹尺寸加成（%） / Third-stack size bonus (%) | 50 | 50 | 63 | 50 | 0 - 200 |
| 四层魔弹尺寸加成（%） / Fourth-stack size bonus (%) | 100 | 100 | 100 | 100 | 0 - 200 |
| 四层魔法暴击率加成（百分点） / Fourth-stack magic crit (points) | 10 | 10 | 10 | 10 | 0 - 100 |
| 生命转魔力所需瓶数 / Life to mana bottles | 1 | 1 | 1 | 1 | 1 - 10 |
| 生命转魔力冷却（秒） / Life to mana cooldown (s) | 0 | 0 | 0 | 0 | 0 - 120 |
| 魔力转生命所需瓶数 / Mana to life bottles | 1 | 1 | 1 | 1 | 1 - 10 |
| 魔力转生命冷却（秒） / Mana to life cooldown (s) | 15 | 15 | 15 | 15 | 0 - 120 |
| 前三层每层充能（毫秒） / Time per stack, 1 to 3 (ms) | 1500 | 1500 | 1500 | 1500 | 500 - 4000 |
| 共振保留时间（毫秒） / Resonance grace period (ms) | 1000 | 1000 | 1000 | 1000 | 167 - 4000 |
| 共振每层消散时间（毫秒） / Time per stack lost (ms) | 500 | 500 | 500 | 500 | 83 - 2000 |
| 每层每秒生命恢复 / Life per layer per second | 3 | 3 | 4 | 3 | 0 - 30 |
| 每层每秒魔力恢复 / Mana per layer per second | 10 | 10 | 12 | 10 | 0 - 60 |

The fourth stack takes as long as the first three combined. At the defaults, the third stack arrives at 4.5 seconds and the fourth at 9 seconds. Damage stops rising at three stacks. [See the fourth stack and Twin Streams](guide.md#streams-en).

第四层的充能时间等于前三层之和。默认 4.5 秒达到三层，9 秒达到四层。伤害加成止于第三层。[查看星云第四层与双生星流](guide.md#streams-zh)。

## 星尘 / 召唤与挥鞭 / Stardust / Summons and whips

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 战盔仆从栏位 / Minions from helm | 3 | 5 | 6 | 5 | 0 - 12 |
| 套装额外仆从栏位 / Minions from set | 5 | 10 | 13 | 10 | 0 - 25 |
| 护胫哨兵栏位 / Sentries from greaves | 1 | 2 | 2 | 2 | 0 - 10 |
| 套装额外哨兵栏位 / Sentries from set | 2 | 4 | 6 | 4 | 0 - 20 |
| 鞭长加成（%） / Whip range (%) | 35 | 35 | 44 | 35 | 0 - 150 |
| 召唤武器挥鞭伤害（%） / Whip damage with summons (%) | 75 | 75 | 94 | 75 | 1 - 150 |
| 天顶星尘龙基础伤害 / Zenith Stardust Dragon base damage | 110 | 220 | 275 | 220 | 1 - 3000 |
| 其他武器挥鞭伤害（%） / Whip damage with other weapons (%) | 50 | 50 | 63 | 50 | 1 - 120 |
| 召唤武器挥鞭间隔（%） / Whip delay with summons (%) | 100 | 100 | 100 | 100 | 50 - 300 |
| 其他武器挥鞭间隔（%） / Whip delay with other weapons (%) | 100 | 100 | 100 | 100 | 50 - 300 |

## 皇天 / 盗贼与黑洞 / Empyrean / Rogue and gravity wells

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 皇天普通锁敌距离（像素） / Empyrean normal lock-on range (pixels) | 1600 | 1600 | 1600 | 1600 | 0 - 4000 |
| 皇天潜伏锁敌距离（像素） / Empyrean stealth lock-on range (pixels) | 2200 | 2200 | 2200 | 2200 | 0 - 4000 |
| 潜伏上限 / Maximum stealth | 130 | 130 | 163 | 130 | 10 - 300 |
| 潜伏回复（%） / Stealth regeneration (%) | 20 | 20 | 25 | 20 | 0 - 150 |
| 盗贼弹速（%） / Rogue velocity (%) | 15 | 15 | 19 | 15 | 0 - 100 |
| 潜伏攻击伤害（%） / Stealth strike bonus (%) | 25 | 25 | 31 | 25 | 0 - 150 |
| 潜伏攻击补充充能（毫秒） / Stealth ward charge (ms) | 500 | 500 | 500 | 500 | 0 - 2000 |
| 潜伏攻击缩短闪避冷却（毫秒） / Stealth dodge recovery (ms) | 1000 | 1000 | 1000 | 1000 | 0 - 5000 |
| 普通黑洞每秒伤害（%） / Normal pulse per second (%) | 15 | 15 | 19 | 15 | 1 - 100 |
| 潜伏黑洞每秒伤害（%） / Stealth pulse per second (%) | 30 | 30 | 38 | 30 | 1 - 150 |
| 普通坍缩伤害（%） / Normal collapse (%) | 95 | 95 | 119 | 95 | 1 - 400 |
| 潜伏坍缩伤害（%） / Stealth collapse (%) | 217 | 217 | 271 | 217 | 1 - 600 |
| 黑洞最长存续时间（秒） / Gravity well lifetime cap (s) | 30 | 30 | 30 | 30 | 10 - 60 |

## 天顶之翼 / 飞行与六剑 / Zenith Wings / Flight and volley

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo's Souls / Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 翼靴跑速加成（%） / Boot speed (%) | 18 | 18 | 18 | 18 | 0 - 100 |
| 全套跑步加速度（%） / Set running acceleration (%) | 50 | 50 | 50 | 50 | 0 - 150 |
| 全套飞行时间（毫秒） / Set flight time (ms) | 6500 | 6500 | 6500 | 6500 | 1000 - 30000 |
| 单穿飞行时间（毫秒） / Solo flight time (ms) | 6000 | 6000 | 6000 | 6000 | 1000 - 30000 |
| 全套悬停速度与加速度（%） / Set hover speed and acceleration (%) | 100 | 100 | 100 | 100 | 50 - 200 |
| 每把翼剑基础伤害 / Base damage per wing blade | 150 | 200 | 250 | 200 | 1 - 2500 |
| 全套每剑蓄能（毫秒） / Charge per wing blade (ms) | 1000 | 1000 | 1000 | 1000 | 200 - 4000 |
| 六剑单轮回复上限 / Set healing limit per volley | 18 | 24 | 30 | 24 | 0 - 200 |
