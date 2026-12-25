using System;
using System.IO;
using System.Collections.Generic;
using Terraria.ModLoader.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Projectiles;

internal sealed class MirrorSpawn : IEntitySource
{
    public string Context => "ProjectZenith.Mirror";
    internal readonly MirrorRound Shot;
    internal readonly bool Lead;
    internal MirrorSpawn(MirrorRound shot,bool lead){Shot=shot;Lead=lead;}
}

public sealed partial class MirrorSource
{
    private int leader;
    private Arsenal form;
    private float aim;
    private bool announced;
    private bool harmless;
    public bool Projected => proxy;

    // Safety decisions are based on the final shot the game created,
    // not the weapon's default projectile (which is often a controller).
    internal static RoundSeed Snapshot(Projectile p,Player owner,bool contact)
    {
        if(contact)return new RoundSeed(0,owner.MountedCenter,default,default,1,p.ArmorPenetration,1,true,false,false);
        return new RoundSeed(p.type,p.Center,p.velocity,new Vector3(p.ai[0],p.ai[1],p.ai[2]),p.extraUpdates,
            p.ArmorPenetration,p.scale,p.tileCollide,Independent(p),p.DistanceSQ(owner.MountedCenter)>160f*160f);
    }

    private static bool Independent(Projectile p)
    {
        if(!p.friendly || p.hostile || p.hide || p.npcProj || p.trap || p.minion || p.sentry ||
            ProjectileID.Sets.Explosive[p.type] || !p.CountsAsClass(DamageClass.Ranged))return false;
        if(p.ModProjectile==null) {
            // Sand, placeables, launchers with liquid/terrain effects,
            // tethered weapons and secondary holdouts stay on the proxy.
            if(p.type is ProjectileID.CopperCoin or ProjectileID.SilverCoin or ProjectileID.GoldCoin or
                ProjectileID.PlatinumCoin or ProjectileID.RottenEgg)return false;
            return p.aiStyle is 1 or 2 or 5 or 24 or 122 or 151 or 181 or 193 ||
                p.type is ProjectileID.Celeb2Rocket or ProjectileID.Celeb2RocketLarge;
        }
        if(p.aiStyle is not (-1 or 0 or 1 or 2 or 5)) return false;
        return IsAmmunition(p.ModProjectile,p.arrow,p.aiStyle);
    }

    // Only type-level facts are stable. Mods can change the arrow flag
    // and aiStyle between shots without registering another projectile.
    private static readonly Dictionary<int,(bool Safe,bool ByName)> standalone = new();
    public override void Unload()=>standalone.Clear();
    private static bool IsAmmunition(ModProjectile mod,bool arrow,int style)
    {
        if(!standalone.TryGetValue(mod.Type,out var traits)){
            string name=mod.Name;
            bool byName=name.Contains("Bullet",StringComparison.OrdinalIgnoreCase)||
                name.Contains("Arrow",StringComparison.OrdinalIgnoreCase)||
                mod.Mod.Name=="CalamityMod" && name is "ExoFire" or "ExoFlareCluster" or "ContagionBall" or
                "FlurrystormIceChunk" or "DrataliornusExoArrow" or "UltimaBolt";
            bool safe=true;
            foreach(var m in mod.GetType().GetMethods()){
                if(m.DeclaringType==typeof(ModProjectile))continue;
                if(m.Name is nameof(ModProjectile.OnSpawn) or nameof(ModProjectile.CutTiles) or
                    nameof(ModProjectile.ShouldUpdatePosition) or nameof(ModProjectile.SendExtraAI) or
                    nameof(ModProjectile.ReceiveExtraAI)) {safe=false;break;}
            }
            standalone[mod.Type]=traits=(safe,byName);
        }
        return traits.Safe && (arrow || style==1 || traits.ByName);
    }

    private void Mark(Projectile p)
    {
        proxy=true;
        p.noDropItem=true;
        p.noEnchantmentVisuals=true;
    }

