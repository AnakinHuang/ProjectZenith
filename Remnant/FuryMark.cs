using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// Per NPC, per viewer. AI synchronization already carries ritual / phase / move.
// Don't send a second network event or let a late packet announce twice.
internal struct FuryMark {
    private bool announced;
    private int age;
    internal bool Start(bool active){
        if(!active)return false;
        if(announced){if(age<32)age++;return false;}
        announced=true;
        return true;
    }
    internal void Update(NPC n,bool active){
        if(Main.dedServ||!n.active||!Start(active)||!DuelField.Member(Main.myPlayer))return;
        CombatText.NewText(n.Hitbox,new Color(255,149,65),Chapters.T("破阵 · 狂暴","Enraged!"),true);
    }
    internal readonly void Draw(SpriteBatch b,Vector2 center,int ticks,int span,bool full,bool star){
        var sheet=ModContent.Request<Texture2D>("ProjectZenith/Remnant/Sanctum/Fury",AssetRequestMode.ImmediateLoad).Value;
        bool quiet=ModContent.GetInstance<VortexDisplay>().DisableEffects;
        int phase=quiet?0:ticks/7%4;
        void Stamp(int row,int offset,int side,Color tint){
            var source=new Rectangle(phase*19,row*19,19,19);
            b.Draw(sheet,GodArt.Snap(center+new Vector2(offset,0)),source,tint,0,new Vector2(side>0?10:9,9),2,
                side>0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
        // No ring or collision-like silhouette. The two halves settle inward.
        if(star)Stamp(2,0,0,Color.White);
        float fade=full&&announced&&!quiet?Math.Clamp(1-age/28f,0,1):0;
        for(int side=-1;side<=1;side+=2){
            int distance=span+(int)MathF.Round(20*fade*fade);
            if(fade>0)Stamp(1,(distance+12)*side,side,new Color(255,139,100)*(.58f*fade));
            Stamp(full?1:0,distance*side,side,Color.White);
        }
    }
}

public partial class TrialAvatar {
    internal FuryMark furyMark;
    internal int FuryLevel=>Clock<78||InRite||Recovering?0:Spent?2:Enraged?1:0;
}

public sealed partial class ZenithGod {
    internal FuryMark furyMark;
    public override void PostAI(){
        furyMark.Update(NPC,Furious&&Live&&!Curtain);
    }
}
