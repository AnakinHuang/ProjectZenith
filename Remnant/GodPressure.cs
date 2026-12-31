using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

public sealed class GodPressure:ModBuff {
    public override string Texture=>"ProjectZenith/Buffs/ZenithPressure";
    public override void SetStaticDefaults(){Main.debuff[Type]=true;Main.buffNoSave[Type]=true;}
}

public sealed partial class ZenithGod {
    private ulong[] last;
    internal void Report(Player p,int dealt,int identity){
        if(!Live||dealt<=0||p.dead||p.ghost||!p.active||!DuelField.Member(p.whoAmI))return;
        if(!TrialParty.Controls(p))return;
        GodShot? style=null;
        if(identity>=0){
            foreach(var q in Main.ActiveProjectiles)if(q.identity==identity&&q.ModProjectile is GodStrike s&&s.Belongs(this)){
                style=s.Style;break;
            }
            if(style==null||style==GodShot.Echo)return;
        }
        p.GetModPlayer<GodMotion>().Receive(this,style);
        if(SoulWorld.Host)Confirm(p,Battle,identity,p.Center);
        else{
            var w=SoulWire.Packet(SoulAction.GodHit);
            w.Write(Battle);w.Write(identity);w.Write(p.Center.X);w.Write(p.Center.Y);w.Send();
        }
    }
    // Host checks the sender, shot, encounter and plausible hit window. Only a
    // bounded position sample crosses the wire, never a damage value or target.
    internal static void Confirm(Player p,uint encounter,int identity,Vector2 point){
        var a=Active;
        if(!SoulWorld.Host||a==null||encounter!=a.Battle||!a.Live||!p.active||p.dead||p.ghost||
           !DuelField.Member(p.whoAmI)||!float.IsFinite(point.LengthSquared())||
           point.Distance(p.Center)>192||!DuelField.Inside(point))return;
        bool lash=false;
        if(identity==-1){
            bool charge=a.Rushing&&a.Time>=a.Warn-4&&a.Time<=a.Warn+a.StrokeTicks+13;
            bool wake=a.MirrorVeil&&a.VeilAge>=2&&a.VeilAge<=StepTicks+10;
            if(!(charge||wake)||point.Distance(a.NPC.Center)>540)return;
        }else{
            bool valid=false;
            foreach(var q in Main.ActiveProjectiles)if(q.identity==identity&&q.ModProjectile is GodStrike s&&s.Belongs(a)){
                valid=s.Confirmable(a,point);lash=s.Style==GodShot.Lash;break;
            }
            if(!valid)return;
        }
        a.last??=new ulong[Main.maxPlayers];
        ulong tick=Main.GameUpdateCount+1;
        if(a.last[p.whoAmI]!=0&&tick-a.last[p.whoAmI]<12)return;
        a.last[p.whoAmI]=tick;
        if(lash&&a.Move==GodMove.Serpent&&a.Time<165&&a.queuedTarget<0)a.queuedTarget=p.whoAmI;
        a.Spawn(GodShot.Echo,point,Vector2.Zero,p.whoAmI);
    }
}

public sealed partial class GodStrike {
    internal bool Confirmable(ZenithGod a,Vector2 point){
        if(Style==GodShot.Echo)return false;
        if(Style==GodShot.Sword)return Age>0&&point.Distance(Projectile.Center)<300;
        if(Style==GodShot.Star)return Age>=8&&point.Distance(Projectile.Center)<300;
        if(Style==GodShot.Well)return Age>=Detonation-5&&Age<=Detonation+22&&point.Distance(Projectile.Center)<Radius+60;
        if(Style==GodShot.Rays&&a.Time<ZenithGod.Gather-5)return false;
        if(Style==GodShot.Edge&&!Bright(a)&&!HasWave(a))return false;
        if(Style==GodShot.Lash&&Age<24||Style==GodShot.Dragon&&Age<TrialDragon.Launch-5)return false;
        var near=Utils.CenteredRectangle(point,new Vector2(340,340));
        foreach(var edge in shape)if(edge.Hit(near))return true;
        return false;
    }
}

