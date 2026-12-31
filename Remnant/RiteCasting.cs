using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using static System.MathF;

namespace ProjectZenith.Common;

internal static partial class RiteArt {
    // Borrow only the client renderer. An NPC has no friendly heldProj,
    // player inventory, mana hooks or player-owned beam to synchronise.
    internal static int SpellSprite(int stage)=>stage switch{
        1=>ProjectileID.DiamondBolt,2=>ProjectileID.DemonScythe,
        3=>ProjectileID.SkyFracture,4=>ProjectileID.RainbowRodBullet,
        5=>ProjectileID.PineNeedleFriendly,6=>ProjectileID.Typhoon,
        _=>ProjectileID.LastPrismLaser
    };
    private static Texture2D Native(int type,bool shot){
        if(shot)Main.instance.LoadProjectile(type);
        else Main.instance.LoadItem(type);
        return shot?TextureAssets.Projectile[type].Value:TextureAssets.Item[type].Value;
    }

    // Sprite attachment points are fractions of one frame. A resource pack
    // can change the resolution without moving the palm or the emitter.
    private static void NativeFrame(SpriteBatch b,int id,bool shot,int frame,Vector2 at,
        Vector2 anchor,float length,float theta,Color tint,bool mirror=false,bool diagonal=false){
        if(b==null || Main.dedServ)return;
        Texture2D sheet=Native(id,shot);
        int count=shot?Math.Max(1,Main.projFrames[id]):1;
        // Sky Fracture packs 14 different blades horizontally. Keep one
        // blade per projectile throughout its flight, including wind-up.
        var src=shot&&id==ProjectileID.SkyFracture&&sheet.Width>=14*sheet.Height?
            sheet.Frame(14,1,frame%14,0):sheet.Frame(1,count,0,frame%count);
        var size=src.Size();
        float refSize=diagonal?size.Length():Max(size.X,size.Y);
        if(length*Zoom>refSize*1.3f&&RiteCanvas.Detail(sheet,src) is Texture2D clean){
            sheet=clean;src=clean.Bounds;size=src.Size();
            refSize=diagonal?size.Length():Max(size.X,size.Y);
        }
        var effect=mirror?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        if(mirror)anchor.X=1-anchor.X;
        b.Draw(sheet,StagePoint(at),src,tint,theta,anchor*size,length*Zoom/Max(1,refSize),effect,0);
    }
    private static void SpellFlight(SpriteBatch b,TrialAvatar a,Vector2 at,float angle,int age,float alpha,int identity,Color tone){
        int s=a.Stage;
        float rot=s switch{
            2=>age*.24f,6=>-age*.29f,5=>angle+PI/2,3=>angle+PI*.25f,
            _=>angle+PI/2
        };
        float size=TrialShot.SpellSize(s,age);
        NativeFrame(b,SpellSprite(s),true,s==3?(identity&int.MaxValue):age/4,at,new Vector2(.5f),size,rot,(s==4?tone:s==5?Color.White:hot)*alpha);
    }

    // Ease out of the second drink, then keep the fingers, crystal and
    // the beam on a single axis. Do not rotate a flat icon around its corner.
    private static float PalmRadius(Vector2 axis)=>31+4*axis.Y*axis.Y;
    internal static (Vector2 palm,Vector2 muzzle,Vector2 axis) CastSockets(
        TrialAvatar a,Vector2 p,int d,float lift,int sign=1){
        Vector2 axis=a.CastDir*sign;
        Vector2 center=a.NPC.Center-Main.screenPosition;
        Vector2 origin=a.Stage==7?center:center+new Vector2(0,5)*TrialSize.FixedGrowth;
        int lead=a.Stage==7?a.FirstSide:d;
        var rest=a.Socket(p,lead*sign*21,12);
        float radius=a.Stage==7?PalmRadius(axis):28;
        var palm=Vector2.Lerp(rest,Local(origin+axis*(radius*TrialSize.FixedGrowth)),lift);
        var tip=a.Stage==7?TrialShot.Muzzle(origin,axis):origin+axis*(68*TrialSize.FixedGrowth);
        return(palm,Local(tip),axis);
    }
    private static void Channel(SpriteBatch b,TrialAvatar a,Vector2 p,int d,float settle=0){
        float lift=S((a.RiteFrame-81)/15f)*(1-settle);
        if(a.Stage==7){
            TwinChannel(b,a,p,d,lift,settle);
            return;
        }
        var (hand,tip,axis)=CastSockets(a,p,d,lift);
        float rot=axis.ToRotation();
        int age=Math.Max(0,a.RiteFrame-81);
        float strength=S(age/9f)*(1-settle);
        Color light=Color.White*strength;
        // Keep one draw order through the zenith. The upper arm and hand
        // pass behind the visor, with a continuous shoulder transfer.
        float side=MathHelper.Lerp(d,Math.Clamp(axis.X*2.7f,-1,1),lift);
        FlightImage(b,a,a.SuitTile,p,Color.White,d<0,true,true);
        Sleeve(b,a,p,hand,d,1,0,lift,side);
        bool tome=a.Stage is 2 or 6;
        int item=TrialAvatar.SpellType(a.Stage);
        float tilt=(1-lift)*d*.55f;
        if(tome){
            // A tome lies open in the palm. The spell rises off its page.
            NativeFrame(b,item,false,0,hand+axis*12,new Vector2(.5f),32,
                Math.Clamp(axis.Y*.38f,-.35f,.35f)*d+tilt,light,d<0);
            if(lift>.5f)Beam(b,hand+axis*24,tip,Motes[a.Stage]*(strength*.41f),1);
        }else{
            // Angle the stock about the lower grip, not the cell centre.
            var pivot=new Vector2(.17f,.83f);
            float reach=(tip-hand).Length()/.78f;
            NativeFrame(b,item,false,0,hand,pivot,reach,rot+(d>0?PI*.25f:PI*.75f)+tilt,
                light,d<0,true);
        }
        Stamp(b,24,tip,rot,.35f,Motes[a.Stage]*(strength*lift));
        Grip(b,hand,a.SuitTile,d,1,Atan2(axis.Y,Abs(axis.X))*.56f*side*lift);
        Helmet(b,a,Plate(a.SuitTile)-256,Snap(p),d,Color.White);
    }

