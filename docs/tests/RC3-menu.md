# Project Zenith 1.3.0 RC3 / 主菜单崩溃回归

2026-12-25 · Terraria 1.4.4.9 · tModLoader 2026.10.3.1 · [GitHub #1](https://github.com/AnakinHuang/ProjectZenith/issues/1)

The reported 1.1.0 client failed inside `SwordAspect.HeldName` while building the first tooltip line. A synthetic item with a positive type and no per-item globals reproduces that stack without the player's other mods. The log does not identify the specific item.

玩家日志中的异常发生在生成提示框首行时。只需一个有类型但尚未初始化模组数据的临时物品，即可在旧版重现同一段调用栈。日志无法确定当时悬停的具体物品。

RC3 leaves menu names to the original hook chain. In a world it checks the slot bounds and type before reading the per-item display. Only a matching active display can bypass the native affix pass.

主菜单沿用原有的名称处理流程。世界内先检查物品数据槽的范围和类型，仅对当前已激活、名称和前缀均匹配的武器使用全解放名称。

| Build / 版本 | Profile / 环境 | Result / 结果 |
| --- | --- | --- |
| 1.1.0, 1.2.1, 1.3.0 RC2 | PZ + PZMenuProbe | All three threw `IndexOutOfRangeException` at `SwordAspect.cs` line 33 via `HoverName` and `MouseText_DrawItemTooltip_GetLinesInfo`. |
| 1.3.0 RC3 | English, Simplified Chinese | 88/88 in each run, slot 1 |
| 1.3.0 RC3 | Calamity, Fargo's Souls, crossover DLC, prerequisites and Thorium | 88/88, slot 14 · 238 equipment and integration checks passed |
| 1.3.0 RC3 | Crossover without Thorium | 60,506 StarProbe checks passed. Wing departure checks passed. |

The crossover logs still contain two Fargo AddStat errors and a missing SeaFood key. These also occurred in the baseline without AQoL. See [RC2 environment](RC2-compatibility.md) for the exact mod versions.

## Reproduction / 复测

1. In an isolated profile create a separate `PZMenuProbe` mod with `modReferences = ProjectZenith`. Copy [MenuNameProbe.cs.txt](MenuNameProbe.cs.txt) into it as `Probe.cs`.
2. Run with `-server -nosteam` using the target PZ package. Check the console for `[NAME] PASS 88`. Use a fresh profile for each build. An exception is logged by the probe so reaching world selection alone does not count as a pass.
3. The probe switches between menu, world and menu states and calls the native tooltip line builder. It checks null, empty, truncated, unfilled and wrong-type globals, plus ordinary and Unbound names, clones and restoration.

本次在隔离环境直接运行游戏的提示框逻辑，没有操作玩家的存档，也没有重放完整客户端整合包。图形客户端可按玩家步骤补验，重载模组后打开模组列表并悬停，再进入世界调整配置，退回主菜单重复操作。

RC3 SHA-256 `ec7626e3c041b36d4ee9611edc9ab4296dc1afb687b82e90e420ce1447fb5dc7`
