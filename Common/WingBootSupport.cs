using System;
using System.Reflection;
using Terraria.ID;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed class WingBootSupport : ModSystem
{
    // Resolve only the public per-player accessory flags. Avoid invoking a
    // second accessory's update or adding any dependency on Calamity assets.
    private static ModPlayer profile;
    private static FieldInfo tracers, treads;
    private static readonly object Enabled = true;

    public override void Load() => On_Player.ApplyTouchDamage += TileContact;
    public override void Unload()
    {
        On_Player.ApplyTouchDamage -= TileContact;
        profile = null;
        tracers = treads = null;
    }
    private static void TileContact(On_Player.orig_ApplyTouchDamage orig, Player player, int type, int x, int y)
    {
        // Only intercept direct tile contact. Neither enemy damage nor darts,
        // explosives or other trap projectiles pass through this hook.
        if (player.TryGetModPlayer<ZenithPlayer>(out var state) && state.Wings && state.WingRank>=6) return;
        orig(player, type, x, y);
    }
    public override void PostSetupContent()
    {
        // Shoe Slot indexes types at load time. The functional wingSlot
        // value is per item and never participates in its boot registry.
        if (ModLoader.TryGetMod("ShoeSlot", out Mod shoes))
            foreach(var wing in ModContent.GetContent<Items.ZenithWings>()) if(wing.Rank>=2)shoes.Call(wing.Type);
        if (!ModLoader.TryGetMod("CalamityMod", out Mod cal)) return;
        if (cal.TryFind("CalamityPlayer", out profile)) {
            tracers = Find("seraphTracers");
            treads = Find("angelTreads");
        }
        if (tracers == null || treads == null)
            Mod.Logger.Warn("Calamity wing boot flags unavailable. Vanilla boot effects remain active.");
    }
    internal static int Speed(int rank)=>rank==Ascent.Final?Ascent.At(rank).WingSpeed:
        Math.Max(Ascent.At(rank).WingSpeed,rank>=3?8:0);
    internal static void Equip(Player p,int rank,bool flight,bool hidden)
    {
        // One pair, never add a second copy of the fixed movement bonus.
        p.moveSpeed+=Speed(rank)/100f;
        // Either opening recipe unlocks the same traversal kit. Enabling
        // the native states never replenishes jumps or carpet time in midair.
        p.carpet=p.jumpBoost=p.noFallDmg=p.waterWalk2=true;
        p.GetJumpState(ExtraJump.CloudInABottle).Enable();
        p.GetJumpState(ExtraJump.BlizzardInABottle).Enable();
        p.GetJumpState(ExtraJump.SandstormInABottle).Enable();
        if(rank==2){p.jumpSpeedBoost+=.8f;return;}
        p.iceSkate=true;
        bool complete=rank>=6;
        float run=complete?(ZenithFlight.Boosted(p)?9.5f:9f):6.75f;
        p.accRunSpeed=Math.Max(p.accRunSpeed,run);
        int rocket=complete?4:3;
        if(p.rocketBoots==0)p.rocketBoots=rocket;
        if(!hidden&&p.vanityRocketBoots==0)p.vanityRocketBoots=rocket;
        if(rank>=4)p.fireWalk=true;
        if(rank>=5)p.lavaMax+=420;
        if(!complete)return;
        p.autoJump=p.waterWalk=p.lavaImmune=p.lavaRose=true;
        p.buffImmune[BuffID.OnFire]=p.buffImmune[BuffID.Burning]=true;
        Apply(p,!flight);
    }

    internal static string Travel(int rank)
    {
        bool cn=JourneyText.CN;
        string text=cn?"水面行走、免摔、飞毯滑行，继承云、暴雪和沙暴三次空中跳跃":
            "Walk on water, negate fall damage and glide on a carpet. Cloud, Blizzard and Sandstorm jumps";
        if(rank>=4)text+=cn?"\n下 + 跳跃可悬停":"\nHold Down + Jump to hover";
        if(rank>=6)text+=cn?"，按下快速坠落":". Down to dive";
        if(rank>=7)text+=cn?"，上 + 跳跃加速升空，松开方向键快速制动":". Up + Jump for rapid ascent and release movement to brake";
        if(rank>=3)text+=cn?$"\n冰上机动、火箭助推，移速 +{Speed(rank)}%":
            $"\nSkate on ice, use rocket boosts, +{Speed(rank)}% movement speed";
        if(rank>=4)text+=cn?"\n免疫灼热物块":"\nImmune to hot blocks";
        if(rank==5)text+=cn?"，熔岩防护 7 秒":", 7 seconds of lava protection";
        if(rank>=6)text+=cn?"，熔岩行走、熔岩免疫、自动连跳，免疫燃烧和伤害性物块":
            ", walk on lava, lava immunity, auto-jump, fire and contact tile immunity";
        int part=JourneyForge.BootPart(rank);
        if(part>0)text+="\n"+(cn?"本阶靴材 · ":"Boot component · ")+Lang.GetItemNameValue(part);
        return text;
    }

    private static FieldInfo Find(string name)
    {
        FieldInfo field = profile.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
        return field?.FieldType == typeof(bool) && !field.IsInitOnly ? field : null;
    }
    internal static void Apply(Player player, bool ground)
    {
        if (profile == null || !player.TryGetModPlayer(profile, out ModPlayer target)) return;
        tracers?.SetValue(target, Enabled);
        if (ground) treads?.SetValue(target, Enabled);
    }
}
