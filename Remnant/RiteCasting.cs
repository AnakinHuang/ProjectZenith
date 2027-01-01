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
    // Lock throws two projectiles. The native sprites are visual only.
    // Each fractional grip is measured on the item sheet. Trial V caches
    // its day/night form in the same launch flag as the sword echo.
    internal static (int item,int shot,Vector2 grip,float held,float flying,float angle) ThrowKit(int stage,int face)=>stage switch{
        2=>(ItemID.ThornChakram,ProjectileID.ThornChakram,new(6/38f,26/38f),42,36,0),
        3=>(ItemID.Flamarang,ProjectileID.Flamarang,new(5/18f,.50f),40,38,0),
        4=>(ItemID.LightDisc,ProjectileID.LightDisc,new(4/32f,20/32f),44,38,0),
        5 when face==6=>(ItemID.ShadowFlameKnife,ProjectileID.ShadowFlameKnife,new(.50f,24/30f),42,44,PI/2),
        5=>(ItemID.PaladinsHammer,ProjectileID.PaladinsHammerFriendly,new(6/38f,32/38f),44,38,PI/4),
        6=>(ItemID.PossessedHatchet,ProjectileID.PossessedHatchet,new(5/34f,25/30f),46,40,PI/4),
        7=>(ItemID.DayBreak,ProjectileID.Daybreak,new(14/48f,34/48f),60,70,PI/4),
        _=>throw new ArgumentOutOfRangeException(nameof(stage))
    };
    private static void ThrowAim(SpriteBatch b,TrialAvatar a,Vector2 p,int d,Vector2 aim,float wind,bool tele){
        var kit=ThrowKit(a.Stage,a.Face);
        int age=a.Tick-a.Warn;
        float lift=tele?S(wind*2.8f):1-S(age/18f);
        float snap=tele?S((wind-.74f)/.26f):1;
        float cock=lift*(1-snap),reach=lift*snap;
        var hand=a.Socket(p,d*(22+a.ArmLead),9);
        var shoulder=a.Socket(p,d*13,-2);
        hand=Vector2.Lerp(hand,a.Socket(p,d*18,-18),cock);
        hand=Vector2.Lerp(hand,shoulder+aim*24,reach);
        float rest=FacingPitch(d,ReadyPitch);
        float angle=rest+MathHelper.WrapAngle(aim.ToRotation()-rest)*lift-d*1.03f*cock;
        float pitch=MathHelper.WrapAngle(angle-(d<0?PI:0))+d*kit.angle;
        Airframe(b,a,a.SuitTile,p,1,d<0,true);
        Sleeve(b,a,p,hand,d,1,0,lift);
        float alpha=tele?1:S((age-22)/10f);
        if(alpha>0)NativeFrame(b,kit.item,false,0,hand,kit.grip,kit.held,pitch,Color.White*alpha,d<0);
        var wrist=Wrist(angle,d);
        Grip(b,hand,a.SuitTile,d,1,wrist.pitch,wrist.view);
        if(!tele&&age<8)Stamp(b,Spark,hand+aim*9,angle,.36f,Danger(Forms[5])*(1-S(age/8f)));
    }
    // Stock dimensions and grip / bore centres in source pixels. One profile
    // drives both lenses and the hand, including the two faces of trial V.
    internal static (int gun,int shot,float width,float height,float x,float y,float bore,float span,Color ink) Rifle(int stage)=>stage switch{
        3=>(ItemID.PhoenixBlaster,ProjectileID.MeteorShot,42,30,7,21,6,54,new Color(255,91,115)),
        4=>(ItemID.Megashark,ProjectileID.CrystalBullet,70,28,23,24,17,76,new Color(107,191,255)),
        5=>(ItemID.VenusMagnum,ProjectileID.ChlorophyteBullet,52,28,8,20,8,62,new Color(146,255,101)),
        6=>(ItemID.VortexBeater,ProjectileID.VortexBeaterRocket,66,28,10,22,10,74,new Color(74,248,222)),
        7=>(ItemID.SDMG,ProjectileID.MoonlordBullet,66,32,34,26,18,80,new Color(144,255,213)),
        _=>throw new ArgumentOutOfRangeException(nameof(stage))
    };
    // The bore is parallel to +X in the original frame. Reflect *before*
    // pitching it. The local normal always points towards the trigger guard.
    internal static (int side,float pitch,Vector2 grip,Vector2 nozzle) GunPose(int stage,Vector2 axis,float scale){
        var g=Rifle(stage);
        int side=axis.X<0?-1:1;
        var normal=new Vector2(-axis.Y,axis.X)*side;
        float step=g.span*scale/g.width;
        return(side,Atan2(axis.Y,Abs(axis.X))*side,normal*((g.y-g.bore)*step),axis*((g.width-g.x)*step));
    }
    private static void MirrorLens(SpriteBatch b,int stage,Vector2 source,Vector2 axis,float scale,float alpha,float charge){
        var g=Rifle(stage);
        var gun=GunPose(stage,axis,.78f*scale);
        var hub=source-axis*(.39f*g.span*scale);
        Ring(b,hub,(20+4*(1-charge))*scale,g.ink*(.48f*alpha),charge*2,4);
        NativeFrame(b,g.gun,false,0,source,new Vector2(1,g.bore/g.height),.78f*g.span*scale,
            gun.pitch,Color.Lerp(Color.White,g.ink,.19f)*alpha,gun.side<0);
        Stamp(b,24,source,gun.pitch,(.13f+.12f*charge)*scale,g.ink*alpha);
    }
    private static void RifleAim(SpriteBatch b,TrialAvatar a,Vector2 p,Vector2 screen,int d,float wind,bool tele){
        var g=Rifle(a.Stage);
        var origin=Local(a.NPC.Center-screen);
        var target=Local(a.Aim-screen);
        var aim=(target-origin).SafeNormalize(Vector2.UnitX*d);
        int age=a.Tick-a.Warn;
        float lift=tele?S(wind*2.6f):1-S((age-15)/20f);
        float rest=FacingPitch(d,ReadyPitch);
        float pitch=rest+MathHelper.WrapAngle(aim.ToRotation()-rest)*lift;
        var axis=lift>=1?aim:pitch.ToRotationVector2();
        var gun=GunPose(a.Stage,axis,1);
        float kick=tele?0:5*(1-S(age/9f));
        Vector2 bore=origin+axis*(26-kick);
        Vector2 palm=Vector2.Lerp(a.Socket(p,d*(22+a.ArmLead),9),bore+gun.grip,lift);
        Vector2 tip=palm-gun.grip+gun.nozzle;
        if(tele){
            var warning=Danger(g.ink);
            if(lift>=1&&Vector2.Dot(target-tip,axis)>4)Forecast(b,tip,target,warning,.14f+.26f*wind,false);
            for(int j=-1;j<=1;j+=2){
                Vector2 at=Local(TrialAvatar.Lens(a.NPC.Center,j)-screen);
                Forecast(b,at,target,warning,.17f+.38f*wind,false);
                MirrorLens(b,a.Stage,at,(target-at).SafeNormalize(aim),1,S(wind*3),wind);
            }
        }
        Airframe(b,a,a.SuitTile,p,1,d<0,true);
        Sleeve(b,a,p,palm,d,1,0,lift,MathHelper.Lerp(d,Math.Clamp(axis.X*2.7f,-1,1),lift));
        NativeFrame(b,g.gun,false,0,palm,new Vector2(g.x/g.width,g.y/g.height),
            g.span,gun.pitch,Color.White,gun.side<0);
        var wrist=Wrist(axis.ToRotation(),gun.side);
        Grip(b,palm,a.SuitTile,gun.side,1,wrist.pitch,wrist.view);
        float flash=tele?.44f*wind:1-S(age/8f);
        if(flash>0)Stamp(b,24,tip,pitch,tele?.23f:.42f,Color.Lerp(g.ink,Color.White,.45f)*flash);
    }

    // Tile 195 measured 30 by 11 source pixels with a five-pixel shaft
    // at 1.52x. Quantise in world space before the shared point sampler.
    internal static (float length,float crest,float shaft) RoundProfile(float growth){
        float unit=1.52f*growth*.5f;
        return(2*Round(30*unit),2*Round(11*unit),2*Round(5*unit));
    }
    // Keep the hostile TrialBlade and its true centre. Vanilla ammunition
    // contributes a frame only, never a friendly AI, debuff or extra hit.
    private static void MirrorRound(SpriteBatch b,Projectile pr,int stage,Vector2 at,Vector2 u,int age,float scale){
        var g=Rifle(stage);
        if(pr.ai[1]>0){
            Forecast(b,at,at+u*234,Danger(g.ink),.50f);
            MirrorLens(b,stage,at,u,scale,S(pr.ai[1]/4),1);
            Stamp(b,Dial,at,-u.ToRotation()+age*.08f,.28f*scale,g.ink*.78f);
            return;
        }
        if(b==null||Main.dedServ)return;
        float r=u.ToRotation();
        Vector2 normal=new(-u.Y,u.X);
        var shape=RoundProfile(scale);
        float reach=stage==6?28*scale:shape.length;
        var end=at-u*(reach*.5f);
        Beam(b,end-u*(16*scale),end,g.ink*.38f,3*scale);
        Stamp(b,Bloom,at,0,.25f*scale,g.ink*.62f);
        if(stage==6){
            NativeFrame(b,g.shot,true,age/4,at,new Vector2(.5f),reach,r+PI/2,Color.White);
        }else{
            // The native Luminite streak is 2 by 120 pixels. Preserve the
            // entire head-to-tail ramp and give thin frames the old girth.
            Texture2D sheet=Native(g.shot,true);
            var src=sheet.Frame(1,Math.Max(1,Main.projFrames[g.shot]),0,0);
            float width=Math.Clamp(reach*src.Width/src.Height,shape.shaft,shape.crest);
            Beam(b,end,at+u*(reach*.5f),wine*.89f,width+4);
            b.Draw(sheet,StagePoint(at),src,Color.White,r+PI/2,src.Size()*.5f,
                new Vector2(width/src.Width,reach/src.Height)*Zoom,SpriteEffects.None,0);
            // The shoulders meet the shaft at the true damage centre. Keep
            // the bright spine distinct from the outer flight marker.
            float radius=(shape.crest-2)*.5f;
            var nose=at+u*radius;
            for(int j=-1;j<=1;j+=2){
                var flank=at+normal*(j*radius);
                Beam(b,at-u*radius,flank,g.ink,2);
                Beam(b,flank,nose,Color.Lerp(g.ink,Color.White,.61f),2);
            }
            Beam(b,at-u*(reach*.31f),at+u*(reach*.36f),Color.Lerp(g.ink,Color.White,.6f)*.86f,2);
        }
        Barb(b,at+u*(reach*.5f+2),u,6,1);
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
