using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.GameContent;
using Terraria.ID;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// Rendering is client-only. Each build consumes the scratch pose immediately
// and stores value-type DrawData in Terraria's own player or projectile pass.
public sealed partial class CelestialArt : ModSystem
{
    private static Asset<Texture2D> originalItem, zenithEdge, heldAtlas;

    // One item slot only. Preserve the resource pack or earlier mod that
    // provided the original asset, and never undo a later replacement.
    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        Main.instance.LoadItem(ItemID.Zenith);
        originalItem = TextureAssets.Item[ItemID.Zenith];
        zenithEdge = ModContent.Request<Texture2D>("ProjectZenith/Art/ZenithEdge", AssetRequestMode.ImmediateLoad);
        TextureAssets.Item[ItemID.Zenith] = zenithEdge;
    }

    internal static CelestialRig Rig;
    private static Asset<Texture2D> steelSheet,swirlSheet,atlas, fractal, pinion, halo, sigils, armorLights, solarSeal;
    private static Asset<Texture2D> gold, folded, helmet, plate, greaves, ready, compactReady;
    private static Asset<Texture2D> sky, skyGilded, flightArmor, solarStride, riftEcho, astralStaff;
    internal static void Flight(List<DrawData> entries, AerialPose pose, bool idle) =>
        FlightArmor.Apply(entries, pose, idle, helmet.Value, plate.Value, greaves.Value, flightArmor.Value);
    internal static Texture2D Gilding => gold.Value;
    public override void Load()
    {
        if (Main.dedServ) return;
        Rig = new CelestialRig { WorldView=true };
        collaredVisors=ModContent.Request<Texture2D>("ProjectZenith/Art/CollaredVisors");
        panoply=ModContent.Request<Texture2D>("ProjectZenith/Art/Panoply");
        visorStyles=ModContent.Request<Texture2D>("ProjectZenith/Art/VisorStyles");
        LoadVortex();
        LoadStardust();
        solarSeal = ModContent.Request<Texture2D>("ProjectZenith/Art/SolarSeal");
        armorLights = ModContent.Request<Texture2D>("ProjectZenith/Art/ArmorLights");
        LoadEmpyrean();
        sigils = ModContent.Request<Texture2D>("ProjectZenith/Art/Sigils");
        sunSpirit=ModContent.Request<Texture2D>("ProjectZenith/Art/SolarSpirit");
        sunHalfSpirit=ModContent.Request<Texture2D>("ProjectZenith/Art/SolarHalfSpirit");
        sunHalfArmor=ModContent.Request<Texture2D>("ProjectZenith/Art/SolarHalfArmor");
        sunArmor=ModContent.Request<Texture2D>("ProjectZenith/Art/SolarArmor");
        astralStaff=ModContent.Request<Texture2D>("ProjectZenith/Art/AstralStaff");
        riftEcho=ModContent.Request<Texture2D>("ProjectZenith/Art/RiftEcho");
        solarStride=ModContent.Request<Texture2D>("ProjectZenith/Art/SolarPose");
        spectrum = ModContent.Request<Texture2D>("ProjectZenith/Art/NebulaSpirit");
        regalia = ModContent.Request<Texture2D>("ProjectZenith/Art/NebulaArmor");
        seal = ModContent.Request<Texture2D>("ProjectZenith/Art/NebulaSeal");
        sky = ModContent.Request<Texture2D>("ProjectZenith/Art/SkyBlades");
        skyGilded = ModContent.Request<Texture2D>("ProjectZenith/Art/SkyGilded");
        flightArmor = ModContent.Request<Texture2D>("ProjectZenith/Art/FlightPose");
        helmet = ModContent.Request<Texture2D>("ProjectZenith/Items/ZenithHelm_Head");
        plate = ModContent.Request<Texture2D>("ProjectZenith/Items/ZenithPlate_Body");
        greaves = ModContent.Request<Texture2D>("ProjectZenith/Items/ZenithGreaves_Legs");
        heldAtlas = ModContent.Request<Texture2D>("ProjectZenith/Art/ZenithHeld");
        gold = ModContent.Request<Texture2D>("ProjectZenith/Art/ZenithFiligree");
        ready = ModContent.Request<Texture2D>("ProjectZenith/Art/PinionReady");
        compactReady = ModContent.Request<Texture2D>("ProjectZenith/Art/PinionFoldedReady");
        folded = ModContent.Request<Texture2D>("ProjectZenith/Art/PinionFolded");
        steelSheet = ModContent.Request<Texture2D>("ProjectZenith/Art/SpiritSteel");
        halo = ModContent.Request<Texture2D>("ProjectZenith/Art/Aureole");
        pinion = ModContent.Request<Texture2D>("ProjectZenith/Art/Pinion");
        atlas = ModContent.Request<Texture2D>("ProjectZenith/Art/Celestial");
        swirlSheet = ModContent.Request<Texture2D>("ProjectZenith/Art/TitleDetails");
        fractal = ModContent.Request<Texture2D>("ProjectZenith/Art/Fractal");
    }
    public override void Unload()
    {
        if (zenithEdge != null && ReferenceEquals(TextureAssets.Item[ItemID.Zenith], zenithEdge))
            TextureAssets.Item[ItemID.Zenith] = originalItem;
        originalItem = zenithEdge = heldAtlas = null;
        panoply=visorStyles=collaredVisors=null;
        Rig = null;
        bloodBody=bloodSuit=bloodWing=bloodSight=bloodMist=null;
        stellarBody=stellarSuit=stellarWing=stellarSeal=null;
        verdant=veil=optic=sunSpirit=sunArmor=sunHalfSpirit=sunHalfArmor=solarStride=riftEcho=astralStaff=null;
        spectrum = regalia = seal = null;
        sky = skyGilded = flightArmor = null;
        ready = compactReady = helmet = plate = greaves = gold = folded = steelSheet = swirlSheet = atlas = fractal = pinion = halo = sigils = armorLights = solarSeal = null;
    }
    // Full diagonal sprites keep their pixel grid. Rotate about the grip and
    // normalize only once, in the final SpriteBatch transform. Pose coordinates
    // and the gameplay segment still use the same 40 / 56 unit lengths.
    private static readonly Vector2 WingGrip = new(9, 47), FractalGrip = new(10, 54);
    private static readonly Vector2 WingAxis = new Vector2(56, 0) - WingGrip;
    private static readonly Vector2 FractalAxis = new Vector2(58, 0) - FractalGrip;
    private static readonly float WingFactor = 40f / WingAxis.Length(), FractalFactor = 56f / FractalAxis.Length();
    private static readonly float WingTurn = -WingAxis.ToRotation(), FractalTurn = -FractalAxis.ToRotation();

    public static Vector2 AlignBlade(int tile, ref Vector2 scale, ref float rotation, SpriteEffects flip = SpriteEffects.None)
    {
        bool wing = tile == CelestialRig.Zenith;
        scale *= wing ? WingFactor : FractalFactor;
        // A vertical UV reflection also mirrors the diagonal blade axis
        // and the grip in the local 58 x 64 cell. Compensate both here.
        if (!wing && (flip & SpriteEffects.FlipVertically) != 0) {
            rotation -= FractalTurn;
            return new Vector2(FractalGrip.X, 64f - FractalGrip.Y);
        }
        rotation += wing ? WingTurn : FractalTurn;
        return wing ? WingGrip : FractalGrip;
    }

    // One clock for every draw entry, including armor, dye layers, the
    // apparition, its blade, halo and wings. Never change player visibility.
    public static float BlinkOpacity(int remaining) =>
        DodgeFade.FocusOpacity(ZenithMotion.BlinkTicks-remaining);

    public static void Phase(List<DrawData> cache, int remaining, int direction, bool shadow)
    {
        if (cache == null || remaining <= 0 || remaining >= ZenithMotion.BlinkTicks) return;
        DrawPhase(cache,BlinkOpacity(remaining),remaining,direction,shadow);
    }

    public static void DodgePhase(List<DrawData> cache, DodgeFade fade, int direction, bool shadow)
    {
        if (cache == null || !fade.Active || fade.Age==0) return;
        DrawPhase(cache,fade.Opacity,fade.FocusLeft,direction,shadow);
    }

    private static void DrawPhase(List<DrawData> cache, float opacity, int focusLeft, int direction, bool shadow)
    {
        int count = cache.Count;
        // A single low-alpha refraction converges from the opposite side
        // during the return. Respect already hidden layers and other fades.
        float residual = shadow ? 0 : .60f * opacity * (1f - opacity) * ZenithMotion.Ease(focusLeft / 8f);
        float side = focusLeft > ZenithMotion.BlinkTicks - 4 ? -direction : direction;
        float offset = side * MathF.Round(1f + (1f - opacity) * 4f);
        for (int i = 0; i < count; i++) {
            DrawData item = cache[i];
            Color original = item.color;
            item.color = original * opacity;
            item.color.R = (byte)(item.color.R * (.65f + .35f * opacity));
            cache[i] = item;
            if (residual < .01f || original.A == 0) continue;
            item.color = original * residual;
            item.color.R /= 3;
            item.position.X += offset;
            cache.Add(item);
        }
    }

    // Player draw layers (including WeaponOut Lite) queue the actual item
    // independently of the inventory and of Final Fractal projectiles.
    // Reuse their exact pose, color, shader and draw order. Never append
    // a duplicate weapon or disturb the held projectile insertion index.
    internal static void GildHeld(List<DrawData> cache, int ticks, Player player)
    {
        if (ticks <= 0 || zenithEdge == null || heldAtlas == null) return;
        GildEntries(cache, ticks, zenithEdge.Value, heldAtlas.Value, player);
    }

    public static void GildEntries(List<DrawData> cache, int ticks, Texture2D blade, Texture2D gilded, Player player=null)
    {
        if (ticks <= 0 || cache == null || blade == null || gilded == null) return;
        Rectangle frame = SwordAspect.Frame(ticks);
        for (int i = 0; i < cache.Count; ++i) {
            DrawData entry = cache[i];
            if (!ReferenceEquals(entry.texture, blade)) continue;
            var crop = entry.sourceRect ?? new Rectangle(0, 0, 56, 56);
            if (crop.X < 0 || crop.Y < 0 || crop.Width <= 0 || crop.Height <= 0 ||
                crop.Width > 56 || crop.Height > 56 || crop.X > 56 - crop.Width || crop.Y > 56 - crop.Height) continue;
            crop.X += frame.X;
            entry.texture = gilded;
            entry.sourceRect = crop;
            cache[i] = entry;
            if(player!=null)OpacityLink.Replaced(player,cache,i,null);
        }
    }

    internal static void LightArmor(List<DrawData> cache, int flowTick, float transfer, float shade = 0f, float visibility = 1f)
    {
        float age = flowTick - 1 - WingMotion.PlayerArrival(ZenithMotion.Ease(transfer));
        if (age <= 0 || age >= WingMotion.BodyTicks || cache == null) return;
        // Only reuse visible PZ equip entries. Respect real body frames, arm
        // movement, dyes, composite armor, vanity replacements and opacity.
        int count = cache.Count;
        Texture2D helm = helmet.Value, chest = plate.Value, legs = greaves.Value;
        for (int i = 0; i < count; i++) {
            var part = cache[i];
            int band = part.texture == chest ? 0 : part.texture == helm ? 1 : part.texture == legs ? 2 : -1;
            if (band < 0 || part.color.A == 0) continue;
            part.color = CelestialRig.PlateLight(age, band, part.color.A, shade)*visibility;
            if (part.color.A > 0) cache.Add(part);
        }
    }

    private static void WingDraw(Texture2D sprite, Piece part, Vector2 offset, List<DrawData> cache, float preview,
        Vector2 grip, Vector2 scale, float rotation, float visibility)
    {
        // Both alternate sheets are square frames in a single strip.
        int side = sprite.Height;
        bool tall=side is 42 or 32;
        int stride=tall?74:64, shift=side==32?42:side==28?36:0;
        float ratio = side / 56f;
        var area = new Rectangle(Math.Max(0, part.Shine) * side, 0, side, side);
        int skin=WingLook;
        if(skin!=0 && skin!=1) {
            bool compact=side==32;
            sprite=Material(skin,part.Shine<0?(compact?"Folded":"Pinion"):(compact?"FoldedReady":"Ready"));
            int span=sprite.Height;
            area=new Rectangle(Math.Max(0,part.Shine)*span,0,span,span);
            var mount=EdgePose.Pinion(skin,span,compact,part.Angle,part.Scale.X*preview);
            grip=mount.pivot/ratio;
            rotation=mount.angle;
            scale=new Vector2(mount.zoom*ratio);
            part=part with {Flip=mount.flip};
        }
        else if(part.Palette>CelestialRig.BloodBank){
            area.X=part.Shine<0?0:(part.Shine+1)*side;
            area.Y=(part.Palette-CelestialRig.BloodBank-1)*stride+shift;
            sprite=bloodWing.Value;
        }
        else if(part.Palette>StardustLight.Bank && part.Palette<=RushPose.HalfSunBank){
            area.X=part.Shine<0 ? 0 : (part.Shine+1)*side;
            area.Y=(part.Palette-StardustLight.Bank-1)*stride+shift;
            sprite=stellarWing.Value;
        }
        var command = new DrawData(sprite, (offset + part.At * preview).Floor(), area, part.Tint * visibility,
            rotation, grip * ratio, scale / ratio, part.Flip, 0);
        if (cache == null) Main.EntitySpriteDraw(command);
        else cache.Add(command);
    }

    // Cut along the source axis that projects furthest onto world Y.
    // Crop around the original pivot (including both flips), keeping all
    // pixels aligned with the unsliced pose. Only the moving edge splits.
    internal static void Sweep(List<DrawData> cache,DrawData draw,Piece part,float preview) {
        Rectangle src=draw.sourceRect??new Rectangle(0,0,draw.texture.Width,draw.texture.Height);
        float dx=MathF.Sin(draw.rotation)*draw.scale.X/preview;
        float dy=MathF.Cos(draw.rotation)*draw.scale.Y/preview;
        bool x=Math.Abs(dx)*src.Width>Math.Abs(dy)*src.Height;
        bool flip=(part.Flip&(x?SpriteEffects.FlipHorizontally:SpriteEffects.FlipVertically))!=0;
        int length=x?src.Width:src.Height;
        float mid=(src.Width*.5f-draw.origin.X)*dx+(src.Height*.5f-draw.origin.Y)*dy;
        float step=x?dx:dy;
        float a=part.Visibility(mid-length*.5f*step), b=part.Visibility(mid+length*.5f*step);
        if(length<=5 || Math.Abs(a-b)<.03f){
            float light=part.Visibility(mid);
            if(light>.002f) {draw.color*=light;cache.Add(draw);}
            return;
        }
        for(int j=0;j<length;j+=4){
            int len=Math.Min(4,length-j), pos=flip?length-j-len:j;
            float light=part.Visibility(mid+(pos+.5f*(len-length))*step);
            if(light<=.002f)continue;
            var layer=draw;
            if(x){
                layer.sourceRect=new Rectangle(src.X+j,src.Y,len,src.Height);
                layer.origin.X-=pos;
            }else{
                layer.sourceRect=new Rectangle(src.X,src.Y+j,src.Width,len);
                layer.origin.Y-=pos;
            }
            layer.color*=light;
            cache.Add(layer);
        }
    }

    internal static void Emit(Vector2 offset, List<DrawData> player = null, float previewScale = 1f, float compact = 0f,
        float opacity = 1f, float wingOpacity = 1f,int echoLook=0,float rackWeight=-1)
    {
        // Resolve the local viewer's setting only for passes with actual
        // armor lights. Keep the rig, timers, and all other materials intact.
        int lightPercent = -1;
        float blend = ZenithMotion.Ease((compact - .15f) / .70f);
        foreach (Piece part in Rig.Parts) {
            bool socket=part.Wing||part.Tile>=CelestialRig.Halo&&part.Tile<CelestialRig.SweepFrame;
            float weight=part.Wing?wingOpacity:opacity;
            if(socket&&rackWeight>=0)weight*=rackWeight;
            if(weight<=0)continue;
            var tint = weight==1 ? part.Tint : part.Tint*weight;
            if (tint.A == 0) continue;
            var scale = part.Scale * previewScale;
            float rotation = part.Angle;
            Texture2D sprite;
            Vector2 origin;
            Rectangle? area = null;
            int i = part.Tile;
            bool haloTile=i>=CelestialRig.Halo && i<CelestialRig.SweepFrame;
            if(haloTile && (RingRank<=2 || RingRank==3 && (Ascent.State?.Wings!=true || MathF.Round(8*ZenithMotion.Aperture(Ascent.State.Motion))==0)))continue;
            if(SpiritSteel.IsSword(i)){
                int look=echoLook>0?echoLook:BodyLook;
                var weapon=new DrawData(steelSheet.Value,(offset+part.At*previewScale).Floor(),
                    SpiritSteel.Cell(look,i),tint,part.Angle,SpiritSteel.Grip,
                    Vector2.One*(SpiritSteel.Scale(part)*previewScale),
                    SpiritSteel.Facing(look,part.Angle,part.Flip,part.BraceSide),0);
                Submit(player,weapon,part,previewScale,weight:weight);
                continue;
            }
            if(i==CelestialRig.VortexSwirl){
                var mark=new DrawData(swirlSheet.Value,(offset+part.At*previewScale).Floor(),
                    CelestialRig.SwirlFrame(part.Shine),tint,0f,new Vector2(20),
                    scale,part.Flip,0);
                Submit(player,mark,part,previewScale,weight:weight);
                continue;
            }
            if(i==CelestialRig.MirrorWeapon) {
                DrawGun(part with { Tint=tint },offset,player,previewScale);
                continue;
            }
            if (i == CelestialRig.Zenith) {
                // Both hand-detailed sprites use the approved grip / tip
                // transform. Only the texture density changes during transfer.
                origin = AlignBlade(i, ref scale, ref rotation);
                float lower = 1f - blend * (tint.A / 255f);
                if (blend < 1f)
                    WingDraw((part.Shine < 0 ? pinion : ready).Value, part, offset, player, previewScale, origin, scale, rotation,
                        weight*Math.Clamp((1f - blend) / lower, 0, 1));
                if (blend > 0f)
                    WingDraw((part.Shine < 0 ? folded : compactReady).Value, part, offset, player, previewScale, origin, scale, rotation, blend*weight);
                continue;
            }
            if(i==CelestialRig.SolarSeal) {
                sprite=solarSeal.Value;
                area=new Rectangle(part.Shine%16*34,part.Shine/16*34,34,34);
                origin=new Vector2(17);
            }
            else if(i==CelestialRig.ArmorFlare) {
                if (lightPercent < 0)
                    lightPercent = Math.Clamp(ModContent.GetInstance<VortexDisplay>()?.ArmorLightOpacity
                        ?? VortexDisplay.DefaultArmorLightOpacity, 0, 100);
                if (lightPercent == 0) continue;
                // Round premultiplied channels together before a whip can
                // slice the sprite. Even the faintest fades remain monotonic.
                static int Dim(byte value, int percent) => (value * percent + 50) / 100;
                tint = new Color(Dim(tint.R,lightPercent), Dim(tint.G,lightPercent),
                    Dim(tint.B,lightPercent), Dim(tint.A,lightPercent));
                if (tint.A == 0) continue;
                sprite=armorLights.Value;
                area=new Rectangle(part.Shine%24*40,part.Shine/24*40,40,40);
                origin=new Vector2(20);
            }
            else if(i==CelestialRig.BloodFlare) {
                sprite=sigils.Value;
                area=new Rectangle(36+part.Shine*18,part.FlareFrame*20,18,20);
                origin=new Vector2(9,10);
            }
            else if(i==CelestialRig.BloodSight) {
                sprite=bloodSight.Value;
                area=new Rectangle(part.Shine%24*33,part.Shine/24*33,33,33);
                origin=new Vector2(16);
            }
            else if(i==CelestialRig.BloodWell) {
                sprite=TexturePages.Image("Art/EmpyreanWell");
                area=new Rectangle(part.Shine%12*125,part.Shine/12*85,125,85);
                origin=new Vector2(62,42);
            }
            else if(i==CelestialRig.BloodCorona) {
                sprite=TexturePages.Image("Art/EmpyreanCorona");
                area=new Rectangle(part.Shine*255,0,255,255);
                origin=new Vector2(127.5f);
            }
            else if(i==CelestialRig.BloodMist) {
                sprite=bloodMist.Value;
                area=new Rectangle(part.Shine*13,0,13,17);
                origin=new Vector2(6,8);
            }
            else if (i==CelestialRig.AstralStaff) {
                sprite=astralStaff.Value;
                origin=new Vector2(21,19);
            }
            else if (i==CelestialRig.RiftEcho) {
                sprite=riftEcho.Value;
                area=new Rectangle(0,0,56,56);
                origin=new Vector2(28);
            }
            else if (i==CelestialRig.RiftGold||i==CelestialRig.RiftSteel) {
                // Exactly the same texture and cell as the carried item.
                bool gilded=i==CelestialRig.RiftGold;
                sprite=gilded?heldAtlas.Value:zenithEdge.Value;
                int age=Ascent.State?.GoldAge ?? 0;
                area=gilded && age>0 ? SwordAspect.Frame(age)
                    : new Rectangle(gilded?(12+(part.Shine&15))*56:0,0,56,56);
                origin=new Vector2(28);
            }
            else if(i==CelestialRig.StardustSeal){
                sprite=stellarSeal.Value;
                area=new Rectangle(part.Shine%24*33,part.Shine/24*33,33,33);
                origin=new Vector2(16f);
            }
            else if (i==CelestialRig.Hologram) {
                sprite=optic.Value;
                area=new Rectangle(part.Shine%10*24,part.Shine/10*12,24,12);
                origin=new Vector2(12,6);
            }
            else if (i == CelestialRig.Hexagram) {
                sprite = seal.Value;
                area = new Rectangle(0,0,33,33);
                origin = new Vector2(16.5f);
            }
            else if (i == CelestialRig.SkyFractal || i == CelestialRig.SkyZenith) {
                // Lower ranks and the First Fractal resolve to their native
                // texture in Weapon below. Only the Zenith uses a fitted flat.
                int age = i == CelestialRig.SkyZenith ? Ascent.State?.GoldAge ?? 0 : 0;
                sprite = age > 0 ? skyGilded.Value : sky.Value;
                int cell = age > 0 ? SwordAspect.Frame(age).X / 56 : 14;
                area = new Rectangle(cell % 14 * CelestialRig.SkyWidth, cell / 14 * CelestialRig.SkyHeight,
                    CelestialRig.SkyWidth, CelestialRig.SkyHeight);
                // Keep the boot contact unchanged as the inlay travels.
                origin = new Vector2(CelestialRig.SkyWidth, CelestialRig.SkyHeight) * .5f;
                origin.X += (part.Flip & SpriteEffects.FlipHorizontally) != 0 ? -4 : 4;
                origin.Y += (part.Flip & SpriteEffects.FlipVertically) != 0 ? 2 : -2;
            }
            else if (haloTile) {
                sprite = halo.Value;
                int frame = i - CelestialRig.Halo;
                area = new Rectangle((frame % 8) * 44, (frame / 8) * 48, 44, 48);
                origin = new Vector2(22, 24);
            }
            else {
                sprite = atlas.Value;
                int x = i % 8 * 96 + 48, y = i / 8 * 96 + 48;
                int half = i switch { < 8 => 23, < 16 => 19, 16 => 7, 17 => 17, 18 => 37,
                    < 27 => 46, 27 => 8, 28 => 7, < 31 => 9, _ => 0 };
                int side = half == 0 ? 1 : half * 2;
                area = new Rectangle(x - half, y - half, side, side);
                origin = new Vector2(side * .5f);
            }
            if(part.Palette>CelestialRig.BloodBank && area.HasValue){
                int stage=part.Palette-CelestialRig.BloodBank;
                area=SpiritCrop(i,stage,area.Value);
                sprite=bloodBody.Value;
            }
            else if(part.Palette>RushPose.HalfSunBank && area.HasValue){
                area=SpiritCrop(i,part.Palette-RushPose.HalfSunBank,area.Value);
                sprite=sunHalfSpirit.Value;
            }
            else if(part.Palette>StardustLight.Bank && area.HasValue){
                int stage=part.Palette-StardustLight.Bank;
                area=SpiritCrop(i,stage,area.Value);
                sprite=stellarBody.Value;
            }
            else if (part.Palette != 0 && area.HasValue) {
                bool warm=part.Palette>9;
                area = SpiritCrop(i,warm?part.Palette-9:Math.Abs(part.Palette),area.Value);
                sprite = (warm?sunSpirit:part.Palette>0?spectrum:verdant).Value;
            }
            var draw = new DrawData(sprite, (offset + part.At * previewScale).Floor(), area, tint,
                rotation, origin, scale, part.Flip, 0);
            draw.texture=SpiritTexture(sprite,i);
            Register(ref draw,i);
            if(haloTile && RingRank is 3 or 4)PartialHalo(ref draw,i,part.ArcRow);
            if(i==CelestialRig.SkyFractal || i==CelestialRig.SkyZenith && WingLook>0)
                Weapon(WingLook,ref draw,part.Angle,part.Scale*previewScale,true,part.BraceSide);
            if ((i==CelestialRig.RiftEcho || i==CelestialRig.RiftSteel || i==CelestialRig.RiftGold)
                && BodyLook is 3 or 4 or 5 or 6 or 13) {
                int steel=BodyLook;
                draw.texture=Material(steel,i==CelestialRig.RiftEcho?"RiftEcho":"Rift");
                draw.sourceRect=new Rectangle(0,0,56,56);
                if(EdgePose.Curved(steel)){
                    draw.effect&=SpriteEffects.FlipHorizontally;
                    draw.rotation=draw.effect==SpriteEffects.None?MathHelper.PiOver4:-MathHelper.PiOver4;
                }
            }
            Submit(player,draw,part,previewScale,weight:weight);
            if (i == 27 && part.Shine >= 0) {
                // Preserve the same jewel and class coloring as the other
                // three sockets. Just the outer mount and the cut change.
                int row=part.Palette<0 ? CelestialRig.BloodBank+9-part.Palette : part.Palette;
                var setting = new DrawData(sigils.Value, draw.position,
                    new Rectangle(part.Shine * 18, row*20, 18, 20), Color.White * (weight*(part.Shine == 0 ? .80f : 1f)),
                    rotation, new Vector2(9, 10), scale, part.Flip, 0);
                Register(ref setting,i,true);
                Submit(player,setting,part,previewScale,true,weight);
            }
        }
    }
}

