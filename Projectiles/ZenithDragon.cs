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
    // Target acquisition and the quiet timer retain the original deadline.
    // Finish drawing the tail out before handing steering to the chosen target.
    public const int Emergence=Birth+100;
    public const int ExitInterval=9, FadeOut=21, End=Tail*ExitInterval+FadeOut;
    private readonly Vector2[] spine=new Vector2[Tail+1];
    private readonly Vector2[] tangent=new Vector2[Tail+1],departure=new Vector2[Tail+1];
    private bool ready,retreating;
    private int target=-1,through;
    private int count;
    private int Last => count==0 ? Tail : count+1;
    internal int FullyOut => Last==Tail ? Emergence : Birth+Last*LinkInterval+FadeIn;
    private int FirstHit => Last==Tail ? Birth+9 : FullyOut;
    public override void SendExtraAI(System.IO.BinaryWriter w) => w.Write((byte)count);
    public override void ReceiveExtraAI(System.IO.BinaryReader r) {int n=r.ReadByte();count=n is 3 or 5 or 7?n:0;}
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
        ProjectileID.Sets.DontAttachHideToAlpha[Type]=true;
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
        Projectile.hide=true;
    }
    public override bool ShouldUpdatePosition() => false;
    internal void Retire()
    {
        if(Age<0)return;
        Projectile.friendly=false;
        Projectile.ai[0]=-1;
        Projectile.ai[2]=Main.player[Projectile.owner].direction;
        SyncHead();
    }
    internal void SyncHead()
    {
        if(Main.netMode==NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncProjectile,number:Projectile.whoAmI);
    }
    private float Visibility(int age,int i)
    {
        if(age<0)return 1-ZenithMotion.Ease((-age-(Last-i)*ExitInterval)/(float)FadeOut);
        return ZenithMotion.Ease((age-Birth-LinkInterval*i)/(float)FadeIn);
    }
    public override bool? CanDamage() => Age<FirstHit || !Projectile.friendly ? false : null;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if(!ready || Age<FirstHit)return false;
        for(int i=0;i<=Last;i++){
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
    // Keep a single per-cast reflection for the whole chain. Choosing a
    // separate flip from each segment's X speed turns alternate plates over
    // as the neck crosses vertical.
    internal int GateSide => (Age<0 && Projectile.ai[2]!=0 ? Projectile.ai[2] : Projectile.ai[1])<0 ? -1 : 1;
    private int side => Projectile.ai[1]<0 ? -1 : 1;
    private Vector2 Project(Vector2 v,Player p) => new(v.X*side,v.Y*p.gravDir);

    private void Enter(Player p)
    {
        Vector2 gate=DragonProcession.Gate(p,GateSide,Age);
        int frame=Math.Max(Age,Birth);
        for(int i=0;i<=Last;i++){
            var sample=DragonProcession.Sample(frame,i);
            spine[i]=gate+Project(sample.Offset,p);
            tangent[i]=Project(sample.Tangent,p);
        }
        Projectile.Center=spine[0];
        // Do not transfer owner speed (particularly a dash) to the head.
        Projectile.velocity=Age<=Birth ? Vector2.Zero : tangent[0]*(94f/60f);
    }

    private void Follow()
    {
        spine[0]=Projectile.Center;
        tangent[0]=Projectile.velocity.SafeNormalize(tangent[0]);
        for(int i=1;i<=Last;i++){
            var forward=(spine[i-1]-spine[i]).SafeNormalize(tangent[i-1]);
            if(i>1)forward=(forward+.13f*(spine[i-2]-spine[i-1]).SafeNormalize(forward)).SafeNormalize(forward);
            spine[i]=spine[i-1]-forward*DragonProcession.Spacing(i);
        }
        // Use the tangent at the plate itself, not the angle of the link
        // ahead. Blend out the last sampled tangent during the handoff.
        float blend=ZenithMotion.Ease((Age-(Last==Tail?DragonProcession.Released:FullyOut))/6f);
        for(int i=1;i<=Last;i++){
            var axis=(spine[i-1]-spine[Math.Min(Last,i+1)]).SafeNormalize(tangent[i-1]);
            tangent[i]=blend<1 ? Vector2.Lerp(tangent[i],axis,blend).SafeNormalize(axis) : axis;
        }
    }

    private void Return(Player p)
    {
        Projectile.friendly=false;
        Projectile.velocity=Vector2.Zero;
        if(!retreating){
            // Interpolate from an immutable snapshot. Interpolating from
            // the previous tick's position makes the tail collapse before the spark.
            Array.Copy(spine,departure,spine.Length);
            retreating=true;
        }
        var gate=DragonProcession.Gate(p,GateSide,Age);
        for(int i=Last;i>=0;i--){
            float u=1-Visibility(Age,i);
            spine[i]=Vector2.Lerp(departure[i],gate,u)-Vector2.UnitY*(29*p.gravDir*MathF.Sin(MathHelper.Pi*u));
        }
        Projectile.Center=spine[0];
    }

    public override void OnKill(int timeLeft)
    {
        if(Age<=-(Last*ExitInterval+FadeOut) && (uint)Projectile.owner<Main.maxPlayers)
            Main.player[Projectile.owner].GetModPlayer<StarRite>().FinishReturn(this);
    }
    public override void AI()
    {
        int id=Projectile.owner;
        if ((uint)id>=Main.maxPlayers){Projectile.Kill();return;}
        Player p=Main.player[id];
        var state=p.GetModPlayer<ZenithPlayer>();
        if(count==0)count=Ascent.Segments(state.Rank);
        if(!p.active || p.dead || !state.Full || state.Rank<5 || count!=Ascent.Segments(state.Rank) ||
            (Age%30==0 && FindZenithDragonHeadOfOwner(id)!=this)){
            Projectile.friendly=false; Projectile.Kill(); return;
        }
        Projectile.timeLeft=10;
        if(!ready){
            if(Projectile.ai[1]==0)Projectile.ai[1]=p.direction;
            var dir=Projectile.velocity.SafeNormalize(new Vector2(side,0));
            for(int i=0;i<=Last;i++){
                tangent[i]=dir;
                spine[i]=i==0 ? Projectile.Center : spine[i-1]-dir*DragonProcession.Spacing(i);
            }
            // Only the first valid head update, including a newly synced head.
            // Joining an existing fight or receiving a correction stays quiet.
            if (Age is >= 0 and <= 2) ZenithAudio.Play(p, ZenithCue.Dragon);
            ready=true;
        }
        if(Age<0){
            if(--Projectile.ai[0] <= -End)Projectile.Kill();
            else Return(p);
            return;
        }
        if(Age<36000)Projectile.ai[0]++;
        else Projectile.ai[0]=360;
        Projectile.friendly=Age>=FirstHit;
        if(Age%30==0)Projectile.damage=StarRite.BaseDamage(p);
        if(Age<=(Last==Tail?DragonProcession.Released:FullyOut)){
            Enter(p);
            if(Age>=FullyOut)Seek(p);
        }else { Pursue(p); Follow(); }
        if(Age>Birth && Age%30==0) SyncHead();
    }
    // Render once above the player layers. Drawing behind the rear halo,
    // hand and wing rack hides the first few frames of every new link.
    public override void DrawBehind(int index,System.Collections.Generic.List<int> behindNPCsAndTiles,
        System.Collections.Generic.List<int> behindNPCs,System.Collections.Generic.List<int> behindProjectiles,
        System.Collections.Generic.List<int> overPlayers,System.Collections.Generic.List<int> overWiresUI) => overPlayers.Add(index);

    private static void Spark(Vector2 at,Color tint,float radius)
    {
        void Line(float x,float y) => Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,at,
            new Rectangle(0,0,1,1),tint,0,new Vector2(.5f),new Vector2(x,y),SpriteEffects.None);
        Line(radius*2+1,1); Line(1,radius*2+1);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(!ready || Age>=0 && Age<=Birth || (uint)Projectile.owner>=Main.maxPlayers)return false;
        float ink=OpacityLink.Shot(Projectile);
        if(ink<=0)return false;
        Texture2D tex=TextureAssets.Projectile[Type].Value;
        var player=Main.player[Projectile.owner];
        var flip=side*player.gravDir<0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        Vector2 adjustment=Vector2.Zero;
        if(Age<(Last==Tail?DragonProcession.Released:FullyOut)+8){
            var gate=DragonProcession.Gate(player,GateSide,Age);
            adjustment=player.RotatedRelativePoint(gate)-gate;
            if(Age>=0)adjustment*=1-ZenithMotion.Ease((Age-(Last==Tail?DragonProcession.Released:FullyOut))/8f);
        }
        int age=Age;
        bool full=VortexDisplay.CurrentDetail==EffectDetail.Full;
        // Keep connectors, scales and star glints on the same projected joints.
        // Never retain screen coordinates across cameras or simulation ticks.
        Span<Vector2> screen=stackalloc Vector2[Tail+1];
        Span<float> alpha=stackalloc float[Tail+1];
        for(int i=Last;i>=0;i--){
            float a=alpha[i]=Visibility(age,i);
            screen[i]=spine[i]-Main.screenPosition+adjustment*(age<0?1-a:1);
        }
        for(int i=Last;i>=1;i--){
            float a=alpha[i]*alpha[i-1];
            if(a<=0)continue;
            var delta=screen[i-1]-screen[i];
            float squared=delta.LengthSquared();
            if(squared>29*29 || squared<.01f)continue;
            var start=screen[i];
            float angle=delta.ToRotation(), length=delta.Length();
            void Link(float height,Color color,float y=0) =>
                Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,start+Vector2.UnitY*(y*player.gravDir),
                    new Rectangle(0,0,1,1),color*(a*ink),angle,new Vector2(0,.5f),
                    new Vector2(length,height),SpriteEffects.None);
            if(full)Link(11,new Color(8,15,40));
            Link(8,new Color(50,105,160));
            if(full)Link(2,new Color(135,252,236),2);
        }
        for(int i=Last;i>=0;i--){
            float a=alpha[i];
            if(a<=.001f)continue;
            var pos=screen[i];
            int frame=((int)(Main.GameUpdateCount/7)+i)&3;
            int row=i==0?0:i==Last?2:1;
            var rect=new Rectangle(frame*64,row*64,64,64);
            Main.EntitySpriteDraw(tex,pos,rect,Color.White*(a*ink),tangent[i].ToRotation(),new Vector2(32),
                .65f+.35f*a,flip);
            if(!full || a>=1)continue;
            float glow=MathF.Sin(MathHelper.Pi*a);
            if(Age<0){
                for(int j=0;j<12;j++){
                    var at=pos+((i+j)*3.34f-Age/30f).ToRotationVector2()*(17*glow);
                    Spark(at,(j%2==0?new Color(255,214,139):new Color(121,244,255))*(glow*ink),1.5f);
                }
            }
            else if(Age<=(Last==Tail?DragonProcession.Released:FullyOut) && DragonProcession.Sample(Age,i).AtMouth)
            {
                Spark(pos,Color.White*(glow*ink),4);
            }
        }
        return false;
    }
}
