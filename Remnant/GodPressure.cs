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
    private uint encounter,recoilBattle;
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
        encounter=0;control=streak=ground=rest=0;releaseAt=0;planned=false;
    }
    public override void OnEnterWorld(){recoilBattle=0;Reset();}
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
        if(releaseAt!=0&&Forced(ZenithGod.Active))StopSteering();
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
        if(a.Terminal||Forced(a)){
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
    // Recovery owns the movement of each participating local player / bot.
    // Plan once per battle. Neither a new equip pass nor a repeated clock
    // packet can restart the push or prolong the wall stun.
    private const int WallStun=16,RampTicks=20;
    private const float OpenPush=720f,Speed=80f;
    private int impactAt,releaseAt,pushAge;
    private bool constrained,planned;
    private Vector2 from,to,step,axis;
    // The attack timer resets at fury. Advance this once per local movement
    // step so a state change or corrected NPC clock cannot cut a flight short.
    private bool Forced(ZenithGod a)=>pushAge<releaseAt&&a!=null&&recoilBattle==a.Battle&&
        (a.Repelling||a.Furious)&&DuelField.Bounded==constrained&&Eligible(a);

    private static float Travel(int ticks){
        if(ticks>=RampTicks)return OpenPush+Speed*(ticks-RampTicks);
        // Blend linear and quadratic speeds. Both reach Speed on step 20.
        // Their sums are 840 and 574 px. Choose the blend whose sum is 720,
        // so open fights keep their 45-tile range and still reach full speed.
        const float linear=Speed*(RampTicks+1)/2;
        const float quadratic=linear*(2*RampTicks+1)/(3*RampTicks);
        const float weight=(linear-OpenPush)/(linear-quadratic);
        float sum=Speed*ticks*(ticks+1)/(2*RampTicks);
        return sum*(1-weight+weight*(2*ticks+1)/(3*RampTicks));
    }

    private bool NearBurst(ZenithGod a){
        var d=Player.Center-a.NPC.Center;
        if(DuelField.Bounded||MathF.Abs(d.X)<=1536&&MathF.Abs(d.Y)<=960)return true;
        if(Main.dedServ||Player.whoAmI!=Main.myPlayer)return false;
        var size=new Vector2(Main.screenWidth,Main.screenHeight);
        var half=size*.5f/Main.GameViewMatrix.Zoom;
        var delta=a.NPC.Center-(Main.screenPosition+size*.5f);
        return MathF.Abs(delta.X)<=half.X+a.NPC.width*.5f&&MathF.Abs(delta.Y)<=half.Y+a.NPC.height*.5f;
    }
    private bool Clear(Vector2 position)=>DuelField.Safe(position,Player.width,Player.height)&&
        (!constrained||DuelField.Fits(position,Player));

    private Vector2 WallPoint(Vector2 direction){
        var box=DuelField.Bounds;
        Vector2 lo=new(box.Left,box.Top),hi=new(box.Right-Player.width,box.Bottom-Player.height);
        var origin=Vector2.Clamp(from,lo,hi);
        static float Hit(float p,float d,float min,float max)=>MathF.Abs(d)<1e-6f?
            float.PositiveInfinity:((d>0?max:min)-p)/d;
        float x=Hit(origin.X,direction.X,lo.X,hi.X),y=Hit(origin.Y,direction.Y,lo.Y,hi.Y);
        var end=Vector2.Clamp(origin+direction*Math.Min(x,y),lo,hi);
        if(x<y)end.X=direction.X>0?hi.X:lo.X;
        else end.Y=direction.Y>0?hi.Y:lo.Y;
        if(Clear(end))return end;
        // A natural cavern may intersect the boundary. Find a clear spot
        // along the struck wall, then back off along the ray if sealed.
        var tangent=x<y?Vector2.UnitY:Vector2.UnitX;
        for(int i=8;i<=256;i+=8){
            if(Clear(end+tangent*i))return end+tangent*i;
            if(Clear(end-tangent*i))return end-tangent*i;
        }
        for(float d=8;d<Math.Min(x,y);d+=8)
            if(Clear(end-direction*d))return end-direction*d;
        return from;
    }
    private void StartRecoil(ZenithGod a){
        recoilBattle=a.Battle;pushAge=releaseAt=0;
        if(!NearBurst(a))return;
        if(Player.mount.Active)Player.mount.Dismount(Player);
        from=Player.position;
        var direction=(Player.Center-a.NPC.Center).SafeNormalize(Vector2.UnitX*(a.Face<0?-1:1));
        constrained=DuelField.Bounded;
        to=constrained?WallPoint(direction):from+direction*OpenPush;
        axis=(to-from).SafeNormalize(Vector2.Zero);
        float distance=constrained?Vector2.Distance(from,to):OpenPush;
        if(!float.IsFinite(distance))return;
        impactAt=0;
        while(impactAt<RampTicks&&Travel(impactAt)<distance)impactAt++;
        if(impactAt==RampTicks)impactAt+=(int)MathF.Ceiling((distance-Travel(RampTicks))/Speed);
        releaseAt=impactAt+(constrained?WallStun:0);
        Mod.Logger.Debug($"[PZ impulse] player={Player.whoAmI} bounded={constrained} frame={a.Time} from={from} to={to} hit={a.Time+impactAt} release={a.Time+releaseAt} ramp={RampTicks}");
    }
    // A shelf of lava or solid tiles may cross the path even when the
    // chosen wall point is clear. Slide along it without banking missed steps.
    private Vector2 WallStep(Vector2 target){
        var here=Player.position;
        if(Clear(target))return target;
        var box=DuelField.Bounds;
        bool side=to.X==box.Left||to.X==box.Right-Player.width;
        var slide=side?new Vector2(target.X,here.Y):new Vector2(here.X,target.Y);
        if(!Clear(slide))return here;
        var end=side?new Vector2(to.X,here.Y):new Vector2(here.X,to.Y);
        if(Clear(end)){
            // Keep the original speed component and arrival time on the
            // unobstructed axis. Stop at the actual contact point.
            to=end;
            if(side){from.Y=here.Y;axis.Y=0;}
            else{from.X=here.X;axis.X=0;}
        }
        return slide;
    }
    private void StopSteering(){
        Player.controlLeft=Player.controlRight=Player.controlUp=Player.controlDown=false;
        Player.controlJump=Player.controlHook=Player.controlMount=false;
        Player.controlUseItem=Player.controlUseTile=false;
    }
    public override bool CanUseItem(Item item)=>releaseAt==0||!Forced(ZenithGod.Active);
    private void Recoil(ZenithGod a){
        if(recoilBattle!=a.Battle&&a.Repelling&&a.Time>=ZenithGod.LaunchTick&&a.Time<ZenithGod.FuryStart&&Eligible(a))
            StartRecoil(a);
        if(!Forced(a))return;
        restore=false;
        StopSteering();
        if(Player.mount.Active)Player.mount.Dismount(Player);
        if(Player.grapCount>0||Player.grappling[0]>=0)Player.RemoveAllGrapplingHooks();
        int left=impactAt-pushAge;
        step=left<=1?to:from+axis*Travel(pushAge+1);
        var offset=step-Player.position;
        if(!constrained&&offset.LengthSquared()>96f*96f){releaseAt=0;Player.velocity=Vector2.Zero;return;}
        if(offset.LengthSquared()>Speed*Speed)step=Player.position+offset.SafeNormalize(Vector2.Zero)*Speed;
        if(constrained){
            if(left==0)to=Player.position;
            step=WallStep(left==0?to:step);
        }else{
            // Never tunnel through terrain or world borders in open combat.
            var delta=step-Player.position;
            int n=(int)MathF.Ceiling(delta.Length()/8);
            for(int i=1;i<=n;i++)if(!Clear(Player.position+delta*((float)i/n))){
                step=Player.position+delta*((i-1f)/n);releaseAt=0;break;
            }
        }
        if(!Clear(step))step=Player.position;
        planned=true;
        Player.fallStart=Player.fallStart2=(int)(Player.position.Y/16);
        // Supply the normal movement pass once. Correct any interference from
        // flight, resistance or platform collision only at the safe endpoint.
        Player.velocity=Vector2.Clamp(step-Player.position,new(-Speed),new(Speed));
        if(left==0)Mod.Logger.Debug($"[PZ impulse] wall player={Player.whoAmI} position={Player.position} hold={WallStun}");
    }
    private void CompleteStep(){
        if(!planned)return;
        planned=false;
        var a=ZenithGod.Active;
        if(!Eligible(a)||a.Battle!=recoilBattle||!(a.Repelling||a.Furious)||DuelField.Bounded!=constrained){
            releaseAt=0;return;
        }
        if(Clear(step))Player.position=step;
        if(++pushAge>=releaseAt)releaseAt=0;
        Player.velocity=Vector2.Zero;
        Player.fallStart=Player.fallStart2=(int)(Player.position.Y/16);
    }
    public override void PreUpdateMovement(){
        var a=ZenithGod.Active;
        if(a==null||!TrialParty.Controls(Player)||
            Player.dead||Player.ghost||!DuelField.Member(Player.whoAmI))return;
        if(a.Move==GodMove.Arrival||DuelField.Closing)return;
        if(a.Terminal||Forced(a)){
            if(a.Move==GodMove.Prism)PrismGuard.Guide(a,Player);
            else Recoil(a);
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
        CompleteStep();
        if(!restore)return;restore=false;
        if(MathF.Abs(Player.velocity.X-scaled.X)<.001f)Player.velocity.X=before.X;
        if(MathF.Abs(Player.velocity.Y-scaled.Y)<.001f)Player.velocity.Y=before.Y;
    }
}