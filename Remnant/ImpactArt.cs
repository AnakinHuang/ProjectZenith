using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
namespace ProjectZenith.Common;
internal static partial class RiteArt {
    private static void Impact(SpriteBatch b,Projectile pr,TrialAvatar a,int s,int source,Vector2 at,Vector2 dir){
        int age=(int)pr.ai[1],rank=a.Stage;
        if(s==TrialShot.Well){Singularity(b,pr.Center,at,rank,age);return;}
        if(!RiteCanvas.PresentCut(b,pr,a))Ribbon(b,pr,a,false);
    }
    internal static void Singularity(SpriteBatch b,Vector2 world,Vector2 at,int stage,int age,int detonation=GodStrike.Blast){
        bool final=stage==8;
        int level=final?Math.Clamp(age/18,0,10):TrialImpact.Level(stage,age),cap=final?10:Ascent.Well(stage);
        int end=final?detonation:TrialImpact.Collapse(stage);
        float time=age/60f,init=S(age/10f),warn=S(1-(end-age)/(float)(final?end-GodStrike.Grow:TrialImpact.Hold));
        int radius=final?(int)GodStrike.WellRadius(age):TrialImpact.Radius(stage,age);
        const float size=TrialImpact.WellScale;
        bool collapse=age>=end;
        float fade=1-S((age-end-TrialImpact.Burst)/(float)TrialImpact.Fade);
        Color red=new(252,65,103),ember=new(255,163,97),ivory=new(255,249,222);
        Color metal=Color.Lerp(red,ember,warn),rim=Color.Lerp(metal,ivory,warn*.72f);
        if(!collapse){
            int row=level==cap?3:level>=5?2:level>=1?1:0;
            int frame=(age*2/5)%24+24*row;
            float scale=(.10f+.90f*init)*(1-.94f*warn*warn)*radius/112f;
            // Same pixel sheet as the player's Empyrean set. The ring
            // remains at the full hit radius while the core contracts.
            Fabric(b,4,at,new Rectangle(frame%12*249,frame/12*169,249,169),hot*.94f,
                0,new Vector2(124.5f,84.5f),new Vector2(scale),SpriteEffects.None);
            for(int j=0;j<10;j++){
                float f=(age*.024f+j*.373f)%1;
                var u=(j*2.4f+time*1.4f+.35f*f).ToRotationVector2();
                float r=(.91f-.67f*f)*radius;
                if(!DuelField.Inside(world+u*r))continue;
                Beam(b,at+u*r,at+u*(r-(5+8*warn)*size),rim*(Sin(PI*f)*.77f),1.5f*size);
            }
        }else{
            float impact=Math.Clamp((age-end+1)/(float)TrialImpact.Burst,0,1);
            Stamp(b,Bloom,at,time,2.3f*size*fade,red*(.74f*fade));
            Stamp(b,Spark,at,0,1.34f*size*fade,ivory*fade);
            for(int j=0;j<16;j++){
                var u=(j*PI/8+time*.26f).ToRotationVector2();
                float r=DuelField.Limit(world,u,radius);
                Beam(b,at+u*(.67f*r*impact),at+u*r,(j%2==0?ivory:red)*(.68f*fade),2*size);
            }
        }
        for(int i=0;i<60;i++){
            float phi=i*PI/30f;
            Vector2 u=phi.ToRotationVector2(),v=(phi+PI/30f).ToRotationVector2();
            Vector2 a=world+u*radius,z=world+v*radius;
            if(!TrialImpact.Clip(ref a,ref z))continue;
            Vector2 p=at+(a-world),q=at+(z-world);
            Beam(b,p,q,metal*(.29f*fade),(collapse?9:4)*size);
            Beam(b,p,q,rim*(fade*(i%3==1&&level<cap?.29f:.93f)),(collapse?4:2)*size);
            if(level==cap&&!collapse){
                float inset=radius*warn*.88f;
                Beam(b,p-u*inset,q-v*inset,ivory*.76f,1.7f*size);
            }
        }
        // Each socket lights on its own timer. No kills or inventory checks.
        for(int i=0;i<cap;i++){
            float theta=i*MathHelper.TwoPi/cap-PI*.5f+time*.5f;
            var u=theta.ToRotationVector2();
            if(!DuelField.Inside(world+u*radius))continue;
            Stamp(b,209,at+u*radius,theta+PI*.5f,.64f*size,(i<level?rim:Color.SlateGray*.58f)*fade);
            if(i<level)Stamp(b,Spark,at+u*radius,theta,(.42f+.16f*warn)*size,ivory*(fade*.83f));
        }
    }
}

