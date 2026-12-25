using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Persisted order. Classic always uses the original texture and crop.
public enum VisorStyle { Classic, Arc, ArcGold, Spire, SpireGold }

public sealed partial class CelestialArt
{
    private static Asset<Texture2D> visorStyles;
    private static VisorStyle SelectedVisor =>
        ModContent.GetInstance<VortexDisplay>()?.HelmetVisor ?? VortexDisplay.DefaultHelmetVisor;

    // One 46x66 slot serves all 20 rows. Walking raises the helmet two
    // pixels. Keep any native top/bottom crop, rotation, dye and flip.
    private const int Columns=11, Pitch=66, Palettes=55, VortexStart=28;
    private static bool TryVisor(ref DrawData draw,ref Rectangle crop,VisorStyle style,bool plain)
    {
        if (style is <VisorStyle.Arc or >VisorStyle.SpireGold || visorStyles?.IsLoaded!=true ||
            crop.Width!=46 || crop.Y<0 || crop.Bottom>1280 || crop.Y%64+crop.Height>64) return false;
        int palette=0;
        if (!plain) {
            int column=(crop.X-828)/46;
            if (crop.X<828 || column>=9) return false;
            int start=draw.texture==sunArmor?.Value ? 1 :
                draw.texture==sunHalfArmor?.Value ? 10 :
                draw.texture==regalia?.Value ? 19 :
                draw.texture==veil?.Value ? VortexStart :
                draw.texture==stellarSuit?.Value ? 37 :
                draw.texture==bloodSuit?.Value ? 46 : -1;
            if (start<0) return false;
            palette=start+column;
        }
        int slot=((int)style-1)*Palettes+palette;
        int row=crop.Y/64;
        int rise=row is >=7 and <=9 or >=14 and <=16 ? 2 : 0;
        crop.X=slot%Columns*46;
        crop.Y=slot/Columns*Pitch+rise+crop.Y%64;
        draw.texture=visorStyles.Value;
        return true;
    }

    // Use exactly the same neutral, Vortex, Stardust and Empyrean masks
    // as ArmorSilhouette. Solar and Nebula are excluded from that pass.
    private static bool VisorSilhouette(DrawData draw)
    {
        if (visorStyles?.IsLoaded!=true || draw.texture!=visorStyles.Value ||
            draw.sourceRect is not Rectangle r) return false;
        int palette=(r.Y/Pitch*Columns+r.X/46)%Palettes;
        return palette==0 || palette>=VortexStart;
    }

    internal static void DressHelmet(List<DrawData> entries,Terraria.Player player=null)
    {
        var style=SelectedVisor;
        if (style==VisorStyle.Classic || visorStyles?.IsLoaded!=true || helmet?.IsLoaded!=true) return;
        for (int i=0;i<entries.Count;i++) {
            var d=entries[i];
            if (d.texture!=helmet.Value || d.sourceRect is not Rectangle r ||
                r.X!=0 || r.Width!=40 || r.Y<0 || r.Bottom>1120 || r.Height<=0 || r.Y%56+r.Height>56)
                continue;
            var crop=Regalia.ArmorCell(r);
            if (!TryVisor(ref d,ref crop,style,true)) return;
            Regalia.Fit(ref d,crop);
            entries[i]=d;
            if(player!=null)OpacityLink.Replaced(player,entries,i,Terraria.ModLoader.EquipType.Head);
        }
    }
}
