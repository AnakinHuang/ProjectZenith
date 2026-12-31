using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Share vertices between consecutive hit segments. A row of rotated rectangles
// leaves pinholes on the outer bend, especially during the first 12 ticks.
public sealed partial class GodStrike {
    private VertexPositionColor[] strip;
    internal void Ribbon(GraphicsDevice g,BasicEffect brush,Vector2 start,ZenithGod a){
        if(shape.Count==0)return;
        bool live=Bright(a),quiet=ModContent.GetInstance<VortexDisplay>().DisableEffects;
        float fade=Math.Clamp((WaveEnd-Steel(a).Wave)/14f,0,1);
        strip??=new VertexPositionColor[(TrialImpact.Sectors+1)*2];
        brush.CurrentTechnique.Passes[0].Apply();
        void Band(int first,int end,float thickness,Color tone){
            Vector2 Normal(LitEdge e){
                var dir=(e.B-e.A).SafeNormalize(Vector2.UnitX);
                return new Vector2(-dir.Y,dir.X);
            }
            int count=0;
            for(int i=first;i<=end;i++){
                var left=shape[Math.Max(first,i-1)];var right=shape[Math.Min(i,end-1)];
                var normal=(Normal(left)+Normal(right)).SafeNormalize(Normal(right));
                var point=((i==end?left.B:right.A)-start)*.5f;
                float width=(left.Width+right.Width)*.5f;
                if((i==first||i==end)&&width<4)width=1;
                var r=normal*(width*.25f*thickness);
                strip[count++]=new(new Vector3(point-r,0),tone);
                strip[count++]=new(new Vector3(point+r,0),tone);
            }
            g.DrawUserPrimitives(PrimitiveType.TriangleStrip,strip,0,count-2);
        }
        for(int first=arcStart;first<shape.Count;){
            int end=first+1;
            // Never connect disconnected arcs across a clipped arena edge.
            while(end<shape.Count&&shape[end].Tint==shape[first].Tint&&end-first<TrialImpact.Sectors&&
                Vector2.DistanceSquared(shape[end-1].B,shape[end].A)<.05f)end++;
            var color=shape[first].Tint==2?Gold:Cyan;
            if(live&&!quiet)Band(first,end,1.30f,color*.25f);
            Band(first,end,1f,color*(live?.94f:fade*.34f));
            Band(first,end,.64f,Color.Lerp(color,Color.White,.32f)*(live?.93f:fade*.18f));
            if(live)Band(first,end,.33f,Color.White);
            first=end;
        }
    }
}
