using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectZenith.Common;

public sealed partial class CelestialRig
{
    // Build only the HUD and six swords. No body, growth masks, cone rays,
    // trails or lighting passes are constructed and discarded afterwards.
    internal void ReducedBack(WingMotion motion, int dir, int gravity, float time,
        int charge, bool full, bool wings, WingFlight flight, int lens, StarRite rite) =>
        ReducedVisible(motion,dir,gravity,time,charge,full,wings,flight,lens,rite,true,true);

    internal void ReducedVisible(WingMotion motion, int dir, int gravity, float time,
        int charge, bool full, bool wings, WingFlight flight, int lens, StarRite rite,
        bool showEffects,bool showWings,Vector2 petOffset=default)
    {
        Parts.Clear();
        Visor=default;
        float dial=rite?.Dial ?? 0, transfer=rite?.Transfer ?? 0;
        var flip=gravity<0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        var ring=petOffset+new Vector2(0,-22-27*ZenithMotion.Ease(dial)) + ZenithMotion.HaloOffset(motion,0);
        if (transfer>0) ring=Vector2.Lerp(ring,rite.Dock,transfer);
        if (showWings && (wings || flight.Active)) {
            // Keep the physical attack trajectory. The resting rack mounts on
            // the player without changing the carrier used for collision.
            motion.Departure=0;
            Span<WingBlade> rack=stackalloc WingBlade[6];
            int pairs=Ascent.PairCount(Ascension.DisplayRank(true));
            ZenithMotion.Wings(rack,motion,time,ring,1f,pairs);
            foreach (var blade in rack) {
                if(blade.Index%3>=pairs)continue;
                int t=flight.LocalTime(blade.Index);
                int slot=dir>0 ? (blade.Index+3)%6 : blade.Index;
                int shine=WingFlight.Order(slot)<flight.Cells ? 7 : -1;
                if (flight.Active && t<WingFlight.Travel)
                    FlyingBlade(blade,flight,t,gravity,wings,shine,0,0,plain:true);
                else if (wings)
                    DrawPinion(V(blade.Grip,1,gravity),blade.Scale,blade.Angle*gravity,blade.Light,shine);
            }
        }
        if(!showEffects)return;
        var center=V(ring,1,gravity);
        if (full || wings) {
            bool open=transfer>0 || dial>0 || lens>=3;
            int frame=open ? 7 : ZenithMotion.HaloFrame(motion);
            var face=flip | (dir>0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
            Add((full && charge>=4 ? RadiantHalo : Halo)+frame,center,open ? 1f : .88f,0,.95f,face);
            SetArcPose(Ascent.PairCount(Ascension.DisplayRank(wings)),motion,0f);
        }
        if (!full) return;
        if (dial>0)
            DrawStarDial(rite,center,gravity,1f);
        else if (lens>=3)
            Add(Hexagram,center,.86f,0,lens==4 ? 1f : .58f,flip);
        int sockets=Math.Clamp(Ascent.Rank-1,0,4);
        for (int i=0;i<sockets;i++) {
            float x=(i-(sockets-1)*.5f)*11f;
            var at=center+V(new Vector2(x,(i==0 || i==3 ? -25 : -28)-10*dial-18*transfer),1,gravity);
            Parts.Add(new Piece(27,at,new Vector2(i==3 ? 1.08f : .90f),0,flip,
                charge>i ? Color.White : new Color(98,89,124,207),i==3 ? (charge>=4 ? 1 : 0) : -1));
        }
    }
}
