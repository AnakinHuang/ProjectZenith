using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Modded rarity IDs are registration slots, not an ordinal scale. In particular,
// Calamity gives the Zenith its own BurnishedAuric rarity. Never add one to it.
public sealed class ZenithAureate : ModRarity
{
    public override Color RarityColor => new(255, 215, 116);
}

public sealed class SwordAspect : GlobalItem
{
    private sealed record Display(string Override, string Title, int Before, int After, int Prefix, GameCulture Culture);
    private Display active, preview;
    public override bool InstancePerEntity => true;
    internal static bool Eligible(Item item) => item!=null && !item.IsAir && !item.accessory &&
        item.useStyle>0 && (item.useTime>0 || item.useAnimation>0) && ZenithStrike.Classify(item)!=EchoSource.None;
    public override bool AppliesToEntity(Item item, bool lateInstantiation) =>
        item.type==ItemID.Zenith || lateInstantiation && Eligible(item);

    public static int Promote(int original) =>
        original >= ItemRarityID.White && original < ItemRarityID.Purple
            ? original + 1 : ModContent.RarityType<ZenithAureate>();

    internal void Equip(Item sword)
    {
        if (active != null && sword.prefix == active.Prefix && active.Culture == Language.ActiveCulture) return;
        Restore(sword);
        preview = null;
        string name = sword.Name;
        string prior = name == Lang.GetItemNameValue(sword.type) ? null : name;
        string title = Language.GetTextValue("Mods.ProjectZenith.ReleaseName", name);
        active = new Display(prior, title, sword.rare, Promote(sword.rare), sword.prefix, Language.ActiveCulture);
        sword.rare = active.After;
        sword.SetNameOverride(title);
    }

    private static void RestoreValues(Item item, Display old)
    {
        if (old == null || item.IsAir) return;
        if (item.rare == old.After) item.rare = old.Before;
        if (item.Name != old.Title) return;
        if (old.Override == null) item.ClearNameOverride();
        else item.SetNameOverride(old.Override);
    }

    internal void Restore(Item sword)
    {
        RestoreValues(sword, active);
        active = preview = null;
    }

    // A clone may be a drop, a transfer, or the vanilla tooltip scratch item.
    // Always strip the temporary changes. Only Main.HoverItem may use the
    // immutable token to show the selected instance's actual damage and name.
    public override GlobalItem Clone(Item from, Item to)
    {
        var copy = (SwordAspect)base.Clone(from, to);
        RestoreValues(to, active);
        copy.active = null;
        copy.preview = active;
        return copy;
    }

    internal static bool Selected(Player owner, Item item)
    {
        Item held = owner.HeldItem;
        if (ReferenceEquals(held, item)) return true;
        return ReferenceEquals(item, Main.HoverItem) && held.type == item.type &&
            item.TryGetGlobalItem<SwordAspect>(out var clone) && clone.preview != null &&
            held.TryGetGlobalItem<SwordAspect>(out var live) && ReferenceEquals(clone.preview, live.active);
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        if (!Main.dedServ && !Main.gameMenu) Describe(Main.LocalPlayer, item, tooltips);
    }

