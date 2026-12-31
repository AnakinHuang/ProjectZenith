using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// One client scene per encounter. Closing keeps the same music through the
// farewell. The vanilla mixer handles the transition back to the biome.
public sealed class DuelScore : ModSceneEffect {
    public override SceneEffectPriority Priority=>SceneEffectPriority.BossHigh;
    internal static string Track(int stage)=>stage==8?"Music/ThirdKnock":"Music/HalfInch";
    public override int Music=>Main.dedServ?-1:MusicLoader.GetMusicSlot(Mod,Track(DuelField.Stage));
    public override bool IsSceneEffectActive(Player player)=>!Main.dedServ&&player.active&&
        DuelField.LocalEntrant&&(DuelField.Fighting||DuelField.Closing);
}

public sealed class DuelSound:ModSystem {
    private static readonly SoundStyle dash=new SoundStyle("ProjectZenith/Sounds/SteelRush"){Volume=.58f,PitchVariance=.06f,MaxInstances=2};
    private static readonly SoundStyle blink=new SoundStyle("ProjectZenith/Sounds/StarStep"){Volume=.78f,MaxInstances=1};
    private static readonly SoundStyle phase=new SoundStyle("ProjectZenith/Sounds/VortexGlass"){Volume=.74f,MaxInstances=1};
    private static readonly SoundStyle well=new SoundStyle("ProjectZenith/Sounds/Eventide"){Volume=.49f,MaxInstances=2};
    private ModNPC actor;
    private bool rushing,step,veiled;
    // Watch edges on the receiving client too. A position correction cannot
    // retrigger a sound while the same pose is on screen.
    private void ResetCues(){actor=null;rushing=step=veiled=false;}
    public override void OnWorldUnload()=>ResetCues();
    public override void PostUpdateEverything(){
        if(Main.dedServ||Main.gameMenu||!DuelField.LocalEntrant||!DuelField.Fighting||
           (uint)DuelField.Boss>=Main.maxNPCs||!Main.npc[DuelField.Boss].active){
            if(actor!=null)ResetCues();
            return;
        }
        var n=Main.npc[DuelField.Boss];
        if(actor!=n.ModNPC){rushing=step=veiled=false;actor=n.ModNPC;}
        bool a=actor is TrialAvatar {Dash:true} or ZenithGod {Dashing:true} or ZenithGod {Wake:true};
        bool b=actor is ZenithGod {FirstRush:true,Time:<14};
        bool c=actor is ZenithGod {Sheltered:true};
        if(a&&!rushing)SoundEngine.PlaySound(dash,n.Center);
        if(b&&!step)SoundEngine.PlaySound(blink,n.Center);
        if(c&&!veiled)SoundEngine.PlaySound(phase,n.Center);
        rushing=a;step=b;veiled=c;
    }
    internal static void Collapse(Projectile q){
        if(!Main.dedServ&&DuelField.LocalEntrant&&DuelField.Fighting&&DuelField.Boss==(int)q.ai[0])
            SoundEngine.PlaySound(well,q.Center);
    }
}
