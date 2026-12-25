# Project Zenith 1.3.0 RC5 / 全解放攻速与魔耗

2026-12-26 · Terraria 1.4.4.9 · tModLoader 2026.10.3.1 · Calamity 2.2.4

## Playback and measurements / 测量方法

The timing probe uses an isolated server, a temporary player, actual equip hooks and Calamity’s EarthHoldout AI. It holds the attack for 100 ticks and counts transitions into CanDamage windows. Each row starts with 1.85× melee speed from other sources, full Zenith armor effects, the Sigil and Unbound Legendary. The harness adds the effects of three Unbound armor pieces and seven Unbound accessories. No character files are needed.

测试使用独立专服中的临时玩家，调用装备逻辑、使用动画和无限大地的刀身 AI。每轮持续 100 帧，记录进入可伤害状态的次数。基础近战攻速 1.85 倍，启用天顶套与天顶剑印，武器带全解放·传奇。三件盔甲与七件饰品按实际装备钩子累计。可伤害窗口与命中目标的次数需要分别验证。

| Case / 场景 | RC4 ticks | RC5 ticks | RC5 windows | RC5 mana after payment |
|---|---:|---:|---:|---:|
| Local / 本机饰品攻速为零 | 14 | 14 | 6 | 91 |
| Default speed and cost / 默认攻速、魔耗 | 12 | 12 | 5 | 91 |
| Stress / 极限值 | 2 | 8 | 8 | 100 |

At two ticks the original weapon AI returned no damage windows. Four and five ticks lost alternating windows. At six ticks both phases could deal damage. A 5× limit on the Unbound contribution leaves eight ticks on a 42-tick swing. The existing 6× external-only rate retained seven ticks with or without the prefixes. Other mods can independently change final timings.

全解放盔甲与饰品合计前 60 个百分点按原值生效，超出部分记为 x，折合 40x / (40 + x) 个百分点。武器结算时只撤回全解放超过 5 倍速的部分，保留其他来源的基础攻速。此保护只覆盖继承近战攻速的非鞭类武器。另测了万花筒的鞭长和控制点，未对独立鞭速加限制。

A 20-mana payment starting at 100 with the old stress setup returned 161 because the effective cost was negative. The safeguard now keeps that payment at zero. A pre-existing negative multiplier from another mod is left to that mod.

极限设置下，基础 20 点的扣蓝曾让魔力从 100 升至 161，现在保持 100。检查也覆盖交换盔甲与饰品顺序、卸装、职业专属词缀、其他模组先行修改魔耗以及后续装备追加折扣。

## Reproduction / 复测

Build [TimingProbe.cs.txt](TimingProbe.cs.txt) as Timing.cs in a separate local PzTimingCheck test mod with modReferences = ProjectZenith. Run on an isolated -server -nosteam profile with ProjectZenith and SummonBuffManager, then repeat with CalamityMod and CalamityModMusic. The expected markers are [TIMING] PASS 67 and [TIMING] PASS 104. Test code stays out of the release package.

在六模组 RC4 自动验收工具中，使用 Auto.cmd 跑完整回归，或用 python -X utf8 -B Check.py --only speed earth 只跑上述两组。Earth.cmd 可在拍摄存档副本内对比两段动作，单独记录刀身命中。图形客户端本轮停在 Steam 登录检查，实机画面、碰撞和联机仍待验证。
