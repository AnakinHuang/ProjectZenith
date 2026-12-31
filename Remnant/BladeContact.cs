using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// Controllers keep their own lifetime, charge state and owner. Suppress only
// the intersecting part of a sustained attack against the trial NPC.
public sealed class BladeContact:GlobalProjectile {
    public override bool InstancePerEntity=>true;
    private ulong through;
    private int blocked=-1;
    public override bool? CanHitNPC(Projectile projectile,NPC target)=>
        target.whoAmI==blocked&&Main.GameUpdateCount<=through&&target.ModNPC is TrialAvatar or ZenithGod?false:null;
    internal static bool Candidate(Projectile q){
        if(!q.active||!q.friendly||q.hostile||q.damage<=0||q.npcProj||q.trap||q.minion||q.sentry||
           q.minionSlots>0||q.bobber||q.aiStyle==ProjAIStyleID.Hook||!DuelField.Member(q.owner)||
           Main.projPet[q.type]||ProjectileID.Sets.LightPet[q.type])return false;
        Player p=Main.player[q.owner];
        return p.active&&!p.dead&&!p.ghost&&float.IsFinite(q.velocity.LengthSquared());
    }
    internal static bool Controller(Projectile q)=>Main.player[q.owner].heldProj==q.whoAmI||
        ProjectileID.Sets.IsAWhip[q.type]||q.aiStyle is ProjAIStyleID.Yoyo or ProjAIStyleID.Boomerang or 19||
        (q.penetrate<0&&(q.velocity.LengthSquared()<=1||q.netImportant||Main.player[q.owner].channel));
    internal static bool Probe(Projectile q,Vector2 a,Vector2 b,float width){
        if(!TrialImpact.Clip(ref a,ref b))return false;
        int steps=Math.Max(1,(int)MathF.Ceiling(Vector2.Distance(a,b)/width));
        for(int i=0;i<=steps;i++){
            Vector2 v=Vector2.Lerp(a,b,i/(float)steps);
            if(!q.Colliding(q.Hitbox,Utils.CenteredRectangle(v,new Vector2(width))))continue;
            var block=q.GetGlobalProjectile<BladeContact>();
            block.blocked=DuelField.Boss;block.through=Main.GameUpdateCount+1;return true;
        }
        return false;
    }
}