    private void Begin(Projectile p,MirrorSpawn source)
    {
        Mark(p);
        var r=source.Shot;
        var seed=r.Seed;
        harmless=r.Damage<=0;
        p.CritChance=r.Critical;
        p.ArmorPenetration=seed.ArmorPiercing;
        p.originalDamage=p.damage=r.Damage;
        if(p.ModProjectile is MirrorBolt proxyBolt)proxyBolt.Configure(seed);
        else {
            p.extraUpdates=seed.Extra;
            p.scale=seed.Scale;
            p.tileCollide=seed.Tiles;
        }
        if(source.Lead) {leader=r.Gun;form=r.Style;aim=r.Direction.ToRotation();}
        p.netUpdate=true;
    }

    public override bool? CanCutTiles(Projectile p)=>proxy?false:null;
    public override bool CanHitPvp(Projectile p,Player target)=>!proxy;
    public override bool CanHitPlayer(Projectile p,Player target)=>!proxy;
    public override bool? CanDamage(Projectile p)=>harmless?false:null;

    // Extra AI only tags already-synced projectiles and carries one cosmetic
    // recoil cue per volley. Never use these bits to spawn a projectile.
    public override void SendExtraAI(Projectile p,BitWriter bits,BinaryWriter data)
    {
        bits.WriteBit(proxy);
        if(!proxy)return;
        bits.WriteBit(harmless);
        bits.WriteBit(leader>0);
        if(leader<=0)return;
        data.Write7BitEncodedInt(leader);
        data.Write((byte)form);
        data.Write(aim);
    }
    public override void ReceiveExtraAI(Projectile p,BitReader bits,BinaryReader data)
    {
        if(!bits.ReadBit())return;
        Mark(p);
        harmless=bits.ReadBit();
        if(!bits.ReadBit())return;
        int item=data.Read7BitEncodedInt();
        byte style=data.ReadByte();
        float angle=data.ReadSingle();
        if(item<1 || item>=ItemLoader.ItemCount || style>(byte)Arsenal.Pulse || !float.IsFinite(angle) ||
            (uint)p.owner>=Main.maxPlayers)return;
        leader=item;form=(Arsenal)style;aim=angle;
        if(announced||Main.dedServ||p.owner==Main.myPlayer)return;
        announced=true;
        var player=Main.player[p.owner];
        if(!player.active||player.dead||!player.GetModPlayer<ZenithPlayer>().Full)return;
        var state=player.GetModPlayer<VortexPlayer>();
        state.Hands.Fire(Main.GameUpdateCount,new MirrorRound(item,form,angle.ToRotationVector2(),0,0,0,0,0,state.Active));
    }
}

