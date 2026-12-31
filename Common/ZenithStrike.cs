using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

public enum EchoSource { Blade, Ranged, Magic, Summon, Zenith, Return, Other, None }

public sealed class ZenithStrike : GlobalItem
{
    public static EchoSource Classify(Item item)
    {
        if (!CombatAffinity.Attack(item)) return EchoSource.None;
        var form = CombatAffinity.Weapon(item);
        if (item.type == ItemID.Zenith) return EchoSource.Zenith;
        return form switch {
            Affinity.Solar => EchoSource.Blade, Affinity.Vortex => EchoSource.Ranged,
            Affinity.Nebula => EchoSource.Magic, Affinity.Stardust => EchoSource.Summon,
            _ => EchoSource.Other
        };
    }

    // One event per animation. No Shoot or on-hit duplication from multishot.
    public override void UseAnimation(Item item, Player player)
    {
        var state = player.GetModPlayer<ZenithPlayer>();
        if (item.type==ItemID.Zenith) player.GetModPlayer<SwordTrace>().Swing();
        if (!Main.dedServ && Eligible(player) && player.HeldItem.type==item.type)
            state.Motion.Stardust.Request(player,item);
        if (Eligible(player) && player.HeldItem.type==item.type && NebulaCharge.IsSpell(item)) {
            state.Nebula.Begin();
            if (!Main.dedServ) state.Motion.BeginCast();
        }
        if (state.Wings) state.Volley.Weapon(player, item);
        if (Eligible(player) && Empyrean.Launched(item) && player.HeldItem.type==item.type)
            player.GetModPlayer<EmpyreanPlayer>().Start(item);
        else {
            if (Eligible(player) && player.HeldItem.type==item.type && Empyrean.Compatible(item))
                player.GetModPlayer<EmpyreanPlayer>().PresentThrow();
            Attack(player, item, false);
        }
    }

    private static bool Eligible(Player owner) => owner.active && !owner.dead && !owner.CCed &&
        !owner.noItems && owner.GetModPlayer<ZenithPlayer>().Full;

