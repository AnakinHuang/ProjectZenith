# Development standard / 开发规范

[Build / 构建](build.md) / [Release history / 发行记录](releases/README.md) / [Artwork / 美术](assets/README.md)

[Shared standards / 系列规范](https://github.com/AnakinHuang/MovementSpeedLimiter/blob/main/docs/development_standard.md) / [Series guide / 系列指南](collection.md)

- Target tModLoader 1.4.4 Stable on both sides. Keep optional mods optional. Keep balance and crafting authority on the server, presentation on the client. / 面向 tModLoader 1.4.4 稳定版，客户端和服务端均安装。联动模组保持可选，平衡与合成由服务端管理，外观由客户端决定。
- Keep English and Simplified Chinese keys paired. Show players seconds or milliseconds. Keep the default D visor separate from the five-frame item animation. / 中英文本地化键一一对应，玩家可见的时间使用秒或毫秒。默认 D 镜片与五帧物品动画彼此独立。
- For code changes, use a disposable save for Build + Reload. Check standalone loading and the integrations touched. Test both facing directions, midair recovery, hover, Solar doubles and hiding the guardian after changes to drawing. / 修改代码后使用独立存档构建并重载，验证单模和受影响的联动。改绘制时测试双向持械、空中收招、悬停、日耀分身和神影隐藏。
- Run `python3 docs/check_release.py` with Python 3.9 or newer. Add `--tmod /path/to/ProjectZenith.tmod` to check the accepted binary. Use --check-publish-source on the publishing PC to verify the files at the recorded source location. Keep accepted builds outside Git and use release assets for downloads. / 使用 Python 3.9 或更新版本运行检查脚本。加上 `--tmod` 和文件路径可核对验收包。在发布电脑上同时加上 --check-publish-source，检查包内记录的源码目录和工坊文件。安装包单独归档，发布时作为附件上传。
- Keep player-facing release bullets in sync. Keep `changelog.txt` in the source root for Workshop publishing. Its archive copy is in `docs/releases/`. Verify the path recorded by the tested build, the listing name, description and change notes before submitting. Preserve the tested binary when only documents or artwork outside the mod change. / 更新日志与发行说明保持双语条目同步。工坊读取源码根目录的 `changelog.txt`，存档副本位于 `docs/releases/`。提交前核对验收包记录的源码目录、工坊名称、介绍和更新日志。只修改文档或外部素材时保留验收原包。
- Keep real gameplay screenshots separate from sprite and draw-call replays. Retain the original crop scale, do not stretch the pixels, and keep raw captures and personal paths out of published data. / 实机截图与绘制回放分开归档。裁剪保持原比例，不拉伸像素，公开文件不包含原始截图目录或个人路径。

## Prefix editors / 词缀编辑器

Project Zenith registers 14 standard `ModPrefix` entries in `PrefixCategory.Custom`. Enumerate `Mod.GetContent<ModPrefix>()` and check `item.CanApplyPrefix(id)`, or query the catalog after content setup without a compile-time dependency.

天顶计划使用 tModLoader 的自定义类别注册 14 个标准词缀。可枚举模组词缀并检查装备是否适用，也可在内容加载完成后直接查询，无需添加编译依赖。

```csharp
if (ModLoader.TryGetMod("ProjectZenith", out var pz)) {
    int[] all = (int[])pz.Call("GetPrefixIds");
    int[] compatible = (int[])pz.Call("GetPrefixIds", item);
}
```

Each call returns a fresh array of runtime IDs. The filtered list follows the available classes. For example, Empyrean requires Calamity. Resolve IDs again after a reload. Use explicit IDs for editor selections. Repeated random rolls can miss rare or locked entries.

每次调用都会返回独立的运行时编号数组。指定装备后会考虑可用职业，例如皇天需要灾厄。重载后请重新查询编号。编辑器按编号选择即可，反复随机重铸可能漏掉稀有或尚未解锁的词缀。

- `item.Prefix(-2)` uses the current character's collection and the configured chances. Server-side callers can set the owner with `Main.CurrentPlayerOverride`. / 标准重铸按当前角色的收集记录和配置几率判定。服务端可指定当前玩家。
- `item.Prefix(-1)` keeps the natural acquisition pool. `item.Prefix(-3)` probes eligibility. / 普通获取沿用原词缀池，资格检查不改变装备。
- Positive IDs use tModLoader's normal compatibility checks. Keep the editor's permission checks and use its normal prefix reset and sync path. / 正编号沿用 tModLoader 的装备适用性检查，保留编辑器的权限检查、词缀重置和同步流程。

## Media checks / 发行素材核对

[Capture manifest / 实录清单](screenshots/v2.json) / [Gallery / 图集](screenshots/README.md#capture-210) / [Previous edition / 上一版](screenshots/third_knock.md)

Check both languages against the same timeline. Separate the feature era from the capture version. Keep the first four shots for equipment and the last four for the trials. Use stills for reduced motion, animated WebP for playback and a small GIF fallback. Keep platform-specific encodes outside the mod tree.

中英文共用一条时间线，玩法首次出现的版本与实录版本分别标记。前四张展示装备，后四张展示试炼。减少动态效果时显示静帧，默认播放 WebP，并保留轻量 GIF。平台专用动图独立存放。
