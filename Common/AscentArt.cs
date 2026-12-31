using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

public sealed partial class CelestialArt
{
    private static readonly Dictionary<(int,string),Texture2D> materials=new();
    private static Texture2D Material(int level,string key) {
        if(materials.TryGetValue((level,key),out var t))return t;
        return materials[(level,key)]=ModContent.Request<Texture2D>($"ProjectZenith/Art/Ascent/S{level}/{key}",AssetRequestMode.ImmediateLoad).Value;
    }
    internal static int Look(int rank,bool red=false) => rank switch {
        2 when red=>12,5 when !Main.dayTime=>13,>=7=>0,_=>rank
    };
    private static int View(Player p,int j) {
        var s=p.GetModPlayer<ZenithPlayer>();
        if(p.armor?[j+10]?.ModItem is ZenithGear vanity)return Look(vanity.Rank,vanity.Crimson);
        if(p.armor?[j]?.ModItem is ZenithGear worn) {
            int rank=p.GetModPlayer<Ascension>().Before(j,Math.Min(7,worn.Rank));
            return Look(rank,worn.Crimson || rank==2 && worn.Rank!=2 && p.GetModPlayer<Ascension>().FromCrimson);
        }
        return Look(j==0?s.HeadRank:j==1?s.ChestRank:s.LegRank,s.BloodHead);
    }
    private static void ApplyMaterial(Player p,ref DrawData d,ref Rectangle r,bool isHead,bool legs,bool plain,VisorStyle style) {
        int q=View(p,isHead?0:legs?2:1);
        if(q==0)return;
        if(isHead){
            int start=plain ? 0 : d.texture==sunArmor?.Value ? 1 : d.texture==sunHalfArmor?.Value ? 10 :
                d.texture==regalia?.Value ? 19 : d.texture==veil?.Value ? 28 :
                d.texture==stellarSuit?.Value ? 37 : 46;
            int col=plain?0:Math.Clamp((r.X-828)/46,0,8);
            int slot=55*(int)style+start+col;
            int row=r.Y/64;
            int rise=row is >=7 and <=9 or >=14 and <=16 ? 2 : 0;
            r.X=slot%11*46;
            r.Y=slot/11*66+rise+r.Y%64;
            d.texture=Material(q,"Faces");
            return;
        }
        string key=plain?"Panoply":d.texture==solarStride?.Value?"SolarPose":d.texture==flightArmor?.Value?"FlightPose":
            d.texture==sunArmor?.Value?"SolarArmor":d.texture==sunHalfArmor?.Value?"SolarHalfArmor":
            d.texture==regalia?.Value?"NebulaArmor":d.texture==veil?.Value?"VortexArmor":d.texture==stellarSuit?.Value?"StardustArmor":"EmpyreanArmor";
        d.texture=Material(q,key);
    }
    private static int Skin(bool wing) {
        int rank=Ascension.DisplayRank(wing);
        return Look(rank,rank==2 && Ascension.Crimson(wing));
    }
    private static int BodyLook => Skin(false);
    private static int WingLook => Skin(true);
    private static int RingRank {
        get {
            if(Ascent.State is not {} s)return 11;
            if(s.Full)return Ascension.DisplayRank(false);
            return s.Wings?Math.Min(s.WingRank,4):1;
        }
    }
    private static Texture2D SpiritTexture(Texture2D t,int tile) {
        // The pommel gauntlet is packed after the gem, separately from
        // the near hand (16). Whips can exchange the two sockets.
        if(tile<0 || (tile>18 && tile!=28) || BodyLook==0)return t;
        string key=t==atlas?.Value?"Celestial":t==bloodBody?.Value?"EmpyreanSpirit":
            t==sunHalfSpirit?.Value?"SolarHalfSpirit":t==stellarBody?.Value?"StardustSpirit":
            t==sunSpirit?.Value?"SolarSpirit":t==spectrum?.Value?"NebulaSpirit":t==verdant?.Value?"VortexSpirit":null;
        return key==null?t:Material(BodyLook,key);
    }
    private static void Weapon(int q,ref DrawData d,float theta,Vector2 original,bool board,int braceSide) {
        d.texture=q==0?fractal.Value:Material(q,"Held");
        var mount=EdgePose.Held(q,d.texture.Height,theta,board,d.effect,braceSide);
        d.sourceRect=null;
        d.effect=mount.flip;
        d.rotation=mount.angle;
        d.scale=original*mount.zoom;
        d.origin=mount.pivot;
        d.position+=mount.shift*original.X;
    }
    private static void PartialHalo(ref DrawData d,int tile,byte arcRow) {
        var motion=Ascent.State.Motion;
        int spread=Math.Clamp((int)MathF.Round(8*ZenithMotion.Aperture(motion)),0,8);
        // Use one fixed mask per perspective for the full breathing cycle.
        // The 16 levels are symmetric and leave the rim at the same pixels.
        int rank=RingRank;
        d.texture=Material(rank,"Arcs");
        int row=rank==4 && arcRow>0 ? arcRow-1 : spread*4+3;
        d.sourceRect=new Rectangle((tile-CelestialRig.Halo)%8*52,row*56,52,56);
        if(rank==4) {
            float open=ZenithMotion.Ease((row/4)/8f);
            float pulse=.5f-.5f*MathF.Cos(MathHelper.TwoPi*(Main.GameUpdateCount%30)/30f);
            float low=MathHelper.Lerp(.38f,.90f,open),high=MathHelper.Lerp(.63f,1f,open);
            d.color*=MathHelper.Lerp(low,high,pulse)/high;
        }
    }
}
