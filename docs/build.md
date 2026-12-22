# Build / 本地构建

[Project Zenith](../README.md) / [Compatibility / 兼容](compatibility.md)

[Reforging / 天顶重铸](reforging.md) / [Developer notes / 开发规范](development_standard.md)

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
