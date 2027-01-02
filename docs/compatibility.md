# 🧩 Compatibility / 模组兼容

[Project Zenith](../README.md) / [English](#english) / [简体中文](#simplified-chinese) / [Guide / 玩家指南](guide.md)

[Series guide / 系列指南](collection.md) / [Reforging / 天顶重铸](reforging.md) / [Artwork / 美术设计](artwork.md)

<a id="english"></a>

## English

**v2.2.0** / [Boss Rush and arena travel](trials.md#en). Check the version shown in tModLoader on the server and every client. [Upgrading from v1.4](guide.md#upgrade). The host chooses the boundaries. Each client chooses its visual detail. Resource packs use the engine texture loader. When comparing looks after a reload, check the same vanity slots and dyes.

Calamity Boss Rush can include trial VII at Auric strength after Yharon and the Zenith God at the end. Both switches are on by default. The host can change either one and reload. Neither fight awards regular trial progress.

For Fargo's Souls, the suit checks the live dash method and matches dash bonuses by name. An unrecognized dash keeps the suit's base movement. If the manager cannot be matched, the original Fargo handler stays in place.

### Choose your adventure

All eight trials work standalone. Compatible throwing classes can call Empyrean. Rogue stealth strikes use Calamity. [Trial and finale requirements](trials.md#en)

[See the five paths](showcase.md) / [Compare the four profiles](presets.md) / [Learn to hover](guide.md#english)

Project Zenith runs on its own. The server selects the combat profile and recipes. Each client controls visibility and debugging locally. Install the same version on every client and the server.

| Mod or setup | What changes |
| --- | --- |
| Vanilla | All four base classes, the armor, wings and Sigil work without other mods. Finish crafting at the Ancient Manipulator. |
| Zenith Armor | At the Goblin, a missed Project Zenith armor roll returns to the other modifier pool. Existing modifiers still work if the host turns off new armor rolls. See [reforging](reforging.md). |
| HERO's Mod and DragonLens | The prefix editors list compatible modifiers even before collection, with random odds at zero or with armor rolls disabled. Manual selection keeps the usual world-stage bonuses. |
| Auto Reforge / Auto Reforge Plus | The replacement Goblin menus hide unavailable Zenith rolls and apply the Goblin multiplier before their own discounts. If a target becomes unavailable, the menu drops it before spending more coins. |
| Remote reforging | Standard reforge requests use the same character unlock and odds as the Goblin. The mod handling the request sets the price. |
| The Stars Above | Bury the Light can roll Unbound Unreal wherever the ordinary Unreal modifier is available. Tested with The Stars Above 2.2.0.0. |
| Tools and hybrid weapons | Each upgrade follows the ordinary modifier on the item, including exclusions set by other mods. Items without a prefix pool stay unchanged. |
| Calamity | Rogue mechanics join the set. Zenith Pressure uses the five elemental modifiers when supported. Calamity recipes use Draedon's Forge. The server can switch to vanilla recipes and reload. |
| Fargo's Souls | A dedicated profile is selected first on a fresh configuration. Calamity still controls rogue mechanics and its own recipes. |
| Opacity & Transparency Controller 5.1+ | Optional. Turn on Follow OTC opacity in Local Settings / Appearance. Armor set effects control the Apparition, halo and ornaments. Wings control flight and hover swords. Minions control the dragon and apparition whips. Own and other shots control echoes and mirror shots. Targeting, Pressure and the active well boundary stay readable. In Vortex phase you can separately follow OTC invisible player opacity. If both links are on, enable **Use OTC character settings** in OTC to give it priority over EVS. |
| Equipment & Vanity Switch | When enabled in Local Settings / Vortex phase, the EVS link uses its invisible player opacity for your character. Under Calamity, the EVS server option for stacking glove speed also includes the Zenith Sigil. |
| Wing Slot Extra and Shoe Slot | A functional secondary pair of Zenith Wings can provide hover and fast fall. Boot mode fits the shoe slot. The active wings still own flight time. |
| Summon & Buff Manager and Quality of Terraria | SBM 5.0.2 and later recognize all five Zenith indicators as armor buffs. If an icon is hidden, check the filters in both mods. |
| Live Mod Config | Numeric settings support direct entry and steps. The Calamity recipe switch requires a reload. |

The first profile selection follows Fargo's Souls, then Calamity, then Vanilla. Manually selecting a profile never loads another mod. A profile changes values, while crossing walls, blocking and whip rotation still depend on the corresponding gameplay conditions.

### At the Goblin Tinkerer

Armor and vanity pieces can roll ordinary accessory modifiers. Armor Reforge manages the armor pool when enabled, then EVS, then Project Zenith. Only functional armor can roll Project Zenith class and Unbound Armor modifiers. The host can disable new rolls without removing existing modifiers.

Project Zenith can reforge gear in all five miscellaneous slots on its own. When EVS provides this feature, it controls base reforging. Equipment Reforge has first priority when enabled. In either case, the Project Zenith switch still controls new Unbound Accessory rolls on these items. See [prices, unlocks and options](reforging.md).

### Before you travel

If your wings will not hover, check that they are in flight mode. Shift + right-click the wings in your inventory to switch back from boots. In midair, hold Down to fall faster or Down and Jump together to hover. Hiding the Apparition only changes its resting display.

You can keep the Celestial Shell, Moon Shell or Neptune’s Shell equipped. Even with Gills active in a For the worthy world, you can hover in the air. The merfolk form keeps its swimming controls underwater.

### Through the Halo (v1.2.0)

The two effects switches apply to all wearers on your screen. They leave the host profile, hit detection, flight and other players' choices alone. Armor opacity and the separate lock and pressure controls keep their saved values.

We checked the Zenith Stardust Dragon with Project Zenith alone, with Calamity, and with Calamity and the five QoL mods together. The checks covered interrupted charge, turning, reversed gravity, Solar blocks and dashes, Vortex travel and the moment damage stops on recall.

### Stars in Accord (v1.1.0)

This release was checked in standalone and Calamity setups. The checks covered the two tiers of Zenith Pressure, glove stacking and the six-blade volley. [Watch the updated combat clips](actions.md) or [compare the damage values](guide.md#pressure-en).

### Earlier compatibility checks

Unbound Accessory matches Lucky at the default 4% critical strike chance. We compared the in-game values with and without Calamity, including stacked accessories. LMC recognized all 79 reforging settings in the isolated check.

Auto Reforge 2024.8.31 and Auto Reforge Plus 1.0.9 were tested separately with and without the Calamity setup. The checks covered missing collection pieces, unlocking with the same item in the slot, zero odds, removal of stale targets before payment and the price after discounts. The menus retain their own discount rules.

An isolated tModLoader run called the modifier-list methods of HERO's Mod 0.4.18.1 and DragonLens 2.2. With Calamity 2.2.4 and Zenith Armor 0.8.7.6 loaded, each editor returned all 14 modifiers across compatible items. The tests invoked the editors' own selection handlers and reloaded the edited items. A graphical client check is still needed.

The original equipment tests used Terraria 1.4.4.9 with tModLoader 2026.10.3.1. Calamity 2.2.4 was loaded. Tests covered the settings and item state, native armor drawing instructions, recipes and simulated wing inputs. The Fargo profile was checked separately. The live editor test used an isolated LMC fixture. Online latency, remote clients, all third-party menus and boss performance still need gameplay feedback.

The bilingual text update was checked separately in an isolated tModLoader profile. Dark Harvest, Kaleidoscope and Morning Star each dealt damage and applied their native target effects. A second set of tests confirmed three consecutive blocks and a fourth-gem dodge that left all three shields intact.

<a id="simplified-chinese"></a>

## 简体中文

**v2.2.0** / [Boss Rush 与联机回位](trials.md#cn)。以服务端和每位玩家在 tModLoader 中实际加载的版本为准，保持一致。[从 v1.4 升级](guide.md#upgrade)。界壁规则由房主决定，特效精简程度各端独立设置。启用资源包时由游戏引擎管理贴图。重载后对照外观时，保持时装栏与染料一致。

灾厄 Boss Rush 可在犽戎后加入七阶金源，在终场加入天顶神。两项默认开启，房主可分别调整，重载生效。两场均不计入常规试炼进度。

与 Fargo 魂灵联动时，天顶套按实际冲刺方法接管输入，按冲刺名称识别加成。未识别的冲刺沿用天顶套基础移动。若找不到兼容的冲刺管理方法，保留法狗原有处理。

### 选择你的旅途

天顶计划可独立完成八阶试炼。适配的投掷武器也可唤起皇天，潜伏攻击由灾厄提供。[试炼与终章](trials.md#cn)

[五职业宣传画廊](showcase.md) / [四套预设对照](presets.md) / [如何御剑悬停](guide.md#simplified-chinese)

天顶计划可以独立运行。房主选择战斗预设和配方，玩家各自调整外观和调试模式。客户端与服务端请使用相同版本。

| 模组或环境 | 实际效果 |
| --- | --- |
| 原版 | 四职业、三件盔甲、翅膀和剑印都可使用。在远古操纵机完成最终合成。 |
| Zenith Armor | 在哥布林处重铸盔甲，未抽中天顶计划词缀时仍由原有词缀池决定结果。关闭新盔甲重铸后，已有词缀仍生效。[重铸说明](reforging.md) |
| HERO's Mod 和 DragonLens | 词缀编辑器按装备列出适用项。未集齐五件、几率为零或关闭盔甲重铸时，仍可手动选择。属性照常随世界进度成长。 |
| Auto Reforge / Auto Reforge Plus | 两种哥布林替代界面都隐藏当前抽不到的天顶计划词缀，按哥布林倍率计费，再应用各自的折扣。已选目标失效时，会在继续扣款前移除该目标。 |
| 远程重铸 | 使用标准重铸请求时，角色解锁条件和几率与哥布林相同，收费由发起重铸的模组决定。 |
| The Stars Above | 埋葬光明能出普通虚幻时，也能出全解放·虚幻。已在 The Stars Above 2.2.0.0 验证。 |
| 工具与多职业武器 | 每种全解放词缀沿用对应普通词缀的条件，保留其他模组对该物品的禁用规则。没有词缀池的物品保持原样。 |
| 灾厄 | 增加盗贼机制。支持五系结算时，天顶威压会响应元素弱点与抗性。灾厄配方在嘉登熔炉完成，房主可关闭该配方并重载。 |
| Fargo 魂灵 | 新配置优先选择对应预设。盗贼机制和灾厄材料仍由灾厄提供。 |
| 透明度控制器 OTC 5.1+ | 可在本地设置 / 外观中开启「跟随 OTC 透明度」。神影、光环和装饰跟随套装特效，剑翼和御剑跟随翅膀，天顶龙和神影鞭跟随召唤物，回响和镜像弹按自己与其他玩家的弹幕分别调整。锁敌、威压和黑洞有效范围保留。「星璇虚化」可单独跟随 OTC 的隐身人物不透明度。与 EVS 联动同时开启时，可在 OTC 打开「优先使用 OTC 的人物设置」切换来源。 |
| 装备与时装切换器 EVS | 「本地设置 / 星璇虚化」中的 EVS 联动默认关闭。开启后，自己的角色沿用 EVS 的隐身人物不透明度。启用灾厄时，天顶剑印也遵循 EVS 服务端的手套攻速叠加设置。 |
| Wing Slot Extra 与 Shoe Slot | 生效中的天顶副翼也能提供悬停和快速坠落。跑鞋模式可放进鞋栏。主翼仍决定飞行时间。 |
| 召唤与Buff管理器 SBM 和 QoT | SBM 5.0.2 起会把五个天顶套状态图标归入盔甲组。如果看不到某个图标，可检查两个模组的隐藏规则。 |
| 模组实时配置器 LMC | 支持数值输入与步进调整。灾厄配方切换需要重载。 |

首次选择预设时，按 Fargo 魂灵、灾厄、原版的顺序判断。手动切换预设只改变数值。穿墙、格挡与轮鞭等能力仍需满足实际触发条件。

### 哥布林工匠的盔甲与杂项重铸

盔甲和对应时装均可重铸饰品词缀。盔甲的基础词缀池依次由 Armor Reforge、EVS、天顶计划管理。只有功能盔甲能抽到职业词缀和全解放盔甲词缀。关闭重铸会保留已有词缀。

天顶计划单独启用即可重铸五种杂项装备。同时启用支持杂项重铸的 EVS 时，由 EVS 管理基础重铸。启用 Equipment Reforge 时优先使用它的规则。其他模组接管后，天顶计划的开关只管这些装备能否抽到全解放饰品词缀。详见[解锁、计价与设置](reforging.md)。

### 出发前检查

天顶之翼无法悬停时，先看看是否处于跑鞋模式。在背包里按住 Shift 右键点击天顶之翼，切回翼靴模式。在空中单独按住下键会快速坠落，同时按住下键和跳跃键才会悬停。隐藏神影只影响常驻显示。

天界壳、月亮贝壳和海神贝壳都可以继续戴。在启用 For the worthy 规则的世界里，即使有鱼鳃效果，空中也能御剑悬停。入水变成人鱼后照常游泳。

### 游龙入阵 (v1.2.0)

两个特效开关对你画面里的所有穿戴者生效。房主预设、命中判定、飞行和其他玩家的选择都不受影响。甲光不透明度、锁敌与威压标记仍保留原有设置。

分别在单独启用天顶计划、搭配灾厄、搭配灾厄和五款系列模组的环境中检查了天顶星尘龙。检查覆盖充能中断、转身、反重力、日耀格挡和冲撞、星璇穿隙，以及退场时停止造成伤害的时机。

### 星辰共鸣 (v1.1.0)

v1.1.0 分别在独立运行和启用灾厄的环境核对了两档天顶威压、手套攻速叠加与六剑齐射。[观看本版实录](actions.md)或[查看威压数值](guide.md#pressure-zh)。

### 历次兼容性检查

全解放饰品默认提供与幸运相同的 4% 暴击率。已在启用和未启用灾厄的环境中对照原版幸运，包含多件叠加的情况。隔离测试中 LMC 识别了全部 79 项重铸设置。

在有无灾厄的两种环境下，分别验证了 Auto Reforge 2024.8.31 和 Auto Reforge Plus 1.0.9。检查覆盖未集齐五件、物品留在槽内时解锁、几率归零、扣款前移除失效目标和折后价格。两款模组各自保留原有的折扣计算方式。

在隔离的 tModLoader 环境调用了 HERO's Mod 0.4.18.1 和 DragonLens 2.2 的词缀列表方法。同时启用灾厄 2.2.4 和 Zenith Armor 0.8.7.6 时，两个编辑器各自在适用装备上列齐了 14 种词缀。已调用各自的点选处理方法，并将编辑后的装备存档再读回。实际图形界面仍需客户端验收。

装备定稿时的隔离测试使用 Terraria 1.4.4.9 和 tModLoader 2026.10.3.1，实际加载灾厄 2.2.4。测试覆盖配置、装备状态、原生盔甲绘制指令、合成配方和模拟飞行操作。Fargo 魂灵只验证了数值预设，实时编辑使用独立的 LMC 测试组件。跨设备联机、延迟、第三方客户端界面和 Boss 实战表现还需要玩家反馈。

这次双语说明更新另开隔离环境复测。暗黑收割、万花筒和晨星均造成了伤害，并施加原版命中效果。连续三次格挡逐层消耗护盾，第四颗宝石触发的闪避则保留全部三层。
