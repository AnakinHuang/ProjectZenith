using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace ProjectZenith.Common;

// A release only spawns hostile trial projectiles. No player equipment code,
// friendly minions, loot or world-changing effects are run on behalf of an NPC.
internal enum TrialMove : byte { Signature, Solar, Mirror, Nebula, Lash, Lock, Vortex }
internal static class TrialShot {
    internal const int Echo=6, Reflection=7, Left=8, Right=9, Flare=10, Rift=11,
        Whip=12, Spell=14, Prism=15;
    internal static int Age(Projectile p)=>Math.Max(0,145-p.timeLeft);
    internal static bool IsSpell(int code)=>code is Spell or Prism;
    // Keep the source form in the synchronised projectile style instead of
    // reading the boss's current move after a dodge or the next wind-up.
    internal static int EchoStyle(TrialMove move)=>move==TrialMove.Signature?Echo:Prism+(int)move;
    internal static bool IsEcho(int code)=>code==Echo||code>Prism&&code<=Prism+(int)TrialMove.Vortex;
    internal static TrialMove EchoForm(int code)=>code==Echo?TrialMove.Signature:(TrialMove)(code-Prism);
    // Low five bits hold the move, then face/counter flags. The upper bits
    // freeze the selected weapon at launch, including for late joiners.
    internal const int Well=22,DrawCut=23,Return=24,NightFlag=32,CounterFlag=64;
    internal static bool Stationary(int type)=>type is Well or DrawCut;
    internal static bool Seed(int type,int rank)=>(type is Left or Right)&&Ascent.Well(rank)>0;
    internal static int WithFace(int kind,int stage,int face)=>stage==5&&face==6?kind|NightFlag:kind;
    internal const int WeaponShift=7;
    // Weapon IDs 11 and 12 belong to the Zenith pair. VI uses the next
    // three values in order, independently of its current attack pattern.
    internal const int Terra=13,TrueNight=14,TrueLight=15;
    internal static int Kind(Projectile p)=>(int)p.ai[2]&31;
    internal static int Weapon(Projectile p)=>(int)p.ai[2]>>WeaponShift;
    // Signature blades, Solar pairs and Vortex trios share the actor's
    // two-pixel grid. The damage rectangle and launch flags are independent.
    internal static bool Sampled(Projectile p,TrialAvatar a){
        int s=Kind(p);
        return s is >=0 and <=5 or Whip or Reflection or Left or Right or Flare or Rift||IsSpell(s)||IsEcho(s);
    }
    internal static bool Counter(Projectile p)=>((int)p.ai[2]&CounterFlag)!=0;
    internal static int SourceFace(Projectile p,TrialAvatar a)=>
        a.Stage==5?(((int)p.ai[2]&NightFlag)!=0?6:5):a.Face;
    internal const int Links=18;
    // The very same curve is used for the whip links and their hit tests.
    internal static Vector2 Cord(Vector2 hand,Vector2 dir,float reach,int age,int link){
        float u=link/(float)Links;
        float t=Math.Clamp(age/28f,0,1);
        float extension=Sin(t*PI);
        float r=reach*(.10f+.90f*extension);
        float arc=Cos(PI*t)*1.14f*Sin(u*PI*.8f);
        return hand + dir.RotatedBy(arc*(dir.X<0?-1:1))*(u*r);
    }
    internal static float Length(int rank)=>TrialSize.Growth*Math.Min(414,254+rank*23);
    internal static Vector2 Anchor(TrialAvatar a,Vector2 direction)=>a.NPC.Center+new Vector2(direction.X<0?-25:25,10)*TrialSize.Growth;
    internal const float BaseBlind=76, Blind=BaseBlind*TrialSize.FixedGrowth, Reach=8192, PrismScale=6;
    internal const int Charge=21, Live=12, Fade=6;
    // Non-channelled rites I-VI use moving spells. Let their slowest
    // launch cross the open-field engagement range before retiring.
    internal static int FlightTicks=>DuelField.Bounded?108:128;
    internal static float LaunchSpeed(int stage)=>(stage switch{1=>10,2=>8,3=>16,4=>13,5=>15,_=>13});
    internal static int Delay(int stage)=>stage is 2 or 3?3:2;
    internal static float SpellSize(int stage,int age){
        float size=stage switch{1=>16,2=>37,3=>48,4=>23,5=>21,_=>41};
        // Leave the hand clear. Grow only after the shot leaves the muzzle.
        float gain=stage switch{1=>3,2=>3.25f,3=>3.5f,4=>3.75f,5=>4,_=>4.5f};
        float t=Math.Clamp((age-Delay(stage))/11f,0,1);
        return size*TrialSize.FixedGrowth*MathHelper.Lerp(.8f,gain,t*t*(3-2*t));
    }
    internal static Vector2 Muzzle(Vector2 center,Vector2 direction)=>center+direction*Blind;
    // One pulse, two opposing half-lines. Each end clips to its own wall.
    internal static bool BeamHit(Rectangle box,Vector2 center,Vector2 direction){
        if(DuelField.Bounded&&!DuelField.Bounds.Intersects(box))return false;
        float span=PrismSpan(center,direction),dist=0;
        var start=Muzzle(center,direction);
        return span>0&&Collision.CheckAABBvLineCollision(box.TopLeft(),box.Size(),
            start,start+direction*span,13*PrismScale,ref dist);
    }
    internal static float PrismSpan(Vector2 center,Vector2 direction)=>
        Max(0,DuelField.Limit(center,direction,Reach)-Blind);
}

