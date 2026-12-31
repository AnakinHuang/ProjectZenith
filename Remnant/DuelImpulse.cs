using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// The owning player applies a short arena movement, independently of the
// engine's hit recoil. Keep the player's equipment/immunity flags intact.
public sealed class DuelImpulse : ModPlayer {
    private ModNPC source;
    private Vector2 force;
    private int remaining,wait;
    internal bool Moving=>remaining>0;
    private bool Local=>TrialParty.Controls(Player);
    internal static Vector2 Attraction(Vector2 velocity,Vector2 acceleration,float limit){
        float mag=acceleration.Length();
        if(mag<.00001f)return Vector2.Zero;
        var axis=acceleration/mag;
        return axis*Math.Clamp(limit-Vector2.Dot(velocity,axis),0,mag);
    }
    internal void Lash(TrialAvatar a){
        if(a.InRite||a.Recovering||wait>0&&source==a)return;
        Vector2 to=a.NPC.Center-Player.Center;
        float speed=Math.Clamp((to.Length()-52)/7,0,10+a.Tier);
        if(speed>0)Launch(a,to.SafeNormalize(Vector2.Zero)*speed);
    }
    internal void Launch(ModNPC a,Vector2 delta){
        if(!Local||!Player.active||Player.dead||Player.ghost||!DuelField.Allows(Player.whoAmI)||
            DuelMember.Watching(Player)||delta.LengthSquared()<.01f)return;
        source=a;remaining=7;wait=90;force=delta;
        if(Player.grapCount>0)Player.RemoveAllGrapplingHooks();
    }
    private void Clear(){source=null;remaining=wait=0;}
    public override void OnEnterWorld()=>Clear();
    public override void UpdateDead()=>Clear();
    public override void PreUpdateMovement(){
        if(wait==0)return;
        if(!Local){Clear();return;}
        if(!Player.active||Player.dead||Player.ghost||source==null||!source.NPC.active||
           source.NPC.ModNPC!=source||!DuelField.Allows(Player.whoAmI)||DuelMember.Watching(Player)||
           source is ZenithGod {Terminal:true}||source is TrialAvatar trial&&(trial.InRite||trial.Recovering)){
            Clear();return;
        }
        wait--;
        if(!Moving)return;
        var step=force*(.52f+.48f*remaining/7f);
        remaining--;
        var v=Collision.TileCollision(Player.position,step,Player.width,Player.height,false,false,(int)Player.gravDir);
        Player.velocity=v;
        DuelField.Move(Player);
        if(Vector2.DistanceSquared(step,Player.velocity)>.01f)remaining=0;
    }
}
