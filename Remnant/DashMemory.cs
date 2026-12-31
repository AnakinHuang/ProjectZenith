using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// One contact check per NPC and player. Never enlarge the swept rectangle:
// only the luminous core of an actual, visible snapshot may deal damage.
internal static class DashMemory {
    internal const int Count=3;
    internal static bool Sample(NPC n,int age,int index,out Vector2 center){
        center=n.Center;
        int delay=index*2;
        if(index<1||index>Count||age<delay||n.velocity.LengthSquared()<16||n.damage<=0)return false;
        center=GodArt.Snap(n.Center-n.velocity*delay);
        return DuelField.Inside(center);
    }
    internal static bool Test(NPC n,int age,Rectangle player,ref MultipliableFloat factor,ref Rectangle hit){
        if(hit.Intersects(player))return true;
        for(int i=1;i<=Count;i++){
            if(!Sample(n,age,i,out var at))continue;
            var core=Utils.CenteredRectangle(at,n.Size*.72f);
            if(!core.Intersects(player))continue;
            hit=core;
            factor*=i switch{1=>.60f,2=>.50f,_=>.40f};
            break;
        }
        return true;
    }
}
public partial class TrialAvatar {
    internal int ShadowAge=>Dash&&!Reposition?StrokeAge:-1;
    public override bool ModifyCollisionData(Rectangle victimHitbox,ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier,ref Rectangle npcHitbox)=>
        DashMemory.Test(NPC,ShadowAge,victimHitbox,ref damageMultiplier,ref npcHitbox);
}
public sealed partial class ZenithGod {
    internal int ShadowAge=>Retreating?Time:Dashing?Time-Warn:-1;
    // Reuse the actual blade sweep and trailing silhouettes, including their
    // reduced contact power. Never treat the whole dash path as a hit.
    internal int ContactDamage(Player p){
        if(!(Dashing||Wake)||NPC.damage<=0||!Live||!DuelField.Member(p.whoAmI))return 0;
        int channel=-1;
        var ratio=new MultipliableFloat();
        var box=NPC.Hitbox;
        ModifyCollisionData(p.Hitbox,ref channel,ref ratio,ref box);
        return box.Intersects(p.Hitbox)?Math.Max(1,(int)MathF.Round(NPC.damage*ratio.Value)):0;
    }
    public override bool ModifyCollisionData(Rectangle victimHitbox,ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier,ref Rectangle npcHitbox){
        if(Rift)return RiftContact(victimHitbox,ref npcHitbox);
        if(Retreating)npcHitbox=Rectangle.Empty;
        return DashMemory.Test(NPC,ShadowAge,victimHitbox,ref damageMultiplier,ref npcHitbox);
    }
}