public partial class TrialAvatar {
    // A normal cycle is always the opener. Secondary forms never replace the
    // native pattern on its own turn. All peers derive the same choice.
    private const TrialMove N=TrialMove.Signature,S=TrialMove.Solar,L=TrialMove.Lash,
        M=TrialMove.Mirror,V=TrialMove.Vortex,E=TrialMove.Lock;
    private static readonly TrialMove[][] Measures=[
        [], [N], [N,S,E,N,L], [N,M,S,N,E,L], [N,V,M,N,E,L,N,S],
        [N,V,M,N,L,E,N,S], [N,V,L,N,M,E,N,S], [N,L,N,V,N,M,N,E,N,S]
    ];
    internal static TrialMove Select(int stage,int cycle){
        var forms=Measures[stage];
        return forms[cycle%forms.Length];
    }
    internal TrialMove Move=>InRite?TrialMove.Nebula:Select(Stage,Cycle);
    internal bool Signature=>Move==N;
    internal bool HasEcho=>Stage>=3&&(Signature||Move==S||Stage>=4);
    internal int Form=>Countering?1:Move==V?2:(int)Move;
    internal int SuitTile=>Form==0?Face:96+(Form-1)*9+Face;
    internal static Vector2 Lens(Vector2 center,int sign)=>center+new Vector2(102*sign,-52)*TrialSize.Growth;
    internal bool InRite=>ritual>0&&ritual<=RiteEnd;
    internal bool Recovering=>ritual>RiteEnd;
    internal bool Spent=>ritual<0;
    internal int RiteFrame=>ritual;
    internal const int Gather=96,Recovery=64;
    internal const int RedTick=26,BlueTick=65;
    internal int ChargeCap=>Ascent.Amp(Stage);
    // Keep the charge ladder independent of the new sweep speeds so
    // all four Zenith pips still light before the last burst.
    internal int Lap=>TrialScale.Lap(Stage,mode,refinement);
    internal static int SweepTurns(int stage,bool extra)=>(stage switch{1=>1,<=4=>2,_=>3})+(extra?1:0);
    internal int Turns=>SweepTurns(Stage,extraSpin);
    private int ChargeSteps=>ChargeCap+(extraSpin?2:1);
    internal int Charge=>Math.Min(ChargeCap,SweepIndex(ritual-Gather,Sweep,ChargeSteps));
    private bool extraSpin;
    private byte potions;
    internal int Bottles=>potions;
    internal int Reserve=>Math.Max(1,NPC.lifeMax/5);
    internal int Mana{get;private set;}
    private void Drink(){
        if(ritual==RedTick&&(potions&1)==0){
            potions|=1;
            int life=Math.Min(Reserve,NPC.lifeMax-NPC.life);
            if(SoulWorld.Host){
                NPC.life+=life;NPC.netUpdate=true;
            }
            if(!Main.dedServ&&life>0)NPC.HealEffect(life,false);
        }
        if(ritual==BlueTick&&(potions&2)==0){
            potions|=2;Mana=Reserve;NPC.netUpdate=true;
            if(!Main.dedServ)CombatText.NewText(NPC.Hitbox,Color.DeepSkyBlue,"+"+Mana);
        }
        if(!Main.dedServ&&(ritual==RedTick||ritual==BlueTick))
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Item3 with { Volume=.6f },NPC.Center);
    }
    internal int Sweep=>Lap*Turns;
    internal int RiteEnd=>Gather+Sweep;
    internal static double PulseSlots(int stage,int lap,int difficulty)=>stage==7?(double)lap/TrialShot.Live:
        (int)Round(lap/(stage switch{1=>3.85f,2=>4.4f,3=>4.1f,4=>3.95f,5=>4.25f,_=>4.6f}-.12f*difficulty));
    // A lap of VII ends halfway through a pulse. Never restart or round the
    // 12-tick train at a lap boundary. The last partial pulse pays its share.
    internal int Pulses=>Stage==7?(Sweep+TrialShot.Live-1)/TrialShot.Live:
        Turns*(int)PulseSlots(Stage,Lap,Tier);
    // Angle fraction = (110x + x^2 + 14x^4) / 125. Over 288 ticks per
    // turn in the old profile this gave 66 deg/s at entry, 75 mean, 100.8 at
    // the end. One continuous acceleration across all laps. Use integer
    // thresholds for pulse counts, including the very last mana payment.
    private static long SweepUnits(int elapsed,int duration){
        long t=Math.Clamp(elapsed,0,duration),d=duration;
        return t*((110*d+t)*d*d+14*t*t*t);
    }
    private static long SweepTotal(long d)=>125L*d*d*d*d;
    internal static int SweepIndex(int elapsed,int duration,int count)=>
        (int)(SweepUnits(elapsed,duration)*count/SweepTotal(duration));
    internal static float SweepAngle(int elapsed,int duration,int count)=>
        (float)((double)SweepUnits(elapsed,duration)*count/SweepTotal(duration));
    internal float Turn=>SweepAngle(ritual-Gather,Sweep,Turns);
    internal float Bearing=>entryAngle+Turn*MathHelper.TwoPi;
    internal int FirstSide=>Cos(entryAngle)<0?-1:1;
    internal Vector2 CastDir=>Vector2.UnitX.RotatedBy(Bearing);
    internal static int SpellType(int stage)=>stage switch{
        1=>ItemID.DiamondStaff,2=>ItemID.DemonScythe,3=>ItemID.SkyFracture,
        4=>ItemID.RainbowRod,5=>ItemID.Razorpine,6=>ItemID.RazorbladeTyphoon,_=>ItemID.LastPrism};
    private bool showedStart,showedEnd;
    private void Cue(bool entering){
        if(Main.dedServ||(entering?showedStart:showedEnd))return;
        if(entering)showedStart=true;else showedEnd=true;
        if(Main.LocalPlayer.Distance(NPC.Center)>1700)return;
        Color c=entering?new Color(246,161,255):new Color(121,243,222);
        CombatText.NewText(NPC.Hitbox,c,entering?
            Chapters.T("星云 · ","Nebula · ")+Lang.GetItemNameValue(SpellType(Stage)):
            Chapters.T("星云消散","Nebula fades"));
        Terraria.Audio.SoundEngine.PlaySound((entering?SoundID.Item29:SoundID.Shatter) with {Volume=.45f},NPC.Center);
    }
    private short ritual;
    private float entryAngle;
    private void WriteRite(BinaryWriter w){w.Write(ritual);w.Write(entryAngle);w.Write(extraSpin);w.Write(potions);w.Write(Mana);WriteGuard(w);}
    private void ReadRite(BinaryReader r){
        ritual=r.ReadInt16();entryAngle=r.ReadSingle();extraSpin=r.ReadBoolean();potions=r.ReadByte();Mana=r.ReadInt32();
        NPC.dontTakeDamage=InRite||Clock<78;
        if(InRite||Recovering)NPC.damage=0;
        ReadGuard(r);
    }
    private void ClearAttacks(bool finishWave=false){
        if(!SoulWorld.Host)return;
        foreach(var q in Main.ActiveProjectiles)
            if(q.ModProjectile is TrialBlade blade&&(int)q.ai[0]==NPC.whoAmI&&
                (!finishWave||TrialShot.Kind(q)!=TrialShot.Spell))blade.Retire();
    }
    private void BeginRite(){
        DismissDragon();
        ritual=1;NPC.dontTakeDamage=true;NPC.damage=0;NPC.velocity*=.14f;
        NPC.life=Math.Max(1,NPC.life);
        entryAngle=(focus-NPC.Center).SafeNormalize(Vector2.UnitX).ToRotation()+PI*.32f;
        protection=default;carry=veil=flash=0;ResetStep();ClearAttacks();Dispel();NPC.netUpdate=true;
    }
    // Direct lethal hits and DoT also pass this guard. CheckDead can run on
    // several peers during a single hit. The host sends the canonical clock.
    public override bool CheckDead(){
        if(Spent||Recovering)return !LastChance();
        if(ritual==0)BeginRite();
        NPC.life=Math.Max(1,NPC.life);
        return false;
    }
    private bool AdvanceRite(Player p){
        if(ritual<0)return false;
        if(ritual==0){
            if(!SoulWorld.Host||Clock<78||NPC.life>NPC.lifeMax/10)return false;
            focus=p.Center;BeginRite();
        }else ritual++;
        NPC.damage=0;
        if(ritual>RiteEnd){
            Cue(false);
            if(ritual==RiteEnd+1){
                // Leave only already launched bolts in flight. No new shots,
                // no lingering ray, no extension to invulnerability.
                ClearAttacks(true);NPC.netUpdate=true;
            }
            NPC.dontTakeDamage=false;NPC.velocity*=.83f;
            if(ritual>RiteEnd+Recovery){
                ritual=-1;
                NPC.ai[1]=77+(Cycle+1)*Span;
                NPC.netUpdate=true;
            }
            return true;
        }
        Drink();Cue(true);
        NPC.dontTakeDamage=true;
        if(ritual>=Gather-12)NPC.velocity=Vector2.Zero;
        else NPC.velocity*=.78f;
        if(AuricEntry&&DuelField.Bounded){
            // Even the smallest frame has a clear orbit at the chosen hub.
            // Ease off a rail, settle before the inner ring hardens and lock
            // both muzzles in place before the first aiming cue.
            const int settle=Gather-TrialShot.Charge-9;
            var hub=DuelField.Centre.ToVector2()*16;
            NPC.velocity=Vector2.Zero;
            if(ritual>=settle)NPC.Center=hub;
            else{
                float start=MathHelper.SmoothStep(0,1,(ritual-1f)/settle);
                float next=MathHelper.SmoothStep(0,1,ritual/(float)settle);
                NPC.Center=Vector2.Lerp(NPC.Center,hub,(next-start)/(1-start));
            }
        }else if(ritual<Gather-14){
            float distance=NPC.Distance(p.Center);
            if(distance>370f||distance<125f)
                Steer(p.Center+new Vector2(NPC.Center.X<p.Center.X?-235:235,-72),15,true);
        }
        if(ritual==Gather-(Stage==7?TrialShot.Charge:14)){
            if(AuricEntry&&SoulWorld.Host)
                Mod.Logger.Debug($"[PZ auric] lock walls={DuelField.Bounded} span={DuelField.Radius} offset={NPC.Distance(DuelField.Bounds.Center.ToVector2()):F1} members={DuelField.Count}");
            entryAngle=(p.Center-NPC.Center).SafeNormalize(Vector2.UnitX).ToRotation()+PI*.32f;
            NPC.netUpdate=true;
        }
        // A pair has no privileged side. Turning the body at each vertical
        // crossing would mirror the helmet twice every revolution.
        if(ritual<Gather-14)NPC.direction=NPC.spriteDirection=focus.X<NPC.Center.X?-1:1;
        else if(Stage!=7)NPC.direction=NPC.spriteDirection=CastDir.X>=0?1:-1;
        int t=ritual-Gather+(Stage==7?TrialShot.Charge:0);
        // A continuous holdout has fixed real-time hit windows. Other
        // weapons release at evenly spaced angles on the accelerating arc.
        int Beat(int at)=>Stage==7?at/TrialShot.Live:SweepIndex(at,Sweep,Pulses);
        if(t>=0&&t<Sweep&&(t==0||Beat(t)!=Beat(t-1))){
            int beat=Beat(t);
            int cost=(int)((long)Reserve*(beat+1)/Pulses-(long)Reserve*beat/Pulses);
            if(Mana<cost||(potions&2)==0)return true;
            Mana-=cost;
            if(SoulWorld.Host)CastMagic(beat);
            if(!Main.dedServ&&(Stage==7||beat%6==0))Terraria.Audio.SoundEngine.PlaySound(SoundID.Item20 with {Volume=.28f,Pitch=-.24f+.48f*Turn/Turns, MaxInstances=2},NPC.Center);
        }
        if(t==0||t>0&&(SweepIndex(t,Sweep,Turns)!=SweepIndex(t-1,Sweep,Turns)||
                SweepIndex(t,Sweep,ChargeSteps)!=SweepIndex(t-1,Sweep,ChargeSteps)))NPC.netUpdate=true;
        return true;
    }
    internal Vector2 Wand=>Stage==7?TrialShot.Muzzle(NPC.Center,CastDir):
        NPC.Center+(new Vector2(0,5)+CastDir*68)*TrialSize.FixedGrowth;
    private void CastMagic(int beat){
        Vector2 d=CastDir;
        if(Stage==7){
            Fire(NPC.Center,d,TrialShot.Prism,TrialShot.Charge,1);
            return;
        }
        var muzzle=Wand;
        float speed=TrialShot.LaunchSpeed(Stage)+.42f*Charge;
        int n=Stage==5?3:Stage==3&&beat%2==1?2:1;
        for(int j=0;j<n;j++)Fire(muzzle,d.RotatedBy((j-(n-1)*.5f)*.145f),TrialShot.Spell,TrialShot.Delay(Stage),speed);
    }
    private void Release(Vector2 dir){
        // Ghost emerges from this suit on the actual attack frame. The echo
        // commits to the same aim point and never follows a dodging player.
        if(HasEcho)Fire(NPC.Center,dir,TrialShot.EchoStyle(Move),22,12+Stage*.68f);
        ReleaseNova();
        switch(Move){
            case N:Pattern(Skill,dir);break;
            case S:
                for(int side=-1;side<=1;side+=2)
                    Fire(NPC.Center,dir.RotatedBy(side*.46f),TrialShot.Flare,8,8);
                break;
            case V:
                for(int j=0;j<3;j++){
                    var node=NPC.Center+dir*(j*82);
                    Fire(node,dir.RotatedBy((j-1)*.22f),TrialShot.Rift,25+6*j,12);
                }
                break;
            case M:
                Fire(NPC.Center,dir,TrialShot.Reflection,0,13);
                for(int side=-1;side<=1;side+=2){
                    var muzzle=Lens(NPC.Center,side);
                    Fire(muzzle,(focus-muzzle).SafeNormalize(dir),TrialShot.Reflection,12,12);
                }
                break;
            case E:
                for(int side=-1;side<=1;side+=2)
                    Fire(NPC.Center,dir.RotatedBy(side*.72f),side<0?TrialShot.Left:TrialShot.Right,Graded&&refinement>=2&&side>0?30:6,9);
                break;
            case L:
                Fire(TrialShot.Anchor(this,dir),dir,TrialShot.Whip,0,1);
                break;
        }
    }
}