public sealed class ApparitionLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => PlayerDrawLayers.BeforeFirstVanillaLayer;
    internal static bool AllowPose(PlayerDrawSet d) => !Main.gameMenu && !d.drawPlayer.dead &&
        d.drawPlayer.active && !d.drawPlayer.invis && d.shadow == 0f;
    internal static bool HasWings(Player p) => p.wings>0 && p.wings==ZenithWings.RegisteredSlot || p.TryGetModPlayer<ZenithPlayer>(out var state) && state.ShowPair;
    public override bool GetDefaultVisibility(PlayerDrawSet d)
    {
        if (d.headOnlyRender || d.shadow != 0f || d.drawPlayer == null) return false;
        // UICharacter calls PlayerFrame but does not process functional gear
        // or activate the player. Respect its resolved vanity/hidden wing slot.
        if (VortexDisplay.CurrentDetail==EffectDetail.Off) return false;
        if (Main.gameMenu) return HasWings(d.drawPlayer) && OpacityLink.Back.Wings>0;
        if (!AllowPose(d)) return false;
        var state = d.drawPlayer.GetModPlayer<ZenithPlayer>();
        bool rack=HasWings(d.drawPlayer);
        bool companion=!state.Full && d.drawPlayer.GetModPlayer<SpiritBond>().Visible;
        var opacity=OpacityLink.Back;
        return opacity.Effects>0 && (state.Full || rack || companion) ||
            opacity.Wings>0 && companion ||
            opacity.Wings>0 && (rack || state.Volley.Flight.Active || state.Motion.Aerial.RideTicks!=0);
    }

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        var player = drawInfo.drawPlayer;
        var state=player.GetModPlayer<ZenithPlayer>();
        var pet=(!Main.gameMenu && player.whoAmI==Main.myPlayer ? Main.LocalPlayer : player).GetModPlayer<SpiritBond>();
        bool solo=!Main.gameMenu && !state.Full && pet.Visible;
        using var scope=new Ascent.Scope(solo ? null : player);
        var opacity=OpacityLink.Back;
        if (opacity.Effects<=0 && opacity.Wings<=0) return;
        Vector2 anchor = drawInfo.Position + player.Size * .5f - Main.screenPosition;
        if (Main.gameMenu) {
            var pose = new WingMotion();
            pose.Update(player.direction, 0f, 0f, false, false, player.width);
            if (VortexDisplay.CurrentDetail==EffectDetail.Reduced)
                CelestialArt.Rig.ReducedBack(pose,player.direction,1,Main.GlobalTimeWrappedHourly,0,false,true,default,0,null);
            else
                CelestialArt.Rig.Back(pose, player.direction, 1, Main.GlobalTimeWrappedHourly, 0, false, true, 0, false);
            // UICharacter already scales the entire player. Use the same
            // folded atlas, anchor and relative size as /pz hide in-world.
            CelestialArt.Emit(anchor, drawInfo.DrawDataCache, compact: ZenithMotion.Compact(pose, 1f),
                opacity:opacity.Effects,wingOpacity:opacity.Wings);
            return;
        }
        var vortex=player.GetModPlayer<VortexPlayer>();
        var settings=ModContent.GetInstance<VortexDisplay>();
        var flight = state.Wings ? state.Volley.Flight : default;
        if (flight.Active)
            flight = flight with { Origin = flight.Origin - player.Center, Focus = flight.Focus - player.Center };
        if (settings.Detail==EffectDetail.Reduced) {
            int g=(int)player.gravDir;
            var pose=solo ? pet.Solo : state.Motion;
            CelestialArt.Rig.ReducedVisible(pose,player.direction,g,Main.GlobalTimeWrappedHourly,
                state.VisibleLayers,state.Full,solo || HasWings(player),flight,state.LensStage,
                state.Full ? player.GetModPlayer<StarRite>() : null,opacity.Effects>0,opacity.Wings>0,pet.LocalOffset);
            CelestialArt.EmitPlayer(anchor,drawInfo.DrawDataCache,g,ZenithMotion.Compact(pose,1f)>.5f ? 1f : 0f,opacity.Effects,opacity.Wings);
            pet.ReportPose(state.Full,solo?1:state.Carrier,CelestialArt.Rig.Parts.Count);
            vortex.ArmorBegin=drawInfo.DrawDataCache.Count;
            return;
        }
        if(solo){
            // One final-rank costume. No charge gems, attacks, second rack or
            // combat effects when the player is wearing unrelated equipment.
            int g=(int)player.gravDir;
            var viewer=Main.LocalPlayer.GetModPlayer<ZenithPlayer>();
            CelestialArt.Rig.Back(pet.Solo,player.direction,g,Main.GlobalTimeWrappedHourly,
                0,true,true,1f,false,flight:flight,bodyOpacity:viewer.BodyOpacity*.01f,
                showEffects:opacity.Effects>0,showWings:opacity.Wings>0,companionOnly:true);
            CelestialArt.EmitPlayer(anchor,drawInfo.DrawDataCache,g,opacity:opacity.Effects,wingOpacity:opacity.Wings);
            pet.ReportPose(state.Full,solo?1:state.Carrier,CelestialArt.Rig.Parts.Count);
            vortex.ArmorBegin=drawInfo.DrawDataCache.Count;
            return;
        }
        // The live weapon drives a short reversible fade, independent of
        // lingering recoil and render frame rate.
        var view=vortex.View;
        var dash=player.GetModPlayer<ZenithRush>();
        var rush=dash.DrawPose;
        var ink=state.Full && !player.mount.Active && state.Blink<=0 && state.Flash<=0?view.Phase*rush.Silhouette:0;
        if(opacity.Effects>0)dash.Prints.Paint(drawInfo.DrawDataCache,Main.GameUpdateCount,anchor,player.Center,ink);
        bool sight=view.Phase>0 && (settings?.SightLine ?? true) && vortex.Optic.Opacity>0;
        Vector2? sightPoint = state.Focus.Point - player.Center;
        if (sight && !view.Visible && TerraBotWard.HasPointer(player))
            sightPoint = Main.MouseWorld - player.Center;
        CelestialArt.Rig.Back(pet.Pose(state.Motion), player.direction, (int)player.gravDir, Main.GlobalTimeWrappedHourly,
            state.VisibleLayers, state.Full, HasWings(player), state.Carrier, state.Glow > 0, state.BladeCharge,
            Main.LocalPlayer.GetModPlayer<ZenithPlayer>().OffsetLens, flight, opacity.Effects>0 ? state.Whips.DrawView(player) : default, state.Flash > 0, state.VortexFacing,
            Main.LocalPlayer.GetModPlayer<ZenithPlayer>().BodyOpacity * .01f,
            view,(settings?.SpiritVisibility ?? 50)*.01f,sight,sightPoint is Vector2 gaze ? Regalia.Local(gaze,(int)player.gravDir) : null,vortex.Optic.Opacity,rush,player.GetModPlayer<EmpyreanPlayer>().View,
            Main.LocalPlayer.GetModPlayer<ZenithPlayer>().RearPoint,state.WardGrowth,state.SolarFrame,settings?.DefaultForm ?? ArmorForm.Zenith,
            player,Regalia.Local(ParryLayer.CastingHand(player),(int)player.gravDir),opacity.Effects>0,opacity.Wings>0);
        vortex.Sight=CelestialArt.Rig.Visor;
        var ascent=player.GetModPlayer<Ascension>();
        float visibility=1;
        if(ascent.LocalScene && player.itemAnimation==0 && !flight.Active && state.Flash<=0 &&
           state.Blink<=0 && state.Glow<=0 && rush.Fusion<=0 && player.velocity.Y==0){
            visibility=Ceremony.RestVisibility(ascent.Time);
        }
        CelestialArt.EmitPlayer(anchor, drawInfo.DrawDataCache, (int)player.gravDir,
            ZenithMotion.Compact(state.Motion, 1f - ZenithMotion.Ease(state.Carrier))*(1-rush.Fusion),opacity.Effects*visibility,opacity.Wings*visibility,
            FieldProjection.DisplayRack(player,ascent)?FieldProjection.RackOpacity(ascent.Time):-1);
        pet.ReportPose(state.Full,solo?1:state.Carrier,CelestialArt.Rig.Parts.Count);
        vortex.ArmorBegin=drawInfo.DrawDataCache.Count;
    }
}

