using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Independent per wearer. Time advances on game updates, never on an
// extra projectile update or one of the player's shadow draw passes.
public struct StardustLight
{
    public const int FadeTicks=12, PulseTicks=12, Base=5, Bank=18;
    private int fade, remaining, pending;
    public readonly float Presence => ZenithMotion.Ease(fade/(float)FadeTicks);
    private float dragonPulse;
    public readonly float Flash => Math.Max(dragonPulse,remaining<=0 ? 0 :
        remaining==PulseTicks ? .50f : ZenithMotion.Ease(remaining/9f));
    public readonly float Power => Math.Max(Presence,Flash);
    public readonly int Level => (int)MathF.Round(Base*Power+(9-Base)*Flash);

    // Check live actors only. Slot totals omit zero-slot companions, and
    // projectiles fired by dismissed sentries can outlive their owner.
    public static bool HasCompanion(Player owner)
    {
        foreach (var p in Main.ActiveProjectiles)
            if(p.owner==owner.whoAmI && !p.hostile && !p.npcProj && (p.minion||p.sentry))return true;
        return false;
    }

    private static bool Lit(Player owner) =>
        owner.GetModPlayer<StarRite>().DragonPresent || HasCompanion(owner);

    public void Update(Player owner,bool full)
    {
        bool worn=full && owner.active && !owner.dead && !Main.gameMenu;
        bool specialist=worn && StarCycle.Specialist(owner.HeldItem);
        if(!specialist)pending=0;
        Tick(worn,specialist && Lit(owner));
        dragonPulse=worn ? owner.GetModPlayer<StarRite>().Pulse : 0;
    }

    // UseAnimation runs before the first summon exists. Hold the event
    // without lighting the suit until an owned minion or sentry appears.
    public void Request(Player owner,Item held)
    {
        if(!StarCycle.Specialist(held))return;
        if(Lit(owner)){pending=0; Trigger(held);}
        else pending=20;
    }

    public void Tick(bool equipped, bool summon)
    {
        if(!equipped){ this=default;return; }
        fade=Math.Clamp(fade+(summon?1:-1),0,FadeTicks);
        if(!summon && remaining==PulseTicks)remaining=5;
        if(remaining>0)remaining--;
        if(pending>0) {
            if(summon) { pending=0; if(remaining<6)remaining=PulseTicks; }
            else pending--;
        }
    }

    // Reaching the same strike by two paths cannot add two flashes.
    // Existing animation and whip replication deliver the event to peers.
    public void Trigger(Item held)
    {
        if(!StarCycle.Specialist(held)||remaining>=6)return;
        remaining=PulseTicks;
    }
}

public sealed partial class CelestialArt
{
    private static Asset<Texture2D> stellarBody,stellarSuit,stellarWing,stellarSeal,stellarBloom;
    internal static Texture2D StarBloom => stellarBloom.Value;
    private static void LoadStardust()
    {
        stellarBody=ModContent.Request<Texture2D>("ProjectZenith/Art/StardustSpirit");
        stellarSuit=ModContent.Request<Texture2D>("ProjectZenith/Art/StardustArmor");
        stellarWing=ModContent.Request<Texture2D>("ProjectZenith/Art/StardustWings");
        stellarSeal=ModContent.Request<Texture2D>("ProjectZenith/Art/StardustSeal");
        stellarBloom=ModContent.Request<Texture2D>("ProjectZenith/Art/StardustBloom");
    }
    internal static void StarWear(List<DrawData> draws,int level)
    {
        if(level is <1 or >9 || stellarSuit==null)return;
        RecolorArmor(draws,level,level,helmet.Value,plate.Value,stellarSuit.Value);
    }
}

public sealed partial class CelestialRig
{
    public const int StardustSeal=RiftSteel+1;

    // One sprite inside the actual halo. Its projected face, running lean,
    // vertical flip and compact transfer all derive from the same draw.
    private void Constellation(Piece ring, float time, StardustLight light, float weight)
    {
        int frame=(int)(time*16f)%24;
        int intensity=(int)MathF.Round(4f*light.Flash);
        int face=(ring.Tile-Halo)%8;
        float squash=MathHelper.Lerp(.75f,1f,face/7f);
        var scale=ring.Scale*new Vector2(squash,1);
        // Recess by two pixels on the far side of a side-on halo. A
        // face-on ring recenters the star, including inverted flight.
        float side=(ring.Flip&SpriteEffects.FlipHorizontally)!=0?-1:1;
        var seat=ring.At+new Vector2(2*side*(1-face/7f)*ring.Scale.X,0).RotatedBy(ring.Angle);
        Parts.Add(new Piece(StardustSeal,seat,scale,ring.Angle,ring.Flip,
            ring.Tint*(weight*(.90f+.10f*light.Flash)),frame+24*intensity));
    }

    // Only the six approved energy inks and the blue-green wing grips are
    // recolored. Exclude held swords, weapon art and effect primitives.
    private void StellarPalette(int first,int level)
    {
        if(level<1)return;
        for(int i=first;i<Parts.Count;i++){
            var piece=Parts[i];
            if(piece.Tile is >=0 and <=28 or Zenith || piece.Tile>=Halo&&piece.Tile<SweepFrame)
                Parts[i]=piece with {Palette=StardustLight.Bank+level};
        }
    }
}
