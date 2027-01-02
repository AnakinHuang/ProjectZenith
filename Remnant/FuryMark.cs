using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// Per NPC, per viewer. AI synchronization already carries ritual / phase / move.
// Don't send a second network event or let a late packet announce twice.
internal struct FuryMark {
    private bool announced;
    private int age;
    internal bool Start(bool active){
        if(!active)return false;
        if(announced){if(age<32)age++;return false;}
        announced=true;
        return true;
    }
    internal void Update(NPC n,bool active){
        if(Main.dedServ||!n.active||!Start(active)||!DuelField.Member(Main.myPlayer))return;
        CombatText.NewText(n.Hitbox,new Color(255,149,65),Chapters.T("破阵 · 狂暴","Enraged!"),true);
    }
    internal readonly float Heat=>announced?MathHelper.SmoothStep(.20f,1,age/18f):1;

}

public partial class TrialAvatar {
    internal FuryMark furyMark;
    // The attack clock pauses for the sweep. Its own frame continues through recovery.
    internal int FuryClock=>Clock+Math.Max(0,RiteFrame);
    internal int FuryLevel=>Clock<78?0:Spent?2:InRite||Recovering||Enraged?1:0;
}

public sealed partial class ZenithGod {
    internal FuryMark furyMark;
    // The light starts gathering ten ticks before the impulse. Only the
    // colour follows this lead. Hits still count until RecoveryTicks.
    internal const int IgnitionStart=RecoveryTicks-10,IgnitionTicks=26;
    internal float FlameGold=>Furious?1:Move!=GodMove.Spent?0:
        MathHelper.SmoothStep(0,1,Math.Clamp((Time-IgnitionStart)/(float)IgnitionTicks,0,1));
    public override void PostAI(){
        if(NPC.active)protection.Apply(NPC);
        furyMark.Update(NPC,Furious&&Live&&!Curtain);
    }
}

// Local-only point sprites. Solar's two clocks stay independent of the
// battle timer and do not advance on a second camera draw.
[Autoload(Side=ModSide.Client)]
public sealed partial class FurySheet:ModSystem {
    internal static Asset<Texture2D> Atlas,Guards,Slots;
    internal static byte[] Seams;
    public override void Load(){
        Atlas=ModContent.Request<Texture2D>("ProjectZenith/Remnant/Sanctum/Fury",AssetRequestMode.AsyncLoad);
        Guards=ModContent.Request<Texture2D>("ProjectZenith/Remnant/Sanctum/GuardGlass",AssetRequestMode.AsyncLoad);
        Slots=ModContent.Request<Texture2D>("ProjectZenith/Remnant/Sanctum/FurySlots",AssetRequestMode.AsyncLoad);
        Pulse=ModContent.Request<Texture2D>("ProjectZenith/Remnant/Sanctum/VortexPulse",AssetRequestMode.AsyncLoad);
        Patches=Mod.GetFileBytes("Remnant/Sanctum/VortexPulse.bin");
        if(Patches.Length!=PatchBytes)throw new System.IO.InvalidDataException("Vortex pose count");
        Seams=Mod.GetFileBytes("Remnant/Sanctum/Seams.bin");
        if(Seams.Length!=FuryLight.BookLength)throw new System.IO.InvalidDataException("Sanctum seam count");
    }
    public override void Unload(){Slots=null;Pulse=null;Patches=null;Guards=null;Atlas=null;Seams=null;}
}