    private static void TwinChannel(SpriteBatch b,TrialAvatar a,Vector2 p,int d,float lift,float settle){
        int age=Math.Max(0,a.RiteFrame-81);
        float strength=S(age/9f)*(1-settle);
        int animation=age<120?age/5:24+(age-120)/2;
        // Drop the passive arm. Both gauntlets now own a cuff and an elbow.
        FlightImage(b,a,a.SuitTile,p,Color.White,d<0,true,true,true);
        for(int sign=-1;sign<=1;sign+=2){
            var (hand,tip,axis)=CastSockets(a,p,d,lift,sign);
            // Shoulders pass at different heights. Both elbows stay bent
            // when the arm projects straight up or down.
            float side=MathHelper.Lerp(a.FirstSide*sign,Math.Clamp(axis.X*1.65f-axis.Y*.52f,-1,1),lift);
            int flip=axis.X<0?-1:1;
            Sleeve(b,a,p,hand,flip,1,0,lift,side,true);
            float rot=axis.ToRotation();
            var wrist=Wrist(rot,flip,-.45f*Abs(axis.Y));
            float reach=(TrialShot.BaseBlind-PalmRadius(axis))*(.56f+.44f*lift)*TrialSize.FixedGrowth/Zoom;
            float roll=wrist.pitch*Math.Clamp(Abs(axis.X)*3,0,1);
            NativeFrame(b,ProjectileID.LastPrism,true,animation,hand+axis*(.47f*reach),
                new Vector2(.5f),1.065f*reach,rot+PI/2,Color.White*strength);
            Grip(b,hand,a.SuitTile,flip,1,roll*lift,wrist.view,wrist.size);
            if(lift<=.90f)continue;
            Stamp(b,Spark,tip,rot,.24f+.07f*Sin(age*.21f),Color.White*(strength*lift));
            float spread=1-S((age-15)/TrialShot.Charge);
            for(int j=0;j<6;j++){
                float theta=age*.12f+j*PI/3;
                Stamp(b,24,tip+Polar(theta,4+spread*8)*sign,theta,.14f,
                    Rays[j]*(strength*(.50f+.48f*spread)));
            }
        }
        // Keep the visor in front of the rising arm for the whole turn.
        Helmet(b,a,Plate(a.SuitTile)-256,Snap(p),d,Color.White);
    }
    // There can be queued, live and spent pulses at once. Draw one pair,
    // never a fan of stale headings. A live pulse owns the white centre.
    internal static Projectile VisiblePrism(TrialAvatar a){
        Projectile best=null;
        int score=-1;
        foreach(var q in Main.ActiveProjectiles){
            if(q.ModProjectile is not TrialBlade || (int)q.ai[0]!=a.NPC.whoAmI ||
               TrialShot.Kind(q)!=TrialShot.Prism)continue;
            int age=TrialShot.Age(q);
            int priority=age>=TrialShot.Charge+TrialShot.Live?1:
                age>=TrialShot.Charge?100:age+2;
            if(priority>score){best=q;score=priority;}
        }
        return best;
    }
    private static void Prism(SpriteBatch b,Projectile pr,TrialAvatar a){
        if(!a.InRite||a.RiteFrame>=a.RiteEnd||VisiblePrism(a)!=pr)return;
        int age=TrialShot.Age(pr);
        PrismRay(b,pr,a,age,a.CastDir);
        PrismRay(b,pr,a,age,-a.CastDir);
        // Projectile passes can cover the top of the lock on vertical sweeps.
        // Restore only its opaque pixels. Never repeat the ward halo or shield.
        if(Locked(a)&&Abs(a.CastDir.Y)>.68f){
            Vector2 centre=a.NPC.Center-Main.screenPosition;
            Vector2 offset=a.FloatOffset*S((a.Clock-54)/24f)-new Vector2(0,64);
            WardSeal(b,centre+offset*TrialSize.Growth,TrialSize.Growth);
        }
    }
    private static void PrismRay(SpriteBatch b,Projectile pr,TrialAvatar a,int age,Vector2 axis){
        var start=TrialShot.Muzzle(a.NPC.Center,axis)-Main.screenPosition;
        float length=TrialShot.PrismSpan(a.NPC.Center,axis);
        if(length<=.01f)return;
        bool emitter=true;
        if(b!=null&&!Main.dedServ){
            // Clip only the drawing work. The authoritative reach never depends
            // on a particular player’s camera, resolution or UI scale.
            var half=new Vector2(Main.screenWidth,Main.screenHeight)*.5f;
            var size=half/Main.GameViewMatrix.Zoom+new Vector2(360);
            float lo=0,hi=length;
            if(!TrialImpact.Slab(start.X-half.X,axis.X,size.X,ref lo,ref hi)||
                !TrialImpact.Slab(start.Y-half.Y,axis.Y,size.Y,ref lo,ref hi)||hi<=lo)return;
            emitter=lo==0;start+=lo*axis;length=hi-lo;
        }
        var end=start+axis*length;
        bool live=age>=TrialShot.Charge&&age<TrialShot.Charge+TrialShot.Live&&pr.ai[1]<=0;
        float focus=S((a.RiteFrame-TrialAvatar.Gather)/(float)TrialShot.Charge);
        float power=live?1f:.37f+.39f*focus;
        Vector2 normal=new(-axis.Y,axis.X);
        float time=a.RiteFrame*.16f;
        float spread=1-focus;
        // The native cap is taller than a short segment against the wall.
        // Reduce longitudinal scale there without changing beam diameter.
        for(int j=0;j<6;j++){
            float theta=j*PI/3+time;
            float gap=(Sin(theta)*spread*7+(j-2.5f)*1.95f*focus)*TrialShot.PrismScale;
            var offset=normal*gap;
            var from=start+offset;
            var ray=(end+offset*(1+spread*3)-from).SafeNormalize(axis);
            float len=DuelField.Limit(from+Main.screenPosition,ray,length);
            if(len<=.1f)continue;
            Color hue=Rays[j]*(power*(.79f+.14f*Cos(theta)));
            hue.A=(byte)(hue.A*.67f);
            Laser(b,from,from+ray*len,hue,(.15f+.08f*focus)*TrialShot.PrismScale);
        }
        RaysEdge(b,start,axis,length,live,power);
        if(live){
            Laser(b,start,end,new Color(255,255,255,160),.32f*TrialShot.PrismScale);
            if(emitter)Stamp(b,Spark,start,time,1.18f,Color.White);
        }else if(age<TrialShot.Charge){
            // Dashed sight only. No white core during a non-damaging frame.
            for(float s=0;s<length;s+=46)
                Beam(b,start+axis*s,start+axis*Min(length,s+14),Color.Plum*.56f,1);
        }
    }
    private static void Laser(SpriteBatch b,Vector2 start,Vector2 end,Color color,float width){
        float length=Vector2.Distance(start,end);
        if(length<3){Beam(b,start,end,color,width*18);return;}
        if(b==null||Main.dedServ)return;
        Texture2D texture=Native(ProjectileID.LastPrismLaser,true);
        if(texture.Width<26||texture.Height<78){Beam(b,start,end,color,width*18);return;}
        var old=DelegateMethods.c_1;
        float previous=DelegateMethods.f_1;
        try{
            DelegateMethods.f_1=1;
            DelegateMethods.c_1=color;
            Utils.DrawLaser(b,texture,start,end,new Vector2(width,Min(1,length/80)),DelegateMethods.RainbowLaserDraw);
        }finally{
            DelegateMethods.c_1=old;
            DelegateMethods.f_1=previous;
        }
    }
}
