using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace ProjectZenith.Common;

// The exact swept test stays on LitEdge. Reject only whole groups which
// would fail its first bounds test. Held weapons never go through this path.
internal sealed class EdgeGroups {
    private const int Step=16;
    private readonly record struct Group(Vector2 Min,Vector2 Max,int First,int End,float Radius);
    private readonly List<Group> groups=new(20);

    internal void Build(List<LitEdge> edges){
        groups.Clear();
        for(int first=0;first<edges.Count;first+=Step){
            int end=Math.Min(edges.Count,first+Step);
            var low=new Vector2(float.PositiveInfinity);
            var high=new Vector2(float.NegativeInfinity);
            float radius=0;
            for(int i=first;i<end;i++){
                var e=edges[i];
                low=Vector2.Min(low,Vector2.Min(e.A,e.B));
                high=Vector2.Max(high,Vector2.Max(e.A,e.B));
                radius=MathF.Max(radius,e.Width*.5f);
            }
            groups.Add(new(low,high,first,end,radius));
        }
    }

    internal bool Intercepts(List<LitEdge> edges,Projectile q){
        var start=q.Center;
        var end=start+q.velocity*(q.extraUpdates+1);
        var lo=Vector2.Min(start,end);
        var hi=Vector2.Max(start,end);
        var half=new Vector2(q.width,q.height)*.5f;
        foreach(var group in groups){
            // Add the radius in the same order as LitEdge, even at world edges.
            var pad=half+new Vector2(group.Radius);
            if(hi.X+pad.X<group.Min.X || lo.X-pad.X>group.Max.X ||
               hi.Y+pad.Y<group.Min.Y || lo.Y-pad.Y>group.Max.Y)continue;
            for(int i=group.First;i<group.End;i++)
                if(edges[i].Intercepts(q))return true;
        }
        return false;
    }
}
