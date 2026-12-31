using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using ProjectZenith.Common;

namespace ProjectZenith.Relics;

// The inventory style is also the saved row in the tile sheet. Append only.
public abstract class TrialRelic : ModItem
{
    internal abstract int Row { get; }
    internal const int Variants=8;
    // Preserve both prototype identifiers and tile rows from the art tests.
    // All eight rows now have both finishes.
    internal static bool IsPlayable(int row)=>(uint)row<Variants*2;
    internal static int Mate(int row)=>ItemAt(row^Variants);
    public sealed override void SetStaticDefaults(){
        if(!IsPlayable(Row)){
            Item.ResearchUnlockCount=0;
            return;
        }
        Item.ResearchUnlockCount=1;
        ItemID.Sets.ShimmerTransformToItem[Type]=Mate(Row);
    }
    public sealed override void AddRecipes(){
        // Bind both directions to an actual relic. No new unlock source,
        // no cross-stage upgrade or decrafting path for free gel.
        if(!IsPlayable(Row))return;
        int rank=Row%Variants+1;
        CreateRecipe().AddIngredient(Mate(Row)).AddIngredient(TrialForge.Gel(rank))
            .AddTile(JourneyForge.Station(rank)).DisableDecraft().Register();
    }
    public sealed override void SetDefaults(){
        Item.DefaultToPlaceableTile(ModContent.TileType<RemnantPlinth>(),Row);
        Item.width=30; Item.height=40;
        Item.rare=ItemRarityID.Master;
        Item.master=true;
        Item.value=Item.sellPrice(gold:5);
    }

    // Keep saved styles and internal names stable.
    internal static int ItemAt(int row)=>row switch {
        0=>ModContent.ItemType<RemnantPrototypeRelic>(),
        1=>ModContent.ItemType<RemnantBlightRelic>(),
        2=>ModContent.ItemType<RemnantNightfallRelic>(),
        3=>ModContent.ItemType<RemnantHallowedRelic>(),
        4=>ModContent.ItemType<RemnantHeroRelic>(),
        5=>ModContent.ItemType<RemnantTerraRelic>(),
        6=>ModContent.ItemType<RemnantZenithRelic>(),
        7=>ModContent.ItemType<ZenithGodRelic>(),
        8=>ModContent.ItemType<RemnantPrototypeRelicPrismatic>(),
        9=>ModContent.ItemType<RemnantBlightRelicPrismatic>(),
        10=>ModContent.ItemType<RemnantNightfallRelicPrismatic>(),
        11=>ModContent.ItemType<RemnantHallowedRelicPrismatic>(),
        12=>ModContent.ItemType<RemnantHeroRelicPrismatic>(),
        13=>ModContent.ItemType<RemnantTerraRelicPrismatic>(),
        14=>ModContent.ItemType<RemnantZenithRelicPrismatic>(),
        15=>ModContent.ItemType<ZenithGodRelicPrismatic>(),
        _=>throw new ArgumentOutOfRangeException(nameof(row))
    };
}

public sealed class RemnantPrototypeRelic : TrialRelic { internal override int Row=>0; }
public sealed class RemnantBlightRelic : TrialRelic { internal override int Row=>1; }
public sealed class RemnantNightfallRelic : TrialRelic { internal override int Row=>2; }
public sealed class RemnantHallowedRelic : TrialRelic { internal override int Row=>3; }
public sealed class RemnantHeroRelic : TrialRelic { internal override int Row=>4; }
public sealed class RemnantTerraRelic : TrialRelic { internal override int Row=>5; }
public sealed class RemnantZenithRelic : TrialRelic { internal override int Row=>6; }
public sealed class ZenithGodRelic : TrialRelic { internal override int Row=>7; }

public sealed class RemnantPrototypeRelicPrismatic : TrialRelic { internal override int Row=>8; }
public sealed class RemnantBlightRelicPrismatic : TrialRelic { internal override int Row=>9; }
public sealed class RemnantNightfallRelicPrismatic : TrialRelic { internal override int Row=>10; }
public sealed class RemnantHallowedRelicPrismatic : TrialRelic { internal override int Row=>11; }
public sealed class RemnantHeroRelicPrismatic : TrialRelic { internal override int Row=>12; }
public sealed class RemnantTerraRelicPrismatic : TrialRelic { internal override int Row=>13; }
public sealed class RemnantZenithRelicPrismatic : TrialRelic { internal override int Row=>14; }
public sealed class ZenithGodRelicPrismatic : TrialRelic { internal override int Row=>15; }

