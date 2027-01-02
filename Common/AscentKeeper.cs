using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.GameContent.Bestiary;

namespace ProjectZenith.Common;

// Keep the original town NPC identity, room assignment and player housing.
[AutoloadHead]
public sealed partial class AscentKeeper : ModNPC
{
    public override void SetStaticDefaults(){
        RemnantWard.Innate(Type);
        Main.npcFrameCount[Type]=Frames;
        NPCID.Sets.ExtraFramesCount[Type]=9;
        NPCID.Sets.AttackFrameCount[Type]=4;
        NPCID.Sets.DangerDetectRange[Type]=480;
        NPCID.Sets.AttackType[Type]=0;
        NPCID.Sets.AttackTime[Type]=30;
        NPCID.Sets.AttackAverageChance[Type]=45;
        NPCID.Sets.HatOffsetY[Type]=4;
    }
    public override void SetDefaults(){
        NPC.width=22; NPC.height=44;
        NPC.townNPC=true; NPC.friendly=true;
        NPC.aiStyle=7; NPC.damage=16; NPC.defense=20; NPC.lifeMax=350;
        NPC.knockBackResist=.4f; NPC.HitSound=SoundID.NPCHit4; NPC.DeathSound=SoundID.NPCDeath6;
        // Town AI keeps its door-sized physical body. Flight is a foot-anchored pose.
        AnimationType=-1;
    }
    public override bool CanTownNPCSpawn(int count)=>TrialForge.Sold||SoulWorld.Met;
    public override bool CanChat()=>SoulWorld.Awakening<=0&&!TrialFight.Active;
    private int protection;
    public override bool PreAI(){
        int rank=CurrentStage();
        if(protection!=rank){
            RemnantWard.Grant(NPC,rank);
            protection=rank;
        }
        bool free=CanChat();
        NPC.dontTakeDamage=!free;
        if(!free)NPC.velocity=Vector2.Zero;
        return free;
    }
    internal const int Frames=32, Side=128;
    // The faintest trailing pixels may skim the floor. The body, crystal
    // and grip remain attached to the same foot anchor on steps.
    internal const float Scale=.94f, Foot=103f;
    internal static Rectangle Pose(uint clock)=>new(0,(int)(clock/5%Frames)*Side,Side,Side);
    internal static Vector2 Pivot(NPC n,Vector2 screen)=>new(
        MathF.Round(n.Bottom.X-screen.X),MathF.Round(n.Bottom.Y-screen.Y+MathHelper.Clamp(n.gfxOffY,-10,1)-Foot));
    internal static int FormIndex()=>TrialAvatar.Visage(CurrentStage());
    internal static int CurrentStage(){
        int stage=Math.Min(7,RemnantStory.Next());
        if(TrialForge.Sold)for(int q=7;q>stage;q--)if(JourneyForge.Open(q)){stage=q;break;}
        return stage;
    }
    public override void FindFrame(int frameHeight)=>NPC.frame=Pose(Main.GameUpdateCount);
    public override bool PreDraw(SpriteBatch b,Vector2 screenPos,Color lightColor){
        if(NPC.IsABestiaryIconDummy){
            if(!KeeperDialogue.DrawDummy(b,NPC))DrawFigure(b,FormIndex(),NPC.Center-screenPos,.70f,Color.White,NPC.spriteDirection);
            return false;
        }
        if(!RiteArt.Keeper(b,NPC,screenPos))return false;
        var pos=Pivot(NPC,screenPos);
        var color=Color.Lerp(lightColor,Color.White,.50f)*NPC.Opacity;
        RenderFigure(b,FormIndex(),Main.GameUpdateCount,pos,0,Scale,color,NPC.spriteDirection,LocalRelease());
        return false;
    }
    public override void PostAI(){
        if(!Main.dedServ&&CanChat())
            Lighting.AddLight(NPC.Bottom-new Vector2(0,52),.08f,.28f,.30f);
    }
    public override void SetBestiary(BestiaryDatabase db,BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ProjectZenith.Journey.Keeper"));
    public override string GetChat(){
        var greeting=RemnantStory.Greeting(Main.LocalPlayer);
        SoulWire.Request(NPC.whoAmI,SoulAction.Talk);
        return greeting;
    }
    public override void SetChatButtons(ref string button,ref string second) {
        button=Chapters.T("神魄与试炼","Spirit record");
        second=Chapters.T("残魂商店","Remnant shop");
    }
    public override void OnChatButtonClicked(bool first,ref string shop){
        shop=null;
        if(CanChat())RemnantDesk.Open(NPC.whoAmI,first);
    }
    public override void AddShops(){
        var shop=new NPCShop(Type);
        shop.Add(Items.ZenithFieldNotes.Stock());
        Condition vendor=new(Mod.GetLocalization("Remnant.Vendor"),()=>TrialForge.Sold);
        for(int i=1;i<=7;i++)shop.Add(Mod.Find<ModItem>(Gels[i-1]).Type,JourneyForge.Gate(i),vendor);
        shop.Add(ModContent.ItemType<UnionGel>(),new Condition(Mod.GetLocalization("Remnant.Union"),()=>JourneyForge.Open(11)),vendor);
        shop.Register();
    }
    private static readonly string[] Gels=["DawnGel","BlightGel","NightfallGel","SanctumGel","HeroGel","TerraGel","CrownGel"];
    public override void TownNPCAttackStrength(ref int damage,ref float knockback){damage=18;knockback=3f;}
    public override void TownNPCAttackCooldown(ref int cooldown,ref int random){cooldown=30;random=20;}
    public override void TownNPCAttackProj(ref int projType,ref int delay){projType=ProjectileID.SapphireBolt;delay=1;}
    public override void TownNPCAttackProjSpeed(ref float multiplier,ref float gravity,ref float offset){multiplier=8f;offset=1f;}
}
