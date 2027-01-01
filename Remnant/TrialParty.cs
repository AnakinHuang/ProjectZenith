using System;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Only a follower of a player who already opted in may join. Never classify
// a human via name, a missing socket, team colour, an input flag or aggro.
public sealed class TrialParty:ModSystem {
    private static Func<int,bool> bot;
    private static Func<int,Player> following;
    private static Func<int,object> brain;
    private static PropertyInfo mode;
    internal static bool Available=>bot!=null;
    // TerraPlayerBot 1.0.11 only scales vanilla IDs. Read its live setting
    // at spawn, never replace the opt-in roster with the HP headcount.
    private static Mod botMod;
    private static FieldInfo health;
    private static bool TryLocalCount(out int count){
        count=1;
        if(Main.netMode!=NetmodeID.SinglePlayer||Main.dedServ||!Available||health==null)return false;
        try{
            if(botMod.GetConfig("BotSinglePlayerConfig") is not {} config||
                health.GetValue(config) is not bool enabled)return false;
            if(!Main.expertMode||!enabled)return true;
            foreach(var v in Main.ActivePlayers)
                if(TerraBotWard.Linked?TerraBotWard.Owns(v):IsBot(v.whoAmI))count++;
            count=Math.Min(count,12);
            return true;
        }catch(Exception e){
            health=null;
            ModContent.GetInstance<TrialParty>().Mod.Logger.Warn("Using the trial roster for HP: "+e.Message);
            return false;
        }
    }
    internal static int LifeCount(int roster)=>TryLocalCount(out int local)?local:roster;
    // The original Empress is a vanilla NPC. Only the replacement profile
    // needs a new count, since it overwrites her already scaled life.
    internal static int? RadiantCount()=>TryLocalCount(out int local)?local:null;
    public override void PostSetupContent(){
        if(!ModLoader.TryGetMod("TerraPlayerBot",out var pack))return;
        var system=pack.GetContent<ModSystem>().FirstOrDefault(x=>x.GetType().FullName=="TerraPlayerBot.TerraPlayerBotSystem");
        if(system==null)return;
        try{
            var t=system.GetType();
            var method=t.GetMethod("GetBrain",[typeof(int)]);
            mode=method?.ReturnType.GetProperty("Mode");
            brain=method?.CreateDelegate<Func<int,object>>(system);
            following=t.GetMethod("GetFollowTarget",[typeof(int)])?.CreateDelegate<Func<int,Player>>(system);
            if(brain!=null&&following!=null&&mode!=null)
                bot=t.GetMethod("IsBot",[typeof(int)])?.CreateDelegate<Func<int,bool>>(system);
        }catch(Exception e){Disable(e);}
        botMod=pack;
        var flag=pack.GetConfig("BotSinglePlayerConfig")?.GetType().GetField("MultiplayerBossHealth",
            BindingFlags.Public|BindingFlags.Instance);
        if(flag?.FieldType==typeof(bool))health=flag;
    }
    private static void Disable(Exception e){
        bot=null;
        ModContent.GetInstance<TrialParty>().Mod.Logger.Warn("TerraPlayerBot follower check unavailable: "+e.Message);
    }
    public override void Unload(){botMod=null;health=null;bot=null;following=null;brain=null;mode=null;}
    // Only the owning peer applies player physics. Registered companions are
    // simulated by their world authority, not by the player who created them.
    internal static bool Controls(Player p){
        if(Main.netMode!=Terraria.ID.NetmodeID.Server&&p.whoAmI==Main.myPlayer)return true;
        if(!SoulWorld.Host||!DuelField.Member(p.whoAmI)||!IsBot(p.whoAmI))return false;
        try{return !TerraBotWard.Linked||TerraBotWard.Owns(p);}
        catch(Exception e){Disable(e);return false;}
    }
    internal static bool IsBot(int i){
        if(bot==null||(uint)i>=Main.maxPlayers)return false;
        try{return bot(i);}catch(Exception e){Disable(e);return false;}
    }
    internal static bool CanFollow(Player p,Player leader,bool follows)=>follows&&
        leader!=null&&leader.active&&!leader.ghost&&!leader.dead&&DuelField.Member(leader.whoAmI)&&
        p.whoAmI!=leader.whoAmI&&p.active&&!p.dead&&!p.ghost&&DuelField.Nearby(p);
    internal static bool FollowsAny(Player p,System.Collections.Generic.List<Player> members){
        if(!IsBot(p.whoAmI))return false;
        try{
            var b=brain(p.whoAmI);
            return b!=null&&mode.GetValue(b)?.ToString()=="Follow"&&
                following(p.whoAmI) is Player owner&&!IsBot(owner.whoAmI)&&members.Contains(owner);
        }catch(Exception e){Disable(e);return false;}
    }
    internal static bool Joins(Player p){
        if(!IsBot(p.whoAmI))return false;
        try{
            if(TerraBotWard.Linked&&!TerraBotWard.Owns(p))return false;
            var b=brain(p.whoAmI);
            return b!=null&&CanFollow(p,following(p.whoAmI),mode.GetValue(b)?.ToString()=="Follow");
        }catch(Exception e){Disable(e);return false;}
    }
}