internal readonly partial struct FuryLight {
    private readonly int tick,bank;
    private readonly float strength,ink,lift,material;
    private readonly bool quiet,reduced,full;
    private readonly int cooling;
    internal FuryLight(int ticks,bool gold,float opacity,float heat,float lift=1,int cooling=-1){
        this.cooling=cooling;
        // Changing the colour of the glass is independent of optional fire, heat and particle opacity.
        material=gold?opacity*Dim(cooling,7,24):0;
        var display=ModContent.GetInstance<VortexDisplay>();
        quiet=display.DisableEffects;reduced=display.ReduceEffects;
        tick=quiet?0:ticks;bank=gold?276:0;full=gold;
        ink=cooling<0?opacity:quiet?0:opacity*Dim(cooling,0,12);
        this.lift=lift;
        strength=quiet?0:Math.Min(1,opacity*(gold?heat:lift*.89f)*(reduced?.76f:1)*display.ArmorLightOpacity/75f);
    }
    private static float Dim(int t,int start,int end)=>MathHelper.SmoothStep(1,0,Math.Clamp((t-start)/(float)(end-start),0,1));
    private static void Put(SpriteBatch b,Vector2 at,Rectangle src,Vector2 pivot,Vector2 scale,float angle,int side,float amount,bool vortex=false){
        if(amount<1f/255)return;
        if(side<0)pivot.X=src.Width-pivot.X;
        b.Draw((vortex?FurySheet.Pulse:FurySheet.Atlas).Value,at,src,Color.White*Math.Min(1,amount),angle,pivot,scale,
            side<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    internal void Seal(SpriteBatch b,Vector2 hub,Vector2 mark,Vector2 rim,float angle,int side,float size,float fade=1){
        float power=ink*fade;
        if(power<1f/255)return;
        if(!quiet){
            int f=(reduced?tick/2:tick)%40;
            Put(b,hub,new Rectangle(f%10*34,bank+60+f/10*34,34,34),new Vector2(17),rim,angle,side,
                power*(reduced?.62f:full?1:.85f*lift));
        }
        int phase=tick/7%4;
        // One status inside the upper arch. A static mark survives effects-off.
        Put(b,mark,new Rectangle(196+phase*9,bank,9,9),new Vector2(4),new Vector2(size),0,1,power);
    }
    internal float GoldExit=>cooling>=0?material:0;
    // Existing 532 body poses, eight prism frames, then three cuts of thirteen frames.
    // Each material patch stores local x/y, atlas x/y (little-endian), and width/height.
    private const int Sockets=540,Surfaces=8,Stride=8;
    internal const int BookLength=Sockets*10+(Sockets+39)*Surfaces*Stride;
    private void Inlays(SpriteBatch b,Vector2 p,int pose,int side,int scale){
        if(material<=0)return;
        var book=FurySheet.Seams;
        int k=Sockets*10+pose*Surfaces*Stride;
        for(int n=0;n<Surfaces;n++,k+=Stride){
            if(book[k+6]==0)continue;
            int x=unchecked((sbyte)book[k]),y=unchecked((sbyte)book[k+1]);
            var src=new Rectangle(book[k+2]|book[k+3]<<8,book[k+4]|book[k+5]<<8,book[k+6],book[k+7]);
            // Reflect the source rectangle around precisely the same anchor as Paste.
            var offset=new Vector2((side<0?-x-src.Width:x)*scale,y*scale);
            b.Draw(FurySheet.Atlas.Value,p+offset,src,Color.White*material,0,Vector2.Zero,scale,
                side<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
    }
    internal void Plume(SpriteBatch b,int socket,Vector2 anchor,int side,float scale,float angle=0,float pixel=2,int tint=0){
        if(strength<=0||reduced&&socket>=3)return;
        int part=socket==0?0:socket<=2?1:2;
        int lead=socket switch{1=>7,2=>15,3=>12,4=>19,_=>0};
        int cell=24*part+(tick/3+5+lead)%24;
        var src=new Rectangle(cell%18*18,bank+196+cell/18*20,18,20);
        // Six colour steps keep every frame's alpha, pivot and scale intact.
        if(tint>0)src.Y=160*(tint-1)+(full?80:0)+cell/18*20;
        int begin=part==2?0:part==1?4:9;
        float heat=Dim(cooling,begin,begin+13);
        var size=new Vector2(scale,part==1?scale*lift:scale);
        if(cooling>=0)size*=new Vector2(.42f+.58f*heat,.25f+.75f*heat);
        Put(b,anchor,src,new Vector2(5,16),size,angle,side,strength*heat*(part==2?.76f:1),tint>0);
        if(cooling<=begin||reduced)return;
        // A dying spark takes the color of the last lit socket. No RNG or world particles.
        float u=(cooling-begin)/17f;
        if(u>=1)return;
        var drift=new Vector2(side*MathF.Round((2+socket%3)*u),-MathF.Round(2+10*u));
        var point=anchor+drift*pixel;
        Put(b,pixel==1?point.Floor():GodArt.Snap(point),new Rectangle(200,bank+4,1,1),Vector2.Zero,
            new Vector2(pixel),0,1,strength*MathF.Sin(MathHelper.Pi*u));
    }
    internal void God(SpriteBatch b,Vector2 at,int pose,int face,float pulse=0){
        int slot=pose is >=1326 and <1334?532+pose-1326:pose-722;
        if((uint)slot>=Sockets||pose is >=1254 and <1326)return;
        var p=GodArt.Snap(at);
        if(pulse<1)Inlays(b,p,slot,face,2);
        if(pulse>0)FurySheet.Glass(b,p,slot,face,pulse*ink);
        int tint=(int)MathF.Round(6*pulse);
        if(strength<=0)return;
        // A zero pair denotes a seam hidden behind steel in the authored pose.
        var book=FurySheet.Seams;
        int index=slot*10;
        for(int s=0;s<(reduced?3:5);s++){
            int x=unchecked((sbyte)book[index++]),y=unchecked((sbyte)book[index++]);
            if(x==0&&y==0)continue;
            Plume(b,s,at+new Vector2(2*x*face,2*y),s==1||s==3?-face:face,2,tint:tint);
        }
    }
}

internal static partial class RiteArt {
    private static void TrialSeal(SpriteBatch b,TrialAvatar a,Vector2 p,float t,float fade){
        int level=a.FuryLevel;
        if(level==0||Suit(a.Face)<3)return;
        var light=new FuryLight(a.FuryClock,level==2,fade,a.furyMark.Heat);
        TrialSeal(b,light,a.Face,a.Rack,p,t);
    }
    private static void TrialSeal(SpriteBatch b,FuryLight light,int face,WingMotion m,Vector2 p,float t){
        int rank=Suit(face);
        if(rank<3)return;
        float fade=1;
        float open=ZenithMotion.Aperture(m),yaw=ZenithMotion.Side(m)*(1-open);
        // Match Regalia's eight aperture steps. A partial arch has no
        // free-standing crown: both the fire and its core follow the metal.
        if(rank==3){
            if(MathF.Round(open*8)==0)return;
            fade*=ZenithMotion.Ease((open-.125f)/.625f);
            if(fade<=0)return;
        }
        var hub=CelestialRig.HaloCenter(m,t,0,ZenithMotion.Ease(m.Cast),false);
        float scale=Figure*(1-.12f*ZenithMotion.Compact(m,1));
        var ring=new Vector2(44f/52*(.5f+.5f*open),48f/56*.94f)*scale;
        float angle=-.095f*yaw*m.Run;
        var center=p+hub*Figure;
        var mark=center+new Vector2(-6*yaw,-14*scale/Figure).RotatedBy(angle);
        light.Seal(b,PixelPoint(center,null),GodArt.Snap(StagePoint(mark)),ring*Zoom,angle,yaw>0?-1:1,2,fade);
    }
    private static void TrialLights(SpriteBatch b,TrialAvatar actor,RigPose a,Vector2 at,Vector2 hip,int d,float opacity){
        var light=new FuryLight(actor.FuryClock,actor.FuryLevel==2,opacity,actor.furyMark.Heat);
        TrialLights(b,light,a,at,hip,d);
    }
    private static void TrialLights(SpriteBatch b,FuryLight light,RigPose a,Vector2 at,Vector2 hip,int d){
        var neck=new Vector2(4*d,-10);
        var pivot=at+neck.RotatedBy(a.TorsoLean);
        // Let the horizontal visor flame stream back along the cross. The hot
        // core is 2–3 texels behind x=12, inside its vertical bar at x=9–10.
        light.Plume(b,0,StagePoint(pivot+new Vector2(8*d,-9).RotatedBy(a.HelmPitch)),-d,Zoom,a.HelmPitch);
        light.Plume(b,1,StagePoint(a.Socket(at,-19*d,-5)),-d,Zoom*Figure,a.TorsoLean);
        light.Plume(b,2,StagePoint(a.Socket(at,16*d,-3)),d,Zoom*Figure,a.TorsoLean);
        int stride=a.LegPose;
        light.Plume(b,3,StagePoint(hip+new Vector2((-9-3*stride)*d,9-2*stride).RotatedBy(a.LegTrail)),-d,Zoom*Figure,a.LegTrail);
        light.Plume(b,4,StagePoint(hip+new Vector2((6+2*stride)*d,9-stride).RotatedBy(a.LegTrail)),d,Zoom*Figure,a.LegTrail);
    }
}
