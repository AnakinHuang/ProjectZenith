using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ProjectZenith.Common;

// Facing is cosmetic. Combat still permits practice targets for testing.
public sealed class ApparitionFocus
{
    public const float WatchRange = 500f;
    private int index = -1, species, side, hold, scan;
    private bool watching;
    public int Side { get; private set; }
    public Vector2? Point { get; private set; }

    // Use the Guardian's chaseability test, not a name or contact damage
    // heuristic. Modded targets (including QoT) declare their own allegiance.
    internal static bool Hostile(Player p,NPC n)
    {
        if (n==null || n.life<=0 || n.type<=0 || n.type==NPCID.TargetDummy ||
            !DuelField.MayAttack(p,n) || !n.CanBeChasedBy(p) || n.townNPC) return false;
        int t=n.type;
        if (NPCID.Sets.CountsAsCritter[t] || NPCID.Sets.TownCritter[t] ||
            NPCID.Sets.ActsLikeTownNPC[t] || NPCID.Sets.TakesDamageFromHostilesWithoutBeingFriendly[t]) return false;
        return p.npcTypeNoAggro is not { } safe || t>=safe.Length || !safe[t];
    }

    private static bool Valid(Player p,int id) =>
        (uint)id < Main.maxNPCs && Hostile(p,Main.npc[id]) &&
        (Main.npc[id].DistanceSQ(p.Center) <= ZenithStrike.DetectionRange*ZenithStrike.DetectionRange ||
         Empyrean.Weapon(p.HeldItem) && Empyrean.Valid(p,id,Math.Max(Empyrean.Near,Empyrean.Far)));
    private bool Live(Player p) => Valid(p,index) && Main.npc[index].type==species &&
        (!watching || Main.npc[index].DistanceSQ(p.Center)<WatchRange*WatchRange);

    public void Reset()
    {
        index=-1; Side=side=hold=scan=0; Point=null; watching=false;
    }

    public void Observe(Player p,NPC target,bool selected=false)
    {
        if (target==null || !Valid(p,target.whoAmI) || Main.npc[target.whoAmI]!=target) return;
        if (!selected && hold>0 && target.whoAmI!=index && Live(p)) return;
        if (watching || target.whoAmI!=index || target.type!=species || selected) hold=selected?30:12;
        watching=false;
        index=target.whoAmI;
        species=target.type;
        UpdateSide(p);
    }

    private void UpdateSide(Player p)
    {
        int manual=p.MinionAttackTargetNPC;
        int focus=Valid(p,manual) ? manual : index;
        if (focus<0) { Side=side=0; Point=null; return; }
        Vector2 at=Main.npc[focus].Center;
        float dx=at.X-p.Center.X;
        if (!float.IsFinite(dx)) { Reset(); return; }
        if (Math.Abs(dx)>6 || side==0) side=dx==0?p.direction:Math.Sign(dx);
        Side=side;
        Point=at;
    }

    // Same center and search radius as the Stardust Guardian. A manual
    // minion mark or active combat takes precedence over a passive glance.
    private void LookAround(Player p)
    {
        float limit=WatchRange*WatchRange;
        int nearest=-1;
        for (int i=0;i<Main.maxNPCs;i++) {
            NPC n=Main.npc[i];
            if (n==null || !n.active) continue;
            float d=n.DistanceSQ(p.Center);
            if (!(d<limit) || !Hostile(p,n)) continue;
            nearest=i;
            limit=d;
        }
        if (nearest<0) return;
        // Keep the old side on near-ties to avoid flickering between packs.
        if (index>=0 && index!=nearest && Main.npc[index].DistanceSQ(p.Center)<=limit*1.1f) return;
        index=nearest;
        species=Main.npc[index].type;
        watching=true;
    }

    public void Tick(Player p,bool equipped)
    {
        if (!equipped || !p.active || p.dead) { Reset(); return; }
        if (hold>0) hold--;
        if (scan>0) scan--;
        if (index>=0 && !Live(p)) { index=-1; hold=0; watching=false; scan=0; }
        if (!Main.dedServ && (watching || index<0) && scan==0 && !Valid(p,p.MinionAttackTargetNPC)) {
            LookAround(p);
            scan=12;
        }
        UpdateSide(p);
    }
}
