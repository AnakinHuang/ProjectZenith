# Player guide / 玩家指南

[Project Zenith](../README.md) / [English](#english) / [简体中文](#simplified-chinese) / [Presets / 数值](presets.md)

[Reforging / 天顶重铸](reforging.md) / [Combat and flight / 战斗与飞行实录](actions.md) / [Compatibility / 模组兼容](compatibility.md)

![Armor, wings, fragments and Sigil / 护甲、翅膀、碎片与剑印](assets/project_zenith/gallery/04_forge.png)

<a id="english"></a>

## English

### Keep a second Zenith

The armor and wings never consume your sword. The Sigil does. In vanilla, combine a Fire Gauntlet and a Zenith. With Calamity recipes enabled, use an Elemental Gauntlet, a Zenith, 3 Auric Bars and 4 Shadowspec Bars. The Sigil occupies an accessory slot and can be worn with other gloves.

### Two ways to forge the same gear

| Step | Where | What to keep |
| --- | --- | --- |
| Journey's Beginning | Iron or Lead Anvil | Early pieces for each slot. A copper helmet starts the helm fragment. |
| Journey's End | Mythril or Orichalcum Anvil | Later armor for the same slot, or the second set of wing materials. |
| Final piece | Ancient Manipulator, or Draedon's Forge with Calamity recipes | Two matching fragments plus final materials. Armor needs the matching Forbidden piece and all four pillar pieces for that slot. |

You can also bring every ingredient to the final station together. The Guide shows all alternatives. With Calamity recipes, armor also uses the matching Empyrean piece and endgame bars. The preset and recipe switch are independent. Reload after changing the recipe switch.

**Classic worlds** have a second option for Zenith Wings. Replace the Celestial Starboard with **one extra Hoverboard and 8 Luminite Bars**. Bring two Hoverboards for a direct craft. With fragments, one is already in Journey's End. Expert, Master and Journey worlds keep the original recipe. Calamity materials and the final station still follow the host's recipe setting.

Shimmer returns the materials recorded when you crafted the gear, including the alternatives you chose. A staged item breaks down to its ingredients. Reforges are lost. If a required mod is missing, restore it before dismantling. Legacy items may lack a complete material record.

### At the Goblin Tinkerer

Project Zenith lets you [reforge armor](reforging.md) from the start, including gear from other mods. The host can turn this off in **Zenith Reforging / Armor reforging / Enable armor reforging**. Pick up or craft the Zenith sword, Helm, Plate, Greaves and Wings on one character to unlock Unbound rolls. Hover over the item in the Goblin's reforge slot to see which pieces you still need. The Sigil is optional.

With the full set, hold the Zenith to unlock golden First Fractal echoes and reveal its Unbound name. Wear the Zenith Sigil with the set to give other eligible weapons echoes too. An Unbound modifier adds **One with the Blade** and grants the exclusive Unbound Zenith rarity. With the Zenith Sigil, other weapons follow the same naming pattern, such as **Unbound · Unreal S.D.M.G.** Turn off **Animate rarity text** in **Local Settings / Status display** to see the Unbound Zenith rarity fade from violet to gold. The sword name ends in a gold **One with the Blade**.

**Unbound Accessory** adds 4% critical strike chance and 4% melee speed per accessory by default. Adjust Lucky and Violent separately in [Zenith Reforging](reforging.md). Set either one to 0% to remove just that bonus.

### Three ways to open a fight

- **[Solar](actions.md#clip-04)** - Let a charged shield take the hit, then double-tap left or right to dash through the enemy.
- **[Vortex](actions.md#clip-05)** - Fire once, phase and fire again. Dash through a thin wall while phased. After a successful crossing, the default cooldown is 4 seconds.
- **[Nebula](actions.md#clip-06)** - Keep landing magic hits. With the default profile, violet stars appear at 4.5s and the fourth seal closes at 9s. You gain 10 points of magic crit. Standard bolts and Last Prism beams double in width. A brief glint travels along the beam or across a bolt as each stack takes effect. The hitbox changes immediately. Hidden shots and custom collision or rendering may keep their own size. The damage bonus stops at three stacks.

<a id="pressure-en"></a>

### Zenith Pressure

Every class can apply Zenith Pressure by landing a First Fractal echo. Pressure joins Calamity's debuff row when available. Otherwise a separate seal appears near the lower right of the target. Hover over that seal or hold **Shift** over the affected target to see the remaining time and penalties. In **Local Settings / Status display**, turn off **Prefer Calamity's debuff row** to keep the seal separate, or hide it entirely.

| Seal | Duration | Vanilla DPS | Calamity base DPS | Damage dealt | Defense loss after 2s | Soft cap |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Teal · Zenith Pressure | 4s | 15 | 200 | -5% | 6 | 12 |
| Gold · Unbound · Zenith Pressure | 6s | 18 | 240 | -10% | 12 | 24 |

The reference is Hellfire from the Fire Gauntlet in vanilla or Elemental Mix from the Elemental Gauntlet with Calamity. Regular Pressure matches that debuff on a neutral target. Unbound adds 20% to its damage per second. The Sigil's base glove determines which values apply, independently of stat presets and crafting options.

With Calamity 2.2.4, both tiers of Pressure use Calamity's own damage calculation. Heat, cold, sickness, water and electricity each have a 20% weight. A regular enemy with a single weakness takes 240 or 288 damage per second. A single resistance reduces that to 180 or 216. The tooltip shows Pressure's contribution alone. If a different Calamity build lacks the required interface, the fallback is a flat 200 or 240 DPS without elemental modifiers.

Each hit of the same tier refreshes the timer. Wearing the Zenith Sigil upgrades your next echo. The stronger effect takes over and keeps the time already built up. A weaker hit cannot extend or downgrade it. Once the seal fades, defense recovers. Linked body segments share a single drain. Damage reduction covers contact and hostile shots traceable to the afflicted enemy while the effect lasts.

The Sigil replaces the Fire Gauntlet's Hellfire, or the Elemental Gauntlet's Elemental Mix with Calamity. Eligible melee hits can apply the stronger seal even without the full armor. The original gauntlets, a separate Magma Stone and unrelated debuffs keep their effects.

In vanilla, different gloves can add melee speed. Calamity normally uses the highest glove speed. With Equipment & Vanity Switch 5.0.2, enable **Stack melee speed from different gloves** on the server to count the Sigil and each distinct glove once. With default equipment bonuses, the Sigil, Elemental Gauntlet and Fire Gauntlet together give 18.75% melee speed with stacking off and 47.75% with it on. This option changes speed only. The Sigil shares the Elemental Gauntlet's native damage flag.

With the full set, a melee hit lights the armor, halo and Apparition in Solar colors for 0.9 seconds, at most once every 3 seconds. Zenith counts too. A real block or dash takes over immediately. The glow grants no extra protection.

During a block, the Solar rim overlays the current class emblem. Spell beams, potion colors and the summoning staff keep their timing. Full Vortex fusion still folds the silhouette into the blade.

<a id="streams-en"></a>

### Twin Streams

Wear the full set, hold a magic weapon and use Quick Heal or Quick Mana. At zero stacks, potions have only their usual effect and leave stored uses untouched.

| Nebula stacks | Healing potion, extra mana | Mana potion, extra life |
| --- | ---: | ---: |
| 1 or 2 | 75% | 25% |
| 3 | 100% | 40% |
| 4 | 125% | 50% |

Each percentage uses the potion's potency. By default a healing potion can restore mana every time, while life from a mana potion has a 15-second cooldown. Each direction can store one use. It triggers on the next valid drink after cooldown. A mixed potion counts once, with healing taking priority.

<a id="dragon-en"></a>

### Zenith Stardust Dragon

Hold a summon weapon or whip and keep landing hits. Your minions and sentries count too. The halo rises above the helm. One arc lights up every half second, and stardust arrives at 2, 4 and 6 seconds. When all twelve arcs are lit, the halo moves back and the dragon's eye opens. The Zenith Stardust Dragon swims out of the eye head first, followed by seven body segments and a tail. Your original Stardust Dragon stays beside it. It follows your designated target without taking a minion slot. Hold a summon weapon or whip near enemies to keep it without attacking. The dragon leaves after 10 seconds off class or 12 consecutive seconds without enemies in pursuit range, whichever happens first. Swapping back only resets the class timer. Training dummies do not extend combat. After the timeout it deals no damage while returning to the halo tail first. Removing the set or dying dismisses it immediately.

### Solar and Vortex dashes

Double-tap left or right, or use Calamity's dash key. With a full set and no mount, one input launches one suit dash. Active accessories count even if their appearance is hidden. EVS functional vanity slots work too. An ordinary vanity slot or an item in your bag adds nothing.

- The strongest speed tier and the strongest bash are selected independently. Statis' Void Sash gives up to 25% more speed and distance. Asgardian Aegis contributes 1,000 base bash damage and God Slayer Inferno. A successful shield hit can extend remaining immunity.
- Evasion Scarf or Deep Diver reduces the starting cooldown by 25% once. The scarf dodge shares Calamity's cooldown. Ambergris adds a fading burst and an extra recovery step every third tick. The armor finishes the current movement before starting another dash. Wall crossing keeps its own cooldown and 20-tile limit.
- Old Duke's Scales applies its 25% boost after the suit selects a dash accessory. Both dashes spend 20% of the meter once at launch. Crossing a wall costs no extra stamina. After 1.5 seconds without a dash, stamina starts recovering, faster while standing still. Exhaustion halves dash speed until stamina is full, even if you take the scales off.
- The pauldron grants knockback protection and 10 percentage points of damage reduction during movement. Diamond of the Deep and Sea Spirit Amulet fire their own charged projectiles. Shield blasts and dash riders use suit hits instead of extra trails. Separate active abilities keep their keybinds.

Solar contact follows the front arc. The Vortex blade deals 25% of that impact once per enemy per dash. The rear amplifier and lingering glow do no damage.

After a successful crossing, the blade and six wings briefly fade to 10% of their usual opacity. With default settings, they return to normal at least 0.13 seconds after the dash. A fourth-charge dodge also leaves a faint tint for 0.1 seconds after its protection ends. Neither visual effect extends immunity, damage or cooldowns.

### One more whip

After a minion, sentry or Zenith Stardust Dragon hits, the Apparition lashes a target in reach as soon as its whip is ready. Each swing needs a fresh hit. It tries these three whips in order and skips one if it cannot reach. You do not have to carry any of them.

With a summon weapon in hand, a lone Zenith Dragon keeps your armor lit. It uses the slower mixed-class whip interval until you have a minion or sentry of your own. Whip damage still follows the weapon you hold.

| Whip | What happens on a hit |
| --- | --- |
| Dark Harvest | Speeds up your whip swings. Summons striking the marked enemy can hit nearby enemies with dark energy. |
| Kaleidoscope | Adds summon tag damage and a chance for summons to critically hit the marked enemy. |
| Morning Star | Adds its own tag damage and critical strike chance for summons. |

Your hand stays free. Try **Durendal** to add a different tag. Hitting with the same whip refreshes that tag. It does not give you a second copy of it.

[Watch the Zenith Stardust Dragon emerge and return](actions.md#clip-07)

### Other classes

Thorium throwers use Empyrean lock-on, echoes and normal gravity wells. The original projectile keeps its flight path. Stealth strikes require a real Calamity rogue weapon. Healer attacks and bard instruments use Nebula while retaining their own damage and resources. Healing alone cannot create an attack.

Other mods keep their damage types. Project Zenith checks explicit class mappings, inherited effects, damage inheritance, then class names and weapon traits. A summon, ammunition or mana cost can resolve an ambiguous weapon. A weapon with no useful signal keeps the general echo.

### [Empyrean](actions.md#clip-08) and rogue lock-on

In **Server Settings / Empyrean**, adjust lock-on from 0 to 4000 pixels. Normal throws default to 1600 pixels (100 tiles) and stealth strikes to 2200 pixels (137.5 tiles). At 0, manual hits still open gravity wells.

Hold a rogue weapon with the full set. Press **comma** to toggle guidance and **period** to switch targets. Point at an eligible enemy to pin it or cycle through visible targets in range. A segmented enemy counts as one. Losing a pin returns you to automatic selection. The toggle lasts for this world session. With guidance off, aim directly at an enemy to land a throw echo. Empty space cannot redirect it to a nearby enemy. Weapon homing, minion orders and manual hits still work. Rebind both keys in **Controls**.

The default Empyrean halo closes around your target. Gold marks light up at all four tips of the crosshair when a stealth strike is ready. For corner blades, disable **Use the Empyrean halo reticle** under **Local Settings / Status display**. Hiding the reticle keeps guidance enabled. Each player sees their own marker.

### [Flight](actions.md#clip-03) and controls

- **Shift + right-click** the Greaves in your inventory to toggle Stride. Do the same on the Wings to switch between flight and boots. Boot mode turns off flight, hover and fast fall.
- **Hold Down** in midair to fall faster, even with no flight time left. Release Down to fall normally. Hold **Down + Jump** to hover on a blade. With the full set, hold **Up + Jump** to climb faster.
- **Double-tap Down** to toggle Vortex phase. Use Up if you reversed the armor set controls. Successful crossings have a 4-second base cooldown. You can still dash while it recovers.

### Local settings

- General contains the welcome message switch.
- **Local Settings / Sound** contains **Zenith ability volume** and **Empyrean lock-on sounds**. Volume defaults to 50%. Set it to 0 to mute all ability cues, or turn off just the lock-on sounds. The rising Nebula tones mark each new stage. A higher target chime signals a stealth lock.
- **Local Settings / Appearance** controls the resting form, visor style, visibility and glow. The default visor is D, a pointed cross with gold trim. Combat changes the visor color and keeps your chosen shape. The helmet icon cycles through all five designs independently. You can also bind **Toggle apparition** in Controls. Hiding it keeps its abilities and Solar doubles.
- **Reduce effects** keeps the six blades, halo, shield gems and Stardust dial. The full Apparition, action doubles, afterimages and elaborate transitions are skipped.
- **Disable effects** also hides the rack, halo and gems. Your armor, the dragon, attack sprites, the black hole boundary and the lock and pressure indicators remain readable. Both switches are under **Local Settings / Appearance**, start off and affect only your screen. Disable effects takes priority. Turn both off to restore the full show with your previous visibility settings.
- **Follow OTC opacity** is optional and off by default. With OTC 5.1, try armor set effects at 50% and wings at 100%. A 75% Apparition will draw at 37.5% before lighting and animation. Minions control the dragon and its guardian's whips. Custom and excluded projectile lists still apply. The PZ switches never turn hidden effects back on.
- **Local Settings / Status display** groups equipment rarity, animated rarity text, expanded tooltips, Empyrean targeting and the Zenith Pressure indicator.
- **Local Settings / Vortex phase** lets you use the invisible player opacity slider from **EVS** or **OTC** for your own character. Both links default to off. If both are on, EVS takes priority unless you enable **Use OTC character settings** in OTC. The OTC master switch must be on for its slider to apply. If neither selected slider is available, PZ uses your own phase setting. Apparition opacity stays independent.
- Turn off **Zenith Wings auto-vault** under **Local Settings / Zenith Wings** to walk up to ledges without jumping. Holding Jump still works in both modes.
- Debug Mode is the last section. It starts off.

<a id="simplified-chinese"></a>

## 简体中文

### 给自己留第二把天顶剑

三件盔甲和天顶之翼都不消耗天顶剑。制作剑印才需要一把。如果还想同时挥舞天顶剑，请备好第二把。原版用烈火手套与天顶剑合成。开启灾厄配方后，使用元素之握、天顶剑、3 个金源锭和 4 个魔影锭。剑印占用饰品栏，可与其他手套同时佩戴。

### 一次合成或分阶段锻造

| 阶段 | 制作站 | 要准备什么 |
| --- | --- | --- |
| 旅途起点 | 铁砧或铅砧 | 按部位收集早期装备。可以从铜头盔开始做起点盔片。 |
| 旅途终点 | 秘银砧或山铜砧 | 收集该部位的后期装备，或者第二组翅膀材料。 |
| 成品 | 远古操纵机，开启灾厄配方后使用嘉登熔炉 | 同一部位的起点和终点碎片，加上最终材料。每件盔甲都需要对应部位的禁忌盔甲和四柱套部件。 |

也可以攒齐所有材料，在最终制作站一次合成。替代材料可询问向导。开启灾厄配方后，盔甲还会用到相应部位的皇天套及毕业锭。配方开关与数值预设独立，切换配方后需要重载。

**经典模式世界** 可以用 **额外一块悬浮板和 8 块夜明锭** 替代天顶之翼配方里的天界星盘。直接合成一共要两块悬浮板，分段锻造时旅途终点已经用掉一块，最终只需再带一块。专家、大师、旅途世界沿用原配方。灾厄材料与锻造台仍由房主的配方设置决定。

投入微光会按制作记录返还实际使用的材料，包括自己选的替代部件。分段制作的装备会直接拆回原料。重铸词缀不会保留。缺少材料所属模组时，恢复该模组后再分解。早期版本的装备可能缺少完整记录。

### 哥布林工匠的铁砧

只安装天顶计划，开局就能找哥布林工匠[重铸盔甲](reforging.md)。房主可在 **天顶重铸 / 盔甲重铸 / 开启盔甲重铸** 中关闭这项功能。用同一角色拾取或制作天顶剑、天顶战盔、天顶胸甲、天顶护胫和天顶之翼，即可解锁全解放词缀。把鼠标移到哥布林重铸槽里的装备上，就能看到还缺哪几件。无需天顶剑印。

穿齐三件盔甲，天顶剑会唤出金色的第一分形回响，稀有度升至天顶级，剑名前加上「全解放」。如果这把剑还带有全解放词缀，剑名末尾会出现「人剑合一」，稀有度升至专属的「全解放 · 天顶」。再佩戴天顶剑印，其他适用武器也能触发回响，名称采用相同格式，例如 **全解放 · 虚幻 太空海豚机枪**。在 **本地设置 / 状态显示** 中关闭 **稀有度文字流光**，「全解放 · 天顶」从浅紫渐变至金色，剑名以金色的「人剑合一」收尾。

**全解放 · 饰** 每件默认增加 4% 暴击率和 4% 近战攻速。在[天顶重铸](reforging.md)里可以分别调整幸运和暴力，设为 0% 只会关闭对应加成。

### 三种起手式

- **[日耀](actions.md#clip-04)** - 先让蓄好的护盾挡下一击，再双击左或右方向键冲过敌阵。
- **[星璇](actions.md#clip-05)** - 先开一枪，进入虚化后再开一枪。虚化中可冲刺穿过薄墙，穿梭成功后默认冷却 4 秒。
- **[星云](actions.md#clip-06)** - 让魔法攻击接连命中，默认 4.5 秒时紫星环绕，9 秒时外六芒星闭合。魔法暴击率增加 10 个百分点，普通魔弹和棱镜光束增至原宽的两倍，伤害加成止于第三层。升层时，微光沿棱镜光束或魔弹边缘掠过，命中判定随层数立即变化。隐藏弹幕及自绘或自定义碰撞的弹幕可能维持原尺寸。

<a id="pressure-zh"></a>

### 天顶威压

各职业的第一分形回响命中后都会施加威压。灾厄绘制减益栏时，印记排入同一行。其他敌怪会在身体右下侧显示独立印记。悬停独立印记，或按住 **Shift** 指向敌怪，即可查看剩余时间与当前减益。可在 **本地设置 / 状态显示** 中关闭「优先使用灾厄减益栏」来固定显示独立印记，也可完全隐藏印记。

| 印记 | 持续时间 | 原版每秒伤害 | 灾厄基础每秒伤害 | 敌怪造成的伤害 | 2 秒时削减防御 | 破防软上限 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 青色 · 天顶威压 | 4 秒 | 15 | 200 | -5% | 6 点 | 12 点 |
| 金色 · 全解放 · 天顶威压 | 6 秒 | 18 | 240 | -10% | 12 点 | 24 点 |

普通威压的每秒伤害取自下位手套对中性目标的减益伤害。原版以烈火手套的狱炎为基准，灾厄以元素之握的元素协鸣为基准。全解放在此基础上提高 20%。基准跟随剑印继承的手套，不受数值预设或合成配方开关影响。

在灾厄 2.2.4 中，两档威压都由灾厄结算，热、冷、疾病、水、电各占 20% 权重。普通敌怪只有一种弱点时，每秒承受 240 或 288 伤害。只有一种抗性时，降至 180 或 216。提示显示威压本身的每秒伤害。遇到无法接入五系结算的灾厄版本时，改用固定的 200 或 240 每秒伤害。

同档回响续时，破防进度保留。戴上天顶剑印后，下次回响会将印记升档。普通威压无法覆盖或延长全解放威压。印记消失后防御恢复，下一次从零开始。共用生命的分节敌怪只承受一份持续伤害。减伤作用于敌怪的接触伤害，以及能追溯到该敌怪的敌对弹幕，命中玩家时印记须仍然生效。

剑印会把继承自烈火手套的狱炎替换为全解放 · 天顶威压。启用灾厄时，替换的是元素之握的元素协鸣。即使未穿齐天顶套，原先能触发手套效果的近战攻击也能施加金色印记。原装手套、单独佩戴的岩浆石和其他来源的减益均保留各自的效果。

原版不同手套的近战攻速可以叠加。灾厄默认只取最高档。使用 EVS 5.0.2 时，房主可开启 **叠加不同手套的近战攻速**，剑印与不同手套各计一次。按默认加成，剑印、元素之握与烈火手套同戴时，近战攻速加成从 18.75% 提高到 47.75%。这项设置只改变攻速。剑印和元素之握共用灾厄的近战伤害标记。

穿齐天顶套后，近战攻击命中会让盔甲、神影和光环短暂显现日耀姿态，天顶剑也可触发。每次持续 0.9 秒，每 3 秒至多一次。格挡与冲撞优先接管，显形本身不提供额外保护。

格挡时，日蚀沿光圈外沿亮起。施法光束、药水转色、召龙举杖都沿原本的节奏继续。星璇完全化剑时，身影与法阵仍随剑身收起。

<a id="streams-zh"></a>

### 双生星流

穿齐天顶套，手持魔法武器，使用快速治疗或快速回魔。星云零层时只保留药水本身的效果，不计瓶数，也不消耗已攒的转化机会。

| 星云层数 | 生命药水额外回蓝 | 魔力药水额外回血 |
| --- | ---: | ---: |
| 一至二层 | 75% | 25% |
| 三层 | 100% | 40% |
| 四层 | 125% | 50% |

转化量按药水效力计算。默认每次喝生命药水都能额外回蓝，魔力药水额外回血有 15 秒冷却。两个方向各能攒一次，冷却结束后等下次有效饮用时触发。混合药水优先按生命药水结算一次。

<a id="dragon-zh"></a>

### 天顶星尘龙

手持鞭子或召唤武器持续命中，仆从与哨兵命中也有效。光环抬至盔顶上方，每半秒点亮一格，在第 2、4、6 秒各回收一次星尘。十二格亮齐后，光环后移，龙眼睁开，龙首、七节龙身和龙尾依次从阵中游出，可与原版星尘龙共存。龙魂跟随指定目标，不占仆从栏。只要攻击范围内有敌人，持鞭或召唤武器即可维持龙魂，无需主动攻击。换职业满 10 秒或连续 12 秒无敌人，任一条件成立便退场。换回只重置职业计时，木桩不算敌人。超时当帧停伤，从尾至首逐节回到光环。死亡或卸下套装立即解除。

### 日耀冲撞与星璇穿隙

双击左右方向键，或使用灾厄冲刺键。穿齐套装且未骑乘时，每次只发动一次天顶套冲刺。隐藏外观不影响加成。EVS 已功能化的时装栏也有效，普通时装栏和背包不计入。

- 速度档位和盾击分别取最高值。虚空腰带最多提高 25% 速度与距离，阿斯加德之庇护提供 1000 点基础盾击伤害和弑神怒焰。命中时若盾牌提供的无敌时间更长，则保留较长的时间。
- 闪避围巾和深潜者可使初始冷却缩短 25%，两者同时装备只计算一次。围巾闪避沿用灾厄冷却。龙涎香提供逐渐衰减的起步加速，每 3 帧额外恢复 1 帧。当前动作结束后才能再次冲刺，穿墙仍有独立冷却和 20 格上限。
- 套装选定冲刺饰品的速度档位后，硫海遗爵之鳞再提高 25% 冲刺速度。日耀冲撞和星璇穿梭起步时各消耗 20% 耐力，穿墙不重复扣除。停止冲刺 1.5 秒后开始恢复耐力，静止时恢复更快。耐力耗尽后冲刺速度减半，摘下鳞片也要等耐力回满才能解除疲惫。
- 肩甲在冲刺期间提供抗击退和 10 个百分点的减伤。深海之钻和海灵护符会发射已蓄好的弹幕。盾牌爆炸和冲刺附伤由天顶套结算，省去重复拖尾。独立主动技能仍使用各自的按键。

日耀冲撞按前方火弧判定。星璇剑刃造成日耀冲撞 25% 的伤害，每次冲刺对同一敌人仅命中一次。后方增幅器和残光没有伤害。

成功穿墙时，剑身和六翼短暂降至原不透明度的 10%。默认设置下，冲刺结束后的恢复过程至少持续 0.13 秒。第四层闪避时，身影先淡出再显现，余光持续到闪避保护结束后 0.1 秒。这两种演出都不会延长无敌时间、伤害判定或冷却。

### 你手里的第四把鞭子

仆从、哨兵或天顶星尘龙命中后，只要目标还在射程内，神影的鞭子一冷却好就会挥出。神影按下表顺序选鞭，够不到目标时会跳过这一把。下一鞭还得等它们再次命中。这三把鞭子都不用放进背包。

手持召唤武器时，即使场上只有天顶龙，盔甲和光环也会亮起。此时神影按其他职业武器的间隔挥鞭。自己的仆从或哨兵登场后恢复召唤职业的间隔，鞭伤始终取决于手持武器。

| 鞭子 | 命中效果 |
| --- | --- |
| 暗黑收割 | 提高你的挥鞭速度。召唤物命中标记目标时，暗黑能量还能波及附近敌人。 |
| 万花筒 | 召唤物攻击标记目标时，获得额外伤害和暴击几率。 |
| 晨星 | 施加自己的标记，同样提高召唤物的伤害和暴击几率。 |

试试手持 **迪朗达尔**，给目标再加一种标记。重复使用同一把鞭子只会刷新对应标记，无法多叠一份。

[看天顶星尘龙出阵与回阵](actions.md#clip-07)

### 其他职业

瑟银投手使用皇天锁敌、回响与普通黑洞，原弹幕保留自己的飞行轨迹。灾厄盗贼武器才能触发潜伏攻击。牧师攻击和吟游诗人的乐器走星云形态，保留各自的伤害类型和资源。单纯治疗不会额外发动攻击。

其他模组优先按明确适配、职业效果继承和伤害继承匹配形态，再结合职业内部名称和武器特征判断。召唤物、弹药需求和法力消耗都可辅助识别。仍无法判断的武器保留通用回响。

### [皇天](actions.md#clip-08)锁敌

打开 **服务端设置 / 皇天** 可调整锁敌距离。普通攻击默认 1600 像素（100 格），潜伏攻击默认 2200 像素（137.5 格），可分别调整至 4000 像素。设为 0 可关闭自动锁敌，手动命中仍能触发黑洞。

穿齐套装并手持盗贼武器，按 **逗号键** 开关锁敌，按 **句号键** 切换目标。鼠标指向另一只可锁定的敌怪可直接选中，也可在视线和射程内轮换。切换时跳过同一只分节敌怪的其他部位，目标失效后恢复自动选择。开关在本次进入世界期间有效，不影响武器自带追踪、仆从指令和手动命中。自由瞄准时把鼠标放在敌怪身上，投掷回响便能命中。指向空处时不会转向附近的敌怪。两键都可在按键设置中修改。

默认使用向内聚焦的皇天光环准星。潜伏攻击就绪时，十字准星的上、下、左、右四端同时亮起金色角标。在 **本地设置 / 状态显示** 关闭 **使用皇天光环准星** 可切换到四角刃纹。每位玩家只看到自己的准星，隐藏准星仍会锁敌。

### [飞行](actions.md#clip-03)与操作

- **Shift + 右键** 点击背包里的护胫切换疾行。对天顶之翼使用相同操作，可切换翼靴和跑鞋。跑鞋模式会关闭飞行、悬停和快速坠落。
- 空中按住 **下键** 快速坠落，松开恢复正常下落。飞行时间耗尽后也能用。按住 **下 + 跳跃** 御剑悬停，穿齐天顶套后还可按住 **上 + 跳跃** 加速爬升。
- **双击下键** 切换星璇虚化。反转套装按键后改用上键。成功穿墙后默认冷却 4 秒，期间仍然可以普通冲刺。

### 本地设置

- 常规设置中可以关闭进入世界时的欢迎语。
- **本地设置 / 声音** 可调整 **天顶套技能音量**，默认 50%，设为 0 即可静音。星云共振每升一层，提示音就会升高，满层时会多一声回响。皇天锁敌时轻响一声，潜伏攻击就绪时会多一声高音。可单独关闭 **皇天锁敌提示音**。
- **本地设置 / 外观** 可选择常驻形态和镜片样式、隐藏神影或调整甲光。镜片默认选用 D 款「尖角金纹」。战斗时镜片随盔甲变色，保留选中的形状。战盔图标会依次展示五款镜片。也可以在按键设置中绑定神影快捷键。隐藏后各项能力和日耀分身仍在。
- 在 **本地设置 / 外观** 开启 **精简特效**，保留六剑、光环、护盾宝石和星尘进度，收起神影、分身、残影和复杂转场。
- **关闭特效** 会进一步隐藏六剑、光环和宝石。盔甲、攻击本体、天顶星尘龙、黑洞范围、锁敌与威压提示仍可见。两项默认关闭，只影响自己的画面。同时开启时，**关闭特效** 优先。关闭两个开关后，原有的显示偏好继续生效。
- **跟随 OTC 透明度** 默认关闭。装好 OTC 5.1 后，试试套装特效 50%、翅膀 100%。神影原本设为 75% 时，叠加光照和动作前为 37.5%，六剑仍保持原亮度。召唤物控制天顶龙和神影挥出的鞭子。弹幕自定义列表与排除名单仍然有效。联动不会重新开启 PZ 已隐藏的特效。
- **本地设置 / 状态显示** 可以调整装备稀有度、文字流光、装备说明、皇天锁敌标记和准星，以及天顶威压印记与灾厄减益栏。
- **本地设置 / 星璇虚化** 中可选择跟随 **EVS** 或 **OTC** 的隐身人物不透明度，只影响自己的角色。两个开关默认关闭。同时开启时默认采用 EVS。想用 OTC，就在 OTC 打开总开关和 **优先使用 OTC 的人物设置**。所选来源均不可用时，沿用 PZ 的玩家不透明度。神影仍可单独调节。
- 若不想在步行遇到障碍时自动起跳，可在 **本地设置 / 天顶之翼** 关闭 **天顶之翼自动跃障**。两种模式下均可按住跳跃键连跳。
- 调试模式在最下方，默认关闭。

## Dormant relics / 沉睡的饰品

You may spot Zenith Mirage, Zenith Rune, Zenith Pact and Zenith Scroll in an item browser. These four relics have lore but no abilities, recipes or drops in v1.3.2.

在物品浏览器里，你或许已经见过天顶幻术、天顶符文、天顶契约和天顶卷轴。四件饰品的传说已经写下，力量还在沉睡。v1.3.2 中它们没有实际效果，也无法通过合成或掉落获得。

## Optional debugging / 可选调试

**Off by default.** Turn on **Enable debug mode** at the bottom of **Local Settings** to use any command below. Turn it off at any time. The keybind and appearance settings work independently.

**默认关闭。** 在 **本地设置** 底部打开 **启用调试模式** 后，才能使用下列指令。关闭后立即停用所有指令，快捷键和外观设置照常可用。

| Command / 指令 | English | 简体中文 |
| --- | --- | --- |
| `/pz` | Show current gear and combat status. | 查看装备与战斗状态。 |
| `/pz hide` | Toggle the resting Apparition for this character. | 切换当前角色的常驻神影。 |
| `/pz opacity 75` | Set Apparition opacity for this character from 0 to 100. Use `default` to clear it. | 修改神影本体不透明度，范围 0 至 100。用 `default` 清除角色单独设置。 |
| `/pz turn a` / `b` | Turn the body alone or turn the halo and blades with it. | 切换神影本体转向或光环与六剑跟随转向。 |
| `/pz point a` / `b` | Choose a two-handed or rear-hand stance. | 切换双手持剑或后手指剑。 |
| `/pz lens` | Switch between center and rear amplifier positions. | 切换增幅器的居中或后侧位置。 |
| `/pz jump` | Check automatic jumps and height. | 查看自动越障次数和高度。 |
| `/pz kit` | Spawn five items in single player. You must be alive with five free main inventory slots. | 单人角色存活且主背包有五个空位时，直接领取三件盔甲、翅膀和剑印。 |

You supply the Zenith sword. Disabling debugging restores the regular opacity slider and preserves a saved command value for the next debug session.

测试装备不含天顶剑。关闭调试后，常态神影不透明度以外观滑条为准，已保存的指令数值会在下次开启调试时恢复。
