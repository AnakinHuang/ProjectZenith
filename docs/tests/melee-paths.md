# 高攻速命中与自动跃障 / Fast melee hits and auto-vault

2026-12-28 · Project Zenith 1.3.3 local build · Terraria 1.4.4.9 · tModLoader 2026.10.3.1

## 帧数 / Timing

在毕业角色副本上逐帧检查正反挥、陨石、骷髅、第三击和主弹体命中。鞭子与长矛先开启轨迹检查再测动画。下表取本轮测点能稳定完成动作的最短帧数，默认多保留 1 帧。不同的武器脚本可能需要单独调整。

The calibration uses a copy of a late-game character. The minimums below refer to the tested attacks and distances. Whip and spear timing was measured with path checks enabled. Defaults add one tick for timing variation.

| 攻击 / Attack | 最短通过 / First passing duration | 默认 / Default | 依据 / Observation |
| --- | ---: | ---: | --- |
| 无限大地 / Earth | 6 | 7 | 5 帧无陨石，6 帧两个方向均能命中 / Both swing directions and meteors returned at 6. |
| 盖尔大剑 / Gael's Greatsword | 2 | 3 | 1 帧没有第三击大骷髅 / The large skull returned at 2. |
| 鞭子 / Whips | 3 | 4 | 1、2 帧各有 11 个零命中点，3 至 8 帧均为 0 / 11 misses at either 1 or 2, none at 3 through 8. |
| 长矛 / Spears | 2 | 3 | 16 倍压力测试中 1 帧全空，2 至 4 帧均能命中 / The 16× stress case missed at 1 and hit at 2 through 4. |

## 定点测试 / Stationary target

隔离运行时使用 27 个配套模组，包括灾厄 2.2.4、星海苍穹 2.2.0.1、EVS 5.1.3 和 Ultimate Potions 1.5.0.2。使用未重铸的测试武器，保留角色装备与增益。对照组和保护组都将全解放饰品近战攻速临时设为每条 +4%。每个测点持续 180 刻，统计主弹体对 32 × 48 像素静止目标的命中。悠悠球测试 70、120、200 像素，鞭子测试 64、140、240、360、540 像素，刺击测试 42、65、96、150、220 像素，其余测试 60、105、128、196、310 像素。

Each cell counts weapon and distance pairs with zero main-projectile hits. Both runs used the same character, unprefixed test weapons and an in-memory +4% Unbound melee speed setting. The harness exercised item and projectile updates for 180 ticks against a fixed 32 × 48 target. It excludes secondary projectiles, minions and direct contact with the item. It does not measure full combat DPS or multiplayer latency.

| 武器组 / Group | 关闭 / Off | 默认保护 / Protected |
| --- | ---: | ---: |
| 原版鞭子 / Vanilla whips | 31 / 45 | 0 / 45 |
| 模组鞭子 / Modded whips | 10 / 35 | 0 / 35 |
| 悠悠球 / Yoyos | 0 / 12 | 0 / 12 |
| 连枷 / Flails | 5 / 45 | 0 / 45 |
| 回旋与飞锤 / Returning weapons and hammers | 44 / 45 | 0 / 45 |
| 长矛 / Spears | 15 / 15 | 0 / 15 |
| 其他对照 / Other controls | 9 / 35 | 0 / 35 |
| 合计 / Total | 114 / 232 | 0 / 232 |

关闭保护时的 232 组命中次数与改动前相同。打开保护后，各组记录的发射速度与关闭时相同。另以饰品攻速 0% 重测，结果为 0 / 232。1 倍近战攻速时有五把连枷够不到 310 像素处的目标，均未补造命中。

All 232 launch speeds matched with protection on and off. The opt-out run reproduced all original hit counts. With 0% Unbound accessory speed, all 232 protected cases registered hits. Five flails at 1× melee speed still fell short at 310 pixels. The fallback never extended their reach.

## 飞斧与飞锤 / Returning projectiles

在同一份角色副本上，用隔离测试代码将使用时间与动画同时压到 1、2、3、4 帧。9 把回旋类武器各测 5 个距离，另测未强制帧数的基线。开启轨迹保护时，每档的 45 个测点都能命中。关闭保护后，1 帧和 4 帧各有 44 个测点完全落空。圣骑士锤和疯狂飞斧在 1 帧时各距离均命中 18 次，3 帧、4 帧时均为 15 次。因此这类武器保留自身出手节奏，不添加统一帧数下限。测点有命中不等于不同节奏的总伤害相同。

The isolated harness forced both use time and animation to 1, 2, 3 or 4 ticks. All 45 weapon and distance pairs registered hits at every tested duration and at normal timing with path protection. Without it, 44 pairs missed entirely at both 1 and 4 ticks. Paladin’s Hammer and Possessed Hatchet each landed 18 hits per distance at 1 tick and 15 at 3 or 4 ticks. A longer use time can reduce throughput.

## 龙与受击反击 / Dragons and retaliation

在每个配置下交替启用和关闭独立命中冷却。将穿透攻击先打或后打，分别检查目标的玩家冷却、龙头共享的各节冷却、受击落星与蜂群，以及另一位玩家的计时。保留负值标记和不可受伤目标的判定。原版荆棘、仙人掌套、海龟套的直接反伤走玩家碰撞流程，未改动。真实受击额外验证星星斗篷与蜂巢的弹体来源。测试中的模拟角色和敌人不会保存到世界。

CooldownProbe uses actual damage and player contact code with temporary players and targets. It covers both attack orders, blocked targets, another owner's timer, all four Stardust Dragon segments, the Zenith Dragon, four cloak stars, six bee accessories and ordinary weapon projectiles. Vanilla bees share a ten-tick interval. Existing modded static cooldowns remain in effect. The test also checks that turning the setting off restores the original behavior.

## 回归 / Regression

- 在隔离测试构建中加入 VaultProbe、PathProbe、TimingProbe、DashProbe、ReforgeProbe、CooldownProbe 和 AudioProbe，使用独立存档目录启动离线专服，在世界选择前检查输出。发布构建须排除这些文件。
- Run those seven probes in a disposable build under a separate save directory with `-server -nosteam`. They run before world selection. Omit all probes from public builds.
- 自动跃障覆盖大世界第 500、2048、5000、8250 列，第 300、1200、2047、2048、2049、2250 行及左右两个方向，包含开关、真实跳跃输入和关闭后的再次启用。
- Movement checks cover 48 positions and directions, including both sides of the deep-world precision boundary, held Jump and changing the setting during a hop.
- PathProbe covers fast travel, missed and already-hit endpoints, oblique and parallel lines, a solid wall, teleports, hostile and secondary shots, external-only speed, global opt-in and opt-out.
