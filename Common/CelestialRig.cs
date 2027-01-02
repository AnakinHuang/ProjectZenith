using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ProjectZenith.Common;

// A pose contains no textures. The client draws it and the test fixture can
// inspect the same attachment points on a dedicated server.
public readonly record struct Piece(int Tile, Vector2 At, Vector2 Scale, float Angle, SpriteEffects Flip, Color Tint, int Shine = -1,
    float SweepPhase = 0f, float SweepWeight = 0f, float SweepOrigin = 0f, int Gravity = 1, int Palette = 0, int FlareFrame = 0, float Growth = 0, bool Wing = false, int BraceSide = 0)
{
    // Physical gauntlet scale, independent of perspective and blade length.
    internal float HandScale { get; init; }
    // Zero selects the legacy row for pieces outside the four-wing carrier.
    internal byte ArcRow { get; init; }
    public float Visibility(float dy=0f) => 1f-SweepWeight*(1f-
        StarSwing.Reveal(SweepPhase,(At.Y+dy-SweepOrigin)*Gravity));
}

public sealed partial class CelestialRig
{
    public const int Fractal = 32, Unbound = 33, Zenith = 34, Halo = 35, RadiantHalo = 43, SweepFrame = 51;
    internal const int VortexSwirl=SolarSeal+1;
    internal const float RestHiltY=2.25f;
    public const float ApparitionScale = 1.04f, GuardScale = .93f, EchoScale = .96f;
    public readonly List<Piece> Parts = new(64);

    // A projected pointing pose and a fused booster can open the blades
    // without changing the player's saved WingMotion. Attach the actual
    // perspective to the halo piece, including in reduced effects mode.
    private void SetArcPose(int pairs, WingMotion rack, float fusion)
    {
        if (pairs != 2) return;
        float spread = Math.Max(ZenithMotion.Aperture(rack), fusion);
        float cast = ZenithMotion.Ease(rack.Cast);
        int pose = fusion > 0f ? 2 : cast <= 0f ? 3 :
            cast >= .75f * spread ? 1 : cast > .25f * spread ? 0 : 3;
        int step = Math.Clamp((int)MathF.Round(spread * 8), 0, 8);
        Parts[^1] = Parts[^1] with { ArcRow = (byte)(1 + step * 4 + pose) };
    }
    private static readonly Color[] Glints = {
        new(255, 165, 90), new(126, 255, 184), new(113, 220, 255),
        new(218, 166, 255), new(255, 132, 200)
    };

    private void MarkWing(int from)
    {
        for(int i=from;i<Parts.Count;i++) Parts[i]=Parts[i] with { Wing=true };
    }

    private void Add(int tile, Vector2 at, float size, float angle, float opacity,
        SpriteEffects flip = SpriteEffects.None) =>
        Parts.Add(new Piece(tile, at, new Vector2(size), angle, flip, Color.White * Math.Clamp(opacity, 0f, 1f)));

    private void Ray(Vector2 at, Vector2 axis, float length, float width, Color tint) =>
        Parts.Add(new Piece(31, at, new Vector2(length, width), axis.ToRotation(), SpriteEffects.None, tint));

    private static Vector2 V(Vector2 point, int dir, int g) => new(point.X * dir, point.Y * g);

    private static Vector2 Torso(WingMotion m, float time) =>
        m.Follow + new Vector2(0, 1.25f * MathF.Sin(time * 3f));

    // Both draw passes must use the same moving origin, including during
    // the ten-tick transfer, opening animation and direction changes.
    internal static Vector2 HaloCenter(WingMotion m, float time, float carry, float aperture, bool offsetLens, float phase=0f)
    {
        var pivot = Vector2.Lerp(new Vector2(0, -22f + 3f * aperture), Torso(m, time) + new Vector2(0, -30), carry);
        pivot += ZenithMotion.HaloOffset(m.OnCarrier(carry,phase), carry);
        // /pz lens remains on the chosen side of the player even in B.
        if (offsetLens) pivot.X -= 34f * ZenithMotion.Side(m) * aperture;
        pivot.Y -= 15f * aperture * (offsetLens ? 1 : 1f - carry);
        return pivot;
    }

