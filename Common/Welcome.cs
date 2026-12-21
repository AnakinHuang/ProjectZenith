using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Keep the delay and per-world lifetime of the other AQoL introductions.
internal sealed class Welcome : ModPlayer
{
    private int wait;
    private static Welcome pending;
    private static string L(string key,params object[] args) =>
        Language.GetTextValue("Mods.ProjectZenith.Welcome."+key,args);
    internal static void Clear()
    {
        if(pending!=null)pending.wait=0;
        pending=null;
    }
    public override void OnEnterWorld()
    {
        if(Main.dedServ || Main.netMode==NetmodeID.Server || Player.whoAmI!=Main.myPlayer)return;
        Clear();
        if(!ModContent.GetInstance<VortexDisplay>().ShowWelcomeMessage)return;
        pending=this;
        wait=30;
    }
    public override void PlayerDisconnect()
    {
        if(ReferenceEquals(pending,this))Clear();
    }
    internal static string Message(string keys,string version)
    {
        var lines=new List<string>{
            $"{L("Title")} [c/AAAAAA:- v{version}]",
            $"[c/E3C989:{L("Greeting")}]",
            L("Guide"),
            string.IsNullOrEmpty(keys)?L("Hide"):L("Toggle",keys),
            L("Settings")
        };
        return string.Join("\n",lines);
    }
    public override void PostUpdate()
    {
        if(wait<=0 || !ReferenceEquals(pending,this))return;
        if(Main.dedServ || Main.netMode==NetmodeID.Server || Main.gameMenu || Player.whoAmI!=Main.myPlayer ||
           !Player.active || !ReferenceEquals(Player,Main.LocalPlayer) || !ModContent.GetInstance<VortexDisplay>().ShowWelcomeMessage){
            Clear();
            return;
        }
        if(--wait!=0)return;
        Clear();
        var key=ZenithMod.ToggleKey;
        string text=key==null ? "" : string.Join(" / ",key.GetAssignedKeys()
            .Concat(key.GetAssignedKeys(InputMode.XBoxGamepad)).Where(x=>!string.IsNullOrWhiteSpace(x)&&x!="None").Distinct());
        Main.NewText(Message(text,Mod.Version.ToString()),new Color(131,229,229));
    }
}

internal sealed class WelcomeLifecycle : ModSystem
{
    public override void OnWorldUnload()=>Welcome.Clear();
    public override void Unload()=>Welcome.Clear();
}
