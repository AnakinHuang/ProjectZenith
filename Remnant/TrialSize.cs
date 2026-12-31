using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

internal static class TrialSize {
    // The suit master is 150%. These three attacks were balanced in A26
    // world units. Their radii, launch points and tell geometry stay there.
    internal const float Authored=1.5f, FixedGrowth=1.7f/Authored;
    internal const int Minimum=150, Maximum=240, Default=175;
    internal static int Normalize(int n)=>(Math.Clamp(n,Minimum,Maximum)+2)/5*5;
    internal static int Percent=>Normalize(ModContent.GetInstance<ZenithBalance>()?.TrialScale??Default);
    internal static float Actor=>Percent*.01f;
    internal static float Growth=>Actor/Authored;
    private static int Even(int original,int value)=>2*(int)MathF.Round(original*value/340f);
    internal static int Width=>Even(54,Percent);
    internal static int Height=>Even(84,Percent);
    // Keep the moving projectile's physical pivot and tile probe unchanged.
    // Only its normal damage rectangle scales. Special attacks supply their
    // own world-space damage tests, independent of this rectangle.
    internal const int Shot=28;
    internal static int Core(int style)=>TrialShot.Stationary(style)||TrialShot.IsSpell(style)
        ?Shot:(int)MathF.Round(Shot*Percent/170f);
    internal static void Fit(NPC n){
        int value=Percent,w=Even(54,value),h=Even(84,value);
        if(n.width==w&&n.height==h)return;
        var shift=new Vector2((n.width-w)*.5f,(n.height-h)*.5f);
        n.position+=shift;
        n.oldPosition+=shift;
        if(n.oldPos!=null)for(int i=0;i<n.oldPos.Length;i++)
            if(n.oldPos[i]!=Vector2.Zero)n.oldPos[i]+=shift;
        n.width=w;n.height=h;
    }
}

internal static partial class RiteArt {
    // Keep scopes nestable. The magic circle has a fixed world scale while
    // the caster and its articulated sleeves follow the server setting.
    [ThreadStatic] private static Vector2? pivot;
    [ThreadStatic] private static float actorZoom;
    internal static float Zoom=>pivot.HasValue?actorZoom:1;
    private static Vector2 StagePoint(Vector2 p)=>pivot is Vector2 o?o+(p-o)*actorZoom:p;
    private static Vector2 Local(Vector2 p)=>pivot is Vector2 o?o+(p-o)/actorZoom:p;
    private readonly struct ActorSpace:IDisposable {
        private readonly Vector2? previous;
        private readonly float priorZoom;
        public ActorSpace(Vector2 origin,float? scale=null){
            previous=pivot;priorZoom=actorZoom;
            pivot=origin;actorZoom=scale??TrialSize.Growth;
        }
        public void Dispose(){pivot=previous;actorZoom=priorZoom;}
    }
}
