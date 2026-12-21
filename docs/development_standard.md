# Development standard / 开发规范

[Build / 构建](build.md) / [Release history / 发行记录](releases/README.md) / [Artwork / 美术](assets/README.md)

- Target tModLoader 1.4.4 Stable on both sides. Keep optional mods optional. Keep balance and crafting authority on the server, presentation on the client. / 面向 tModLoader 1.4.4 稳定版，客户端和服务端均安装。联动模组保持可选，平衡与合成由服务端管理，外观由客户端决定。
- Keep English and Simplified Chinese keys paired. Show players seconds or milliseconds. Keep the default D visor separate from the five-frame item animation. / 中英文本地化键一一对应，玩家可见的时间使用秒或毫秒。默认 D 镜片与五帧物品动画彼此独立。
- For code changes, use a disposable save for Build + Reload. Check standalone loading and the integrations touched. Test both facing directions, midair recovery, hover, Solar doubles and hiding the guardian after changes to drawing. / 修改代码后使用独立存档构建并重载，验证单模和受影响的联动。改绘制时测试双向持械、空中收招、悬停、日耀分身和神影隐藏。
- Run `python3 docs/check_release.py` with Python 3.9 or newer. Add `--tmod /path/to/ProjectZenith.tmod` to check the accepted binary. Keep accepted builds outside Git and use release assets for downloads. / 使用 Python 3.9 或更新版本运行检查脚本。加上 `--tmod` 和文件路径可核对验收包。安装包单独归档，发布时作为附件上传。
- Keep player-facing release bullets in sync. The plain-text changelog lives in `docs/releases/` to keep it outside the packaged resources. Preserve the tested binary when only documents or artwork outside the mod change. / 更新日志与发行说明保持双语条目同步。纯文本更新日志放在 `docs/releases/`，防止进入游戏资源。只修改文档或外部素材时保留验收原包。
- Keep real gameplay screenshots separate from sprite and draw-call replays. Retain the original crop scale, do not stretch the pixels, and keep raw captures and personal paths out of published data. / 实机截图与绘制回放分开归档。裁剪保持原比例，不拉伸像素，公开文件不包含原始截图目录或个人路径。
