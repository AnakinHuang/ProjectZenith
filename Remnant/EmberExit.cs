using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// The client remembers the last live state, not an NPC or player reference.
// Rehearsals, inactive stages and a completely phased blade cannot relight it.
public sealed partial class FurySheet {
    private readonly record struct Snapshot(int Slot,int Face,uint Battle,int Tick,bool Gold,
        float Power,float Lift,Vector2 Center,int Side,ulong Seen);
    private static Snapshot last;
    private static bool claimed;
    private static void Clear(){last=default;claimed=false;}
    public override void ClearWorld()=>Clear();
    public override void OnWorldUnload()=>Clear();
    public override void PostUpdateNPCs(){
        if(Main.dedServ||!DuelField.Fighting||(uint)DuelField.Boss>=Main.maxNPCs)return;
        var n=Main.npc[DuelField.Boss];
        if(!n.active)return;
        if(n.ModNPC is TrialAvatar a){
            int level=a.FuryLevel;
            if(level==0){Clear();return;}
            last=new(n.whoAmI,a.Face,0,a.FuryClock,level==2,level==2?a.furyMark.Heat:1,1,
                n.Center+a.FloatOffset*TrialSize.Growth,n.spriteDirection<0?-1:1,Main.GameUpdateCount);
        }else if(n.ModNPC is ZenithGod g&&g.Live&&!g.Curtain){
            if(g.Phase<=0||g.Move==GodMove.Arrival||g.RiftMix>=1){Clear();return;}
            float power=(1-g.RiftMix)*(g.Phased?.44f:1);
            bool gold=g.FlameGold>=.5f;
            last=new(n.whoAmI,-1,g.Battle,g.Clock,gold,power,!gold&&(g.Phase==2||g.Terminal)?1.20f:1,
                n.Center,g.Face,Main.GameUpdateCount);
        }else return;
        claimed=false;
    }
    internal const int FadeTicks=26;
    internal static bool Ending(int face,uint battle,int age,out FuryLight light){
        light=default;
        if((uint)age>=FadeTicks||last.Power<=0||last.Face!=face||last.Battle!=battle||
            Main.GameUpdateCount-last.Seen>FadeTicks+6)return false;
        claimed=true;
        light=new FuryLight(last.Tick+age,last.Gold,last.Power,1,last.Lift,age);
        return true;
    }
    public override void PostDrawTiles(){
        // Abandon and external cancellations own no farewell scene. Leave just
        // a few short-lived motes at the original world position.
        if(last.Power<=0||claimed||Main.gameMenu||Main.mapFullscreen||DuelField.Running)return;
        ulong t=Main.GameUpdateCount-last.Seen;
        if(t>=FadeTicks){Clear();return;}
        var config=ModContent.GetInstance<VortexDisplay>();
        if(t<2||config.DisableEffects||config.ReduceEffects||config.ArmorLightOpacity==0)return;
        var center=GodArt.Snap(last.Center-Main.screenPosition);
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,
            DepthStencilState.None,RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
        try{
            float size=last.Face<0?2:TrialSize.Growth;
            float power=last.Power*Math.Min(1,config.ArmorLightOpacity/75f);
            for(int i=0;i<5;i++){
                float u=((int)t-2+i*2)/24f;
                if(u>=1)continue;
                float x=(i==0?10*last.Side:(i%2==1?-1:1)*(i<3?18:9))*(1-.35f*u);
                float y=(i==0?-19:i<3?-6:28)-15*u;
                var src=new Rectangle(200,(last.Gold?276:0)+4,1,1);
                b.Draw(Atlas.Value,GodArt.Snap(center+new Vector2(x,y)*size),src,Color.White*(power*(1-u)),
                    0,Vector2.Zero,u<.26f?4:2,SpriteEffects.None,0);
            }
        }finally{b.End();}
    }
}

// Fall.bin is sampled every other tick. Both loss cuts share the same
// opening body track. The visor bows farther than the pauldrons.
internal readonly partial struct FuryLight {
    internal void LastPose(SpriteBatch b,Vector2 foot,int d,int age,int cut){
        if((uint)age>=26)return;
        int frame=age/2;
        bool won=cut==0;
        Inlays(b,foot-new Vector2(0,109),Sockets+cut*13+frame,d,1);
        if(strength<=0)return;
        ReadOnlySpan<byte> body=won?[0,0,0,1,1,1,1,1,2,2,2,2,2]:[0,0,1,1,2,2,3,4,4,5,5,6,7];
        ReadOnlySpan<byte> visor=won?[0,0,0,1,1,2,2,2,3,4,4,4,5]:[0,0,1,1,2,3,4,5,5,7,8,9,10];
        var at=foot-new Vector2(0,109);
        var chest=at+new Vector2(0,body[frame]);
        int eye=frame<3?10:frame>=(won?12:10)?12:11;
        Seal(b,chest+new Vector2(-2*d,-30),chest+new Vector2(d==1?5:-6,-42),new Vector2(1.275f),0,d,1);
        Plume(b,0,at+new Vector2(eye*d,-19+visor[frame]),d,1,0,1);
        Plume(b,1,chest+new Vector2(-20*d,-7),-d,1,0,1);
        Plume(b,2,chest+new Vector2(21*d,-7),d,1,0,1);
        Plume(b,3,chest+new Vector2(-12*d,31),-d,1,0,1);
        Plume(b,4,chest+new Vector2(10*d,30),d,1,0,1);
    }
}
