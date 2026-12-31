using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;

namespace ProjectZenith.Common;

// Model space remains in native player units. Scaling about the soles keeps
// placement independent of camera position and commutes with gravity reversal.
public static class Regalia
{
    public const float Size=1.15f;
    public static Vector2 Lift(int gravity) => new(0,21f*(1-Size)*gravity);
    public static Vector2 World(Vector2 at,int gravity) => at*Size+Lift(gravity);
    public static Vector2 Local(Vector2 world,int gravity) => (world-Lift(gravity))/Size;

    // The revised plates have even extents and centered pivots. Retain the
    // exact physical size and angle of the model, including foreshortening.
    public static void Fit(ref DrawData draw,Rectangle crop)
    {
        var original=draw.sourceRect.Value;
        Vector2 density=new(crop.Width/(float)original.Width,crop.Height/(float)original.Height);
        draw.origin*=density;
        draw.scale/=density;
        draw.sourceRect=crop;
    }
    public static int Extent(int tile) => tile switch {
        <8=>54,<16=>44,16 or 28=>16,17=>40,18=>86,<27=>106,27=>18,<31=>20,_=>1
    };
    public static Rectangle Body(int tile,Rectangle original,bool material)
    {
        bool halo=tile>=CelestialRig.Halo && tile<CelestialRig.SweepFrame;
        int x=material ? original.X/368*432 : 0;
        int y=material ? original.Y/440*510 : 0;
        if(halo)return new Rectangle(x+original.X%368/44*52,y+(material?398:0)+(original.Y%440-(material?344:0))/48*56,52,56);
        int side=Extent(tile);
        if(!material)return new Rectangle(tile%8*112+56-side/2,tile/8*112+56-side/2,side,side);
        (int u,int v)=tile switch {
            <8=>(54*tile,0), <16=>(44*(tile-8),54), <19=>(88*(tile-16),98),
            27=>(306,98), 28=>(264,98), 30=>(284,98),
            _=>((tile-19)%4*106,186+(tile-19)/4*106)
        };
        return new Rectangle(x+u,y+v,side,side);
    }

    // Keep the ring in world units. At radius 80 a single giant source
    // would skip entire inlays. Each size has a separate integer engraving.
    public static Rectangle Orbit(int pass,float radius,out int reference)
    {
        reference=radius<=112?96:radius<=184?160:256;
        int edge=2*reference+5;
        return new Rectangle(pass*edge,reference==96?0:reference==160?197:522,edge,edge);
    }

    // For composite arms the last two columns identify the hand. The row
    // is extension, unlike ordinary frames where the lower rows are rear.
    internal static bool RearSleeve(Rectangle r) => (r.X%360) switch {
        280 => false,
        320 => true,
        _ => r.Y%224 >= 112
    };

    // Some display poses (including WeaponOut Lite) borrow a moving leg
    // while the wearer is stationary. Select a planted silhouette only in
    // our own draw entry. Never write to bodyFrame, legFrame or either arm.
    internal static Rectangle Footing(Player p, Rectangle source, Rectangle normal)
    {
        if (source.X != 0 || source.Height != 56 || source.Y != p.legFrame.Y ||
            p.velocity.Y != 0f || MathF.Abs(p.velocity.X) > .01f ||
            p.mount.Active || p.sitting.isSitting || p.sleeping.isSleeping ||
            p.pulley || p.grapCount > 0 || p.CCed || p.merman || p.shimmering)
            return normal;
        if (source.Y == 0) {
            if (p.shieldRaised) return new Rectangle(46,256,46,64);
            if (p.itemAnimation <= 0 && !p.channel) return normal;
            var held=p.HeldItem;
            if (held == null || held.IsAir || held.damage <= 0 ||
                held.pick > 0 || held.axe > 0 || held.hammer > 0) return normal;
            // Anchor an actual swing or thrust on the near foot. Drawn
            // bows, guns and spells retain the opposite shoulder forward.
            bool advance=held.useStyle is Terraria.ID.ItemUseStyleID.Swing or Terraria.ID.ItemUseStyleID.Thrust;
            return new Rectangle(advance ? 0 : 46,256,46,64);
        }
        if (p.bodyFrame.Y != 0 || !(p.compositeFrontArm.enabled || p.compositeBackArm.enabled))
            return normal;
        return source.Y switch {
            9*56  => new Rectangle(0,256,46,64),
            17*56 => new Rectangle(46,256,46,64),
            _ => normal
        };
    }

