using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
namespace ProjectZenith.Common;

internal static partial class RiteArt {
    // Keep the elemental colour in the blade. Give threats a second signal
    // that survives a light background, team dyes and colour deficiency.
    private static readonly Color ember=new(255,83,55), amber=new(255,194,87),
        wine=new(62,12,46),hot=new(255,164,138);
    private static Color Danger(Color element)=>Color.Lerp(element,ember,.69f);
    private static void Barb(SpriteBatch b,Vector2 at,Vector2 dir,float reach,float opacity){
        if(opacity<.04f)return;
        TrialGuide.Head(b,StagePoint(at),dir,amber*opacity,reach>=8?1:0);
    }
    private static void Forecast(SpriteBatch b,Vector2 start,Vector2 end,Color hue,float power,bool cap=true){
        Vector2 from=StagePoint(start),to=StagePoint(end);
        Vector2 first=from+Main.screenPosition,last=to+Main.screenPosition;
        if(!TrialImpact.Clip(ref first,ref last))return;
        TrialGuide.Sight(b,first-Main.screenPosition,last-Main.screenPosition,hue,power,cap);
    }
    private static void RaysEdge(SpriteBatch b,Vector2 start,Vector2 u,float span,bool live,float power){
        var normal=new Vector2(-u.Y,u.X);
        float radius=6.5f*TrialShot.PrismScale;
        for(int d=-1;d<=1;d+=2){
            var from=start+normal*(radius*d);
            float stop=DuelField.Limit(from+Main.screenPosition,u,span);
            if(stop<5)continue;
            var end=from+u*stop;
            Beam(b,from,end,wine*(power*.92f),live?5:3);
            Beam(b,from,end,ember*power,live?3:1);
            if(!live)continue;
            for(float j=42;j<stop-6;j+=138)
                Barb(b,from+u*j,u,6,.95f);
        }
    }
    internal static bool Locked(TrialAvatar a)=>a.InRite&&a.NPC.dontTakeDamage;
    // This lock is exclusive to the invulnerable part of the final spell.
    // It is not a charge, another actor, a hitbox or a persistent buff.
    private static void LastWard(SpriteBatch b,TrialAvatar a,Vector2 p){
        if(!Locked(a))return;
        // One pass after the caster and before the outline. The prism pass
        // can restore the seal, but must never composite the film twice.
        if(b!=null){
            int frame=((a.RiteFrame-1)/3)%32;
            Rectangle pane=new(frame%8*96,frame/8*128,96,128);
            b.Draw(DuelHud.Image("WardGlass"),Snap(StagePoint(p)),pane,Color.White,
                0,new Vector2(48,64),Zoom,SpriteEffects.None,0);
        }
        float pulse=.5f+.5f*Cos(a.RiteFrame*.102f);
        float energy=.57f+.27f*pulse;
        var cap=p-new Vector2(0,64);
        for(int d=-1;d<=1;d+=2){
            Vector2 One(int x,int y)=>p+new Vector2(x*d,y);
            Vector2 prev=One(9,-56);
            for(int i=0;i<5;i++){
                Vector2 next=i switch{0=>One(44,-40),1=>One(44,4),2=>One(36,29),3=>One(20,48),_=>One(0,61)};
                Beam(b,prev,next,wine*(energy*.65f),4);
                Beam(b,prev,next,Color.Lerp(ember,amber,.42f+pulse*.47f)*energy,2);
                if(i is 0 or 2)Stamp(b,Spark,next,PI*.25f,.22f,Color.Wheat*energy);
                prev=next;
            }
        }
        Stamp(b,Bloom,cap,0,.77f,ember*(.46f+.14f*pulse));
        WardSeal(b,StagePoint(cap),Zoom);
    }
    private static void WardSeal(SpriteBatch b,Vector2 cap,float scale){
        if(b!=null)b.Draw(DuelHud.Image("Ward"),Snap(cap),null,Color.White,
            0,new Vector2(28,16),.94f*scale,SpriteEffects.None,0);
    }
    private static void BreakWard(SpriteBatch b,TrialAvatar a,Vector2 p){
        float u=S((a.RiteFrame-a.RiteEnd)/13f);
        if(u>=1)return;
        for(int d=-1;d<=1;d+=2)for(int i=0;i<3;i++){
            var at=p+new Vector2(d*(10+u*(17+10*i)),-64+u*(i*8-8));
            Stamp(b,24,at,d*u*PI,.28f*(1-u),amber*(1-u));
        }
    }
}
