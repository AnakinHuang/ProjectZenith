using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Share the cross-section at each join. One indexed draw per continuous
// arc, including the luminous edge, translucent wake and outside bloom.
public sealed partial class GodStrike {
    private const int Knots=11;
    private VertexPositionColor[] strip;
    private static readonly short[] stitches=Weave();
    private static short[] Weave(){
        var indices=new short[TrialImpact.Sectors*(Knots-1)*6];
        int k=0;
        for(int i=0;i<TrialImpact.Sectors;i++)for(int j=0;j<Knots-1;j++){
            short a=(short)(i*Knots+j),b=(short)(a+Knots);
            indices[k++]=a;indices[k++]=b;indices[k++]=(short)(a+1);
            indices[k++]=b;indices[k++]=(short)(b+1);indices[k++]=(short)(a+1);
        }
        return indices;
    }
    // A drawing-only list. It must never enter shape, the pressure
    // probes, projectile interception or the networked attack state.
    private List<LitEdge> preparation;
    internal bool Priming(ZenithGod a)=>Style==GodShot.Edge&&!Double&&facing==0&&
        a.Move==GodMove.Plus&&a.Time>=82&&a.Time<a.WaveAt&&
        !ModContent.GetInstance<VortexDisplay>().DisableEffects;
    internal static (float radius,float sweep,float crest,float opacity) CrossForm(int time,bool gold,bool reduced){
        // The last held arc and the first damaging arc share a centreline.
        // At release the live list takes over in both rendering paths.
        if(time<(gold?208:82)||time>=219)return default;
        float open=MathHelper.SmoothStep(0,1,Math.Clamp((time-81)/23f,0,1));
        float meet=MathHelper.SmoothStep(0,1,Math.Clamp((time-207)/10f,0,1));
        float hold=Math.Clamp((time-104)/103f,0,1);
        float breath=MathF.Sin(hold*MathHelper.TwoPi);
        float size=gold?meet:open;
        float radius=gold?MathHelper.Lerp(70,224,meet):202+6*open+10*hold+6*meet;
        float rim=gold?TrialImpact.Opening(TrialImpact.Depth(radius))*MathHelper.Lerp(.15f,1,size):open;
        float width=gold?40:32+4*breath+8*meet;
        float fade=MathHelper.SmoothStep(1,0,Math.Clamp((time-217)/5f,0,1));
        float alpha=(.62f+.055f*breath+.18f*meet)*Math.Min(1,size*3)*fade;
        return(radius,rim,MathHelper.Lerp(3,width,size),alpha*(reduced?.64f:1));
    }
    // Reveal the upper tip first, following the downward stroke. Keep
    // the original winding on each facing for the ribbon normals.
    private static Vector2 Upright(float u,int face,float radius,float open){
        float theta=MathHelper.PiOver2-MathHelper.Pi*open*(face>0?1-u:u)
            -MathHelper.Pi*(1-open);
        float forward=4-46*open+radius*.76f*MathF.Cos(theta);
        return new(forward*face,radius*MathF.Sin(theta));
    }
    private List<LitEdge> PrimeCross(ZenithGod a,out Vector2 fade){
        var pose=Steel(a);
        var path=preparation??=new(2*TrialImpact.Sectors);
        path.Clear();fade=Vector2.Zero;
        bool reduced=ModContent.GetInstance<VortexDisplay>().ReduceEffects;
        // The arcs meet ahead of the armour. Only the live wave uses Cut.
        for(int part=0;part<2;part++){
            bool gold=part==0;
            var k=CrossForm(pose.Time,gold,reduced);
            if(k.opacity<=0)continue;
            if(gold)fade.X=k.opacity;else fade.Y=k.opacity;
            var axis=new Vector2(pose.Face,0);
            var side=new Vector2(-axis.Y,axis.X);
            float depth=TrialImpact.Depth(k.radius);
            // Keep the size and sweep of the gold blade. Its centre travels
            // back as it opens, so the two crowns touch on the forward axis.
            float setback=gold?(224-Upright(.5f,1,224,1).X)*((k.radius-70)/(224-70)):0;
            Vector2 prev=default;
            // Two short tip segments at first, up to a complete arc. Dividing
            // a 3 px glint into 144 pieces would cull every piece as degenerate.
            int steps=gold?TrialImpact.Sectors:Math.Clamp((int)MathF.Ceiling(k.sweep*TrialImpact.Sectors),2,TrialImpact.Sectors);
            for(int i=0;i<=steps;i++){
                Vector2 next;
                if(gold){
                    var u=TrialImpact.Axis(i,k.sweep);
                    next=Projectile.Center+axis*(k.radius*u.X-setback)+side*(depth*u.Y);
                }else next=Projectile.Center+Upright((float)i/steps,pose.Face,k.radius,k.sweep);
                if(i>0){
                    var from=prev;var to=next;
                    if(TrialImpact.Clip(ref from,ref to)&&Vector2.DistanceSquared(from,to)>.01f)
                        path.Add(new(from,to,BladeWidth((2*i-1f)/steps-1,k.crest),gold?2:1));
                }
                prev=next;
            }
        }
        return path;
    }
    internal void Ribbon(GraphicsDevice g,BasicEffect brush,Vector2 start,ZenithGod a){
        bool preview=Priming(a);
        int wave=Steel(a).Wave;
        bool quiet=ModContent.GetInstance<VortexDisplay>().DisableEffects;
        strip??=new VertexPositionColor[(TrialImpact.Sectors+1)*Knots];
        brush.CurrentTechnique.Passes[0].Apply();
        Vector2 opacity=Vector2.One;
        var shape=preview?PrimeCross(a,out opacity):this.shape;
        int arcStart=preview?0:this.arcStart;
        bool live=!preview&&Bright(a);
        float gain=live?1:Math.Clamp((WaveEnd-wave)/14f,0,1)*.39f;
        static Vector2 Normal(LitEdge e){
            var dir=(e.B-e.A).SafeNormalize(Vector2.UnitX);
            return new Vector2(dir.Y,-dir.X);
        }
        for(int first=arcStart;first<shape.Count;){
            int end=first+1;
            // Never bridge a clipped gap or join the two blades.
            while(end<shape.Count&&shape[end].Tint==shape[first].Tint&&end-first<TrialImpact.Sectors&&
                Vector2.DistanceSquared(shape[end-1].B,shape[end].A)<.05f)end++;
            bool gold=shape[first].Tint==2;
            float fade=preview?(gold?opacity.X:opacity.Y):gain;
            Color color=gold?Gold:Cyan;
            Color pearl=Color.Lerp(color,Color.White,live?.57f:preview?.39f:.20f);
            Color edge=live?Color.White:preview?Color.Lerp(color,Color.White,.82f):pearl;
            int count=0;
            for(int i=first;i<=end;i++){
                var left=shape[Math.Max(first,i-1)];var right=shape[Math.Min(i,end-1)];
                var normal=(Normal(left)+Normal(right)).SafeNormalize(Normal(right));
                var world=i==end?left.B:right.A;
                var point=(world-start)*.5f;
                float width=(left.Width+right.Width)*.5f;
                if((i==first||i==end)&&width<4)width=1;
                var r=normal*(width*.25f);
                // Drive the filaments by the absolute tangent, independent
                // of where the arena cropped this arc. Keep the crest fixed.
                float t=MathF.Atan2(normal.Y,normal.X);
                float lace=live&&!quiet?(.5f+.5f*MathF.Sin(t*23-wave*.18f))*
                    (.5f+.5f*MathF.Cos(t*11+wave*.09f))*Math.Min(1,width/28):0;
                void At(float offset,Color c,float alpha)=>
                    strip[count++]=new(new Vector3(point+r*offset,0),c*(alpha*fade));
                At(-1.10f,color,0);
                At(-1f,color,.29f);
                At(-.88f,color,.17f);
                At(-.71f-.11f*lace,pearl,.27f+.42f*lace);
                At(-.60f,color,.30f);
                At(-.26f,color,.79f);
                At(.06f,pearl,.97f);
                At(.30f,edge,1);
                At(.53f,pearl,.96f);
                At(1f,color,.64f);
                At(live&&!quiet?1.30f:1.04f,color,0);
            }
            g.DrawUserIndexedPrimitives(PrimitiveType.TriangleList,strip,0,count,stitches,0,(end-first)*(Knots-1)*2);
            first=end;
        }
    }
    // Same handedness and inset crest when a render target is unavailable.
    private static void DirectWave(SpriteBatch b,Vector2 u,Vector2 v,float width,Color tone,bool live,bool quiet,float fade){
        Vector2 d=(v-u).SafeNormalize(Vector2.UnitX);
        Vector2 r=new Vector2(d.Y,-d.X)*(width*.5f);
        void Stroke(float offset,float size,Color tint)=>
            GodArt.Bar(b,u+offset*r,v+offset*r,width*size,tint*fade);
        if(live&&!quiet)Stroke(.06f,1.17f,tone*.14f);
        Stroke(0,1,tone*.30f);
        Stroke(.22f,.74f,tone*.69f);
        Stroke(.25f,.43f,Color.Lerp(tone,Color.White,.33f)*.83f);
        if(live)Stroke(.30f,.16f,Color.White*.94f);
    }
}