    public void Describe(Player owner, Item item, List<TooltipLine> tooltips)
    {
        if (!owner.GetModPlayer<ZenithPlayer>().Released(item)) return;
        var held = owner.HeldItem;
        if(!held.TryGetGlobalItem<SwordAspect>(out var aspect)) return;
        Display display=aspect.active;
        if (display == null) return;
        int index = tooltips.FindIndex(line => line.Mod == "Terraria" && line.Name == "ItemName");
        if (index >= 0) {
            var name = tooltips[index];
            name.Text = held.HoverName;
            name.OverrideColor = display.After >= ItemRarityID.Count
                ? ModContent.GetInstance<ZenithAureate>().RarityColor
                : Terraria.GameContent.UI.ItemRarity.GetColor(display.After);
        }
        if(held.type!=ItemID.Zenith) {
            int ticks=Resonance.Hasted(Resonance.SigilPeriod,owner.GetWeaponAttackSpeed(held));
            tooltips.Add(new TooltipLine(Mod,"SigilRelease",GearText.Text("SigilActive",100+Tuning.Gear.SigilBoost,GearText.Seconds(ticks)))
                { OverrideColor = new Color(227,201,137) });
            return;
        }
        int rate=owner.GetModPlayer<ZenithPlayer>().LinkPercent;
        if(rate>0)
            tooltips.Add(new TooltipLine(Mod,"SwordLink",GearText.Text("SwordLink",rate)){OverrideColor=new Color(131,229,229)});
        string key = ZenithRelease.EarthTuning ? "EarthPower" : "BasePower";
        tooltips.Add(new TooltipLine(Mod, "ReleasePower", Language.GetTextValue("Mods.ProjectZenith." + key,Tuning.Gear.SwordBoost,ZenithRelease.EarthTarget.ToString("0.###")))
            { OverrideColor = new Color(227,201,137) });
        tooltips.Add(new TooltipLine(Mod, "ReleaseRule", Language.GetTextValue("Mods.ProjectZenith.ReleaseRule",Tuning.Gear.ZenithScale,GearText.Seconds(ZenithRelease.PulsePeriod)))
            { OverrideColor = new Color(131,229,229) });
    }

    public override void PostDrawInInventory(Item item, SpriteBatch batch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        if (item.type!=ItemID.Zenith || Main.dedServ || Main.gameMenu || frame.Width != 56 || frame.Height != 56) return;
        var state = Main.LocalPlayer.GetModPlayer<ZenithPlayer>();
        if (!state.Released(item) || state.GoldAge <= 0) return;
        batch.Draw(CelestialArt.Gilding, position, Frame(state.GoldAge), Color.White * (drawColor.A / 255f),
            0f, origin, scale, SpriteEffects.None, 0f);
    }

    // A 12-tick ignition followed by a traveling glint on a permanent inlay.
    public static Rectangle Frame(int ticks) => new(56 * (ticks <= 12 ? Math.Max(0, ticks - 1)
        : 12 + ((ticks - 13) / 4) % 16), 0, 56, 56);
}

public sealed class ZenithInlay : GlobalProjectile
{
    public override bool AppliesToEntity(Projectile p, bool lateInstantiation) => p.type == ProjectileID.FinalFractal;

    public static bool IsGoldBlade(Projectile p, Player owner) =>
        p.type == ProjectileID.FinalFractal && p.ai[1] == ItemID.Zenith &&
        p.active && !p.hide && p.owner == owner.whoAmI && owner.HeldItem.type == ItemID.Zenith &&
        owner.GetModPlayer<ZenithPlayer>().Released(owner.HeldItem);

    // Match the vanilla Final Fractal sprite transform, life envelope and
    // profile. No texture swaps per draw, no changes to vanilla trails or AI.
    public override void PostDraw(Projectile projectile, Color lightColor)
    {
        if (Main.dedServ || (uint)projectile.owner >= Main.maxPlayers) return;
        Player owner = Main.player[projectile.owner];
        if (!IsGoldBlade(projectile, owner)) return;
        int ticks = owner.GetModPlayer<ZenithPlayer>().GoldAge;
        float t = projectile.localAI[0];
        float wave = Utils.GetLerpValue(0, 20, t, true) * Utils.GetLerpValue(68, 60, t, true);
        if (ticks <= 0 || wave <= 0 || projectile.Opacity <= 0) return;
        Main.EntitySpriteDraw(CelestialArt.Gilding, projectile.Center + Vector2.UnitY * projectile.gfxOffY - Main.screenPosition,
            SwordAspect.Frame(ticks), Color.White * (wave * projectile.Opacity),
            projectile.rotation - MathHelper.PiOver4 * projectile.spriteDirection,
            new Vector2(28), projectile.scale * 1.25f,
            projectile.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
}
