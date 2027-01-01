# Build / 本地构建

[Project Zenith](../README.md) / [Compatibility / 兼容](compatibility.md)

[Reforging / 天顶重铸](reforging.md) / [Developer notes / 开发规范](development_standard.md)

## v2.1.0

[Package identity / 包指纹](releases/v2.1.0.json) / [Performance / 性能说明](performance.md)

Run `python -B docs/check_release.py --tmod ProjectZenith.tmod` from the source root with the frozen package. A new build can differ in binary identity. Keep the recording mod out of the game package.

将待核对的验收包放到项目根目录，运行 `python -B docs/check_release.py --tmod ProjectZenith.tmod`。本地重编的文件哈希可能不同。拍摄辅助模组仅用于独立拍摄环境。

## English

1. Use tModLoader 1.4.4 Stable and its mod development setup. Put the source in a folder named `ProjectZenith` directly inside `ModSources`. The file `build.txt` belongs at the root of that folder.
2. In tModLoader, open Mod Sources and choose Build + Reload for ProjectZenith. The project imports the parent directory's `tModLoader.targets`. Optional mods are detected at runtime.
3. For a clean check, load only Project Zenith. Inspect the five welcome lines, hover over equipment and tap Shift. In Local Settings, test visibility and switch Debug mode on and off. In multiplayer, confirm that the kit is unavailable.
4. Keep one copy of the mod enabled. A local build may differ in binary identity from a release build. Use the archived binary when comparing checksums.

## 简体中文

1. 使用 tModLoader 1.4.4 稳定版及其模组开发环境。将源码放在 `ModSources` 下名为 `ProjectZenith` 的文件夹中，确保进入该目录就能看到 `build.txt`。
2. 在模组源代码页面对天顶计划执行构建并重载。项目从上一级目录导入 `tModLoader.targets`，可选模组在运行时识别。
3. 首次检查可仅启用天顶计划。核对五行欢迎语与 Shift 翻页，切换神影显示和调试模式。多人模式应无法领取测试装备。
4. 保留一份生效的模组。重编译后文件校验值可能变化，核对发行包时请使用原始构建。

## Verify a checkout / 检查源码

Run `python docs/check_release.py` from the repository root. To verify a downloaded build, append `--tmod` and the path to `ProjectZenith.tmod`. Only use `--check-publish-source` on the original build machine.

在仓库根目录运行 `python docs/check_release.py`。核对下载的安装包时，追加 `--tmod` 和 `ProjectZenith.tmod` 的路径。仅在原始构建电脑上使用 `--check-publish-source`。

## Reforging regression checks / 重铸回归检查

Build [MiscProbe.cs.txt](tests/MiscProbe.cs.txt) as a separate disposable mod named MiscProbe, with no required mods. Start a fresh isolated tModLoader server profile for each combination of Project Zenith, Equipment Vanity Switch and Equipment Reforge. Compare the 159 vanilla equipment rows with Equipment Reforge on its own. Five Warding items in the five matching slots should add 20 defense. Test both pricing modes, a disabled slot, modded modifiers, saving and loading.

For automatic menus, add [ReforgeProbe.cs.txt](tests/ReforgeProbe.cs.txt) to a test copy of Project Zenith. Load Auto Reforge and Auto Reforge Plus separately. Put a mount in the slot while modded modifiers are disabled. Restore the permission with the same item still in place. The modifier list must refresh before the next payment. Never include probes in published builds.

将 [MiscProbe.cs.txt](tests/MiscProbe.cs.txt) 单独编译成没有前置的临时测试模组 MiscProbe。为天顶计划、EVS 和 Equipment Reforge 的每种启用组合建立独立测试目录。以单独启用 Equipment Reforge 为对照，核对 159 件原版装备的结果。五件护佑装备放入对应杂项栏后应合计增加 20 点防御。另测两种定价、关闭重铸、模组词缀和存读。

将 [ReforgeProbe.cs.txt](tests/ReforgeProbe.cs.txt) 加入天顶计划的临时副本，分别搭配两款自动重铸模组。禁用模组词缀时放入坐骑，保留同一物品并重新允许模组词缀。下次扣费前，菜单应刷新可选列表。正式构建不包含测试代码。

## Dash regression checks / 冲刺回归检查

Use a disposable copy of the ProjectZenith source. Copy [DashProbe.cs.txt](tests/DashProbe.cs.txt) and [CompatibilityProbe.cs.txt](tests/CompatibilityProbe.cs.txt) into its root as .cs files. Build in an isolated profile and start a fresh dedicated server with `-nosteam` and no world selected. Run once with only PZ and once with Calamity 2.2.4 and its music mod. Look for `[DASH] PASS` and `[COMPAT] DONE` before world selection. These tests simulate movement and inspect cooldown data. Check the visible meter separately in a client. Keep both probes out of release builds.

在临时源码副本的根目录放入上述两份探针，扩展名改为 .cs。用隔离配置构建，以 `-nosteam` 启动专用服务端，不指定世界。分别测试 PZ 单模和 PZ 搭配灾厄 2.2.4 及其音乐包。进入世界选择页前应出现 `[DASH] PASS` 和 `[COMPAT] DONE`。探针模拟冲刺并读取冷却数据，耐力条的画面需在客户端另行确认。正式构建请使用不含探针的源码。

## Visual regression checks / 画面回归检查

Copy the five files alongside [StarProbe.cs.txt](tests/StarProbe.cs.txt), including that file to a disposable mod that references ProjectZenith. Change each extension from .cs.txt to .cs. Run in an isolated server profile with default settings. The probes check both switches, both directions of gravity, wing charge, combat and the dragon sequence. Keep this test mod out of your normal Mods folder.

将 [StarProbe.cs.txt](tests/StarProbe.cs.txt) 及同目录下另四份文件复制到一个引用 ProjectZenith 的独立测试模组中，将扩展名从 .cs.txt 改为 .cs。在独立服务端环境用默认设置运行，检查两个特效开关、正反重力、六剑充能、战斗和龙魂出入阵。日常游玩无需安装测试模组。

The package check reads the release manifest, the current trailer and the archived galleries. On the original build machine, add `--check-publish-source` to compare both icons, the Workshop description and change notes at the path stored in the binary. A local rebuild creates a different artifact.

检查器会核对发行清单、本版预告和历史图集。在构建机器上加 `--check-publish-source`，核对安装包记录的源码路径下的两张图标、工坊正文和更新日志。本地重编产物需单独识别。
