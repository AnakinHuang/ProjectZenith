# v2.1.0 development / 开发验证

The Workshop build and video remain on v2.0.1. The package fingerprint here identifies one local development build. It does not authorize a release.

工坊和视频保留 v2.0.1。此分支校验值对应本地开发包，尚未发布。

## Client / 客户端

* Only private raw pages are released. One worker reads one independent stream at a time. Upload and retirement happen on the graphics thread. A cold draw can still wait for its page. Opening and ending timelines rebind pages before drawing.
* Every visible use renews the page lease. Old skins get at least 120 rendered frames of grace after three newer looks. Ordinary idle leases last 900 frames in the world and 120 in menus. These are retention rules, not a memory cap.
* An enabled pack, a graphics device change or a failed private read uses the engine reader. Engine-owned assets are never disposed by the mod. The developer override PZ_ENGINE_ASSETS=1 selects this path from launch.
* 客户端每次只在后台读一张图，上传和回收留给渲染线程。未预读完成时等原图就绪。装备、时装、剑翼及同屏玩家按实际使用续期。
* 三套更新外观出现后，旧外观至少再留 120 个渲染帧。通常的空闲期限为世界内 900 帧、菜单内 120 帧。启用资源包、设备更换或读取失败时走引擎路径。可在进程环境设置 PZ_ENGINE_ASSETS=1 对照。

## Loading and collision / 加载与碰撞

The ascension and field projection canvases share decoded source tiles. Each canvas retains its own writable tiles and framebuffer. During the final Boss Rush countdown or trial preparation, a background worker reads the opening sheets in the order in which the animation needs them. The first frame references only sheet 7. The two timelines compute a page mask per frame, refresh only those references before drawing and check their source bounds. A direct join, a slow drive or a resource pack can still require a synchronous read. No frames are dropped to hide it.

升阶画布共享只读的底图，改写区域和输出缓冲各自独立。终场倒计时和试炼准备期间按首次使用顺序预读。开场第一帧只需要第 7 号图页。入场与两种退场在绘制前按帧绑定、检查图页边界。临时加入、磁盘过慢或资源包接管时仍可能等待读图，保留完整帧序。

At 32 or more illuminated edges, the slash first rejects groups outside an ordinary projectile's swept bounds. Held weapons still take the original path. Surviving edges use the original intersection test in the original order. The segment list grows on demand.

斩波达到 32 条边时，先排除普通弹幕轨迹触及不到的整组线段。手持武器仍走原判定。候选线段按原顺序精确求交，线段列表按需扩容。

The Zenith God's cross, X and counter waves use the stage VII crest at the centre of the arc, scaled by the 1.70 body ratio. The nominal width grows from 72 to 96 world pixels. Two-pixel tips, the centreline, reach, timing and melee segments are unchanged. The same segment widths drive the ribbon, player contact and projectile clearing, including the counter double.

天顶神的十字、X 字和反击斩按七阶弧心厚度与实体母版的 1.70 倍比例换算。波心标称厚度从出手的 72 世界像素逐渐增至 96，两端仍收至 2 像素。弧线中心、延伸距离、时序和近身剑刃不变。绘制、玩家受击与清弹共用线段宽度，虚化分身反击同样生效。

## Atlas audit / 图集核对

Run `python -B docs/audit_atlas.py` from the checkout. It reads PNG dimensions and the three binary tables, checks rectangle bounds and overlap, counts references and reports the first frame that uses each page. It does not rewrite assets.

| Timeline / 素材 | Pages / 页 | Regions / 区域 | Occupied / 占用 | Outside / 区域外 |
| --- | ---: | ---: | ---: | ---: |
| Poses / 动作 | 8 | 1,335 | 89.62% | 11.92 MiB |
| Arrival / 开场 | 10 | 2,684 | 90.05% | 3.95 MiB |
| Farewell / 退场 | 11 | 4,757 | 86.18% | 5.99 MiB |

The 21.86 MiB outside rectangles is a geometric ceiling for these 29 pages. Earlier GPU experiments found 696 changed pixels under rotation with whole-frame deduplication and 1,660 after trimming. The sample sets differ. Both fail the zero-difference requirement. Keep original page sizes, coordinates, sampling and timing.

运行上述脚本可核对原图尺寸、引用、区域边界与首次使用时点。这 29 张图页共 197.87 MiB，区域外的 21.86 MiB 只表示几何上限。以往整格去重、裁空重排两种试验在旋转时分别发现 696、1,660 个差异像素。两组取样不同，均未达到零差异要求。本版保留原图尺寸、坐标、采样和时序。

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
