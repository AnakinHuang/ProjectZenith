using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public partial class TrialAvatar {
    internal int SuitRank=>RankOf(Stage,mode,refinement);
    internal int Capacity=>Ascent.Shields(SuitRank);
    internal bool CanEvade=>SuitRank>=5;
    internal bool Evading=>veil>0;
    internal int Blocks=>plates;
    internal bool Fourth=>fourth;
    internal int Deflect=>flash;
    internal int ShieldPct=>plates==0?0:plates>=3?Ascent.At(SuitRank).WardHigh:Ascent.At(SuitRank).WardLow;
    private byte plates,flash,veil;
    private short fill;
    private int rest;
    private bool fourth;
    private int founder=-1;
    private Vector2 sidestep;
    private void Arm(Player p){
        founder=p.whoAmI;plates=(byte)Capacity;fourth=CanEvade;
        flash=veil=0;fill=0;rest=0;
    }
    private void WriteGuard(BinaryWriter writer){
        writer.Write(plates);writer.Write(fourth);writer.Write(flash);writer.Write(veil);
        writer.Write(fill);writer.Write(rest);writer.Write(sidestep.X);writer.Write(sidestep.Y);
    }
    private void ReadGuard(BinaryReader reader){
        plates=reader.ReadByte();fourth=reader.ReadBoolean();flash=reader.ReadByte();veil=reader.ReadByte();
        fill=reader.ReadInt16();rest=reader.ReadInt32();sidestep=new(reader.ReadSingle(),reader.ReadSingle());
        if(Evading){NPC.dontTakeDamage=true;NPC.damage=0;}
    }
    private void Protect(ref NPC.HitModifiers hit){
        if(Clock<78||InRite||Recovering||Evading)return;
        if(fourth){
            // HitInfo has a hard one-damage floor. Refund the committed point
            // before CheckDead. Predictions and tooltip reads never spend it.
            hit.SetMaxDamage(1);hit.HideCombatText();return;
        }
        if(plates>0)hit.FinalDamage*=(100-ShieldPct)*.01f;
    }
    public override void HitEffect(NPC.HitInfo hit){
        ConfirmStrike(hit);
        if(Clock<78||hit.Damage<=0||hit.InstantKill||InRite||Recovering||NPC.immortal)return;
        if(fourth||Evading){
            if(hit.Damage==1)NPC.life=Math.Min(NPC.lifeMax,NPC.life+1);
            if(Evading||!SoulWorld.Host)return;
            ResetStep();
            fourth=false;fill=0;rest=60*Ascent.At(SuitRank).DodgeSeconds;
            veil=30;NPC.damage=0;NPC.dontTakeDamage=true;
            var forward=(focus-NPC.Center).SafeNormalize(Vector2.UnitX);
            sidestep=forward.RotatedBy((Cycle%2==0?1:-1)*MathHelper.PiOver2);
            NPC.velocity=Vector2.Zero;NPC.netUpdate=true;
            return;
        }
        if(!SoulWorld.Host||flash>0||plates==0)return;
        if(plates==3)fill=0;
        plates--;flash=12;NPC.netUpdate=true;
    }
    internal bool GuardClock(){
        if(flash>0)flash--;
        if(rest>0)rest--;
        if(veil>0){
            veil--;
            NPC.dontTakeDamage=veil>0;NPC.damage=0;
            NPC.velocity=sidestep*(5.6f*MathF.Sin(MathF.PI*veil/30f));
            if(veil==0){
                // Never resume an old dash at a different origin.
                // The first shield can fire during the very first tell.
                // Replay an unreleased opener or charge from a fresh mark.
                bool retry=Tick<Warn&&(Cycle==0||Charges);
                NPC.ai[1]=77+(Cycle+(retry?0:1))*Span;
                NPC.netUpdate=true;
            }
            return true;
        }
        if(Clock<78||fourth||plates==Capacity&&!CanEvade)return false;
        int period=Ascent.At(SuitRank).WardTicks;
        if(fill<period)fill++;
        if(fill<period||!SoulWorld.Host)return false;
        if(plates<Capacity)plates++;
        else if(rest<=0)fourth=true;
        else return false;
        fill=0;NPC.netUpdate=true;
        return false;
    }
    // This is a single pulse, never a continuing projectile filter. Pets,
    // controllers, hooks, minions and players unrelated to the trial survive.
    internal static bool Transient(Projectile q){
        if(!q.active||!q.friendly||q.hostile||q.damage<=0||q.npcProj||q.trap||
           q.minion||q.sentry||q.bobber||q.aiStyle==ProjAIStyleID.Hook||
           (uint)q.owner>=Main.maxPlayers||q.type<=0||q.type>=ProjectileLoader.ProjectileCount||
           Main.projPet[q.type]||ProjectileID.Sets.LightPet[q.type])return false;
        return Main.player[q.owner].heldProj!=q.whoAmI;
    }
    internal bool InFight(Projectile q){
        if(!Transient(q)||q.Distance(NPC.Center)>2400f)return false;
        var p=Main.player[q.owner];
        return p.active&&DuelField.Allows(q.owner)&&(q.owner==founder||NPC.playerInteraction[q.owner]||TrialFight.Names.Contains(p.name));
    }
    internal void Dispel(){
        if(!SoulWorld.Host)return;
        List<Projectile> cleared=null;
        foreach(var q in Main.ActiveProjectiles){
            if(!InFight(q))continue;
            if(Main.netMode==NetmodeID.Server)(cleared??=new()).Add(q);
            // Deliberately retire without OnKill: an explosive or splitting
            // missile must not create replacement shots inside the ceremony.
            q.active=false;
        }
        if(cleared!=null)SoulWire.Dispel(cleared);
    }
}