    // A standard tML pose uses 40x56 cells. Preserve cropped helmets,
    // the longer climbing row, rotated shoulders and upside-down feet.
    public static Rectangle ArmorCell(Rectangle r,int pitch=56,bool stride=false)
    {
        int from=stride?64:40,to=stride?74:46;
        int row=pitch==64?74:64;
        int top=r.Y%pitch;
        int start=(top*row+pitch/2)/pitch, end=((top+r.Height)*row+pitch/2)/pitch;
        return new Rectangle(r.X/from*to,r.Y/pitch*row+start,to,end-start);
    }
}

public sealed partial class CelestialRig
{
    // The native reference rig also serves as a compact coordinate model.
    public bool WorldView { get; init; }
    private Vector2 Mount(Vector2 point,int gravity)=>WorldView?Regalia.Local(point,gravity):point;
}

public sealed partial class CelestialArt
{
    private static Asset<Texture2D> panoply;

    // Find the slots the client actually queued, before a combat palette
    // can replace their textures. Vanity may hide a functional set or vice
    // versa. Mixed outfits must use the vanilla skeleton in either case.
    internal const int HelmPart=1, ChestPart=2, LegPart=4, CompleteSuit=7;
    private static Asset<Texture2D> collaredVisors;

    internal static int VisibleArmor(List<DrawData> entries)
    {
        Texture2D h=helmet?.IsLoaded==true?helmet.Value:null;
        Texture2D b=plate?.IsLoaded==true?plate.Value:null;
        Texture2D l=greaves?.IsLoaded==true?greaves.Value:null;
        int shown=0;
        for(int i=0;i<entries.Count && shown!=CompleteSuit;i++) {
            var d=entries[i];
            if(d.texture==null || d.sourceRect is not Rectangle r || r.Width!=40 || r.Height<=0)continue;
            if(d.texture==h)shown|=HelmPart;
            else if(d.texture==b)shown|=ChestPart;
            else if(d.texture==l)shown|=LegPart;
        }
        return shown;
    }

    private static void SeatHelmet(ref DrawData draw, ref Rectangle crop, Rectangle source,
        int material, VisorStyle style)
    {
        int row=source.Y/56;
        int rise=row is >=7 and <=9 or >=14 and <=16 ? 2 : 0;
        int top=(source.Y%56*64+28)/56;
        int band=material switch { 1=>1, 2=>2, 12=>3, 3=>4, 4=>5, 5=>6, 13=>7, 6=>8, _=>0 };
        int column=Math.Clamp((int)style,0,4);
        var fitted=new Rectangle(46*column,66*band+rise+top,46,crop.Height);
        if(collaredVisors==null || fitted.Bottom>collaredVisors.Value.Height)return;
        draw.texture=collaredVisors.Value;
        crop=fitted;
    }

    internal static void EmitPlayer(Vector2 center,List<DrawData> cache,int gravity,float compact=0,
        float opacity=1,float wingOpacity=1,float rackWeight=-1)
    {
        Emit(center+Regalia.Lift(gravity),cache,Regalia.Size,compact,opacity,wingOpacity,rackWeight:rackWeight);
    }

