using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ProjectZenith.Common.Chapters;

namespace ProjectZenith.Common;

// A31 regular 1.4.4 spawns, zero HP boost. Each column is calibrated separately.
// Rows: classic, expert, expert revenge, expert death, master, master revenge,
// master death, legendary death. VIII never queries VII's live damage floor.
internal static class TrialScale {
    // Killable Supreme brothers have 80 base defense. Sepulcher's hearts
    // gate damage separately. Do not give a destroyable wyrm that gate.
    internal static int DragonDefense(int stage,int baseDefense,int mode)=>
        stage==8&&mode>0?88:Math.Max(1,(int)((3L*baseDefense+2)/5));

    private static readonly int[,] LifeThousands={
        { 230, 390, 565, 750, 1250 },
        { 368, 624, 904, 1200, 2000 },
        { 552, 820, 1160, 1460, 2850 },
        { 552, 920, 1300, 1680, 3180 },
        { 470, 796, 1150, 1530, 2550 },
        { 704, 1020, 1400, 1790, 3600 },
        { 704, 1120, 1560, 2000, 4500 },
        { 940, 1760, 2920, 4650, 7200 }
    };
    private static readonly int[,] Impact={
        { 145, 170, 192, 210, 340 },
        { 280, 330, 380, 420, 650 },
        { 296, 340, 390, 420, 680 },
        { 310, 350, 395, 420, 720 },
        { 430, 500, 570, 630, 980 },
        { 450, 520, 580, 630, 1040 },
        { 470, 530, 590, 630, 1100 },
        { 720, 860, 1000, 1120, 1750 }
    };
    internal static int Row(int d,int m)=>d==0?0:d==3&&m==3?7:(d==1?1:4)+Math.Clamp(m-1,0,2);
    internal static int Column(int r)=>Math.Clamp(r,0,3);
    internal static int Team(int solo,int people)=>(int)((long)solo*(100+52*(Math.Clamp(people,1,12)-1))/100);
    internal static (int hp,int hit,int armor,float dr) Budget(int d,int mode,int r,int people,bool final=false){
        d=Math.Clamp(d,0,3);
        if(final&&mode==0){
            int hp=d switch{0=>460000,1=>660000,2=>910000,_=>1220000};
            return (Team(hp,people),d switch{0=>260,1=>380,2=>535,_=>760},106+7*d,.50f);
        }
        int k=Row(d,mode),c=final?4:Column(r);
        int life=LifeThousands[k,c]*1000,touch=Impact[k,c];
        // Fill non-reference FTW and difficulty-toggle combinations between adjacent budgets.
        if(d==3&&k!=7){
            int ratio=mode==2?65:40;
            life+=(LifeThousands[7,c]*1000-life)*ratio/100;
            touch+=(Impact[7,c]-touch)*ratio/100;
        }else if(d==0&&mode>1){
            life=life*(mode==3?132:118)/100;
            touch=touch*(mode==3?132:118)/100;
        }
        int def=c switch{0=>50,1=>65,2=>88,3=>118,_=>155};
        float dr=c switch{0=>.20f,1=>k==7?.26f:.23f,2=>k==7?.32f:.25f,3=>k==7?.38f:.26f,_=>.50f};
        return (Team(life,people),touch,def,dr);
    }
    // Encounter budgets, not current player stats. SP/MP share the same 60 Hz clock.
    // Mean 60 Hz lap budget. Difficulty changes the extra lap and weapon cadence,
    // never the player's learned turn rate. Standalone VII uses the lunar entry.
    internal const int PrismLap=514;
    internal static int Lap(int stage,int mode,int rank)=>stage switch {
        1=>288,2=>282,3=>270,4=>258,5=>246,6=>234,
        7=>222-12*(mode==0?0:Column(rank)),8=>PrismLap,
        _=>throw new ArgumentOutOfRangeException(nameof(stage))
    };
    // Fixed stage budgets, independent of target armour, damage reduction and maximum health.
    internal static int Lethal(int stage,int d,int mode,int r,int touch) {
        int raw=stage switch{1=>245,2=>350,3=>458,4=>505,5=>565,6=>590,
            7=>mode>0?Column(r) switch {0=>718,1=>786,2=>852,_=>920}:630,
            _=>mode>0?1080:738};
        int lift=d switch{0=>0,1=>3,2=>5,_=>8};
        if(mode!=0)lift+=(stage<=3?1:stage<=6?4:0)+Math.Max(0,mode-1)*2;
        return ((raw*(100+lift)+100)/200)*2;
    }
    internal static int CollapseDamage(int stage,int tier,int mode,int r)
        =>(int)MathF.Round(Lethal(stage,tier,mode,r,0)*(stage switch{4=>.49f,5=>.50f,6=>.51f,7=>.52f,_=>.535f}))*2;
    // Calamity 2.2.4 normal, Expert, Master and FTW Master defDamage samples.
    // Explicit worm references apply only to the actual head and the telegraphed blink.
    private static readonly int[,] Heads={{70,140,210,373},{100,200,300,533},{235,470,705,1253},{300,600,900,1600}};
    internal static int Head(int stage,int d,int mode,int touch){
        if(mode==0)return (int)MathF.Round(touch*(stage switch{5=>.98f,6=>1.06f,7=>1.18f,_=>1.22f}));
        return (5*Heads[Math.Clamp(stage-5,0,3),Math.Clamp(d,0,3)]+2)/4;
    }
    internal static int DragonLife(int stage,int hp,bool late,int mode,int tier){
        // Both dragons use the encounter budget once, after team and health scaling.
        if(stage==8){
            // One directly damageable head. In Calamity use the
            // larger of Sepulcher's head and ten hearts, never their sum.
            // 2.2.4 measured single-player defaults before external scaling.
            if(mode==0)return Math.Max(1,(int)((long)hp*15/100));
            tier=Math.Clamp(tier,0,3);
            int head=mode>=2?345000:300000;
            int hearts=150000*(tier+1);
            int reference=Math.Max(head,hearts)*(tier==0?105:110)/100;
            int standard=Budget(tier,mode,0,1,true).hp;
            return (int)Math.Clamp(((long)hp*reference+standard/2)/standard,1,int.MaxValue);
        }
        int percent=stage switch{5=>9,6=>10,_=>11};
        return Math.Max(1,(int)((long)hp*(late?percent-3:percent)/100));
    }
    internal static string Name(int t)=>t switch{1=>T("龙蒿","Tarragon"),2=>T("宇宙","Cosmilite"),
        3=>T("金源","Auric"),_=>T("月后","Lunar")};
    internal static ushort Collect(int rank,int part)=>rank is >=8 and <=11&&(uint)part<3?
        (ushort)(1<<((rank-8)*4+part)): (ushort)0;
    internal static ushort Find(int type)=>TrialForge.Locate(type,out int rank,out int part)?Collect(rank,part):(ushort)0;
    internal static void Learn(Player p,ushort mask){
        if(mask==0||(mask&~0x7777)!=0||p==null||!p.active||string.IsNullOrEmpty(p.name))return;
        var j=SoulWorld.For(p);
        if((j.FoundArmour&mask)==mask)return;
        j.FoundArmour|=mask;
        if(Main.netMode==Terraria.ID.NetmodeID.MultiplayerClient){
            var w=SoulWire.Packet(SoulAction.FoundArmour);w.Write(j.FoundArmour);w.Send();
        }else if(Main.netMode==Terraria.ID.NetmodeID.Server)SoulWire.Sync(p);
    }
    internal static int Piece(ulong bits,int part){
        for(int r=11;r>=8;r--)if((bits&TrialForge.Bit(r,part))!=0)return Column(r-7);
        return 0;
    }
    internal static int Reached(ulong bits)=>Math.Min(Piece(bits,0),Math.Min(Piece(bits,1),Piece(bits,2)));
    internal static string Progress(Journal j){
        int rank=Reached(j.TrialPieces);
        if(rank==3)return T("已达金源 · 魔影装备不再升档","Auric reached · final gear keeps this tier");
        string missing="";int count=3;
        for(int i=0;i<3;i++)if(Piece(j.TrialPieces,i)<=rank){
            if(missing.Length!=0)missing+="/";
            missing+=i==0?T("盔","helm"):i==1?T("甲","plate"):T("胫","legs");count--;
        }
        return T("下一档 · ","Next · ")+Name(rank+1)+"  "+count+"/3  ·  "+T("缺 ","need ")+missing;
    }
    // Boss contact outliers (worm heads, environmental bodies, daytime Empress
    // one-shot overrides) are not budgets for regular casts. Contact uses defDamage.
    internal static bool Regular(int id,NPC n){
        if(n==null||n.defDefense>=500||n.lifeMax<=1||n.realLife>=0||
            n.ModNPC is TrialAvatar or ZenithGod||id is NPCID.TheDestroyer or NPCID.EaterofWorldsHead or
            NPCID.EaterofWorldsBody or NPCID.EaterofWorldsTail)return false;
        return n.ModNPC?.Name is not ("DesertScourgeHead" or "AstrumDeusHead" or "AquaticScourgeHead" or "DevourerofGodsHead" or "StormWeaverHead" or "ThanatosHead" or "PrimordialWyrmHead");
    }
}