using System;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

// Local, opt-in ten-second trace. A native sword swing, a golden echo and
// an actual damaging hit are deliberately three separate observations.
public sealed class SwordTrace : ModPlayer
{
    private int remaining, swings, blades, echoes, nativeHits, echoHits, gap, longest, stalls, crowded, transformed, held;
    private float minFree, maxFree;
    private ModPlayer role;
    private FieldInfo crystal;
    internal string BeginTrace()
    {
        if(Player.HeldItem.type!=ItemID.Zenith)
            return Chapters.T("请先手持天顶剑。","Hold Zenith first.");
        remaining=600;
        swings=blades=echoes=nativeHits=echoHits=gap=longest=stalls=crowded=transformed=held=0;
        role=null;crystal=null;
        minFree=float.PositiveInfinity;maxFree=float.NegativeInfinity;
        if (ModContent.TryFind<ModPlayer>("CalamityMod/CalamityPlayer",out var template) &&
            Player.TryGetModPlayer(template,out ModPlayer cal)) {
            role=cal;
            crystal=cal.GetType().GetField("profanedCrystalBuffs",BindingFlags.Public|BindingFlags.Instance);
        }
        return Chapters.T("天顶剑检测就绪。对准敌人持续攻击 10 秒，结束后自动报告。","Zenith trace ready. Hold attack on an enemy for 10 seconds for a local report.");
    }
    public override void OnEnterWorld()=>remaining=0;
    public override void UpdateDead()=>remaining=0;
    internal void Launched(){if(remaining>0)blades++;}
    internal void Swing(){if(remaining>0)swings++;}
    public override void OnHitNPCWithProj(Projectile q,NPC target,NPC.HitInfo hit,int damageDone)
    {
        if (remaining<=0 || (held==0 && !Player.controlUseItem) || q.owner!=Player.whoAmI || damageDone<=0) return;
        if(q.type==ProjectileID.FinalFractal && q.TryGetGlobalProjectile<WeaponOrigin>(out var o) &&
            o.Weapon==ItemID.Zenith) nativeHits++;
        if(q.ModProjectile is FractalEcho echo && echo.Dedicated)echoHits++;
    }
    public override void PostUpdate()
    {
        if (remaining<=0 || Main.dedServ || Player.whoAmI!=Main.myPlayer) return;
        if (Player.HeldItem.type!=ItemID.Zenith) { remaining=0; Main.NewText(Chapters.T("已切换武器，检测结束。","Weapon changed. Trace stopped.")); return; }
        bool down=Player.controlUseItem && Player.altFunctionUse==0;
        if (held==0 && !down) return;
        if(down){
            held++;
            float free=Player.maxMinions-Player.slotsMinions;
            minFree=Math.Min(minFree,free); maxFree=Math.Max(maxFree,free);
            if(crystal?.GetValue(role) is true)transformed++;
            if (Player.itemAnimation==0) { stalls++; longest=Math.Max(longest,++gap); } else gap=0;
        }else gap=0;
        if (remaining%10==0) {
            int n=0;
            foreach (var q in Main.ActiveProjectiles) n++;
            if(n>=Main.maxProjectiles-4)crowded++;
        }
        if(--remaining!=0)return;
        Main.NewText(Chapters.T($"天顶剑 · 按住 {held} 刻 · 起手 {swings} · 出剑 {blades} / 命中 {nativeHits} · 金色回响 {echoes} / 命中 {echoHits}",
            $"Zenith · {held} ticks held · {swings} swings · {blades} blades / {nativeHits} hits · {echoes} golden echoes / {echoHits} hits"));
        Main.NewText(Chapters.T($"空挥等待 {stalls} 刻（最长 {longest}） · 亵渎魂晶变身 {transformed} 刻 · 弹幕池接近满载 {crowded}/60",
            $"Idle while held {stalls} ticks (max {longest}) · Profaned Crystal active {transformed} ticks · near-full projectile pool {crowded}/60"));
        if (crystal!=null) Main.NewText(Chapters.T(
            $"攻击时空余仆从栏 {minFree:0.##}–{maxFree:0.##}"+(transformed>0?" · 魂晶变身会替换普通出剑，可临时卸下魂晶对照。":""),
            $"Free minion slots while attacking {minFree:0.##}–{maxFree:0.##}"+(transformed>0?" · The Crystal replaces normal swings. Unequip it for a comparison.":"")));
    }
    internal void Golden(){if(remaining>0)echoes++;}
}

