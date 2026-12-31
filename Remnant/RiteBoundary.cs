using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace ProjectZenith.Common;

// Track actual displacement, including movement that does not use velocity.
// A late teleport through the centre returns to the entry side. It never buys
// a change of sector or forces a sweep through a damaging projectile.
internal static class RiteBoundary {
    private static readonly Vector2[] prior=new Vector2[256];
    private static ModNPCKey current;
    private readonly record struct ModNPCKey(object Owner,int Frame);
    internal static void Forget(int id)=>prior[id]=default;
    internal static void Reset(){current=default;Array.Clear(prior);}
    private static void Track(object source,int frame){
        if(!ReferenceEquals(current.Owner,source)||frame<current.Frame)Array.Clear(prior);
        current=new(source,frame);
    }
    internal static bool Agent(Player p)=>DuelField.Member(p.whoAmI)&&!p.dead&&!p.ghost&&
        (SoulWorld.Host||p.whoAmI==Main.myPlayer);
    internal static bool Through(Vector2 from,Vector2 to,float radius){
        var span=to-from;
        if(from.LengthSquared()<radius*radius||span.LengthSquared()<1)return false;
        float t=Math.Clamp(-Vector2.Dot(from,span)/span.LengthSquared(),0,1);
        return (from+span*t).LengthSquared()<(radius-1)*(radius-1);
    }
    private static bool Free(Vector2 at,Player p)=>(!DuelField.Bounded||DuelField.Fits(at,p))&&DuelField.Safe(at,p.width,p.height);
    internal static void Place(Player p,Vector2 corner){
        if(SoulWorld.Host)DuelField.Warp(p,corner);
        else{
            p.RemoveAllGrapplingHooks();p.position=corner;p.velocity=Vector2.Zero;
            p.fallStart=p.fallStart2=(int)(corner.Y/16);
            NetMessage.SendData(MessageID.PlayerControls,-1,-1,null,p.whoAmI);
        }
    }
    internal static void Resolve(Player p,Vector2 center,int radius,bool ready,ZenithGod god=null,TrialAvatar trial=null){
        ref var last=ref prior[p.whoAmI];
        var delta=p.Center-center;
        float distance=delta.Length();
        Vector2 outward=delta.SafeNormalize(Vector2.UnitX);
        bool deep=distance<radius-12;
        bool through=Through(last,delta,radius);
        bool first=ready&&distance<radius+32&&god!=null&&!PrismGuard.Clear(center,god.Axis(0),p.Hitbox,86);
        if(through&&(deep||distance>=radius||Vector2.Dot(last,delta)<=0)){
            var old=center+last-p.Size*.5f;
            if(Free(old,p)){Place(p,old);return;}
            outward=last.SafeNormalize(outward);
            deep=true;
        }
        if(!deep&&!first&&distance>=radius){last=delta;return;}
        Vector2 stop=center+outward*(radius+2)-p.Size*.5f;
        if(!deep&&!first&&Free(stop,p)){
            if(p.grapCount>0)p.RemoveAllGrapplingHooks();
            p.position=stop;p.velocity-=outward*Math.Min(0,Vector2.Dot(p.velocity,outward));
            last=p.Center-center;return;
        }
        Vector2 dest;
        bool ok=god!=null?PrismGuard.Landing(god,p,out dest,outward):
            Landing(trial,p,outward,radius,out dest);
        if(ok){Place(p,dest);last=p.Center-center;}
        else if(SoulWorld.Host){
            // A fully sealed arena has no legal exit. Never put a player in
            // blocks or allow farming the ritual from an inaccessible pocket.
            DuelField.Drop(p.whoAmI);
        }
    }
    internal static void Eight(ZenithGod a){
        Track(a,a.Time);
        foreach(var p in Main.ActivePlayers)
            if(Agent(p))Resolve(p,a.AxisOrigin,PrismGuard.Radius,a.Time==ZenithGod.Gather-12,god:a);
    }
    internal static int Size(TrialAvatar a)=>a.Stage==7?176:160;
    private static bool Landing(TrialAvatar a,Player p,Vector2 outward,int radius,out Vector2 at){
        var center=a.NPC.Center;
        // Prefer the entry side, then look for an adjacent free lane. Test the
        // real hitboxes and a short lead, including both beams on tier VII.
        var axis=a.CastDir;
        int phase=a.RiteFrame-TrialAvatar.Gather;
        Vector2 lead=axis.RotatedBy(MathHelper.TwoPi*(
            TrialAvatar.SweepAngle(phase+6,a.Sweep,a.Turns)-a.Turn));
        for(int i=0;i<32;i++){
            var dir=outward.RotatedBy((i%2==0?-i:i+1)*MathHelper.Pi/32);
            for(int r=radius+16;r<=radius+800;r+=32){
                at=center+dir*r-p.Size*.5f;
                if(!Free(at,p))continue;
                var box=Utils.CenteredRectangle(at+p.Size*.5f,p.Size);
                if(a.Stage==7){
                    if(TrialShot.BeamHit(box,center,axis)||TrialShot.BeamHit(box,center,-axis)||
                       TrialShot.BeamHit(box,center,lead)||TrialShot.BeamHit(box,center,-lead))continue;
                }else{
                    if(Vector2.Dot(axis,dir)>.68f||Vector2.Dot(lead,dir)>.68f)continue;
                    if(phase>=0&&Bolts(a,box))continue;
                }
                return true;
            }
        }
        at=default;return false;
    }
    private static bool Bolts(TrialAvatar a,Rectangle box){
        foreach(var q in Main.ActiveProjectiles)
            if(q.ModProjectile is TrialBlade shot&&q.ai[0]==a.NPC.whoAmI&&TrialShot.Kind(q)==TrialShot.Spell&&
                shot.Colliding(q.Hitbox,box)==true)return true;
        return false;
    }
    internal static TrialAvatar Active=>DuelField.Fighting&&(uint)DuelField.Boss<Main.maxNPCs&&
        Main.npc[DuelField.Boss] is {active:true,ModNPC:TrialAvatar {InRite:true} a}?a:null;
    internal static void Check(){
        if(ZenithGod.Active is {Move:GodMove.Prism} god){PrismGuard.Update(god);return;}
        if(Active is not {} a||a.RiteFrame<TrialAvatar.Gather-12)return;
        Track(a,a.RiteFrame);
        foreach(var p in Main.ActivePlayers)if(Agent(p))
            Resolve(p,a.NPC.Center,Size(a),a.RiteFrame==TrialAvatar.Gather-12,trial:a);
    }
    internal static void Guide(Player p){
        if(Active is not {} a||!Agent(p))return;
        Vector2 v=p.Center-a.NPC.Center;
        float distance=v.Length();
        float radius=Size(a)*MathHelper.SmoothStep(0,1,Math.Clamp((a.RiteFrame-26)/52f,0,1));
        if(distance>radius+p.velocity.Length()+8||a.RiteFrame>=TrialAvatar.Gather&&distance<radius-12)return;
        var normal=v.SafeNormalize(-a.CastDir);
        float speed=Vector2.Dot(p.velocity,normal);
        float aim=Math.Min(7,radius-distance);
        if(speed<aim)p.velocity+=normal*(aim-speed);
    }
    internal static bool Forbidden(Vector2 from,Vector2 to){
        if(ZenithGod.Active is {Move:GodMove.Prism} g&&g.Time>=ZenithGod.Gather-12&&g.Time<ZenithGod.Gather+g.Lap)
            return Cross(g.AxisOrigin,PrismGuard.Radius,from,to);
        return Active is {} a&&a.RiteFrame>=TrialAvatar.Gather-12&&Cross(a.NPC.Center,Size(a),from,to);
    }
    private static bool Cross(Vector2 c,int r,Vector2 from,Vector2 to)=>
        Vector2.DistanceSquared(c,to)<r*r||Through(from-c,to-c,r);
    internal static void Draw(SpriteBatch b,TrialAvatar a,Vector2 screen){
        float f=MathHelper.SmoothStep(0,1,Math.Clamp((a.RiteFrame-26)/52f,0,1));
        if(f<=0)return;
        var c=a.NPC.Center-screen;
        var tint=Color.Lerp(RiteArt.Hue(a.Stage),new Color(255,221,147),.46f);
        float r=Size(a)*f;
        bool live=a.RiteFrame>=TrialAvatar.Gather;
        for(int i=0;i<64;i++){
            var u=(i*MathHelper.TwoPi/64).ToRotationVector2();
            var v=u.RotatedBy(MathHelper.TwoPi/64);
            GodArt.Bar(b,c+u*r,c+v*r,2,tint*(live?.57f:.86f));
            if((i&7)!=0)continue;
            var q=c+u*(r+4);
            for(int s=-1;s<=1;s+=2)
                GodArt.Bar(b,q,q-u*7+new Vector2(-u.Y,u.X)*s*6,3,tint*.94f);
        }
    }
}