public sealed class GodMotion:ModPlayer {
    private int control,streak,ground,rest;
    private uint encounter;
    private Vector2 before,scaled;
    private bool restore;
    // Local debug only. No player names, packets, persistent progress or
    // extra hit tests during normal play. Keep counts through respawns.
    private uint sample;
    private int beams,beamHits,wells,wellHits;
    private long beamDamage,wellDamage;
    internal static bool Measuring=>Main.netMode==NetmodeID.SinglePlayer&&
        ModContent.GetInstance<VortexDisplay>()?.DebugMode==true;
    private void BeginSample(ZenithGod a){
        if(a.Battle==sample)return;
        sample=a.Battle;beams=beamHits=wells=wellHits=0;beamDamage=wellDamage=0;
    }
    internal void Observe(ZenithGod a,GodShot kind,int damage=0){
        if(kind is not (GodShot.Rays or GodShot.Well)||!Measuring)return;
        BeginSample(a);
        if(kind==GodShot.Rays){
            if(damage>0){beamHits++;beamDamage+=damage;}else beams++;
        }else{
            if(damage>0){wellHits++;wellDamage+=damage;}else wells++;
        }
    }
    internal string Review(ZenithGod a){
        BeginSample(a);
        return SoulText("接触帧 / 命中 / 伤害   光束 ","Contact ticks / hits / damage   Beam ")+
            $"{beams}/{beamHits}/{beamDamage}"+SoulText("   坍塌 ","   Collapse ")+$"{wells}/{wellHits}/{wellDamage}";
    }
    internal static int FlightLock(int tier)=>120+Math.Clamp(tier,0,3)*10;
    internal int FlightTicks=>ground;
    internal int Exposure=>streak;
    private void Refill(){Player.wingTime=Player.wingTimeMax;Player.rocketTime=Player.rocketTimeMax;}
    private void Grounded(){
        Player.controlJump=Player.controlMount=false;Player.blockExtraJumps=true;
        Player.jump=0;Player.wingTime=Player.rocketTime=0;
        if(Player.velocity.Y*Player.gravDir<0)Player.velocity.Y=0;
    }
    private int Id=>ModContent.BuffType<GodPressure>();
    internal static float Freedom(int t)=>1-.25f*Math.Clamp(t/360f,0,1);
    private void Reset(){
        if(encounter!=0)Player.ClearBuff(Id);
        if(ground>0&&!Player.dead)Refill();restore=false;
        encounter=0;control=streak=ground=rest=0;
    }
    public override void OnEnterWorld()=>Reset();
    public override void UpdateDead()=>Reset();
    // Resolve only contacts accepted by the hurt pipeline. A ward block
    // reaches OnHitPlayer; dodges and immune frames never reach it.
    private bool Eligible(ZenithGod a)=>a!=null&&a.Live&&a.Move!=GodMove.Arrival&&!a.Curtain&&
        DuelField.Fighting&&DuelField.Member(Player.whoAmI)&&Player.active&&!Player.ghost&&!Player.dead&&TrialParty.Controls(Player);
    private bool Pressured(ZenithGod a)=>encounter!=0&&a!=null&&encounter==a.Battle&&Eligible(a)&&
        Player.HasBuff(Id)&&!Player.buffImmune[Id];
    internal bool Vulnerable(ZenithGod a)=>streak>=360&&Pressured(a);
    internal void Touch(ZenithGod a){
        if(!Eligible(a)||Player.buffImmune[Id])return;
        if(encounter!=a.Battle){Reset();encounter=a.Battle;}
        int slot=Player.FindBuffIndex(Id);
        if(slot<0){streak=0;Player.AddBuff(Id,240);}
        else if(Player.buffTime[slot]<240)Player.buffTime[slot]=240;
    }
    // Keep the original bad-regen mechanism. Use the late, post-modifier
    // regen pass once exposed, never both passes and never a second Hurt.
    internal const int PressureDps=16;
    private void Drain(){
        Player.lifeRegenTime=0;
        Player.lifeRegen=Math.Min(0,Player.lifeRegen)-2*PressureDps;
    }
    public override void UpdateBadLifeRegen(){
        if(streak<360&&Pressured(ZenithGod.Active))Drain();
    }
    public override void NaturalLifeRegen(ref float regen){
        if(!Vulnerable(ZenithGod.Active))return;
        regen=0;Drain();
    }
    internal void Receive(ZenithGod a,GodShot? style){
        if(a.Terminal)return;
        if(control>0||ground>0||a.Quiet||style!=null&&style!=GodShot.Lash)return;
        Vector2 direction=style==null?a.Direction.SafeNormalize(Vector2.UnitX):(a.NPC.Center-Player.Center).SafeNormalize(Vector2.UnitX);
        Vector2 change=direction*(style==null?18:15);
        var dest=DuelField.Clamp(Player.Center+change*8,a.Limits,Player.width/2+32,Player.height/2+32);
        change=(dest-Player.Center)/8;
        if(change.Length()>18)change=change.SafeNormalize(Vector2.Zero)*18;
        Player.GetModPlayer<DuelImpulse>().Launch(a,change);
        control=90;
    }
    private static string SoulText(string zh,string en)=>Terraria.Localization.Language.ActiveCulture.Name.StartsWith("zh")?zh:en;
    public override void SetControls(){
        if(ground>0&&DuelField.Member(Player.whoAmI)&&TrialParty.Controls(Player)&&ZenithGod.Active is {Terminal:false}){Player.controlJump=false;Player.controlMount=false;}
    }
    public override void PostUpdateEquips(){
        if(encounter!=0&&!DuelField.Member(Player.whoAmI)){Reset();return;}
        if(!TrialParty.Controls(Player))return;
        var a=ZenithGod.Active;
        if(!Eligible(a)){Reset();return;}
        if(encounter!=a.Battle){Reset();encounter=a.Battle;}
        if(control>0)control--;
        if(rest>0)rest--;
        bool bearing=Player.HasBuff(Id)&&!Player.buffImmune[Id];
        if(!bearing)streak=0;
        else if(streak<360){
            streak++;
            if(streak==300&&!Main.dedServ)
                CombatText.NewText(Player.Hitbox,new Color(244,201,109),SoulText("威压 · 护甲将破","Pressure · Armor failing"));
            if(streak==360&&!Main.dedServ)
                CombatText.NewText(Player.Hitbox,new Color(255,132,112),SoulText("归一 · 真伤","Convergence · True damage"));
        }
        // The finale cancels movement control only. Damage, expiry and
        // renewal continue to use the same buff and six-second clock.
        if(a.Terminal){
            if(ground>0){ground=0;rest=120;Refill();}
            control=0;
            if(a.Move==GodMove.Prism&&a.Time<=ZenithGod.Gather)Refill();
            return;
        }
        if(ground>0){
            if(--ground==0){rest=120;Refill();}
        }else if(streak>=360&&rest==0&&!a.Quiet&&control==0&&
                 (a.Move!=GodMove.Collapse||a.Time+FlightLock(a.Tier)<240)){
            ground=FlightLock(a.Tier);control=90;
            if(!Main.dedServ)CombatText.NewText(Player.Hitbox,new Color(222,176,255),SoulText("天顶禁飞","Grounded"));
        }
        if(ground>0)Grounded();
    }
    public override void PreUpdateMovement(){
        var a=ZenithGod.Active;
        if(a==null||!TrialParty.Controls(Player)||
            Player.dead||Player.ghost||!DuelField.Member(Player.whoAmI))return;
        if(a.Move==GodMove.Arrival||DuelField.Closing)return;
        if(a.Terminal){
            if(a.Move==GodMove.Prism)PrismGuard.Guide(a,Player);
            return;
        }
        if(ground>0){
            Grounded();
            if(Player.mount.Active)Player.mount.Dismount(Player);
        }
        restore=false;
        if(streak>0&&!Player.GetModPlayer<DuelImpulse>().Moving){
            // Scale displacement once. Recover unblocked velocity after the
            // physics step so high-speed wings keep their own acceleration.
            float f=Freedom(streak);
            before=Player.velocity;
            bool flight=ground==0&&(Player.wingTimeMax>0||Player.rocketTimeMax>0||Player.mount.Active)&&
                (Player.controlJump||Player.controlUp||Player.controlDown||before.Y*Player.gravDir<0);
            scaled=new(before.X*f,flight?before.Y*f:before.Y);
            Player.velocity=scaled;restore=true;
        }
        if(Player.grapCount>0||ground>0||control>0){DuelField.Move(Player);return;}
        Vector2 strongest=Vector2.Zero;
        foreach(var q in Main.ActiveProjectiles)if(q.ModProjectile is GodStrike well&&well.Pull&&well.Belongs(a)){
            Vector2 to=q.Center-Player.Center;
            float d=to.Length();if(d<6||d>=well.Size)continue;
            var v=to/d*(.0475f+.0725f*(1-d/well.Size));
            if(v.LengthSquared()>strongest.LengthSquared())strongest=v;
        }
        var pull=DuelImpulse.Attraction(Player.velocity,strongest,3.5f);
        Player.velocity+=pull;scaled+=pull;before+=pull;
        DuelField.Move(Player);
    }
    public override void PostUpdate(){
        if(!restore)return;restore=false;
        if(MathF.Abs(Player.velocity.X-scaled.X)<.001f)Player.velocity.X=before.X;
        if(MathF.Abs(Player.velocity.Y-scaled.Y)<.001f)Player.velocity.Y=before.Y;
    }
}