public sealed class RemnantPlinth : ModTile
{
    internal const int Across=54,Down=72,Count=TrialRelic.Variants*2;
    // Keep the entire world sprite on the 24-cell pedestal grid. Its
    // 26-cell canvas leaves a clear cell at the lowest point of the bob.
    internal const int Height=52,Width=48;
    private ReLogic.Content.Asset<Texture2D> effigies;
    public override void Load(){
        if(!Main.dedServ)effigies=ModContent.Request<Texture2D>("ProjectZenith/Relics/Effigies");
    }
    // A five-second float and a two-second glow beat, shared across the display.
    internal static (float lift,float radius,float light) Pulse(float time){
        float wave=(float)Math.Sin(time*MathHelper.TwoPi/5f);
        float glow=.7f+.3f*(float)Math.Sin(time*MathHelper.TwoPi/2f);
        return (4f*wave,6f+2f*wave,glow);
    }

    public override void SetStaticDefaults(){
        Main.tileFrameImportant[Type]=true;
        Main.tileNoAttach[Type]=true;
        Main.tileLavaDeath[Type]=false;
        TileID.Sets.DisableSmartCursor[Type]=true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
        TileObjectData.newTile.CoordinateHeights=[16,16,16,16];
        TileObjectData.newTile.DrawYOffset=0; // Foot already ends on the last visible scanline.
        TileObjectData.newTile.LavaDeath=false;
        TileObjectData.newTile.Direction=TileObjectDirection.PlaceLeft;
        TileObjectData.newTile.StyleHorizontal=true;
        TileObjectData.newTile.StyleWrapLimit=2;
        TileObjectData.newTile.StyleMultiplier=2;
        TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
        TileObjectData.newAlternate.Direction=TileObjectDirection.PlaceRight;
        TileObjectData.addAlternate(1);
        TileObjectData.addTile(Type);
        DustType=DustID.GoldCoin;
        AddMapEntry(new Color(204,181,72),CreateMapEntryName());
        // tML resolves the matching createTile + placeStyle when mined.
    }

    internal static bool Anchor(Tile t)=>t.TileFrameX%Across==0 && t.TileFrameY%Down==0;
    public override void DrawEffects(int i,int j,SpriteBatch batch,ref TileDrawInfo info){
        if(Anchor(Main.tile[i,j]))Main.instance.TilesRenderer.AddSpecialLegacyPoint(i,j);
    }
    public override void SpecialDraw(int i,int j,SpriteBatch batch){
        var tile=Main.tile[i,j];
        if(!tile.HasTile||tile.TileType!=Type||tile.IsActuated||!Anchor(tile)||
           (tile.IsTileInvisible&&!Main.ShouldShowInvisibleWalls()))return;
        int row=tile.TileFrameY/Down;
        if((uint)row>=Count)return;
        var tex=effigies.Value;
        var source=new Rectangle(0,row*Height,Width,Height);
        var origin=new Vector2(Width/2,Height/2);
        var flip=tile.TileFrameX>=Across?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        var (lift,radius,light)=Pulse(Main.GlobalTimeWrappedHourly);
        Vector2 at=new Vector2(i*16+24,j*16+24+lift)-Main.screenPosition;
        if(!Main.drawToScreen)at+=new Vector2(Main.offScreenRange);
        var lit=tile.IsTileFullbright?Color.White:Lighting.GetColor(i,j);
        batch.Draw(tex,at,source,lit,0,origin,1,flip,0);
        // Keep the two colour multiplications separate. XNA rounds each one.
        Color glint=lit; glint.A=0;
        glint=glint*.1f*light;
        for(int k=0;k<6;k++){
            var offset=(MathHelper.TwoPi*k/6f).ToRotationVector2()*radius;
            batch.Draw(tex,at+offset,source,glint,0,origin,1,flip,0);
        }
    }
    public override void MouseOver(int i,int j){
        int row=Main.tile[i,j].TileFrameY/Down;
        if((uint)row>=Count)return;
        Player p=Main.LocalPlayer;
        p.noThrow=2;
        p.cursorItemIconEnabled=true;
        p.cursorItemIconID=TrialRelic.ItemAt(row);
    }
}

