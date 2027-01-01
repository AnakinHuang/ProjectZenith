# v2.1.0 development / 开发验证

The Workshop build and video remain on v2.0.1. The package fingerprint here identifies one local development build. It does not authorize a release.

工坊和视频保留 v2.0.1。此分支校验值对应本地开发包，尚未发布。

## Client / 客户端

* Only private raw pages are released. One worker reads one independent stream at a time. Upload and retirement happen on the graphics thread. A cold draw can still wait for its page. Opening and ending timelines rebind pages before drawing.
* Every visible use renews the page lease. Old skins get at least 120 rendered frames of grace after three newer looks. Ordinary idle leases last 900 frames in the world and 120 in menus. These are retention rules, not a memory cap.
* An enabled pack, a graphics device change or a failed private read uses the engine reader. Engine-owned assets are never disposed by the mod. The developer override PZ_ENGINE_ASSETS=1 selects this path from launch.
* 客户端每次只在后台读一张图，上传和回收留给渲染线程。未预读完成时等原图就绪。装备、时装、剑翼及同屏玩家按实际使用续期。
* 三套更新外观出现后，旧外观至少再留 120 个渲染帧。通常的空闲期限为世界内 900 帧、菜单内 120 帧。启用资源包、设备更换或读取失败时走引擎路径。可在进程环境设置 PZ_ENGINE_ASSETS=1 对照。

## Measurement / 测量

Start an isolated client with PZ_PERF=1. Close recording software. In client.log filter for PZ_PERF. Each block covers 600 render intervals or the last partial block on unload. Frame intervals include stalls outside PZ. process_alloc_delta covers all managed threads. private_pages_bytes and peak_bytes count only owned RGBA texels. Use independent GPU counters for the total. sync counts cold draws, including uploads. For a before/after comparison keep the same resolution, input, seed and content pack.

在隔离客户端设置 PZ_PERF=1，关闭录制器，在 client.log 筛选 PZ_PERF。每 600 个渲染间隔汇报一次，卸载时汇报余下样本。P95 和 P99 包含其他模组与系统耗时。分配量涵盖整个进程，贴图字节只统计 PZ 自有像素。另测进程工作集与显存。保持相同的种子、操作、分辨率与模组配置。

## Before release / 发布前

1. Compare cold launch, the first trial, a cancelled invitation, a late join, and a second warm run. Repeat ten changes of outfit, including day/night, both evils, wings and vanity on different players.
2. Compare render targets and final output for both facings, inverted gravity, noninteger zoom, dyes, packs, afterimages, both endings and the prism attack. No missing frames or unexplained pixel differences.
3. Check controller weapons, fast projectiles, crossing a wave twice, arena edges and unbounded slashes on a dedicated server. Compare the ordered hit and deletion events.
4. Test low VRAM, a large mod list, device changes, world exits and hot reloads. Verify memory plateaus. Keep the previous public version until real client play passes.

1. 对比冷启动、首战、撤阵、中途加入与复战。十轮换装覆盖昼夜、双邪、多人混搭、剑翼和时装。
2. 对比渲染目标及最终画面，覆盖左右镜像、倒重力、非整数缩放、染料、资源包、拖影、两种退场和棱镜。逐帧核对，不能有缺帧和未解释的像素差异。
3. 专服复核控制器武器、高速弹幕、连续穿越、边界和无界斩波。逐条对照命中与清弹顺序。
4. 低显存设备和大型整合包还需实测。检查切换设备、退服、热重载后的内存平台值，验收前沿用当前正式版。