    internal static void Attack(Player owner, Item item, bool held)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Eligible(owner) ||
            item.type != owner.HeldItem.type || owner.altFunctionUse == 2 && item.shoot > 0 && item.shoot < ProjectileID.Sets.MinionTargettingFeature.Length &&
            (item.sentry || ProjectileID.Sets.MinionTargettingFeature[item.shoot])) return;
        EchoSource kind = Classify(item);
        if(kind==EchoSource.Zenith && !owner.GetModPlayer<ZenithPlayer>().Crowned)kind=EchoSource.Blade;
        if (kind == EchoSource.None) return;
        bool zenith = kind == EchoSource.Zenith;
        var p = owner.GetModPlayer<ZenithPlayer>();
        bool seal = p.Unbinds(item);
        if (zenith ? !held || owner.itemAnimation <= 0 :
            item.channel || held && (!seal || owner.itemAnimation<=0)) return;
        bool rogue=Empyrean.Weapon(item);
        NPC locked=null;
        if (TerraBotWard.Autonomous(owner)) {
            locked=TerraBotWard.Opponent(owner,rogue?Empyrean.LockRange(false):Range,rogue);
            if (locked==null) return;
        }
        if (!p.Ward.Begin(kind,Main.GameUpdateCount,item.type,seal:seal,speed:owner.GetWeaponAttackSpeed(item))) return;
        Vector2 aim = locked?.Center ?? (Main.netMode == NetmodeID.SinglePlayer ? Main.MouseWorld : p.AimPoint);
        Spawn(owner,aim,kind,owner.GetWeaponDamage(item),locked?.whoAmI ?? -1,rogue:rogue,single:seal);
    }

    internal static void ChannelHit(Player owner, NPC target)
    {
        Item item = owner.HeldItem;
        if (Main.netMode == NetmodeID.MultiplayerClient || !Eligible(owner) || !item.channel ||
            !InCompanionRange(owner,target)) return;
        EchoSource kind = Classify(item);
        var state=owner.GetModPlayer<ZenithPlayer>();
        bool seal=state.Unbinds(item);
        if (!seal && Empyrean.Launched(item) && owner.GetModPlayer<EmpyreanPlayer>().StealthChannel) return;
        if (kind is EchoSource.Zenith or EchoSource.None ||
            !state.Ward.Begin(kind,Main.GameUpdateCount,item.type,true,seal,owner.GetWeaponAttackSpeed(item))) return;
        Spawn(owner,target.Center,kind,owner.GetWeaponDamage(item),
            target.DistanceSQ(owner.Center) <= Range*Range ? target.whoAmI : -1,rogue:Empyrean.Weapon(item),single:seal,channelHit:true);
    }

    internal static bool Companion(Projectile proj) =>
        proj.friendly && !proj.hostile && proj.damage > 0 && !proj.npcProj && !proj.trap &&
        proj.ModProjectile is not FractalEcho && StarCycle.ItemForShot(proj.type)==0 &&
        proj.type != ProjectileID.ScytheWhipProj &&
        (proj.minion || proj.sentry || ProjectileID.Sets.MinionShot[proj.type] || ProjectileID.Sets.SentryShot[proj.type]);

    // Only an owner and an identity are carried over the network. Re-read the
    // active summon, its damage and a nearby victim on the server.
    internal static void CompanionHit(Player owner, int identity, int victim, Projectile local = null)
    {
        if ((uint)victim >= Main.maxNPCs || !owner.active || owner.dead || owner.CCed || owner.noItems) return;
        var state = owner.GetModPlayer<ZenithPlayer>();
        if (!state.Full && !state.Wings) return;
        NPC npc = Main.npc[victim];
        if (!CombatContact.Valid(npc) || !DuelField.MayAttack(owner,npc) || npc.DistanceSQ(owner.Center) > DetectionRange * DetectionRange) return;
        Projectile source = local;
        if (Main.netMode == NetmodeID.Server && local == null) {
            source = null;
            foreach (var shot in Main.ActiveProjectiles) {
                if (shot.owner == owner.whoAmI && shot.identity == identity) { source = shot; break; }
            }
            if (source == null || !source.active) return;
            Rectangle bounds = source.Hitbox;
            bounds.Inflate(128,128);
            if (!npc.Hitbox.Intersects(bounds)) return;
        }
        if (source == null || source.owner != owner.whoAmI || !Companion(source)) return;
        if (Main.netMode == NetmodeID.Server && local == null && !state.Contacts.Consume(victim)) return;
        if (state.Full) owner.GetModPlayer<StarRite>().Hit(npc);
        if (state.Wings) state.Volley.Hit(owner, npc);
        if (!state.Full || owner.itemAnimation > 0 || owner.controlUseItem || !InCompanionRange(owner,npc)) return;
        if (Main.netMode == NetmodeID.Server) state.RelayMark(victim);
        if (state.Ward.Companion(Main.GameUpdateCount))
            Spawn(owner, npc.Center, EchoSource.Summon, source.damage,
                npc.DistanceSQ(owner.Center) <= Range * Range ? victim : -1,nativeType:source.DamageType);
    }

    public const float Range = 1040f, DetectionRange = Range * 1.35f;
    internal static bool InCompanionRange(Player owner, NPC npc) =>
        Target(npc) && DuelField.MayAttack(owner,npc) && npc.DistanceSQ(owner.Center) <= DetectionRange * DetectionRange;
    private static bool Target(NPC n) => n.active && !n.friendly && !n.dontTakeDamage &&
        (n.CanBeChasedBy() || n.type == NPCID.TargetDummy);

    internal static void ThrowEcho(Player p, int weapon,int damage,int target,bool charged,bool channel, Vector2 aim)
    {
        if (!Eligible(p) || !Empyrean.Available || damage<=0) return;
        var state=p.GetModPlayer<ZenithPlayer>();
        bool seal=p.HeldItem.type==weapon && state.Unbinds(p.HeldItem);
        if ((seal || !charged) && (channel || !state.Ward.Begin(EchoSource.Other,Main.GameUpdateCount,
            weapon,seal:seal,speed:p.GetWeaponAttackSpeed(p.HeldItem)))) return;
        if (!Empyrean.Valid(p,target,Empyrean.LockRange(charged))) target=-1;
        Spawn(p,aim,EchoSource.Other,damage,target,charged,true,seal,nativeType:Empyrean.Rogue);
    }
    // Yield before a full pool has to evict an existing projectile.
    internal static bool RoomForShot()
    {
        for (int i = 0; i < Main.maxProjectiles; i++)
            if (!Main.projectile[i].active) return true;
        return false;
    }

    private static void Spawn(Player owner, Vector2 point, EchoSource kind, int damage, int target = -1,
        bool charged=false,bool rogue=false,bool single=false,bool channelHit=false,DamageClass nativeType=null)
    {
        var p = owner.GetModPlayer<ZenithPlayer>();
        if(p.Rank<3 || p.Rank<4 && kind!=EchoSource.Blade)return;
        Vector2 reach = point - owner.Center;
        if (!float.IsFinite(reach.LengthSquared()))
            reach = new Vector2(owner.direction * 200f, 0);
        float lockRange = rogue ? Empyrean.LockRange(charged) : Range;
        bool manual=false;
        if (rogue || channelHit && Empyrean.Weapon(owner.HeldItem)) {
            var guide=owner.GetModPlayer<EmpyreanPlayer>();
            // A hit-bound echo belongs to the actual victim. A free throw
            // can only cut the enemy under the original, unclamped cursor.
            manual=!guide.Guidance;
            if (manual && !channelHit) target=-1;
            if (!manual && rogue && target<0) target=guide.Selected(charged);
        }
        // Channel hits, companion hits and committed throws already carry
        // their own victim. Bots have no manual outer-ring animation.
        if (target>=0 && ((uint)target>=Main.maxNPCs || !DuelField.MayAttack(owner,Main.npc[target]))) target=-1;
        if (target<0 && TerraBotWard.Autonomous(owner)) return;
        var cursor=point.ToPoint();
        float detection = Math.Max(DetectionRange, lockRange);
        float cursorRange = lockRange > 0 ? lockRange : Range;
        if (reach.LengthSquared() > cursorRange * cursorRange)
            reach = reach.SafeNormalize(Vector2.UnitX * owner.direction) * cursorRange;
        point = owner.Center + reach;
        if (target < 0) {
            // Nearby enemies take priority over empty cursor space. Keep a
            // deliberate lock at the cursor available for long-range weapons.
            var scan = Utils.CenteredRectangle(owner.Center, new Vector2(1000,800));
            float nearest = float.PositiveInfinity;
            int candidates = 0;
            bool detected = false;
            foreach (var npc in Main.ActiveNPCs) {
                if (!Target(npc) || !DuelField.MayAttack(owner,npc) || rogue && !ApparitionFocus.Hostile(owner,npc)) continue;
                float distance = npc.DistanceSQ(owner.Center);
                if (distance > detection * detection) continue;
                detected = true;
                if (lockRange <= 0 || distance > lockRange * lockRange) continue;
                if (manual && (!npc.Hitbox.Contains(cursor) || !Collision.CanHitLine(
                    owner.Center,1,1,npc.position,npc.width,npc.height))) continue;
                if (kind == EchoSource.Zenith && scan.Intersects(npc.Hitbox)) {
                    // Reservoir sampling gives each nearby enemy an equal chance on each pulse.
                    if (Main.rand.Next(++candidates) == 0) target = npc.whoAmI;
                    continue;
                }
                if (candidates > 0) continue;
                float d = npc.DistanceSQ(point);
                if (d >= nearest || (!manual && d > 360f * 360f && !scan.Intersects(npc.Hitbox))) continue;
                nearest = d;
                target = npc.whoAmI;
            }
            // Preserve the unbound cursor animation in the outer ring. With
            // no valid NPC, skip both the projectile and the blade departure.
            if (!detected) return;
        }
        if (target >= 0) point = Main.npc[target].Center;
        else {
            if (kind == EchoSource.Zenith) point += Main.rand.NextVector2Circular(24f, 24f);
            reach = point - owner.Center;
            if (reach.LengthSquared() > 700f * 700f) point = owner.Center + reach.SafeNormalize(Vector2.UnitX) * 700f;
        }

        int style = p.NextCut;
        bool pair = p.Rank>=5 && !single && (kind == EchoSource.Blade || charged);
        int side = point.X >= owner.Center.X ? -1 : 1;
        if (!pair && (style & 1) != 0) side *= -1;
        // Keep the launch family even when the owner changes weapons before impact.
        var form=kind==EchoSource.Summon ? Affinity.Stardust : rogue ? Affinity.Empyrean : RelicWeapons.Form(owner.HeldItem);
        void Release(int dir, int pattern, EchoSource source) {
            if (!RoomForShot()) return;
            // Keep the actual class for optional damage types such as Rogue.
            int code = CombatAffinity.Encode(source,nativeType ?? owner.HeldItem.DamageType);
            if (charged) dir*=source==EchoSource.Return?3:2;
            int pose = code * 60 + pattern * 4 + Math.Clamp(p.VisibleLayers, 0, 3);
            int index = Projectile.NewProjectile(owner.GetSource_Misc("ProjectZenith.FractalEcho"),
                point, Vector2.Zero, ModContent.ProjectileType<FractalEcho>(),
                Resonance.EchoDamage(damage, source), 0f, owner.whoAmI, target + 1, dir, pose);
            if ((uint)index >= Main.maxProjectiles)return;
            var echo=Main.projectile[index];
            if (!echo.active || echo.owner!=owner.whoAmI || echo.ModProjectile is not FractalEcho visual) return;
            visual.Family=form;
            visual.Look=(byte)(p.Rank==6 ? ((style%3) switch {0=>6,1=>13,_=>5}) : CelestialArt.Look(p.Rank));
            // tML can leave ai[] zeroed for a non-local owner, including a
            // companion in single player. Initialize before the first AI tick.
            echo.ai[0]=target+1;
            echo.ai[1]=dir;
            echo.ai[2]=pose;
            if(Main.netMode!=NetmodeID.Server) return;
            owner.GetModPlayer<PressureContact>().Launched(target,form);
            NetMessage.SendData(MessageID.SyncProjectile, number:index);
        }
        Release(side, style, kind);
        if (pair) Release(-side, ZenithMotion.Crossing(style), EchoSource.Return);
        p.NextCut = (style + 1) % 15;
    }
}
