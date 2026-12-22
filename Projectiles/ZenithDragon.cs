using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Projectiles;

// One independent owner/type identity. The seven links and the tail live in
// this projectile, so a staff cannot lengthen, replace or pay for this chain.
// The head seeks, passes through, loops and returns with the owner's summons.
public sealed class ZenithDragon : ModProjectile
{
    // Index zero is the head. One extra link keeps its original spacing
    // and cadence, and shares the projectile's damage and immunity clock.
    public const int BodyCount=7, Tail=BodyCount+1;
    public const int Birth=64, LinkInterval=12, FadeIn=14;
    public const int TailStart=Birth+Tail*LinkInterval;
    // Keep the original head trajectory. The last link finishes forming
    // just before pursuit starts. The tail continues to fade in behind it.
    public const int Emergence=Birth+100;
    public const int ExitInterval=9, FadeOut=21, End=Tail*ExitInterval+FadeOut;
    private readonly Vector2[] spine=new Vector2[Tail+1];
    private bool ready;
    private int target=-1,through;
    public int Age => (int)Projectile.ai[0];
    public override string Texture => "ProjectZenith/Art/ZenithDragon";
    internal static ZenithDragon FindZenithDragonHeadOfOwner(int owner)
    {
        foreach (var p in Main.ActiveProjectiles)
            if (p.owner==owner && p.ModProjectile is ZenithDragon soul) return soul;
        return null;
    }
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type]=460;
        ProjectileID.Sets.MinionTargettingFeature[Type]=true;
        ProjectileID.Sets.CultistIsResistantTo[Type]=true;
    }
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=32;
        Projectile.friendly=false;
        Projectile.DamageType=DamageClass.Summon;
        Projectile.minionSlots=0;
        Projectile.tileCollide=false;
        Projectile.ignoreWater=true;
        Projectile.penetrate=-1;
        Projectile.netImportant=true;
        Projectile.usesLocalNPCImmunity=true;
        Projectile.localNPCHitCooldown=12;
        Projectile.timeLeft=10;
        Projectile.aiStyle=-1;

    }
    public override bool ShouldUpdatePosition() => false;
    internal void Retire()
    {
        if(Age<0)return;
        Projectile.friendly=false;
        Projectile.ai[0]=-1;
        SyncHead();
    }
    internal void SyncHead()
    {
        if(Main.netMode==NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncProjectile,number:Projectile.whoAmI);
    }
    public static float Visibility(int age,int i)
    {
        if(age<0)return 1-ZenithMotion.Ease((-age-(Tail-i)*ExitInterval)/(float)FadeOut);
        return ZenithMotion.Ease((age-Birth-LinkInterval*i)/(float)FadeIn);
    }
    public override bool? CanDamage() => Age<Birth+9 || !Projectile.friendly ? false : null;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if(!ready || Age<Birth+9)return false;
        for(int i=0;i<spine.Length;i++){
            if(Visibility(Age,i)<.60f)break;
            float radius=i==0?16:10;
            if (Vector2.DistanceSquared(targetHitbox.ClosestPointInRect(spine[i]),spine[i])<=radius*radius) return true;
        }
        return false;
    }
    // Respect designated minion targets before choosing a nearby, chaseable NPC.
    private static bool Valid(Player p,int slot) => (uint)slot<Main.maxNPCs &&
        Main.npc[slot].active && (Main.npc[slot].CanBeChasedBy() || Main.npc[slot].type==NPCID.TargetDummy)
        && Main.npc[slot].DistanceSQ(p.Center)<1400*1400;
    private const float PursuitRangeSq=1150*1150;
    internal bool HasEnemy(Player p,bool deadline)
    {
        // Use the same pursuit envelope as Seek. A training dummy can still
        // be attacked, but cannot keep the dragon alive outside combat.
        bool Hostile(int slot) => Valid(p,slot) && Main.npc[slot].type!=NPCID.TargetDummy;
        if (Hostile(target) || p.HasMinionAttackTargetNPC && Hostile(p.MinionAttackTargetNPC)) return true;
        // Supplement the normal seek when a dummy owns the target. Always
        // scan on the last tick, even if the next seek is several ticks away.
        if (!deadline && Age%12!=0) return false;
        foreach (var n in Main.ActiveNPCs)
            if (Hostile(n.whoAmI) && n.DistanceSQ(Projectile.Center)<PursuitRangeSq) return true;
        return false;
    }
    private void Seek(Player p)
    {
        if(p.HasMinionAttackTargetNPC && Valid(p,p.MinionAttackTargetNPC)){target=p.MinionAttackTargetNPC;return;}
        if (Age%12!=0 && Valid(p,target))return;
        if (Age%12!=0 && target==-1)return;
        float best=PursuitRangeSq;
        target=-1;
        foreach(var n in Main.ActiveNPCs){
            if(!Valid(p,n.whoAmI)) continue;
            float d=Vector2.DistanceSquared(n.Center,Projectile.Center);
            if(d<best){target=n.whoAmI;best=d;}
        }
    }
    private void Pursue(Player p)
    {
        Seek(p);
        float clock=Age*.039f;
        bool hunting=target>=0;
        Vector2 goal=hunting ? Main.npc[target].Center : p.Center+
            new Vector2(116*MathF.Sin(clock),(-82+42*MathF.Sin(2*clock))*p.gravDir);
        Vector2 reach=goal-Projectile.Center;
        float dist=reach.Length();
        float speed=hunting ? Math.Clamp(14+dist*.012f,14,28) : Math.Clamp(dist*.092f,4,30);
        var old=Projectile.velocity;
        var dir=old.SafeNormalize(Vector2.UnitX);
        var desired=reach.SafeNormalize(dir);
        // Maintain forward inertia through a target. Bend into the next pass
        // instead of snapping the whole body around at a direction change.
        float turn=MathHelper.WrapAngle(desired.ToRotation()-dir.ToRotation());
        // Once clear of the target, shorten the turning radius. A constant
        // angular velocity at full speed can otherwise settle into an orbit
        // which never intersects a stationary target again.
        if (!hunting) through=0;
        else if (dist<19 && through==0) through=6;
        float limit=.145f;
        if (hunting) {
            if (through>0) { through--; limit=.025f; }
            else {
                float bend=Math.Clamp(MathF.Abs(turn)/1.2f,0,1);
                limit=MathHelper.Lerp(.21f,.37f,bend);
                speed=MathHelper.Lerp(speed,5.5f,bend*bend);
            }
        }
        if(!hunting && dist>400) limit=.36f;
        Vector2 heading=dir.RotatedBy(Math.Clamp(turn,-limit,limit));
        Projectile.velocity=heading*MathHelper.Lerp(Math.Min(old.Length(),32),speed,hunting?.26f:.13f);
        Projectile.Center+=Projectile.velocity;
        if(Projectile.DistanceSQ(p.Center)>1900*1900){
            Projectile.Center=p.Center;
            Array.Fill(spine,p.Center);
            Projectile.netUpdate=true;
        }
    }
    public override void AI()
    {
        int id=Projectile.owner;
        if ((uint)id>=Main.maxPlayers){Projectile.Kill();return;}
        Player p=Main.player[id];
        if(!p.active || p.dead || !p.GetModPlayer<ZenithPlayer>().Full ||
            (Age%30==0 && FindZenithDragonHeadOfOwner(id)!=this)){
            Projectile.friendly=false; Projectile.Kill(); return;
        }
        Projectile.timeLeft=10;
        var gate=CelestialRig.DragonGate(p);
        if(!ready){
            Array.Fill(spine,Projectile.Center);
            Projectile.ai[1]=Projectile.ai[1]==0 ? p.direction : Projectile.ai[1];
            ready=true;
        }
        if(Age<0){
            Projectile.friendly=false;
            Projectile.velocity=Vector2.Zero;
            for(int i=Tail;i>=0;i--){
                float k=1-Visibility(Age,i);
                if(k>0)spine[i]=Vector2.Lerp(spine[i],gate,.02f+.25f*k);
            }
            Projectile.Center=spine[0];
            if(--Projectile.ai[0] <= -End)Projectile.Kill();
            return;
        }
        if(Age<36000)Projectile.ai[0]++;
        else Projectile.ai[0]=360;
        Projectile.friendly=Age>=Birth+9;
        if(Age%30==0)Projectile.damage=StarRite.BaseDamage(p);
        if(Age<=Birth){
            Projectile.Center=gate;
            Array.Fill(spine,gate);
            return;
        }
        if(Age<Emergence){
            float t=(Age-Birth)/60f;
            Vector2 pos=gate+new Vector2(98*t*Projectile.ai[1],(-54*MathF.Sin(3.5f*t)-19*t)*p.gravDir);
            Projectile.velocity=pos-Projectile.Center;
            Projectile.Center=pos;
        }else Pursue(p);
        spine[0]=Projectile.Center;
        for(int i=1;i<spine.Length;i++){
            if(Age<Birth+LinkInterval*i) {spine[i]=gate;continue;}
            var forward=(spine[i-1]-spine[i]).SafeNormalize(Projectile.velocity.SafeNormalize(Vector2.UnitX));
            if(i>1)forward=(forward+.13f*(spine[i-2]-spine[i-1]).SafeNormalize(forward)).SafeNormalize(forward);
            spine[i]=spine[i-1]-forward*(i==1 ? 22 : i==Tail ? 21 : 18);
        }
        if(Age%30==0) SyncHead();
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(!ready || Age>=0 && Age<=Birth)return false;
        Texture2D tex=TextureAssets.Projectile[Type].Value;
        var gate=CelestialRig.DragonGate(Main.player[Projectile.owner]);
        // Short articulated joints only. A segment that is returning to the
        // halo must never stretch a connecting line across the screen.
        for(int i=Tail;i>=1;i--){
            var delta=spine[i-1]-spine[i];
            float a=Math.Min(Visibility(Age,i),Visibility(Age,i-1));
            if(a<=0 || delta.LengthSquared()>27*27)continue;
            void Link(float height,Color color) =>
                Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,spine[i]-Main.screenPosition,
                    new Rectangle(0,0,1,1),color*(a*.92f),delta.ToRotation(),new Vector2(0,.5f),
                    new Vector2(delta.Length(),height),SpriteEffects.None);
            Link(10,new Color(9,16,41));
            Link(7,new Color(49,103,161));
            Link(2,new Color(121,239,245));
        }
        for(int i=Tail;i>=0;i--){
            float a=Visibility(Age,i);
            if(a<=.001f)continue;
            var delta=i==0 ? Projectile.velocity : spine[i-1]-spine[i];
            if(i==0 && delta.LengthSquared()<.01f)delta=spine[0]-spine[1];
            var pos=spine[i]-Main.screenPosition;
            int frame=((int)(Main.GameUpdateCount/7)+i)&3;
            int row=i==0?0:i==Tail?2:1;
            var rect=new Rectangle(frame*64,row*64,64,64);
            Main.EntitySpriteDraw(tex,pos,rect,Color.White*(a*.95f),delta.ToRotation(),new Vector2(32),
                .68f+.32f*a,delta.X<0?SpriteEffects.FlipVertically:SpriteEffects.None);
            if(a<1){
                float glow=4*a*(1-a);
                for(int j=0;j<5;j++){
                    var dot=Vector2.Lerp(spine[i],gate,j*.14f*(1-a))+
                        (j*1.26f+.08f*Age).ToRotationVector2()*glow*10;
                    Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,dot-Main.screenPosition,
                        new Rectangle(0,0,1,1),(j==0?new Color(255,214,139):new Color(121,244,255))*glow,
                        0,Vector2.Zero,new Vector2(2),SpriteEffects.None);
                }
            }
        }
        return false;
    }
}
