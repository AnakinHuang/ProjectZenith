using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed partial class AscentKeeper {
    internal const string AtlasPath="ProjectZenith/Remnant/Sanctum/";
    private static readonly int[] heads=new int[9];
    private static readonly KeeperProfile profile=new();
    public override void Load(){
        // Keep a static fallback for the NPC list. Profiles resolve individual
        // head slots at draw time without changing the NPC type or housing.
        for(int i=0;i<heads.Length;i++)heads[i]=Mod.AddNPCHeadTexture(Type,AtlasPath+"Head"+i);
    }
    public override ITownNPCProfile TownNPCProfile()=>profile;
    private sealed class KeeperProfile:ITownNPCProfile {
        public int RollVariation()=>0;
        public string GetNameForVariant(NPC n)=>n.getNewNPCName();
        public Asset<Texture2D> GetTextureNPCShouldUse(NPC n)=>TextureAssets.Npc[n.type];
        public int GetHeadTextureIndex(NPC n)=>heads[FormIndex()];
    }
    internal static Rectangle FrameFor(int face,uint clock){
        var r=Pose(clock);
        if(face!=8)r.X=face*Side;
        return r;
    }
    internal static (Texture2D tex,Rectangle frame) Figure(int face,uint clock){
        var image=face==8?TextureAssets.Npc[ModContent.NPCType<AscentKeeper>()].Value:
            ModContent.Request<Texture2D>("ProjectZenith/Remnant/KeeperPhases",AssetRequestMode.ImmediateLoad).Value;
        return (image,FrameFor(face,clock));
    }
    internal static void DrawFigure(SpriteBatch b,int face,Vector2 center,float size,Color tint,int direction=1){
        RenderFigure(b,face,Main.GameUpdateCount,center,58,size,tint,direction,LocalRelease());
    }
    // Match the server's final eligibility check. A spectator's journal
    // must not unlock their own sword just because the host is ready.
    internal static bool Released(Journal record)=>record!=null&&SoulWorld.End(record);
    internal static bool LocalRelease()=>!Main.gameMenu&&!Main.dedServ&&
        SoulWorld.People.TryGetValue(Main.LocalPlayer.name??"",out var record)&&Released(record);
    // Preserve the 47.5-pixel reach from the A33 gloved hand.
    internal const float KeeperScale=47.5f/SpiritSteel.Reach;
    internal static void RenderFigure(SpriteBatch b,int face,uint time,Vector2 center,float pivotY,
        float size,Color tint,int direction,bool released){
        var (tex,r)=Figure(face,time);
        int d=direction<0?-1:1;
        var pivot=new Vector2(64,pivotY);
        var offset=HandPoses[r.Y/Side]-pivot;
        offset.X*=d;
        RiteArt.HeldBlade(b,face,center+offset*size,d,MathHelper.PiOver2,
            KeeperScale*size,tint,released&&face==8,time);
        b.Draw(tex,center,r,tint,0,pivot,size,d<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
}

// Client-only optional hook. DialogueTweak still owns both click handlers,
// typewriter, portrait style, happiness, the UI switch and closing the panel.
public sealed class KeeperDialogue:ModSystem {
    private static NPC subject;
    private static ulong at;
    private static bool painted;
    private static Rectangle slot;
    public override void PostSetupContent(){
        if(Main.dedServ||!ModLoader.TryGetMod("DialogueTweak",out var dialogue))return;
        if(!Bind(dialogue.Call,ModContent.NPCType<AscentKeeper>()))
            Mod.Logger.Warn("DialogueTweak declined one or more optional presentation hooks. Standard NPC chat remains available.");
    }
    internal static bool Bind(Func<object[],object> call,int id){
        bool Try(string key,params object[] rest){
            var args=new object[rest.Length+1];args[0]=key;Array.Copy(rest,0,args,1,rest.Length);
            try{return call(args) is true;}catch(Exception){return false;}
        }
        const string path=AscentKeeper.AtlasPath;
        bool icons=Try("ReplaceShopButtonIcon",id,path+"Book") & Try("ReplaceExtraButtonIcon",id,path+"Trade");
        // Do not arm the pre-hook without the matching post-hook.
        bool portraits=Try("OnPostNPCPortraitDraw",(Action<SpriteBatch,Color,Rectangle,NPC>)End)
            &&Try("OnPreNPCPortraitDraw",(Action<SpriteBatch,Color,Rectangle,NPC>)Start);
        return icons&&portraits;
    }
    internal static Rectangle Inset(Rectangle panel)=>new(panel.X+19,panel.Y+19,90,90);
    private static void Start(SpriteBatch b,Color tint,Rectangle panel,NPC npc){
        subject=null;
        if(npc?.ModNPC is not AscentKeeper||panel.Width<112||panel.Height<112)return;
        at=Main.GameUpdateCount;subject=npc;painted=false;slot=Inset(panel);
    }
    internal static bool DrawDummy(SpriteBatch b,NPC dummy){
        if(subject==null||at!=Main.GameUpdateCount||dummy.whoAmI!=subject.whoAmI||dummy.type!=subject.type)return false;
        bool close=dummy.scale>=2.9f;
        DrawWindow(b,slot,close,1,Color.White);
        painted=true;
        return true;
    }
    private static void End(SpriteBatch b,Color tint,Rectangle panel,NPC npc){
        // World-sampled portraits normally crop a 64px region around the
        // physics body. When talking remotely it can even be off the screen.
        // Fit the current animated sprite inside that same portrait well.
        if(subject==null||subject!=npc||at!=Main.GameUpdateCount)return;
        subject=null;
        if(painted)return;
        var screen=npc.Center-Main.screenPosition;
        bool visible=screen.X>=0&&screen.Y>=0&&screen.X<Main.screenWidth&&screen.Y<Main.screenHeight;
        Color light=visible?Color.Lerp(Lighting.GetColor(npc.Center.ToTileCoordinates()),Color.White,.65f):Color.White;
        DrawWindow(b,slot,false,npc.spriteDirection,light);
    }
    internal static void DrawWindow(SpriteBatch b,Rectangle area,bool close,int facing,Color tint){
        var card=ModContent.Request<Texture2D>(AscentKeeper.AtlasPath+"Sanctum",AssetRequestMode.ImmediateLoad).Value;
        b.Draw(card,area,new Rectangle(623,158,180,180),Color.White);
        int face=AscentKeeper.FormIndex();
        if(close){
            var (texture,src)=AscentKeeper.Figure(face,Main.GameUpdateCount);
            src=new Rectangle(src.X+34,src.Y+4,60,60);
            // The dodge jewel's near wing enters the empty top right of
            // the portrait. Keep the helmet and the full shoulder at 1:1
            // source coordinates, including the original 90px framing.
            if(face<5){
                b.Draw(texture,area,src,tint);
                return;
            }
            int split=area.Height*36/60;
            b.Draw(texture,new Rectangle(area.X,area.Y,area.Width*56/60,split),
                new Rectangle(src.X,src.Y,56,36),tint);
            b.Draw(texture,new Rectangle(area.X,area.Y+split,area.Width,area.Height-split),
                new Rectangle(src.X,src.Y+36,60,24),tint);
        }else AscentKeeper.DrawFigure(b,face,area.Center.ToVector2()-Vector2.UnitY,.78f,tint,facing);
    }
    public override void OnWorldUnload()=>subject=null;
    public override void Unload()=>subject=null;
}