    // Called after native pose and color substitution, before saving
    // silhouettes. Never transform another mod's wings, held items or dyes.
    internal static void Dress(ref PlayerDrawSet info, int shown)
    {
        if(panoply?.IsLoaded!=true || shown==0)return;
        bool suit=shown==CompleteSuit && !info.headOnlyRender;
        var p=info.drawPlayer;
        var cache=info.DrawDataCache;
        var pivot=info.Position+p.Size*.5f-Main.screenPosition;
        var lift=Regalia.Lift((int)p.gravDir);
        Texture2D head=helmet.Value,chest=plate.Value,feet=greaves.Value;
        bool working=SolarStride.WorkingHand(p);
        VisorStyle style=SelectedVisor;
        for(int i=0;i<cache.Count;i++){
            var d=cache[i];
            if(d.texture==null || d.sourceRect is not Rectangle r || r.Height<=0 ||
                r.Width is not (40 or 64) || r.X<0 || r.Y<0)continue;
            bool stride=d.texture==solarStride?.Value;
            bool climb=d.texture==flightArmor?.Value;
            bool plain=d.texture==head || d.texture==chest || d.texture==feet;
            if(!plain&&!climb&&!stride&&d.texture!=regalia?.Value && d.texture!=veil?.Value &&
                d.texture!=sunArmor?.Value && d.texture!=sunHalfArmor?.Value &&
                d.texture!=stellarSuit?.Value && d.texture!=bloodSuit?.Value)continue;
            int row=climb?64:56;
            if(r.Width!=(stride?64:40) || r.X%r.Width!=0 || r.Y%row+r.Height>row)continue;
            bool sleeve=(d.texture==chest || !plain&&!climb&&!stride&&r.X<720) && r.X%360>=80;
            bool rear=sleeve && Regalia.RearSleeve(r);
            bool arm=sleeve && (rear ? p.compositeBackArm.enabled && r.X%360==320 : working);
            var crop=Regalia.ArmorCell(r,row,stride);
            bool isHelmet=plain ? d.texture==head && r.X==0 : !climb && !stride && r.X>=720;
            bool isLeg=d.texture==feet || (stride||climb) && r.X==0;
            if(plain){
                crop.X+=d.texture==head?414:d.texture==feet?460:0;
                if(suit && d.texture==feet)crop=Regalia.Footing(p,r,crop);
                d.texture=panoply.Value;
            }
            if(crop.Right>d.texture.Width || crop.Bottom>d.texture.Height)continue;
            // The engine and each combat form have already chosen their
            // head frame and palette. Swap only that entry before fitting.
            if(View(p,isHelmet?0:isLeg?2:1)!=0)
                ApplyMaterial(p,ref d,ref crop,isHelmet,isLeg,plain,style);
            else if(isHelmet && style!=VisorStyle.Classic)
                TryVisor(ref d,ref crop,style,plain);
            // A bare shirt starts below the pointed lower face. The liner
            // fills only the throat and uses the same dye, crop and flip.
            if(plain && isHelmet && (shown&ChestPart)==0 && !info.headOnlyRender)
                SeatHelmet(ref d,ref crop,r,View(p,0),style);
            // Preserve the original transform, including item/arm pivots,
            // for all partial combinations. Only the two exposed pauldrons
            // settle by one native pixel pair beneath an uncovered face.
            if(!suit && (shown&HelmPart)==0 && d.texture!=null && !isLeg && !isHelmet &&
                !stride && !climb && r.X%360<80 && r.Y%112>=56) {
                float side=(d.effect&SpriteEffects.FlipVertically)==0?1f:-1f;
                d.position+=new Vector2(0,2f*side*d.scale.Y).RotatedBy(d.rotation);
            }
            Regalia.Fit(ref d,crop);
            if(suit){
                var offset=d.position-pivot;
                d.position=pivot+offset*Regalia.Size+lift;
                d.scale*=Regalia.Size;
                // Aim and channel animations use the native grip. Offset the
                // moving sleeve back toward it without relocating the item.
                if(arm){
                    Vector2 hand=rear
                        ? p.GetBackHandPosition(p.compositeBackArm.stretch,p.compositeBackArm.rotation)
                        : p.compositeFrontArm.enabled
                        ? p.GetFrontHandPosition(p.compositeFrontArm.stretch,p.compositeFrontArm.rotation)
                        : p.HandPosition??p.itemLocation;
                    Vector2 contact=hand-p.Center;
                    if(contact.LengthSquared()<48*48)d.position+=contact-Regalia.World(contact,(int)p.gravDir);
                }
                d.position=new Vector2(MathF.Round(d.position.X),MathF.Round(d.position.Y));
            }
            cache[i]=d;
            OpacityLink.Replaced(p,cache,i,isHelmet ? Terraria.ModLoader.EquipType.Head :
                isLeg ? Terraria.ModLoader.EquipType.Legs : Terraria.ModLoader.EquipType.Body);
        }
    }

    // Width distinguishes the newly plotted sheet from the matching
    // compact texture. Both use the same model-space source rectangles.
    internal static void Register(ref DrawData d,int tile,bool socket=false)
    {
        if(d.sourceRect is not Rectangle r)return;
        switch(d.texture.Width){
            case 896 when tile<32:
                Regalia.Fit(ref d,Regalia.Body(tile,r,false));break;
            case 1296:
                Regalia.Fit(ref d,Regalia.Body(tile,r,true));break;
            case 416 when tile>=CelestialRig.Halo && tile<CelestialRig.SweepFrame:
                Regalia.Fit(ref d,Regalia.Body(tile,r,false));break;
            case 80 when socket || tile==CelestialRig.BloodFlare:
                Regalia.Fit(ref d,new Rectangle(r.X/18*20,r.Y/20*24,20,24));break;
            case 1551 when tile==CelestialRig.BloodCorona:
                float radius=126*d.scale.X;
                var target=Regalia.Orbit(r.X/255,radius,out int reference);
                d.sourceRect=target;
                d.origin=new Vector2(target.Width*.5f);
                d.scale=new Vector2(radius/reference);
                break;
            case 2988 when tile==CelestialRig.BloodWell:
                d.sourceRect=new Rectangle(r.X/125*249,r.Y/85*169,249,169);
                d.origin=new Vector2(124.5f,84.5f);
                d.scale*=.5f;
                break;
        }
    }
}
