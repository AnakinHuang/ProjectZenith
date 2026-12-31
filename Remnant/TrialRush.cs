using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace ProjectZenith.Common;

public partial class TrialAvatar {
    internal const int LockTicks=18, RushTicks=18;
    // The cross and the rain land much later than the charge. Keep their
    // original forecast, and reserve a separate short lead for the body.
    private Vector2 approach;
    private bool OpeningPass=>Cycle==0&&Stage is 4 or 7;
    internal bool Charges=>!InRite&&!Recovering&&(Signature?(OpeningPass||Skill is 0 or 1 or 2 or 5):Move is S or V);
    internal bool Dash=>Clock>=78&&!Turning&&!Evading&&!Countering&&Charges&&Tick>=Warn&&Tick<Warn+RushTicks;
    internal bool Committed=>Clock>=78&&Charges&&Tick>=Warn-LockTicks&&Tick<Warn+RushTicks;
    internal Vector2 RushAim=>OpeningPass?approach:focus;
    // A dash travels through its mark. Limit distant pursuit, and shorten
    // the straight path at a wall instead of sliding down it at full damage.
    internal Vector2 Run(){
        Vector2 line=RushAim-NPC.Center;
        Vector2 unit=line.SafeNormalize(NPC.direction<0?-Vector2.UnitX:Vector2.UnitX);
        float extra=Move==V?168:Move==S?136:Stage==1?88:124;
        float floor=((Stage==1?14:Move==V?23:19)+Tier*1.2f)*Fury;
        float travel=Math.Clamp((line.Length()+extra)*Fury,floor*RushTicks,(floor+7f)*RushTicks);
        if(DuelField.Bounded){
            Rectangle box=DuelField.Bounds;
            box.Inflate(-NPC.width/2-16,-NPC.height/2-16);
            if(unit.X!=0)travel=Min(travel,((unit.X>0?box.Right:box.Left)-NPC.Center.X)/unit.X);
            if(unit.Y!=0)travel=Min(travel,((unit.Y>0?box.Bottom:box.Top)-NPC.Center.Y)/unit.Y);
        }
        return unit*Max(0,travel);
    }
    private void HoldLine(){
        // Interrupt only locomotion. A real shield dodge, ritual, or a
        // lost target still takes priority over the charge.
        StepLeft=0;Route=default;Breaking=chargingSafe=false;
        NPC.velocity=Vector2.Zero;
        if(Tick==Warn-LockTicks&&SoulWorld.Host)NPC.netUpdate=true;
    }
}
internal static partial class RiteArt {
    private static void RushLine(SpriteBatch b,TrialAvatar a,Vector2 screen){
        Vector2 path=a.Turning?a.LockedPath:a.Run();
        float span=path.Length()/Zoom;
        if(span<10)return;
        Vector2 dir=path.SafeNormalize(Vector2.UnitX),normal=new(-dir.Y,dir.X);
        Vector2 p=Local(a.NPC.Center-screen);
        Vector2 tip=p+dir*span;
        float f=a.Turning?S(.45f+.55f*a.TurnAge/RushSeries.Pause(a.Stage,a.Tier)):S((a.Tick-a.Warn+TrialAvatar.LockTicks+1)/7f);
        float power=.29f+.64f*f;
        Color hot=Color.Lerp(new Color(247,95,118),new Color(255,185,91),f);
        Color ivory=new Color(255,241,201)*power;
        Beam(b,p,tip,hot*(.23f*power),9);
        Beam(b,p,tip,hot*(.88f*power),2);
        for(int i=0;i<4;i++){
            float q=((i+(a.Turning?a.TurnAge:a.Tick)%12/12f)*.25f);
            Vector2 mark=p+dir*(span*q);
            for(int side=-1;side<=1;side+=2)
                Beam(b,mark-dir*9+normal*side*6,mark,ivory*.8f,2);
        }
        for(int sign=-1;sign<=1;sign+=2)
            Beam(b,tip-dir*16+normal*(sign*10),tip,ivory,3);
        Stamp(b,24,tip,dir.ToRotation(),.28f+.12f*f,ivory);
    }
    private static void RushWake(SpriteBatch b,TrialAvatar a,Vector2 p){
        Vector2 u=a.NPC.velocity.SafeNormalize(Vector2.Zero);
        if(u==Vector2.Zero)return;
        Vector2 v=new(-u.Y,u.X);
        float reach=Min(178,(a.StrokeAge+1)*a.NPC.velocity.Length()/Zoom);
        for(int sign=-1;sign<=1;sign+=2){
            Vector2 at=p-u*13+v*(sign*14);
            for(int j=0;j<6;j++){
                var end=at-u*(reach/6)+v*(sign*1.4f);
                float fade=(6-j)/6f;
                Beam(b,at,end,new Color(255,83,115)*(.47f*fade),5*fade);
                Beam(b,at,end,new Color(255,222,157)*(.96f*fade),1.9f*fade);
                at=end;
            }
        }
    }
}
