using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

public sealed partial class TrialBlade {
    private int stops,returns;
    private bool[] scored;
    internal int Stopped=>stops;
    internal int Returned=>returns;

    // Only reflected bolts have a budget. Unregistered AI, fragments, payloads
    // and the player's damage values are never copied to an enemy projectile.
    private void Parry(TrialAvatar owner,int age){
        int tier=owner.Tier;
        var cfg=owner.Tactics;
        bool close=TrialShot.Counter(Projectile)&&age<=6;
        if(!close&&!TrialImpact.Hits(Style,owner.Stage,age))return;
        var at=Projectile.Center;
        int side=Projectile.velocity.X<0?-1:1;
        Span<Vector2> points=stackalloc Vector2[3],directions=stackalloc Vector2[3];
        int count=0;
        List<Projectile> packet=null;
        foreach(var q in Main.ActiveProjectiles){
            if(!BladeContact.Candidate(q))continue;
            if(BladeContact.Controller(q)){
                if(close)BladeContact.Probe(q,at-Vector2.UnitY*62,at+Vector2.UnitY*62,38);
                else{
                    float r=TrialImpact.Reach(owner.Stage,age),arc=TrialImpact.Opening(TrialImpact.Depth(r));
                    var from=TrialImpact.Point(at,side,r,TrialImpact.Axis(0,arc));
                    for(int k=1;k<=TrialImpact.Sectors;k++){
                        var to=TrialImpact.Point(at,side,r,TrialImpact.Axis(k,arc));
                        var a=from;var b=to;
                        if(TrialImpact.Clip(ref a,ref b)&&BladeContact.Probe(q,a,b,16))break;
                        from=to;
                    }
                }
                continue;
            }
            if(!SoulWorld.Host||!DuelField.Inside(q.Center))continue;
            Vector2 relative=q.Center-at,delta=q.velocity*(q.extraUpdates+1);
            
            // The opening parry occupies only the luminous guard at the hilt.
            // Regular casts must wait for actual contact with the advancing rim.
            if(close){
                float f=Math.Clamp(-Vector2.Dot(relative,delta)/Math.Max(.001f,delta.LengthSquared()),0,1);
                if((relative+delta*f).Length()>66+Math.Min(16,q.width*.5f))continue;
            }else if(!TrialImpact.Crosses(owner.Stage,age,at,side,q.Center,delta,q.Size*.5f))continue;
            if(returns<cfg.Bounces){
                points[count]=q.Center;directions[count++]=(-delta).SafeNormalize(Vector2.UnitX*side);
                returns++;
            }
            if(Main.netMode==NetmodeID.Server)(packet??=new()).Add(q);
            q.active=false;
            stops++;
        }
        // Send identities before spawning anything that might reuse a slot.
        if(packet!=null)SoulWire.Dispel(packet);
        for(int i=0;i<count;i++){
            int code=TrialShot.WithFace(TrialShot.Return,owner.Stage,TrialShot.SourceFace(Projectile,owner));
            Projectile.NewProjectile(Projectile.GetSource_FromAI(),points[i],directions[i]*(8+tier),
                Type,owner.ShotDamage(.18f,true),0,Main.myPlayer,owner.NPC.whoAmI,12+3*i,code);
        }
    }
}

