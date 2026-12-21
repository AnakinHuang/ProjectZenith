using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// Existing equip entries keep their draw order, dye and body opacity.
// A direction change or inverted gravity mirrors the hip pivot as well.
public static class SolarStride
{
    public static bool WorkingHand(Player p)=>p.itemAnimation>0||p.channel||p.heldProj>=0||p.compositeFrontArm.enabled;
    public static void Prepare(ref PlayerDrawSet info)
    {
        var p=info.drawPlayer;
        if(p.body!=ModContent.GetInstance<ZenithPlate>().Item.bodySlot)return;
        if(!p.compositeBackArm.enabled)info.compBackArmFrame=new Rectangle(80,112,40,56);
        if(WorkingHand(p))return;
        info.hideCompositeShoulders=false;
        info.compShoulderOverFrontArm=true;
        info.compFrontArmFrame=new Rectangle(80,0,40,56);
        info.compTorsoFrame.X=0;
    }
    // The fixed wearer study and live armor share the same belt pivot.
    private static float Pitch(in RushPose pose,bool chest,int gravity) =>
        pose.Lean*(chest?.34f:.286f)*pose.Side*gravity;
    private static Vector2 Push(in RushPose pose) => new(1.5f*pose.Lean*pose.Side,0);
    internal static Vector2 Socket(Vector2 point,in RushPose pose,int gravity,bool head)
    {
        if (pose.Lean<=0) return point;
        var belt=new Vector2(0,7*gravity);
        return belt+(point-belt).RotatedBy(Pitch(pose,!head,gravity))+Push(pose);
    }
    public static void Apply(List<DrawData> entries,RushPose pose,bool working,bool backBusy,
        Texture2D helm,Texture2D torso,Texture2D boots,Texture2D strip)
    {
        float t=pose.Lean;
        if(t<=0||strip==null)return;
        int frame=(int)MathF.Round(t*7f);
        for(int i=0;i<entries.Count;i++){
            var d=entries[i];
            if(d.texture==null||d.sourceRect is not Rectangle r||r.Width!=40)continue;
            int fx=(d.effect&SpriteEffects.FlipHorizontally)==0?1:-1;
            int fy=(d.effect&SpriteEffects.FlipVertically)==0?1:-1;
            bool leg=d.texture==boots&&r.Height==56;
            bool chest=d.texture==torso&&r.Height==56;
            bool arm=chest&&r.X>=80, rear=arm&&Regalia.RearSleeve(r);
            if(leg||arm){
                if(arm&&(rear?backBusy:working))continue;
                // When aiming backwards the free arm remains on its own
                // side. Mirror the lower body into the travel direction.
                if(leg&&fx!=pose.Side)d.effect^=SpriteEffects.FlipHorizontally;
                d.origin.X+=12;
                d.texture=strip;
                d.sourceRect=new Rectangle(leg?0:rear?128:64,frame*56,64,56);
            }else if(chest||d.texture==helm&&r.Height is 52 or 56){
                // Pivot at the belt, not the texture center. Helmet rows
                // can be cropped by the native body renderer.
                float angle=Pitch(pose,chest,fy);
                float pivotY=38-r.Y%56;
                var local=(new Vector2(20,fy>0?pivotY:r.Height-pivotY)-d.origin)*d.scale;
                d.position+=(local-local.RotatedBy(angle)).RotatedBy(d.rotation)+Push(pose);
                d.rotation+=angle;
            }else continue;
            entries[i]=d;
        }
    }
}

public sealed partial class CelestialArt
{
    internal static void Launch(List<DrawData> entries,RushPose pose,Player p)=>
        SolarStride.Apply(entries,pose,SolarStride.WorkingHand(p),p.compositeBackArm.enabled,
            helmet.Value,plate.Value,greaves.Value,solarStride.Value);
}
