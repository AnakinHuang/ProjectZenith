# 天顶计划 v1.0.0 / 四套预设 / Project Zenith v1.0.0 presets

- 预设顺序为 Fargo 魂灵、灾厄、原版。自定义独立保存，初始值与灾厄相同。对应设置位于服务端配置。
- 天顶剑以相同套装、无剑印且都不计套装回响的武器输出作为参照，1150 表示无限大地的 1.15 倍。
- 每档 92 个参数。[天顶重铸 / Zenith Reforging](reforging.md) 由四套预设共用。Fargo 魂灵的 52 项强度加成按灾厄基准上调，取整后平均增加 25.34%。其余参数包括触发间隔及通用机制。
- Local appearance settings never alter damage. All four profiles retain independent overrides. Zenith uses native damage relative to Earth and has a separate echo control.

以下为新档位初始值。自定义初始值与灾厄一致。1000 毫秒为 1 秒。每个字段均可单独设置。

Each profile stores separate values. Custom starts at Calamity defaults. Fargo's Souls increases 52 power settings by an average of 25.34% after rounding. The Zenith reference of 1150 means 1.15 times Earth's nominal output with the same armor, no Sigil and no set echoes. Actual fights vary. 1000 ms equals one second.

设置中可输入毫秒。装备提示按实际生效的时间换算成秒。下表给出游戏内设置的数值，旧版存档会自动读取。

## 通用属性 / General stats

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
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

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 护盾每层充能时间（毫秒） / Ward charge time (ms) | 2500 | 2500 | 2500 | 2500 | 500 - 10000 |
| 一至两层格挡减伤（%） / Block at one or two layers (%) | 35 | 40 | 50 | 40 | 0 - 90 |
| 三层格挡减伤（%） / Block at three layers (%) | 55 | 65 | 81 | 65 | 0 - 95 |
| 第四层闪避冷却（秒） / Dodge cooldown (s) | 30 | 30 | 30 | 30 | 5 - 120 |

## 第一分形回响与天顶剑 / First Fractal echoes and Zenith

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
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

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 剑印的手套加成（%） / Glove bonus increase (%) | 25 | 25 | 25 | 25 | 0 - 100 |
| 其他武器全解放加成（%） / Unbound bonus for other weapons (%) | 25 | 25 | 25 | 25 | 0 - 100 |
| 剑印回响间隔（毫秒） / Sigil echo delay (ms) | 167 | 167 | 167 | 167 | 67 - 750 |
| 灾厄剑印回响间隔（毫秒） / Calamity Sigil echo delay (ms) | 133 | 133 | 133 | 133 | 67 - 750 |
| 回响间隔最多缩短（%） / Max echo delay reduction (%) | 25 | 25 | 25 | 25 | 0 - 45 |
| 天顶剑充能与冷却加速（%） / Zenith recovery speed (%) | 10 | 10 | 10 | 10 | 0 - 30 |

## 日耀 / 近战与冲撞 / Solar / Melee and dash

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 胸甲近战攻速（%） / Melee speed (%) | 25 | 35 | 44 | 35 | 0 - 150 |
| 近战武器尺寸（%） / Melee size (%) | 35 | 35 | 44 | 35 | 0 - 150 |
| 冲撞基础伤害 / Base dash damage | 225 | 450 | 563 | 450 | 1 - 3000 |
| 冲刺间隔（毫秒） / Dash cooldown (ms) | 600 | 600 | 600 | 600 | 400 - 3000 |
| 日耀无敌时间（毫秒） / Solar immunity (ms) | 267 | 267 | 267 | 267 | 0 - 400 |

