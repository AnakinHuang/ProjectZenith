# PZ 1.3.0 and OTC 5.1.0 RC2 / 联动验证

2026-12-25 · Terraria 1.4.4.9 · tModLoader 2026.10.3.1

The candidate builds keep PZ on both sides and OTC client-only. Tests ran in isolated profiles using fresh players. The equipment tests reproduced the relevant slots without saving an existing character. These checks cover game logic and render dispatch. They do not measure frame rate or validate actual pixels, sound or live multiplayer.

PZ 保持双端，OTC 保持仅客户端。测试在独立目录运行，以临时角色复现相关配装。验证范围包括装备结算、动作状态、绘制分发和部分粒子生成。未测实际画面、帧率、音效或真人联机。

## Environment / 环境

Calamity Mod 2.2.4, Fargo's Souls 2.0.0.9, Fargo's Mutant 3.4.0.4, Calamity - Fargo's Souls DLC 1.3, Luminance 1.0.14, DAYBREAK 2.4.1, FargoSeeds 1.0.2 and Thorium 1.7.3.0. The combined profile also loaded both music dependencies. HPE served as a reference only.

| Check / 项目 | Result / 结果 |
| --- | --- |
| PZ candidate with the crossover | 60,506 checks passed, including free aim, pressure, gloves and poses. The wing probe also passed. |
| PZ candidate with the crossover and Thorium | 238 external equipment and integration checks passed. Switching functional vanity off and on twice gave speed tiers of 20%, 25%, 20%, 25%. Shield bash stayed at 1,000. The inventory accessory never counted. |
| PZ compatibility probe | 3,436 checks passed in the combined profile, including class round trips, lunar recipes, native cooldown, debuffs, orbit ownership, cooldown reduction and cancellation. |
| OTC disposable client simulation | 2,289 checks passed. Covered 1,169 registered hazards, all 49 protected Mutant tools and cues, friendly rewards, draw exclusions, detached trails and Reaver spark suppression. |
| PZ and OTC integration | 2,332 checks passed. Tested 360 poses and the hidden path. |
| Loading | Baseline AQoL, Calamity, Mutant, Souls with prerequisites, Thorium, crossover and crossover with Thorium reached world selection in separate profiles. |

## Mechanics / 机制

- 生效饰品经原版装备流程和 EVS 回调读取。虚空腰带提供高档速度，阿斯加德之庇护提供盾击，闪避围巾将基础冷却从 36 帧缩为 27 帧。龙涎香的额外恢复另计。冲刺未结束时不会重新发动。身上的常驻防御与减伤仍由原模组提供。
- The movement curve uses PZ speed tiers. Ambergris adds a decaying opening impulse. The movement solver caps each step at 48 pixels. In the unobstructed pose calculation, a 25% speed tier plus Ambergris increased Solar travel from 480 to about 813 pixels and Vortex travel from 504 to about 824. Wall allowance stayed capped at 20 tiles.
- 盾击与饰品附伤并入天顶套命中。爆炸单独结算一次，分节敌怪按同一生命池去重。该处理保留原有日耀和星璇判定范围及两者伤害比例。独立主动技能和有实际攻击作用的蓄能弹幕保留。
- Thorium's registered weapons included 112 throwers, 80 healer attacks and 127 bard instruments. Pill works as a held item or ammunition. Baseball is ammunition. The actual recipes for Celestial Crown, White Dwarf Mask and Shooting Star Hat all required class fragments and Luminite Bars at the Ancient Manipulator. This version reuses Empyrean and Nebula.
- OTC 新增的已审核来源包括魂灵、突变和联动模组。DLC 的 Luminance 火花与独立轨迹按来源处理。DAYBREAK 和 FargoSeeds 在该配置中未发现需要单独处理的玩家发射点。版本不匹配时不修改对应粒子调用。

## Reproduction / 复测

Use a separate tModLoader save directory and mod path with Steam disabled. Copy [CompatibilityProbe.cs.txt](CompatibilityProbe.cs.txt) and [OpacityProbe.cs.txt](OpacityProbe.cs.txt) to the temporary PZ source as C# files. For render dispatch, use a disposable OTC copy with side set to Both and compile its docs/zero_opacity_probe.cs.txt in the source root. The probe supplies a simulated local player and a draw sink. Production builds exclude all probes. The external equipment harness uses a separate test mod.

- 双开及瑟银环境中，比较日耀冲撞、虚化穿隙、冲墙和反向输入。核对普通时装栏、EVS 功能化时装栏与背包之间的差别。
- 分别检查 0%、1%、100%、排除名单、玩家对战与敌方预警。图形客户端仍需检查混合着色器、分层顺序、多人旁观和实际帧率。
- Review the original Fargo logs separately. The same two AddStat errors and one missing SeaFood key appeared in the profile without AQoL. The OTC build emitted 101 CS1701 runtime reference warnings for Newtonsoft.Json. Both candidate builds compiled without errors.

## SHA-256

| Package | SHA-256 |
| --- | --- |
| ProjectZenith.tmod | 1f2d3ba49e1fdb16f5dee6675fba3953a1656283222e68994d947cb6991473af |
| ProjectileEffectOpacity.tmod | 4786aa1f16178b15e008ecdae60945b5e1a928d10ef92a1aa9e5d18ef4472b08 |