    public void Back(WingMotion m, int dir, int gravity, float time, int tier, bool full,
        bool wings, float transfer, bool awake, int bladeCharge = -1, bool offsetLens = false,
        WingFlight flight = default, StarSwing whip = default, bool blocking = false, int focus = 0, float bodyOpacity = 1f,
        MirrorPose mirror = default, float phaseBody = .50f, bool sight = true, Vector2? sightPoint = null, float optic = 1f, RushPose rush = default, RogueView rogue = default, bool rearPoint = true,
        float growth = 0, int guardTicks = 0, ArmorForm form = ArmorForm.Zenith, Player actor = null, Vector2 hand = default,
        bool showEffects = true, bool showWings = true, bool companionOnly = false)
    {
        Parts.Clear();
        Visor = default;
        if(!showEffects && !showWings)return;
        if(!full){mirror=default;rush=default;}
        float mix=rush.Fusion;
        float returning=rush.Silhouette;
        if(showEffects && rush.Wake>0)Backdraft(rush,gravity,bodyAnchor:Torso(m,time),carry:transfer);
        if(showEffects && mix>0)Wake(rush,gravity,mix);
        int rigStart=Parts.Count;
        float fade=mirror.Phase;
        int jade=(int)MathF.Round(fade*9);
        float cover=blocking ? (guardTicks>0 ? GuardCover(guardTicks) : 1) : 0;
        if (cover>0 || m.Cast>0) mirror=mirror with { Raise=m.Cast>0 ? 0 : mirror.Raise*(1-cover) };
        bool firing=mirror.Visible;
        int shown=Ascension.DisplayRank(false),wingStage=Ascension.DisplayRank(true);
        int visiblePairs=Ascent.PairCount(wings?wingStage:shown);
        if(shown<Ascent.Rank && shown<5) {
            tier=Math.Min(tier,Ascent.Shields(shown));
            growth=0;
        }
        bool ready = full && tier >= 4;
        tier = Math.Clamp(tier, 0, 3);
        growth = !full || ready ? 0 : Math.Clamp(growth,0,.98f);
        float inlay = tier==3 ? growth : 0;
        var wearer=full ? actor?.GetModPlayer<ZenithPlayer>() : null;
        float guardHeat = full ? Math.Max(BlockHeat(guardTicks),wearer?.Sun.Handoff(guardTicks) ?? 0) : 0;
        float heat = Math.Max(rush.Flame,guardHeat);
        var passive=full && !blocking ? ArmorTheme.Passive(form,m,guardHeat,rush,rogue.Wear,fade) : ArmorForm.Zenith;
        // Follow the first push-off, then cool on the same clock as the
        // solar armor. A rift crossing never borrows this emblem.
        float eclipse = Math.Max(heat,.87f*rush.Blaze)*(1-mix);
        float carry = ZenithMotion.Ease(transfer);
        var flip = gravity < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        var body = Torso(m, time)*(1-mix);
        var rite=full ? actor?.GetModPlayer<StarRite>() : null;
        float stroke=wearer?.Stroke ?? 0;
        bool holding=actor==null || NebulaCharge.IsSpell(actor.HeldItem);
        if (stroke>0 && holding) m.Cast=Math.Max(m.Cast,ZenithMotion.Ease(stroke*10));
        bool magic = full && m.Cast > 0 && holding;
        if (!holding) m.Cast=0;
        var waveLight = full ? m.Wave : default;
        float red = full ? rogue.Wear : 0;
        // Pointing and engraving use the same projection, but only the
        // gesturing hand yields to a block. The reticle stays seated.
        float projection = magic || firing ? 0 : rogue.Point*red;
        float point = projection*(1-cover);
        // Only borrow the projection geometry. Do not start a spell,
        // fill empty sockets, generate mana or consume the wing volley.
        if (projection>0) m.Cast=projection;
        float aperture = magic || projection>0 ? ZenithMotion.Ease(m.Cast) : 0;
        float offset = offsetLens ? aperture : 0f;
        float compact = ZenithMotion.Compact(m, 1f - carry);
        // Phase borrows A only for the attachment projection. The underlying
        // B turn keeps tracking the apparition, ready for a smooth return.
        var ring = HaloCenter(m, time, carry, aperture, offsetLens, fade);
        // The star gate stays at the shared projectile origin through
        // the last link. If another class takes the rack, leave a fading
        // star rim behind, exactly where the mouth was before the split.
        float transferStar=rite?.Transfer ?? 0;
        float dial=rite?.Dial ?? 0;
        // Match the preview's 49 px of headroom before opening the gate.
        // Until the twelfth mark only the height changes. Keep the full
        // sideways transfer for the eye, including with a hidden carrier.
        float liftDial=ZenithMotion.Ease(dial);
        var ceremonyRing=ring-Vector2.UnitY*((28-9*carry)*liftDial);
        if(transferStar>0)ceremonyRing=Vector2.Lerp(ceremonyRing,rite.Dock,transferStar);
        // Passive Vortex can remain on while holding a whip. Its spiral
        // shares one halo. Only a lens or a moving rack needs a second rim.
        float separateGate=Math.Max(aperture,mix);
        ring=Vector2.Lerp(ceremonyRing,ring,separateGate);
        float starFace=Math.Max(liftDial,transferStar)*(1-separateGate);
        // Keep the four guard gems above the emerging neck, including
        // while a rift borrows the swords below it.
        var wardAnchor=Vector2.Lerp(ring,ceremonyRing,Math.Max(liftDial,transferStar));
        wardAnchor.Y-=MathHelper.Lerp(dial*12,29,transferStar);
        // Only the rack travels to the pommel. Preserve the coordinates
        // used by active seals, targeting and the streams' exchange point.
        var classRing=ring;
        if(mix>0)ring=Vector2.Lerp(ring,new Vector2(-rush.Side*Pommel,0),mix);
        // Only an actively charging lens can leave cones at empty grips.
        // A volley on its own, a folding lens and the palm tail leave none.
        float conePower = showEffects && magic && m.Charging ? aperture*(1-mix) : 0f;
        var rackView = m.OnCarrier(carry,fade);
        if (rite!=null && !magic && projection==0 && !firing)
            rackView.Cast=Math.Max(rackView.Cast,rite.Pose*(1-separateGate));
        if (showWings && (wings || flight.Active) || conePower > 0) {
            // An echo can launch on the very same tick. Only the volley
            // steers the blades until they have returned to the rack.
            if (flight.Active) rackView.Departure = 0;
            int nearSide = rackView.Facing == m.Facing ? dir : Math.Sign(rackView.Facing);
            Span<WingBlade> rack = stackalloc WingBlade[6];
            ZenithMotion.Wings(rack, rackView, time, ring, 1f - carry,visiblePairs);
            foreach (WingBlade site in rack) {
                if(site.Index%3>=visiblePairs)continue;
                WingBlade sword=mix>0?OpenRift(site,ring,mix,visiblePairs):site;
                int t = flight.LocalTime(sword.Index);
                // Begin with the exposed bank so the first charge reads on
                // either facing. Light its opposite before the next pair.
                int shine = ((int)(time * 15f) + 2 * WingFlight.Order(sword.Index)) & 15;
                if ((!showWings || !wings) && conePower > 0)
                    VacantSocket(sword,V(sword.Grip,1,gravity),(sword.Angle*gravity).ToRotationVector2(),conePower,waveLight.Power);
                if (showWings && flight.Active && t < WingFlight.Travel) {
                    FlyingBlade(sword, flight, t, gravity, wings, shine, wings ? conePower : 0f,waveLight.Power);
                    continue;
                }
                if (!showWings || !wings) continue;
                int visibleSlot = nearSide > 0 ? (sword.Index + 3) % 6 : sword.Index;
                bool lit = WingFlight.Order(visibleSlot) < flight.Cells;
                DrawPinion(V(sword.Grip, 1, gravity), sword.Scale, sword.Angle * gravity,
                    sword.Light*rush.Veil, wingStage==2 && m.LiftAge is >0 and <=15 ? m.LiftAge : lit ? shine : -1);
            }
            // The centered lens sits behind the helm. Carry the charge along
            // the actual sword axes so it also reads outside the silhouette.
            if (showEffects && magic && mix<1 && (wings || conePower > 0)) {
                float wave = ChargePhase(m.CastAge);
                float sweep = ZenithMotion.Ease(wave / .74f);
                float strength = .86f * m.Cast * MathF.Sin(MathHelper.Pi * sweep) * returning;
                if (strength > .01f) {
                    foreach (WingBlade sword in rack) {
                        if(sword.Index%3>=visiblePairs)continue;
                        var axis = V(sword.Angle.ToRotationVector2(), 1, gravity);
                        Vector2 at = V(sword.Grip, 1, gravity) + axis * (sword.Scale * (38f - sweep * 36f));
                        Ray(at, new Vector2(-axis.Y, axis.X), 6f, 2f, NebulaLight.Dye(new Color(139, 255, 246),new Color(255,178,255),waveLight.Power) * strength);
                    }
                }
            }
        }
        var stars=full ? m.Stardust : default;
        // Keep the running lens and a phase dash legible while a previous
        // item fades away. The crest can also ride the hidden, wingless ring.
        int ringIndex=-1;
        float dust=stars.Power*(1-aperture);
        float starlight=Math.Max(transferStar,dial);
        if (showEffects && (carry > 0 || wings || magic || ready || mix>0 || dust>0 || red>0 || inlay>0 || eclipse>0 || starlight>0))
        {
            float tilt=ZenithMotion.Side(rackView)*(1-ZenithMotion.Aperture(rackView))*(1-starFace);
            float yaw=tilt*(1-mix);
            // The gold bevel and blue inlay share a single reflected face.
            // Leave both wing banks and the center of rotation untouched.
            var face = flip | (yaw > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
            int baseSlot=ready ? RadiantHalo : Halo;
            int faceFrame=(int)MathF.Round(MathHelper.Lerp(ZenithMotion.HaloFrame(rackView),7,starFace));
            int slot=baseSlot+(int)MathF.Round(MathHelper.Lerp(faceFrame,7,mix));
            float brightness = ready ? .96f + .04f * MathF.Sin(time * 4f) : wings ? .98f : Math.Max(carry, m.Cast);
            if (!wings && !ready) brightness=Math.Max(brightness,Math.Max(eclipse,starlight));
            brightness=Math.Max(Math.Max(brightness,mix),Math.Max(inlay,Math.Max(dust,red)))*rush.Veil;
            Add(slot, V(ring, 1, gravity), 1f - .12f * compact*(1-mix), -.095f * yaw * gravity * m.Run, brightness, face);
            SetArcPose(visiblePairs,rackView,mix);
            ringIndex=Parts.Count-1;
            if(inlay>0)Parts[ringIndex]=Parts[ringIndex] with {Growth=inlay};
            var ringPiece=Parts[ringIndex];
            int firstMotif=Parts.Count;
            if (jade>0 && red<.01f) {
                Parts[^1] = Parts[^1] with { Palette = -jade };
                VortexRing(V(ring,1,gravity),yaw,1f-.12f*compact*(1-mix),gravity,time,fade*brightness*(1-.74f*dust));
            }
            else if (waveLight.Ring>0) Parts[^1] = Parts[^1] with { Palette = waveLight.Ring };
            var readout=ringPiece;
            float detailPower=Math.Max(aperture,Math.Max(dust,red));
            if(mix>0 && detailPower>0) {
                // Keep the original perspective, even at full fusion. A
                // ceremony already supplies its own rim when the two split.
                readout=ringPiece with {
                    At=V(classRing,1,gravity), Scale=new Vector2(1-.12f*compact),
                    Angle=-.095f*tilt*gravity*m.Run, Tile=baseSlot+faceFrame,
                    Flip=flip|(tilt>0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None),
                    Tint=Color.White*MathHelper.Lerp(brightness,.78f,mix)
                };
                float rim=.65f*detailPower*mix*(1-starlight);
                if(rim>.001f)Parts.Add(readout with {Tint=Color.White*rim,Growth=0});
            }
            if(dust>.001f) {
                var chart=readout;
                if(starlight>0 && separateGate>0) {
                    float split=separateGate*starlight;
                    chart=readout with {
                        At=V(Vector2.Lerp(classRing,ceremonyRing,starlight),1,gravity),
                        Tile=baseSlot+(int)MathF.Round(MathHelper.Lerp(faceFrame,7,split)),
                        Angle=readout.Angle*(1-split),
                        Tint=Color.Lerp(readout.Tint,Color.White*.86f,split)
                    };
                }
                Constellation(chart,time,stars,dust*(1-red));
                Motes(chart,time,gravity,dust*(1-red)*(.76f+.24f*stars.Flash),false);
            }
            if(magic && waveLight.Level==3)
                Motes(readout,time,gravity,waveLight.Seal*aperture,true);
            if(red>.001f)Orbit(readout,time,rogue,aperture*projection);
            if (eclipse>0) {
                // Let the rim and armor report the block. A live class keeps
                // its readout, including during the post-hit solar afterglow.
                float detail = Math.Max(magic ? aperture : 0, Math.Max(fade,Math.Max(dust,red)));
                if (starlight>0) detail=1;
                FadeMotif(firstMotif,.16f*eclipse);
                Eclipse(ringPiece,guardTicks,rush,eclipse,1-.80f*detail);
            }
        }
        // Keep a continuous path from the live Nebula reticle to the
        // moving pommel while the hands and the wearer fold into the rift.
        if (showEffects && magic && mix>0 && aperture>0) {
            var a=V(classRing,1,gravity);
            var b=V(ring,1,gravity);
            float alpha=mix*aperture*rush.Veil;
            if (Vector2.DistanceSquared(a,b)>400f && alpha>.025f) {
                float q=(m.CastAge%WingMotion.LensPeriod)/(float)WingMotion.LensPeriod;
                Thread(a,b,.48f*alpha,false,waveLight.Power);
                Thread(Vector2.Lerp(a,b,Math.Max(0,q-.2f)),Vector2.Lerp(a,b,q),
                    alpha*MathF.Sin(MathHelper.Pi*q),false,waveLight.Power);
            }
        }
        if (showEffects && mix>0)RiftSword(rush,gravity,time,mix);
        if (showEffects && magic)
            Lens(classRing, gravity, m.CastAge, aperture, waveLight);
        if (showEffects && wearer!=null) {
            var origin=V(classRing,1,gravity);
            // The palm becomes the core of the travelling blade. Neither
            // a conversion nor a running cast restarts on reformation.
            hand=Vector2.Lerp(hand,Vector2.Zero,mix);
            var pulse=StreamPulse.Sample(actor.GetModPlayer<TwinStreams>());
            if (magic && stroke>0) {
                float beams=stroke>=1 ? waveLight.Beams : 0;
                OuterSeal(origin,gravity,stroke,1,hand,beams,time,waveLight.Closure,1-pulse.Power);
                // During the grace period the seal can still be closed even
                // after the ordinary casting beams have faded.
                if (stroke>=1 && pulse.Power>0) StreamRays(pulse,origin,gravity,hand,1);
            }
            Streams(pulse,origin,V(body,1,gravity),dir,gravity,carry);
        }
        int fadeFrom=Parts.Count;
        if (showWings && m.Aerial.RideTicks!=0) {
            SkyBlade(m, dir, gravity, full ? carry : 0f, body);
            MarkWing(fadeFrom);
        }
        bool activeWhip = full && whip.Active;
        int chest = full && (focus == 1 || focus == -1) ? focus : dir;
        if (firing) chest=mirror.Facing;
        if (point>0 && Math.Abs(Mount(rogue.Aim,gravity).X-body.X)>2) chest=Math.Sign(Mount(rogue.Aim,gravity).X-body.X);
        bool separate = activeWhip && (firing || blocking || magic || point>0 || whip.Side(chest) != chest);
        // A hidden apparition materialises for a single swing. The halo
        // and wings stay at the independently controlled carrier anchor.
        float bodyLight = activeWhip && !firing ? NativeLash.Opacity : carry*.95f;
        if (firing) bodyLight = MathHelper.Lerp(.84f*mirror.Raise,.95f,carry);
        if (point>0) bodyLight=Math.Max(bodyLight,.88f*point);
        if (fade>0) bodyOpacity = MathHelper.Lerp(bodyOpacity,phaseBody,fade);
        if (showEffects && full && bodyLight > 0) {
            if (!rush.Visible && m.Dash.Remaining > 0) Dash(m.Dash, gravity, tier, time, carry, bladeCharge);
            int firstPlate = Parts.Count;
            // Counter the mirrored torso so the hilt stays in place while
            // hands trade jobs. Keep the point clear of the wearer.
            float hilt=chest==dir ? -3f : 3f;
            float tilt=chest==dir ? 0f : .09f*whip.Release;
            var grip=new Vector2(hilt,RestHiltY);
            float angle=MathHelper.PiOver2-tilt;
            if (point>0) {
                Vector2 local=V(Mount(rogue.Aim,gravity)-V(body,1,gravity),chest,gravity).RotatedBy(-.045f*m.Run);
                float lift=MathF.Sin(point*MathHelper.Pi);
                Vector2 reach;
                if (rearPoint) {
                    // Work from the far socket. Shorten the reach for very
                    // close targets instead of pointing beyond their centers.
                    Vector2 socket=new(11,-12);
                    var delta=local/ApparitionScale-socket;
                    reach=socket+delta.SafeNormalize(Vector2.UnitX)*Math.Min(29,delta.Length()*.68f);
                } else reach=new Vector2(14,-6)+local.SafeNormalize(Vector2.UnitX)*7;
                grip=Vector2.Lerp(grip,reach,point);
                grip.Y-=lift*7;
                var tip=local-grip*ApparitionScale;
                float target=rearPoint?tip.ToRotation():MathF.Atan2(tip.Y,Math.Max(.01f,tip.X));
                angle=MathHelper.Lerp(angle,target,point)-.35f*lift;
            }
            Body(V(body, 1, gravity), chest, gravity, tier, time, ApparitionScale, .045f * m.Run,
                grip,angle,.825f+.08f*point,awake,bodyLight,bladeCharge,m.Aerial.HeadLift,
                activeWhip && !separate ? whip : default, chest != dir, mirror, rearPoint?point:0, point>0);
            if(tier<3 && growth>0) {
                // Mark the main body alone. Independent parries, echoes and
                // attacking doubles retain the equipment they launched with.
                for(int i=firstPlate;i<Parts.Count;i++){
                    var piece=Parts[i];
                    if(piece.Tile is >=0 and <16 && (piece.Tile&3)==tier)
                        Parts[i]=piece with {Growth=growth};
                }
            }
            if (sight && optic>0 && fade>0 && cover<1 && (!magic || optic<1) && bodyOpacity>0 && (carry>0 || firing)) {
                // Use the actual projected helmet transform, including flight pitch.
                for (int i=firstPlate;i<Parts.Count;i++) {
                    Piece helmet=Parts[i];
                    if (helmet.Tile is < 4 or > 7) continue;
                    Visor = VisorTrace.Aim(helmet,chest,gravity,mirror,carry,sightPoint,time,optic*returning*(1-cover));
                    break;
                }
            }
            // Relight only this body's plates, never a second silhouette or
            // the swords. Their original pixel alpha controls the highlight.
            int elapsed = m.FlowTick - 1 - WingMotion.InletTicks;
            if (elapsed > 0 && elapsed < WingMotion.BodyTicks * carry) {
                int endPlate = Parts.Count;
                for (int i = firstPlate; i < endPlate; ++i) {
                    var plate = Parts[i];
                    if (plate.Tile >= 18) continue;
                    int band = plate.Tile < 4 ? 0 : plate.Tile < 12 ? 1 : 2;
                    float stage = elapsed / Math.Max(carry, .01f);
                    Color flash = PlateLight(stage, band, plate.Tint.A, waveLight.Spirit/9f);
                    if (flash.A > 0) Parts.Add(plate with { Tint = flash });
                }
            }
            // Restrict the setting to the manifested body. The First
            // Fractal grip and blade, shields, attacking doubles, halo
            // and detached whip arm keep their independent visibility.
            if (bodyOpacity < 1f || waveLight.Spirit > 0 || jade>0 || firing && carry<1) {
                float alpha = Math.Clamp(bodyOpacity,0,1);
                for(int i=firstPlate;i<Parts.Count;++i) {
                    var part = Parts[i];
                    if (part.Tile is >= 0 and <= 26 or 28) {
                        float ink=alpha;
                        if (firing && carry < 1) {
                            // Dissolve from muzzle to shoulder without detaching the halo.
                            float along=Vector2.Dot(part.At-V(body,1,gravity),mirror.Aim);
                            float weight=ZenithMotion.Ease(mirror.Raise*1.35f-.32f*Math.Clamp((along+14)/48,0,1));
                            ink*=MathHelper.Lerp(weight,1,carry);
                            if(part.Tile==18)ink*=carry;
                        }
                        Parts[i]=part with { Tint = part.Tint * ink, Palette = jade>0 ? -jade : waveLight.Spirit };
                    }
                }
            }
            if(red>0) Cinders(V(body,1,gravity),chest,gravity,time,red*(1-heat)*bodyLight*MathF.Sqrt(bodyOpacity),true,m.Aerial.HeadLift);
            var strobe=PlateAura(m,guardHeat,rush,rogue.Wear,fade,mirror.Flash,passive,out var fire);
            float opacity=bodyLight*MathF.Sqrt(Math.Clamp(bodyOpacity,0f,1f));
            SpiritLights(firstPlate,chest,gravity,time,strobe,opacity);
            if(fire.Power>0)SpiritLights(firstPlate,chest,gravity,time,fire,opacity);
            if (activeWhip) {
                Lash(V(body,1,gravity),dir,gravity,tier,m.Run,whip,separate);
                // The sweep includes the grip, afterimage and sword, but
                // never the player's halo, wings, charge gems or other casts.
                if (!firing && point==0 && carry<1f && (whip.Phase<.35f || whip.Phase>.65f)) {
                    for(int i=firstPlate;i<Parts.Count;i++)
                        Parts[i]=Parts[i] with { SweepPhase=whip.Phase, SweepWeight=1-carry,
                            SweepOrigin=body.Y*gravity, Gravity=gravity };
                }
            }
        }
        // Fade the restored silhouette in step with the blade. Keep the
        // entrance echoes and the four status gems readable throughout.
        if(returning<1)for(int i=fadeFrom;i<Parts.Count;i++)Parts[i]=Parts[i] with {Tint=Parts[i].Tint*returning};
        if (showEffects && rite!=null) {
            float ghost=starlight*Math.Max(separateGate,1-returning);
            if(ghost>.001f)
                Add(Halo+7,V(ceremonyRing,1,gravity),1,0,.86f*ghost,flip);
            StarCeremony(rite,V(ceremonyRing,1,gravity),V(body,1,gravity),chest,gravity,
                returning*(1-aperture),guardHeat);
        }
        if(heat>0)SolarPalette(rigStart,Parts.Count,heat);
        if (full) {
            if(stars.Level>0 && heat<=0)StellarPalette(rigStart,stars.Level);
            if(red>0 && heat<=0) Crimson(rigStart,red*(1-mix));
            if(passive!=ArmorForm.Zenith)TintCommon(rigStart,passive);
            if (!showEffects) return;
            // Resolve once, after all class transitions. The four stones
            // share the halo's exact atlas step, including solar half-tones.
            // With the rig stowed the last fading charge remains legible.
            int tone=ringIndex>=0 ? Parts[ringIndex].Palette :
                heat>0 ? SolarTone(heat) :
                jade>0 ? -jade : passive!=ArmorForm.Zenith ? ArmorTheme.Tone(passive) : waveLight.Ring;
            int sockets=companionOnly ? 0 : Math.Clamp(shown-1,0,4);
            for (int i = 0; i < sockets; i++) {
                float horizontal = (i - (sockets-1)*.5f) * 12f;
                Vector2 at = V(wardAnchor + new Vector2(horizontal * (1 - .10f * offset - .10f * compact), (Math.Abs(horizontal) > 10 ? -28 : -31) - 22 * offset + 3f * compact), 1, gravity);
                bool charged = i == 3 ? ready : tier > i;
                Color tint = charged ? Color.White
                    : new Color(98, 89, 124, 207);
                Parts.Add(new Piece(27, at, new Vector2(i == 3 ? 1.08f : .90f), 0, flip, tint, i == 3 ? (ready ? 1 : 0) : -1, Palette:tone, Growth:!charged && i==tier ? growth : 0));
            }
        }
    }

    // A single unadorned silhouette leaves the apparition, then dissolves.
    // The aim and starting shoulder are latched even if the cursor reverses.
    private void Dash(ApparitionDash dash, int gravity, int tier, float time, float carry, int bladeCharge)
    {
        float age = ApparitionDash.Duration - dash.Remaining;
        float exit = ZenithMotion.Ease(age / ApparitionDash.PauseStart);
        float t = Math.Max(0f, (age - ApparitionDash.PauseEnd) /
            (ApparitionDash.Duration - ApparitionDash.PauseEnd));
        float fade = .75f * exit * (1f - ZenithMotion.Ease((t - .30f) / .70f)) * carry;
        if (fade <= 0) return;
        // Pull clear of the shoulder, hold for six ticks, then accelerate.
        Vector2 origin = dash.Origin + dash.Course * (32f * exit + 106f * t * (.52f + .48f * t));
        int side = dash.Facing;
        float pitch = MathF.Atan2(dash.Course.Y * gravity, Math.Abs(dash.Course.X));
        float lean = .27f + .17f * MathF.Sin(pitch);
        int start = Parts.Count;
        Body(origin, side, gravity, tier, time, .94f - .18f * t, lean,
            new Vector2(15, -4), pitch - lean, .68f, false, fade, bladeCharge);
        for (int i = start; i < Parts.Count; i++) {
            var part = Parts[i];
            var tint = part.Tint;
            tint.R = (byte)(tint.R * .77f);
            tint.G = (byte)(tint.G * .96f);
            Parts[i] = part with { Tint = tint };
        }
    }

    private static float ChargePhase(int age) => age <= 8 ? age / 8f : (age - 8) % WingMotion.LensPeriod / (float)WingMotion.LensPeriod;

    // Six light paths feed a contracting inner aperture. After the initial
    // convergence the light returns in 30-tick waves. No dust or extra shots.
    private void Lens(Vector2 ring, int gravity, int age, float power, NebulaLight hue)
    {
        float phase = ChargePhase(age);
        float pulse = 1f - ZenithMotion.Ease(Math.Min(phase, 1f - phase) * 3f);
        float radius = 13f - 6f * power + 1.4f * (1f - pulse);
        float drift = MathHelper.Pi / 6f + .35f * (1f - power);
        float seal = hue.Seal;
        Color edge = NebulaLight.Dye(new Color(78,226,246),new Color(220,98,255),hue.Power)
            * (power * (.58f + .25f * pulse) * (1-.86f*seal));
        Color streak = NebulaLight.Dye(new Color(207,255,250),new Color(255,194,255),hue.Power)
            * (power * (.35f + .65f * MathF.Sin(MathHelper.Pi * phase)) * (1-.67f*seal));
        Vector2 center = V(ring, 1, gravity);
        for (int i = 0; i < 6; i++) {
            float angle = i * (MathHelper.Pi / 3f);
            var radial = V(angle.ToRotationVector2(), 1, gravity);
            var edgeNormal = V((angle + drift).ToRotationVector2(), 1, gravity);
            var tangent = new Vector2(-edgeNormal.Y, edgeNormal.X);
            Ray(center + edgeNormal * (.8660254f * radius), tangent, radius + .6f, 1.1f, edge);
            Ray(center + radial * MathHelper.Lerp(15.5f, 3.5f, phase), radial, 3.6f, 1.5f, streak);
        }
        Inscribe(center, gravity, age, power, pulse, hue);
        Spark(center,(.7f+.33f*pulse)*power*(1-.55f*seal),power,hue.Power);
    }

    // FNA uses premultiplied alpha. A small alpha with brighter RGB lets
    // engraved highlights catch the wave while leaving dark lines intact.
    public static Color PlateLight(float elapsed, int band, byte sourceAlpha, float shade = 0f)
    {
        if (elapsed <= 0 || elapsed >= WingMotion.BodyTicks || sourceAlpha == 0) return Color.Transparent;
        elapsed = SpreadPhase(elapsed/WingMotion.BodyTicks)*10f;
        float peak = 3.25f + band * 1.35f;
        float gain = ZenithMotion.Ease(1 - MathF.Abs(elapsed - peak) / 3.3f);
        return NebulaLight.Dye(new Color(38,132,169,12),new Color(152,52,204,12),shade) * (gain * sourceAlpha / 255f);
    }

    // Light propagates from a dorsal focus into the crown, spaulders,
    // chest and lower plates. Each path then contracts to a common point.
    // All offsets are in the wearer's local space, mirrored before drawing.
    private static readonly Vector2[] DivineNodes = {
        new(-2, -25), new(-15, -11), new(11, -12), new(4, -5), new(-2, 10)
    };
    private static readonly Vector2[] ArmorNodes = {
        new(-1, -18), new(-10, -7), new(8, -6), new(4, 0), new(-2, 12)
    };
    private void Thread(Vector2 start, Vector2 end, float strength, bool gold, float hue = 0f)
    {
        Vector2 axis = end - start;
        float length = axis.Length();
        if (length < .18f || strength < .01f) return;
        var glow = gold ? new Color(252, 169, 47) : NebulaLight.Dye(new Color(31,174,249),new Color(192,60,255),hue);
        var core = gold ? new Color(255, 239, 169) : NebulaLight.Dye(new Color(158,255,250),new Color(255,211,255),hue);
        Ray((start + end) * .5f, axis, length + .7f, 2.65f, glow * (.38f * strength));
        Ray((start + end) * .5f, axis, length + .35f, 1.08f, core * strength);
    }

    private void Spread(Vector2 entry, Vector2 exit, Vector2 body, int dir, int gravity,
        float lean, float size, float cycle, float power, bool divine, float hue)
    {
        var nodes = divine ? DivineNodes : ArmorNodes;
        cycle = SpreadPhase(cycle);
        bool inward = cycle > .5f;
        float u = ZenithMotion.Ease(inward ? cycle * 2 - 1 : cycle * 2);
        float coverage = inward ? 1 - u : u;
        for (int i = 0; i < nodes.Length; i++) {
            var contact = body + V(nodes[i].RotatedBy(lean) * size, dir, gravity);
            var point = inward ? Vector2.Lerp(contact, exit, u) : Vector2.Lerp(entry, contact, u);
            // Avoid drawing five bright pixels on top of one another at the
            // transfer points. Thin outer traces remain visible at full spread.
            float pulse = power * Math.Min(1, coverage * 4);
            var tail = Vector2.Lerp(point, inward ? contact : entry, .58f);
            Thread(tail, point, pulse * .85f, i == 1 || i == 2, hue);
            if (pulse > .02f) Spark(point,.28f+.12f*coverage,pulse*.89f,hue);
        }
        Spark(inward ? exit : entry,.75f-.4f*coverage,power*(1-coverage),hue);
    }

    public void Focus(WingMotion m, int dir, int gravity, float time, float transfer, bool offsetLens, Vector2 hand, int focus = 0, float phase = 0, float visibility = 1)
    {
        Parts.Clear();
        if (m.FlowTick <= 0 || !float.IsFinite(hand.LengthSquared())) return;
        int age = m.FlowTick - 1;
        float carry = ZenithMotion.Ease(transfer);
        var playerBack = V(new Vector2(-8, -6), dir, gravity);
        var torso = V(Torso(m, time), 1, gravity);
        int chest = focus is -1 or 1 ? focus : dir;
        var deityBack = torso + V(new Vector2(-12, -11).RotatedBy(.045f * m.Run) * ApparitionScale, chest, gravity);
        var inlet = Vector2.Lerp(playerBack, deityBack, carry);
        // Hiding the apparition omits its portion of the wave entirely.
        float arrival = WingMotion.PlayerArrival(carry);
        float local = age - arrival;
        if (age < WingMotion.InletTicks) {
            var ring = V(HaloCenter(m, time, carry, ZenithMotion.Ease(m.Cast), offsetLens, phase), 1, gravity);
            float progress = ZenithMotion.Ease(age / (float)WingMotion.InletTicks);
            var head = Vector2.Lerp(ring, inlet, progress);
            Thread(Vector2.Lerp(ring, head, .38f), head, .94f, false,m.Wave.Power);
            Spark(head,.77f,1f,m.Wave.Power);
        } else if (local < 0) {
            Spread(inlet, playerBack, torso, chest, gravity, .045f * m.Run, ApparitionScale,
                (age - WingMotion.InletTicks) / (arrival - WingMotion.InletTicks), carry, true, m.Wave.Spirit/9f);
        } else if (local < WingMotion.BodyTicks) {
            Spread(playerBack, hand, Vector2.Zero, dir, gravity, 0, 1, local / WingMotion.BodyTicks, 1f, false,m.Wave.Armor/9f);
        } else {
            Palm(hand, local - WingMotion.BodyTicks,m.Wave.Hand);
        }
        if (m.PalmTail > 0)
            Palm(hand, m.PalmTail - 1 - arrival - WingMotion.BodyTicks,m.Wave.Hand);
        if(visibility<1)FadeMotif(0,1-visibility);
    }

    private void Palm(Vector2 hand, float age, float hue)
    {
        if (age < 0 || age >= WingMotion.PalmTicks) return;
        float flash = 1 - ZenithMotion.Ease(age / WingMotion.PalmTicks);
        Spark(hand,.58f + .42f * flash,flash,hue);
        Ray(hand, Vector2.UnitX, 13f * flash, 1.2f, NebulaLight.Dye(new Color(194,255,255),new Color(255,228,255),hue)*flash);
        Ray(hand, Vector2.UnitY, 9f * flash, 1f, NebulaLight.Dye(new Color(119,246,255),new Color(241,149,255),hue)*flash);
    }

    // A visual afterimage centered on the player. No world-coordinate warp.
    public void Blink(int remaining, int gravity)
    {
        Parts.Clear();
        if (remaining <= 0) return;
        int age = ZenithMotion.BlinkTicks - remaining;
        float vanish = 1f - ZenithMotion.Ease(Math.Abs(age - 4) / 4f);
        float returnLight = 1f - ZenithMotion.Ease(Math.Abs(age - 15) / 9f);
        float flash = .86f * vanish + .56f * returnLight;
        float size = .69f + .50f * flash;
        Add(RadiantHalo + 7, Vector2.Zero, size, 0f, .8f * flash,
            gravity < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
        Add(30, Vector2.Zero, 1.5f * flash, 0f, flash);
        Ray(Vector2.Zero, Vector2.UnitY, 65 * flash, 2, new Color(157, 255, 247) * flash);
        Ray(Vector2.Zero, Vector2.UnitX, 42 * flash, 1, new Color(201, 255, 255) * flash);
    }

    // A one-shot response to a confirmed hit. Raise the sword, brace, recoil,
    // recover. It does not intercept an additional projectile or spend a charge.
    public void Block(int ticksLeft, int dir, int g, int armorBeforeHit, float time, bool awakened = false, int bladeCharge = -1)
    {
        Parts.Clear();
        if (ticksLeft <= 0) return;
        float t = ZenithMotion.ParryTicks - ticksLeft;
        float raise = ZenithMotion.Ease(t / 7f);
        float withdraw = ZenithMotion.Ease((t - 28f) / 12f);
        float recoil = ZenithMotion.Ease((t - 7f) / 3f) * (1 - ZenithMotion.Ease((t - 10f) / 6f));
        float brightness = .90f * (.34f + .66f * ZenithMotion.Ease(t / 3f)) * (1 - withdraw);
        float lean = .09f + .13f * raise - recoil * .32f - .22f * withdraw;
        float angle = MathHelper.Lerp(1.28f, -1.42f, raise) - .14f * recoil + .94f * withdraw;
        var origin = V(new Vector2(18 + 20 * raise - 5 * recoil - 13 * withdraw, -29 + 24 * raise + recoil * 2), dir, g);
        var grip = Vector2.Lerp(new Vector2(1, 3), new Vector2(17, 6), raise) - new Vector2(4 * recoil, 5 * withdraw);
        Body(origin, dir, g, armorBeforeHit, time, GuardScale, lean, grip, angle, .95f, awakened, brightness, bladeCharge,braceSide:dir);
        float heat = BlockHeat(ticksLeft);
        SolarPalette(0,Parts.Count,heat);
        SpiritLights(0,dir,g,time+.35f,new(Plume.Solar,Math.Min(heat,brightness)),1f);
        Vector2 axis = V((angle + lean).ToRotationVector2(), dir, g);
        Vector2 at = origin + V(grip.RotatedBy(lean) * GuardScale, dir, g) + axis * 27f;
        ParrySparks(at,axis,t,dir,g);
        float spark = MathF.Max(0f, 1f - MathF.Abs(t - 7f) / 7f);
        if (spark > 0) {
            Add(29, at, .55f + spark * .75f, .14f, spark);
            Ray(at, Vector2.UnitX, 32 * spark, 1.2f, new Color(255, 230, 131) * spark);
            for (int i = -1; i <= 1; i += 2) {
                Vector2 n = new Vector2(dir * .80f, i * .60f);
                Ray(at + n * (9 + (1 - spark) * 14), n, 8 * spark, 1, new Color(255, 209, 89) * spark);
            }
        }
    }

    // The sharp edge lies on the clockwise side of the grip-to-tip axis.
    // A reflection in either world axis reverses the turn. Reflect the UVs
    // about the blade itself so AlignBlade preserves the grip and reach.
    private static SpriteEffects BladeFace(int turn) =>
        turn < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;

    internal void EchoBlade(float step, int variant, int dir, bool awakened)
    {
        Parts.Clear();
        var pass=ZenithMotion.VisibleCut(step,variant);
        if (pass.Opacity<=0) return;
        Add(awakened ? Unbound : Fractal,V(pass.Grip,dir,1),1f,V(pass.Axis,dir,1).ToRotation(),
            pass.Opacity,BladeFace(dir*ZenithMotion.SweepTurn(variant)));
    }

    public void Echo(float step, int variant, int dir, int tier, bool hidden, bool awakened = true, bool volley = false, bool unbound = false)
    {
        Parts.Clear();
        var pass = ZenithMotion.VisibleCut(step, variant);
        if (pass.Opacity <= 0f) return;
        int turn = ZenithMotion.SweepTurn(variant);
        var axis = V(pass.Axis, dir, 1);
        var center = V(pass.Grip, dir, 1);
        var normal = new Vector2(-axis.Y, axis.X);
        // In a flurry, accent the blade crossing the target. Fade the more
        // distant silhouettes before stacking ten full-opacity bodies.
        float a = pass.Opacity;
        if (volley) a *= .16f + .84f * ZenithMotion.Ease((15f - Math.Abs(step - 30)) / 12f);
        Color glow = unbound ? new Color(101, 247, 247) : Glints[(variant & int.MaxValue) % Glints.Length];
        if (unbound) {
            // An ivory-gold edge on both sides of the moving blade. Only
            // the central few frames open the small gold four-point glint.
            float beat = Math.Max(0f, 1f - MathF.Abs(step - 30f) / 5f);
            var gold = new Color(255, 195, 65);
            for (int sign = -1; sign <= 1; sign += 2) {
                var lip = center + axis * 32f + normal * (sign * 6f);
                Ray(lip,axis,48,1.4f,gold*(.85f*a));
                Ray(lip+axis*31f,axis,9,1f,new Color(255,240,167)*a);
                if (beat <= 0) continue;
                var flare = new Vector2(.79f,.61f * sign);
                Ray(Vector2.Zero,flare,38*beat,2f,gold*(.87f*beat));
                Ray(Vector2.Zero,flare,23*beat,1f,new Color(255,250,216)*beat);
            }
        }
        // Short, tapered streaks behind the hand. No opaque crescent over the blade.
        for (int k = 0; k < 5; k++) {
            int n = k - 2;
            float length = 70 - Math.Abs(n) * 16;
            Ray(center - axis * (length * .5f - 22f) + normal * 3 * n, axis, length, 3,
                glow * (a * (.375f - .115f * Math.Abs(n))));
        }
        for (int k = 1; k <= 3; ++k) {
            int flank = k == 2 ? -1 : 1;
            float edge = 31f - 5f * k;
            var streak = center + axis * (9f - 4f * k) + normal * (flank * (3f + k));
            Ray(streak, (axis - normal * (.14f * flank)).SafeNormalize(axis),
                edge * 1.72f, 1.25f, Color.Lerp(glow, Color.White, .48f) * (a * .73f));
        }
        for (int k = 0; k < 3; k++) {
            float d = (step * 1.8f + k * 23f) % 64f;
            Ray(center - axis * (25 + d) + normal * (MathF.Sin(k * 7.5f) * 7f), axis,
                1.5f + k % 3, 1.2f, glow * ((1 - d / 64f) * a));
        }
        float hit = Math.Max(0, 1 - MathF.Abs(step - 29) / 7f);
        if (hit > 0) {
            Ray(Vector2.Zero, Vector2.UnitX, 73f * hit, 1.2f, glow * (.95f * hit));
            Add(30, Vector2.Zero, 1.12f * hit, 0, hit);
        }
        if (hidden || volley && Math.Abs(step - 30) >= 15) {
            Add(awakened ? Unbound : Fractal, center, 1f, axis.ToRotation(), a, BladeFace(dir * turn));
            return;
        }
        // The grip stays on the attack path even when the torso leans.
        float size = EchoScale*(WorldView?Regalia.Size:1f);
        Vector2 grip = new(18, -4 + pass.Axis.Y * 10);
        Vector2 torso = center - V(grip.RotatedBy(pass.Tilt) * size, dir, 1);
        Body(torso, dir, 1, tier, step / 120f, size, pass.Tilt, grip,
            pass.Axis.ToRotation() - pass.Tilt, 1f, awakened, a, bladeTurn: turn);
    }

    private static Vector2 Elbow(Vector2 shoulder, Vector2 hand, int side)
    {
        Vector2 d = hand - shoulder;
        var bend = new Vector2(-d.Y, d.X).SafeNormalize(Vector2.UnitY);
        return (hand + shoulder) * .5f + bend * side * MathF.Sqrt(Math.Max(1, 225f - .25f * d.LengthSquared()));
    }

    private void Body(Vector2 at, int dir, int g, int tier, float time, float size, float lean,
        Vector2 grip, float swing, float swordSize, bool awake, float opacity, int bladeCharge = -1, float headLift = 0f, StarSwing whip = default,
        bool exchangeHands=false, MirrorPose mirror=default, float rear=0, bool pointing=false, int bladeTurn=1, int braceSide=0)
    {
        int z = Math.Clamp(tier, 0, 3);
        var flip = (dir < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None) |
                   (g < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
        Vector2 Point(Vector2 p) => at + V(p.RotatedBy(lean) * size, dir, g);
        void Put(int index, Vector2 pos, float scale = 1, float spin = 0,
            bool reverse = false, float brightness = 1f) =>
            Add(index, Point(pos), size * scale, (lean + spin) * dir * g, opacity * brightness,
                reverse ? flip ^ SpriteEffects.FlipHorizontally : flip);
        void Arm(int index, Vector2 from, Vector2 to, float shade) {
            Vector2 arm = to - from;
            Parts.Add(new Piece(index, Point(from), new Vector2(arm.Length() / 14f, 1) * size,
                (lean + arm.ToRotation()) * dir * g, flip, Color.White * (opacity * shade)));
        }
        Vector2 axis = swing.ToRotationVector2();
        Vector2 left = new(-11, -10), right = new(11, -12);
        // The A31 glove centres straddle a single continuous, extended wrap.
        Vector2 knuckle = new Vector2(-axis.Y, axis.X);
        Vector2 nearHand = grip - axis * 1.45f + knuckle * .95f;
        Vector2 farHand = grip - axis * 11.85f - knuckle * .95f;
        if (whip.Active) {
            Vector2 hand = whip.Hand(Vector2.Zero, exchangeHands ? -dir : dir, g, lean/.045f);
            Vector2 contact=V(Mount(at+hand,g)-at,dir,g).RotatedBy(-lean)/size;
            farHand=Vector2.Lerp(farHand,contact,Math.Min(1,whip.Fade*6));
        }
        var frame=mirror.Visible ? VortexArt.Fit(mirror,g) : default;
        if (mirror.Visible) {
            // Solve the elbows again at the world-space muzzle, not at
            // the enlarged helmet. Keep native ammo origins unchanged.
            if(WorldView){
                Vector2 shift=Mount(at+frame.Tip,g)-at-frame.Tip;
                frame=frame with {Trigger=frame.Trigger+shift,Support=frame.Support+shift,
                    Socket=frame.Socket+shift,Tip=frame.Tip+shift};
            }
            nearHand=Vector2.Lerp(nearHand,V(frame.Trigger,dir,g).RotatedBy(-lean)/size,mirror.Raise);
            farHand=Vector2.Lerp(farHand,V(frame.Support,dir,g).RotatedBy(-lean)/size,mirror.Raise);
        }
        var elbow = Elbow(left, nearHand, 1);
        var farElbow = Elbow(right, farHand, -1);
        if (rear>0) {
            // Release the near gauntlet first and turn it inward onto
            // the hip. A bent outer elbow opens up the breastplate.
            float rest=ZenithMotion.Ease(rear*1.24f);
            nearHand=Vector2.Lerp(nearHand,new Vector2(-10,8.5f),rest);
            nearHand.X-=MathF.Sin(rest*MathHelper.Pi)*5;
            elbow=Vector2.Lerp(elbow,new Vector2(-25.5f,.75f),rest);
            farHand=Vector2.Lerp(farHand,grip-axis*2.15f-knuckle*.5f,rear);
            farElbow=Vector2.Lerp(farElbow,Vector2.Lerp(right,farHand,.49f)+knuckle*3.25f,rear);
        }
        Put(18, new Vector2(0, 6), 1f, .04f * MathF.Sin(time * 3f));
        Put(19 + (int)(time * 16f) % 8, new Vector2((-3 - 3 * headLift), -26 + 3 * headLift), .93f, -.39f * headLift);
        Arm(17, right, farElbow, .85f);
        Put(8 + z, right, .76f, -.06f, true, .78f);
        if (rear>0) Arm(12 + z, farElbow, farHand, .93f);
        Put(z, Vector2.Zero);
        Arm(17, left, elbow, 1);
        Put(4 + z, new Vector2((3 - 3.5f * headLift), -22 - 1.1f * headLift), .96f, -.12f * lean - FlightArmor.Pitch * headLift);
        Put(8 + z, left);
        if (rear<=0) Arm(12 + z, farElbow, farHand, .93f);
        Arm(12 + z, elbow, nearHand, 1f);
        // Fast moving echoes keep their intentional finish. Only the
        // persistent apparition and a parrying double carry a charge clock.
        int progress = bladeCharge < 0 ? (awake ? ZenithMotion.BladeTicks : 0) : bladeCharge;
        int finish = progress == 0 ? Fractal : progress >= ZenithMotion.BladeTicks
            ? Unbound : SweepFrame + progress - 1;
        float oldLight=opacity;
        if(mirror.Visible) opacity*=1-mirror.Raise;
        if(opacity>0) {
            // Aimed throws keep the spine above the blade on screen, even
            // upside down. Other poses mirror with the acting double.
            Vector2 handle = V((swing + lean).ToRotationVector2(), dir, g);
            int turn = pointing ? (handle.X < 0 ? -1 : 1) : dir * g * bladeTurn;
            Add(finish, Point(grip), swordSize, handle.ToRotation(), opacity, BladeFace(turn));
            Parts[^1]=Parts[^1] with {BraceSide=braceSide,HandScale=size};
        }
        opacity=oldLight;
        if (mirror.Visible) {
            // Six motes take the blade into the weapon. The reverse uses the
            // same joints, so a short burst never restarts the transition.
            if (mirror.Raise<1) {
                float travel=mirror.Raise;
                for(int k=0;k<6;k++) {
                    Vector2 start=Point(grip+axis*((k+1)*6));
                    Vector2 end=at+frame.Socket+frame.Axis*(4*k);
                    Vector2 pos=Vector2.Lerp(start,end,travel);
                    float power=MathF.Sin(travel*MathHelper.Pi);
                    pos+=frame.Down*(power*(k%2==0?2:-2));
                    Ray(pos,end-start,3.5f,1.4f,new Color(89,255,207)*(power*opacity*.86f));
                }
            }
            Firearm(at,mirror,frame,g,opacity);
        }
        // Fist tiles grip a vertical shaft in local space. Let the
        // trigger and support wrists turn with the actual gun axis.
        float nearWrist=swing-MathHelper.PiOver2;
        float farWrist=nearWrist;
        if(mirror.Visible){
            var bore=V(frame.Axis,dir,g).RotatedBy(-lean);
            float aim=bore.ToRotation();
            nearWrist=RotateWrist(nearWrist,aim+.13f,mirror.Raise);
            farWrist=RotateWrist(farWrist,aim-(mirror.Style==Arsenal.Bow?0:.67f),mirror.Raise);
        }
        if(whip.Active)
            farWrist=RotateWrist(farWrist,(farHand-farElbow).ToRotation()-MathHelper.PiOver2,whip.Release);
        if(rear>0)nearWrist=RotateWrist(nearWrist,.41f,ZenithMotion.Ease(rear*1.24f));
        Put(exchangeHands?16:28,farHand,.94f,farWrist,true,.94f);
        Put(exchangeHands?28:16,nearHand,.98f,nearWrist);
    }
    internal static float RotateWrist(float start,float end,float phase){
        return start+MathHelper.WrapAngle(end-start)*phase;
    }
}