## 星璇 / 远程与穿隙 / Vortex / Ranged and rifts

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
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

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 战盔魔力上限加成 / Mana from helm | 180 | 300 | 375 | 300 | 0 - 600 |
| 魔法耗魔降低（%） / Magic mana cost reduction (%) | 35 | 45 | 56 | 45 | 0 - 95 |
| 初始魔法增伤（%） / Initial magic damage bonus (%) | 20 | 25 | 31 | 25 | 0 - 150 |
| 满层魔法增伤（%） / Max stack magic damage bonus (%) | 50 | 50 | 63 | 50 | 0 - 200 |
| 基础魔弹尺寸加成（%） / Initial projectile size bonus (%) | 35 | 35 | 44 | 35 | 0 - 150 |
| 满层魔弹尺寸加成（%） / Full projectile size bonus (%) | 50 | 50 | 63 | 50 | 0 - 200 |
| 共振每层充能（毫秒） / Resonance per layer (ms) | 1500 | 1500 | 1500 | 1500 | 500 - 4000 |
| 共振保留时间（毫秒） / Resonance grace period (ms) | 1000 | 1000 | 1000 | 1000 | 167 - 4000 |
| 共振每层消散时间（毫秒） / Time per stack lost (ms) | 500 | 500 | 500 | 500 | 83 - 2000 |
| 每层每秒生命恢复 / Life per layer per second | 3 | 3 | 4 | 3 | 0 - 30 |
| 每层每秒魔力恢复 / Mana per layer per second | 10 | 10 | 12 | 10 | 0 - 60 |

## 星尘 / 召唤与挥鞭 / Stardust / Summons and whips

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 战盔仆从栏位 / Minions from helm | 3 | 5 | 6 | 5 | 0 - 12 |
| 套装额外仆从栏位 / Minions from set | 5 | 10 | 13 | 10 | 0 - 25 |
| 护胫哨兵栏位 / Sentries from greaves | 1 | 2 | 2 | 2 | 0 - 10 |
| 套装额外哨兵栏位 / Sentries from set | 2 | 4 | 6 | 4 | 0 - 20 |
| 鞭长加成（%） / Whip range (%) | 35 | 35 | 44 | 35 | 0 - 150 |
| 召唤武器挥鞭伤害（%） / Whip damage with summons (%) | 75 | 75 | 94 | 75 | 1 - 150 |
| 其他武器挥鞭伤害（%） / Whip damage with other weapons (%) | 50 | 50 | 63 | 50 | 1 - 120 |
| 召唤武器挥鞭间隔（%） / Whip delay with summons (%) | 100 | 100 | 100 | 100 | 50 - 300 |
| 其他武器挥鞭间隔（%） / Whip delay with other weapons (%) | 100 | 100 | 100 | 100 | 50 - 300 |

## 皇天 / 盗贼与黑洞 / Empyrean / Rogue and gravity wells

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 普通锁敌距离（像素） / Normal lock-on range (px) | 1600 | 1600 | 1600 | 1600 | 0 - 4000 |
| 潜伏锁敌距离（像素） / Stealth lock-on range (px) | 2200 | 2200 | 2200 | 2200 | 0 - 4000 |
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

| Setting / 项目 | Vanilla / 原版 | Calamity / 灾厄 | Fargo 魂灵 | Custom / 自定义 | Range / 范围 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 翼靴跑速加成（%） / Boot speed (%) | 18 | 18 | 18 | 18 | 0 - 100 |
| 全套跑步加速度（%） / Set running acceleration (%) | 50 | 50 | 50 | 50 | 0 - 150 |
| 全套飞行时间（毫秒） / Set flight time (ms) | 6500 | 6500 | 6500 | 6500 | 1000 - 30000 |
| 单穿飞行时间（毫秒） / Solo flight time (ms) | 6000 | 6000 | 6000 | 6000 | 1000 - 30000 |
| 全套悬停速度与加速度（%） / Set hover speed and acceleration (%) | 100 | 100 | 100 | 100 | 50 - 200 |
| 每把翼剑基础伤害 / Base damage per wing blade | 150 | 200 | 250 | 200 | 1 - 2500 |
| 全套每剑蓄能（毫秒） / Charge per wing blade (ms) | 1000 | 1000 | 1000 | 1000 | 200 - 4000 |
| 六剑单轮回复上限 / Set healing limit per volley | 18 | 24 | 30 | 24 | 0 - 200 |