public sealed class ParryLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => PlayerDrawLayers.AfterLastVanillaLayer;
    public override bool GetDefaultVisibility(PlayerDrawSet d)
    {
        if (d.headOnlyRender || !ApparitionLayer.AllowPose(d) || VortexDisplay.CurrentDetail!=EffectDetail.Full) return false;
        var state = d.drawPlayer.GetModPlayer<ZenithPlayer>();
        return state.Full && OpacityLink.Foreground>0 && (state.SolarFrame > 0 || state.Motion.FlowTick > 0 ||
            state.Motion.Stardust.Power > 0 || state.Motion.Wave.Level == 3 ||
            d.drawPlayer.GetModPlayer<VortexPlayer>().Blend>0 || d.drawPlayer.GetModPlayer<ZenithRush>().Pose.Visible ||
            d.drawPlayer.GetModPlayer<EmpyreanPlayer>().View.Wear>0);
    }

    internal static Vector2 CastingHand(Player player)
    {
        var arm = player.compositeFrontArm;
        Vector2 point = arm.enabled ? player.GetFrontHandPosition(arm.stretch, arm.rotation)
            : player.HandPosition ?? player.itemLocation;
        Vector2 relative = point - player.Center;
        if (!float.IsFinite(relative.LengthSquared()) || relative.LengthSquared() > 48f * 48f)
            relative = new Vector2(11 * player.direction, -4 * player.gravDir);
        return relative;
    }
    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        var player = drawInfo.drawPlayer;
        using var scope=new Ascent.Scope(player);
        var state = player.GetModPlayer<ZenithPlayer>();
        float opacity=OpacityLink.Foreground;
        if (!state.Full || state.Blink > 0 || opacity<=0) return;
        var viewer = Main.LocalPlayer.GetModPlayer<ZenithPlayer>();
        var phase=player.GetModPlayer<VortexPlayer>();
        phase.ArmorEnd=drawInfo.DrawDataCache.Count;
        // Visor follows the head but renders after the player. Its intensity
        // is independent of both opacity sliders.
        if (phase.Sight.Visible) {
            CelestialArt.Rig.SightOverlay(phase.Sight);
            CelestialArt.EmitPlayer(drawInfo.Position + player.Size * .5f - Main.screenPosition, drawInfo.DrawDataCache,(int)player.gravDir,opacity:opacity);
        }
        var surge=player.GetModPlayer<ZenithRush>().Pose;
        // The plume starts above real armor. Do not recolor or duplicate
        // it as a wearer layer in phase, dash or historical draw passes.
        var rogue=player.GetModPlayer<EmpyreanPlayer>().View;
        float smoke=rogue.Wear*surge.Silhouette*(1-Math.Max(surge.Flame,state.SolarHeat));
        if (smoke>0) {
            CelestialArt.Rig.WearerMist(player.direction,(int)player.gravDir,Main.GlobalTimeWrappedHourly,
                smoke,phase.Blend,state.Motion.Aerial.HeadLift);
            CelestialArt.EmitPlayer(drawInfo.Position+player.Size*.5f-Main.screenPosition,drawInfo.DrawDataCache,(int)player.gravDir,opacity:opacity);
        }
        // Only the idle carrier follows /pz hide. Both Solar doubles are
        // foreground actions with their own lifetime and blade animation.
        float vanguard=1-CelestialRig.GuardCover(state.Flash);
        if(surge.Blaze>0 && vanguard>0) {
            CelestialArt.Rig.SunGuard(surge,(int)player.gravDir,state.VisibleLayers,
                Main.GlobalTimeWrappedHourly,state.BladeCharge,vanguard);
            CelestialArt.EmitPlayer(drawInfo.Position + player.Size * .5f - Main.screenPosition,drawInfo.DrawDataCache,(int)player.gravDir,opacity:opacity);
        }
        if (state.Motion.FlowTick > 0 && surge.Silhouette>0) {
            CelestialArt.LightArmor(drawInfo.DrawDataCache, state.Motion.FlowTick, state.Carrier, state.Motion.Wave.Armor/9f, surge.Silhouette*opacity);
            CelestialArt.Rig.Focus(player.GetModPlayer<SpiritBond>().Pose(state.Motion), player.direction, (int)player.gravDir, Main.GlobalTimeWrappedHourly,
                state.Carrier, viewer.OffsetLens, Regalia.Local(CastingHand(player),(int)player.gravDir), state.Focus.Side, phase.Blend, surge.Silhouette);
            CelestialArt.EmitPlayer(drawInfo.Position + player.Size * .5f - Main.screenPosition, drawInfo.DrawDataCache,(int)player.gravDir,opacity:opacity);
        }
        var settings=ModContent.GetInstance<VortexDisplay>();
        var form=settings.DefaultForm;
        if (settings.ArmorLightOpacity>0 && (form!=ArmorForm.Zenith || state.SolarFrame > 0 ||
            state.Motion.Stardust.Power > 0 || state.Motion.Wave.Level == 3 || phase.Blend > 0 || surge.Blaze > 0)) {
            CelestialArt.Rig.WearerLights(state.Motion,player.direction,(int)player.gravDir,
                Main.GlobalTimeWrappedHourly,state.SolarHeat,surge,rogue.Wear,phase.Blend,
                phase.View.Flash,phase.Blend>0 ? ModContent.GetInstance<VortexDisplay>()?.PlayerInk(player) ?? .5f : 1f,form);
            CelestialArt.EmitPlayer(drawInfo.Position+player.Size*.5f-Main.screenPosition,drawInfo.DrawDataCache,(int)player.gravDir,opacity:opacity);
        }
        if (state.Flash <= 0) return;
        CelestialArt.Rig.Block(state.Flash, state.BlockSide, (int)player.gravDir, state.VisibleLayers + 1,
            Main.GlobalTimeWrappedHourly, state.BlockAwake, state.ParryCharge);
        CelestialArt.EmitPlayer(drawInfo.Position + player.Size * .5f - Main.screenPosition, drawInfo.DrawDataCache,(int)player.gravDir,opacity:opacity);
    }
}