// Trace the first damaging generation only. Attacks from a held controller
// are distinct rounds. Splits, impacts and projectiles from accessories are not.
public sealed partial class MirrorSource : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private int controller;
    private bool used;
    private ulong last;
    private bool direct;
    private bool proxy;
    internal static bool Projection(Projectile p) => p.ModProjectile is MirrorBolt ||
        !((ReadOnlySpan<GlobalProjectile>)p.EntityGlobals).IsEmpty && p.TryGetGlobalProjectile<MirrorSource>(out var info) && info.proxy;

    internal static Arsenal Form(Item item, Projectile p)
    {
        if (ProjectileID.Sets.Explosive[p.type] || p.type == ProjectileID.VortexBeaterRocket || item.useAmmo == AmmoID.Rocket ||
            item.useAmmo == AmmoID.JackOLantern) return Arsenal.Rocket;
        if (item.useAmmo == AmmoID.Gel) return Arsenal.Flame;
        if (item.useAmmo == AmmoID.Arrow || item.useAmmo == AmmoID.Stake || p.arrow) return Arsenal.Bow;
        if (item.useAmmo == AmmoID.Bullet || item.useAmmo == AmmoID.Dart) return Arsenal.Rifle;
        return Arsenal.Pulse;
    }

    private static bool Held(Item item,Projectile p)
    {
        if (p.type is ProjectileID.Phantasm or ProjectileID.VortexBeater or ProjectileID.DD2PhoenixBow or ProjectileID.Celeb2Weapon) return true;
        if (p.ModProjectile == null) return false;
        string name = p.ModProjectile.Name;
        if (p.ModProjectile.Mod.Name == "CalamityMod" && item.channel &&
            name is "ContagionBow" or "DaemonsFlameBow" or "DrataliornusBow" or "RiftburstBow"
                or "NorfleetCannon" or "FlurrystormCannonShooting" or "StarmageddonHeld" or "ChickenCannonHeld") return true;
        return name.Contains("Holdout",StringComparison.OrdinalIgnoreCase) ||
               name.Contains("HeldProj",StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Controller",StringComparison.OrdinalIgnoreCase) ||
               item.channel && p.type == item.shoot && (!p.friendly || p.damage <= 0 || p.velocity.LengthSquared()<.05f);
    }

    public override void OnSpawn(Projectile p,IEntitySource source)
    {
        direct = used = proxy = false;
        controller=leader=0;
        announced=harmless=false;
        if(source is MirrorSpawn copy) {Begin(p,copy);return;}
        if(source is EntitySource_Parent lineage && lineage.Entity is Projectile previous &&
            previous.owner==p.owner && Projection(previous)) {Mark(p);return;}
        if ((uint)p.owner >= Main.maxPlayers || p.ModProjectile is FractalEcho or MirrorBolt || p.trap ||
            p.npcProj || p.hostile || p.sentry || p.minion || ProjectileID.Sets.MinionShot[p.type] ||
            ProjectileID.Sets.SentryShot[p.type]) return;
        Player owner = Main.player[p.owner];
        if (!owner.active || owner.dead || !owner.GetModPlayer<ZenithPlayer>().Full) return;
        var state = owner.GetModPlayer<VortexPlayer>();
        if (!state.Authority) return;
        Item item = owner.HeldItem;
        if (source is EntitySource_Parent parent && parent.Entity is Projectile prior) {
            if (prior.owner != owner.whoAmI) return;
            if (!prior.TryGetGlobalProjectile<MirrorSource>(out var ancestor) ||
                ancestor.controller <= 0 || ancestor.controller != item.type ||
                !VortexPlayer.Ranged(item)) return;
        }
        else if (source is EntitySource_ItemUse use && use.Entity == owner && use.Item.type == item.type &&
                 use.Context != StarCycle.Source && VortexPlayer.Ranged(use.Item)) {
            if (Held(item,p)) { controller = item.type; return; }
        }
        else return;
        if (!p.friendly || p.damage <= 0) return;
        direct = true;
        if (p.velocity.LengthSquared() <= .0001f) return;
        used = true;
        last = Main.GameUpdateCount;
        state.Collect(p,item,Form(item,p),p.velocity);
    }

    public override void OnHitNPC(Projectile p,NPC target,NPC.HitInfo hit,int damageDone)
    {
        if ((!direct && controller==0) || (uint)p.owner >= Main.maxPlayers ||
            damageDone < 1 || !CombatContact.Valid(target) || proxy) return;
        var owner = Main.player[p.owner];
        var item = owner.HeldItem;
        if (!owner.active || owner.dead || !item.channel || !VortexPlayer.Ranged(item) ||
            (controller != 0 ? controller != item.type : !WeaponOrigin.Matches(item,p))) return;
        // Continuous damaging beams can persist across many uses. Never
        // award a second volley for an ordinary arrow or its aftereffects.
        if (used && (p.penetrate != -1 || Main.GameUpdateCount-last < (ulong)Math.Max(6,item.useTime))) return;
        if (controller == 0 && used && !owner.channel) return;
        used = true;
        last = Main.GameUpdateCount;
        owner.GetModPlayer<VortexPlayer>().Collect(p,item,Arsenal.Pulse,
            (target.Center-owner.MountedCenter).SafeNormalize(new Vector2(owner.direction,0))*24f,contact:true);
    }
}

