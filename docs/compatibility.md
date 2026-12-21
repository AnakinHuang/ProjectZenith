# Compatibility / 模组兼容

[Project Zenith](../README.md) / [English](#english) / [简体中文](#simplified-chinese) / [Guide / 玩家指南](guide.md)

<a id="english"></a>

## English

### Choose your adventure

Start with Project Zenith alone for melee, ranged, magic and summon play. Add Calamity if you want to open a gravity well with a rogue weapon. You can wear the Empyrean colors in either world.

[See the five paths](showcase.md) / [Compare the four profiles](presets.md) / [Learn to hover](guide.md#english)

Project Zenith runs on its own. The server selects the combat profile and recipes. Each client controls visibility and debugging locally. Install the same version on every client and the server.

| Mod or setup | What changes |
| --- | --- |
| Vanilla | All four base classes, the armor, wings and Sigil work without other mods. Finish crafting at the Ancient Manipulator. |
| Calamity | Rogue mechanics join the set. Calamity recipes use Draedon's Forge. The server can switch to vanilla recipes and reload. |
| Fargo's Souls | A dedicated profile is selected first on a fresh configuration. Calamity still controls rogue mechanics and its own recipes. |
| Equipment & Vanity Switch | In Local Settings, turn on the optional EVS link to use its invisible-player opacity during Vortex phase. This starts off. |
| Wing Slot Extra and Shoe Slot | A functional secondary pair of Zenith Wings can provide hover. Boot mode fits the shoe slot. The active wings still own flight time. |
| Summon & Buff Manager and Quality of Terraria | The armor uses equipment status icons. If an icon is hidden, check the filters in both mods. |
| Live Mod Config | Numeric settings support direct entry and steps. The Calamity recipe switch requires a reload. |

The first profile selection follows Fargo's Souls, then Calamity, then Vanilla. Manually selecting a profile never loads another mod. A profile changes values, while crossing walls, blocking and whip rotation still depend on the corresponding gameplay conditions.

### Before you travel

If your wings will not hover, check that they are in flight mode. Shift + right-click the wings in your inventory to switch back from boots. Hold Down and Jump together while airborne. Hiding the Apparition only changes its resting display.

### Checks for this build

The original equipment tests used Terraria 1.4.4.9 with tModLoader 2026.10.3.1. Calamity 2.2.4 was loaded. Tests covered the settings and item state, native armor drawing instructions, recipes and simulated wing inputs. The Fargo profile was checked separately. The live editor test used an isolated LMC fixture. Online latency, remote clients, all third-party menus and boss performance still need gameplay feedback.

The bilingual text update was checked separately in an isolated tModLoader profile. Dark Harvest, Kaleidoscope and Morning Star each dealt damage and applied their native target effects. A second set of tests confirmed three consecutive blocks and a fourth-gem dodge that left all three shields intact.

<a id="simplified-chinese"></a>

## 简体中文

### 选择你的旅途

单独启用天顶计划即可体验近战、远程、魔法与召唤。想用盗贼武器唤出皇天黑洞，再加上灾厄。只喜欢皇天配色的话，原版环境也能穿。

[五职业宣传画廊](showcase.md) / [四套预设对照](presets.md) / [如何御剑悬停](guide.md#simplified-chinese)

天顶计划可以独立运行。房主选择战斗预设和配方，玩家各自调整外观和调试模式。客户端与服务端请使用相同版本。

| 模组或环境 | 实际效果 |
| --- | --- |
| 原版 | 四职业、三件盔甲、翅膀和剑印都可使用。在远古操纵机完成最终合成。 |
| 灾厄 | 增加盗贼机制。灾厄配方在嘉登熔炉完成，房主可关闭该配方并重载。 |
| Fargo 魂灵 | 新配置优先选择对应预设。盗贼机制和灾厄材料仍由灾厄提供。 |
| 装备与时装切换器 EVS | 在本地设置中开启联动后，星璇虚化时跟随 EVS 的玩家隐身不透明度。默认关闭。 |
| Wing Slot Extra 与 Shoe Slot | 生效中的天顶副翼也能提供悬停。跑鞋模式可放进鞋栏。主翼仍决定飞行时间。 |
| 召唤与 Buff 管理器 SBM 与 QoT | 套装使用装备状态图标。如果看不到某个图标，可检查两个模组的隐藏规则。 |
| 模组实时配置器 LMC | 支持数值输入与步进调整。灾厄配方切换需要重载。 |

首次选择预设时，按 Fargo 魂灵、灾厄、原版的顺序判断。手动切换预设只改变数值。穿墙、格挡与轮鞭等能力仍需满足实际触发条件。

### 出发前检查

天顶之翼无法悬停时，先看看是否处于跑鞋模式。在背包里按住 Shift 右键点击天顶之翼，切回飞行模式，再在空中同时按住下键和跳跃键。隐藏神影只影响常驻显示。

### 本版检查范围

装备定稿时的隔离测试使用 Terraria 1.4.4.9 和 tModLoader 2026.10.3.1，实际加载灾厄 2.2.4。测试覆盖配置、装备状态、原生盔甲绘制指令、合成配方和模拟飞行操作。Fargo 魂灵只验证了数值预设，实时编辑使用独立的 LMC 测试组件。跨设备联机、延迟、第三方客户端界面和 Boss 实战表现还需要玩家反馈。

这次双语说明更新另开隔离环境复测。暗黑收割、万花筒和晨星均造成了伤害，并施加原版命中效果。连续三次格挡逐层消耗护盾，第四颗宝石触发的闪避则保留全部三层。