public sealed class MirrorBolt : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.Bullet;
    private int flags => (int)Projectile.ai[1];
    private Arsenal Shape => (Arsenal)(flags & 7);
    private bool blast;
    private bool seen;
    private int age;
    public override void SetDefaults()
    {
        var p = Projectile;
        p.width = p.height = 6;
        p.friendly = true;
        p.DamageType = DamageClass.Ranged;
        p.ignoreWater = true;
        p.tileCollide = true;
        p.timeLeft = 240;
        p.penetrate = -1;
        p.usesLocalNPCImmunity = true;
        p.localNPCHitCooldown = -1;
        p.noEnchantmentVisuals = true;
        p.noDropItem = true;
        p.extraUpdates = 1;
    }
    public override bool? CanCutTiles() => false;
    public override bool CanHitPvp(Player target) => false;

    public override void AI()
    {
        var p = Projectile;
        if ((uint)p.owner >= Main.maxPlayers || !Main.player[p.owner].active || Main.player[p.owner].dead ||
            !Main.player[p.owner].GetModPlayer<ZenithPlayer>().Full) { p.Kill(); return; }
        if (!seen) {
            seen = true;
            p.CritChance = Math.Clamp((int)p.ai[2],0,100);
            if (Shape == Arsenal.Flame) { p.Resize(14,14); p.timeLeft = Math.Min(p.timeLeft,23); }
            if (Shape == Arsenal.Rocket) p.Resize(10,10);
        }
        if ((flags & 16)!=0 && !blast) Detonate();
        if (blast) return;
        age++;
        p.rotation = p.velocity.ToRotation();
        if (Shape == Arsenal.Bow && age>28) p.velocity.Y += .048f;
        if (Shape == Arsenal.Flame) p.velocity *= .984f;
    }

    private void Detonate()
    {
        if (blast) return;
        blast = true;
        var p = Projectile;
        p.ai[1] = flags | 16;
        p.velocity = Vector2.Zero;
        p.tileCollide = false;
        p.Resize(88,88);
        p.timeLeft = 10;
        p.netUpdate = true;
    }
    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if (Shape != Arsenal.Rocket) return true;
        Detonate();
        return false;
    }
    public override bool? CanDamage() => blast && Projectile.timeLeft < 8 ? false : null;
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Shape == Arsenal.Rocket) Detonate();
        else Projectile.Kill();
    }
    // Unknown controllers and world-changing explosives never run a second
    // AI. For conventional sprites the proxy uses the registered frame.
    private int template;
    private float displayScale=1f;
    internal void Configure(RoundSeed seed)
    {
        if(seed.Type<=0)return;
        template=seed.Type;
        displayScale=Math.Clamp(seed.Scale,.1f,4f);
        Projectile.extraUpdates=Math.Clamp(seed.Extra,0,120);
        Projectile.timeLeft=120*(Projectile.extraUpdates+1);
    }

    public override void SendExtraAI(BinaryWriter data)
    {
        data.Write7BitEncodedInt(template);
        data.Write((byte)Math.Clamp(Projectile.extraUpdates,0,120));
        data.Write(displayScale);
    }
    public override void ReceiveExtraAI(BinaryReader data)
    {
        int sprite=data.Read7BitEncodedInt();
        int extra=data.ReadByte();
        float scale=data.ReadSingle();
        if(sprite<=0||sprite>=ProjectileLoader.ProjectileCount||extra>120||!float.IsFinite(scale))return;
        template=sprite;
        displayScale=Math.Clamp(scale,.1f,4f);
        Projectile.extraUpdates=extra;
    }

    private bool OriginalFrame(float opacity)
    {
        if(blast||template<=0||template>=TextureAssets.Projectile.Length||
            !ContentSamples.ProjectilesByType.TryGetValue(template,out var sample)||sample.hide||
            sample.hostile||!sample.friendly||sample.minion||sample.sentry||sample.npcProj||sample.trap)return false;
        Main.instance.LoadProjectile(template);
        var asset=TextureAssets.Projectile[template];
        if(asset==null||!asset.IsLoaded)return false;
        var sprite=asset.Value;
        int frames=Math.Max(1,Main.projFrames[template]);
        if(sprite==null || sprite.IsDisposed || sprite.Height%frames!=0)return false;
        int w=sprite.Width,h=sprite.Height/frames;
        if(w<3||h<3||w>96||h>96)return false;
        int frame=age/Math.Max(1,Projectile.MaxUpdates)/4%frames;
        var source=new Rectangle(0,h*frame,w,h);
        float tilt=Projectile.rotation+(w>h?0:MathHelper.PiOver2);
        Main.EntitySpriteDraw(new DrawData(sprite,Projectile.Center-Main.screenPosition,source,Color.White*(.94f*opacity),
            tilt,new Vector2(w,h)*.5f,displayScale,SpriteEffects.None,0));
        return true;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float opacity=OpacityLink.Shot(Projectile);
        if(opacity>0 && !OriginalFrame(opacity))PaintStrokes(Main.EntitySpriteDraw,opacity);
        return false;
    }

    // The game, the isolated draw checks and the preview consume the same
    // DrawData. The static method group in PreDraw is cached by the compiler.
    public void EmitStrokes(Action<DrawData> draw) => PaintStrokes(draw,1f);
    private void PaintStrokes(Action<DrawData> draw,float opacity)
    {
        var strip=TextureAssets.MagicPixel.Value;
        void Stroke(Vector2 at,float angle,float length,float width,Color shade)
        {
            // The vanilla strip is 1 x 1000. Crop exactly one white texel
            // before scaling, even if a resource pack supplies a taller strip.
            draw(new DrawData(strip,at,new Rectangle(0,0,1,1),shade*opacity,angle,
                new Vector2(.5f,.5f),new Vector2(length,width),SpriteEffects.None,0));
        }
        Vector2 at=Projectile.Center-Main.screenPosition;
        var axis=Projectile.rotation.ToRotationVector2();
        Vector2 up=new(-axis.Y,axis.X);
        var rim = (flags&8)!=0 ? new Color(22,248,165) : new Color(49,217,233);
        var ice = new Color(215,255,246);
        float angle=Projectile.rotation;
        if (VortexDisplay.CurrentDetail!=EffectDetail.Full) {
            if (!blast) Stroke(at,angle,Shape==Arsenal.Bow ? 24 : 11,2,ice);
            return;
        }
        if (blast) {
            float t=1-Projectile.timeLeft/10f;
            for(int i=0;i<12;i++) {
                float theta=i*MathHelper.TwoPi/12f;
                Stroke(at+theta.ToRotationVector2()*(10+t*33),theta+MathHelper.PiOver2,6+t*10,2,rim*(1-t));
            }
            return;
        }
        float n=Shape==Arsenal.Bow ? 24 : Shape==Arsenal.Rocket ? 14 : 11;
        if (Shape==Arsenal.Flame) {
            float alpha=Math.Clamp(Projectile.timeLeft/8f,0,1);
            for(int j=-1;j<=1;j++)
                Stroke(at+up*(j*3)-axis*(j*j*4),angle+.18f*j,13-j*j*4,3,(j==0?ice:rim)*alpha);
            return;
        }
        Stroke(at-axis*(n*.65f),angle,n*1.35f,Shape==Arsenal.Rocket?6:3,rim*.68f);
        Stroke(at-axis*(n*.42f),angle,n,1.35f,ice*.97f);
        if (Shape is Arsenal.Bow or Arsenal.Rocket or Arsenal.Pulse)
            for (int sign=-1;sign<=1;sign+=2)
                Stroke(at-axis*3+up*(sign*1.65f),angle-sign*.55f,7,1.45f,rim);
    }
}

