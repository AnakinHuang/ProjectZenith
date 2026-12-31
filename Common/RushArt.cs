using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ProjectZenith.Common;

public sealed partial class CelestialRig
{
    public const int RiftGold=Hologram+1, RiftSteel=RiftGold+1;
    // The ordinary Zenith swing draws its 56x56 diagonal cell at 1.25
    // before any set multiplier. The pommel is 36 image pixels off center.
    public const float RiftSize=1.25f,Pommel=36*RiftSize;

    private void ThreadOfFire(Vector2 start,Vector2 end,float width,Color ink) {
        var d=end-start;
        if(d.LengthSquared()>.02f && ink.A!=0)
            Ray((start+end)*.5f,d,d.Length()+.7f,width,ink);
    }

    // The curve's angles never move. Store both endpoints because float
    // addition at the right edge is not always the next angle's bit pattern.
    private readonly record struct ArcPoint(float Sin,float Cos,float Cut);
    private static readonly ArcPoint[] sunArc=MakeArc();
    private static ArcPoint[] MakeArc()
    {
        static ArcPoint At(float a) {
            float s=MathF.Sin(a);
            return new(s,MathF.Cos(a),22*MathF.Pow(MathF.Abs(s),3));
        }
        var arc=new ArcPoint[45];
        for(int i=-11;i<11;i++) {
            float a=i*.131f;
            arc[2*(i+11)]=At(a);
            arc[2*(i+11)+1]=At(a+.131f);
        }
        arc[44]=At(11*.131f);
        return arc;
    }

    // Reuse the segment geometry across the concentric flame strokes.
    private void FlameLayers(Vector2 start,Vector2 end,float w1,Color c1,float w2,Color c2,
        float w3=0,Color c3=default)
    {
        var d=end-start;
        if(d.LengthSquared()<=.02f || (c1.A|c2.A|c3.A)==0) return;
        var mid=(start+end)*.5f;
        float angle=d.ToRotation(),length=d.Length()+.7f;
        void Layer(float width,Color tint) {
            if(tint.A!=0) Parts.Add(new Piece(31,mid,new Vector2(length,width),angle,SpriteEffects.None,tint));
        }
        Layer(w1,c1);
        Layer(w2,c2);
        if(c3.A!=0) Layer(w3,c3);
    }

    // A bow shock around the lead double and the shoulder of the
    // original apparition. Keep the center open so the armor stays legible.
    internal const float LeadingBottom=34;
    internal static float LeadingHeight(float y,float carry) => Math.Max(46,Math.Max(32,-y+30)*carry+12);
    internal static float LeadingNose(float age) => 59+MathF.Sin(age*.6f)*1.8f;
    internal static float SwordExtent(float mix) => .56f+.44f*mix;
    internal static float SwordTip(float size) => 38.8f*size*RiftSize;
    private void Backdraft(RushPose surge,int gravity,Vector2 bodyAnchor,float carry)
    {
        float power=surge.Wake,age=surge.Tick;
        int d=surge.Side;
        float inertial=ZenithMotion.Ease((age+2)/8f);
        float extension=(.50f+.5f*inertial)*surge.Factor;
        float top=LeadingHeight(bodyAnchor.Y,carry)-12;
        float low=LeadingBottom, high=top+12;
        float middle=(low-high)*.5f;
        float radius=(low+high)*.5f;
        float nose=LeadingNose(age);
        Vector2 Arc(int index,float shift) {
            var k=sunArc[index];
            return V(new Vector2((nose+shift)*k.Cos-k.Cut,middle+radius*k.Sin),d,gravity);
        }
        for(int i=-11;i<11;i++){
            int a=2*(i+11),b=a+1;
            float f=power*(1-MathF.Abs(i*.131f+.066f)*.57f);
            FlameLayers(Arc(a,0),Arc(b,0),10*f+1,new Color(255,63,5,79)*(.42f*f),
                2.1f+1.4f*f,new Color(255,138,17,198)*f);
            ThreadOfFire(Arc(a,1),Arc(b,1),1.4f,new Color(255,247,181,255)*f);
            if(i%4!=0)ThreadOfFire(Arc(a,5.5f),Arc(b,5.5f),1.15f,new Color(255,165,45,174)*(.77f*f));
        }
        // Attach the two outside filaments to the actual ends of the shock.
        // The other three start behind different parts of the torso. Taper
        // both the core and the penumbra, even when the wearer is invisible.
        for(int strand=-2;strand<=2;strand++){
            bool rim=Math.Abs(strand)==2;
            Vector2 root=rim?Arc(strand<0 ? 0 : 44,0):
                V(strand switch {-1=>new Vector2(7,middle-8),0=>new Vector2(19,-2),_=>new Vector2(12,17)},d,gravity);
            float length=(strand==0?105:rim?87:76)*extension+6+root.X*d;
            Vector2 last=root;
            for(int i=1;i<=11;i++){
                // Shorter samples at the front of each flame.
                float u=i/11f, f=u*(.39f+.61f*u);
                float ripple=MathF.Sin(age*.78f-strand*2.13f-f*7.12f)*5.3f*f;
                float bend=(rim?Math.Sign(strand)*3.8f:strand*5f)*f;
                Vector2 at=root+V(new Vector2(-length*f,bend-(10+strand)*f*f+ripple),d,gravity);
                float lead=ZenithMotion.Ease(f/(rim?.30f:.40f));
                if(rim)lead=.20f+.80f*lead;
                float fall=1-f, width=lead*(1-f*f);
                float t=power*(rim?.24f+.76f*lead:lead)*(1-.70f*f);
                var tone=Color.Lerp(new(255,234,134,240),new(255,62,7,211),f);
                FlameLayers(last,at,.8f+width*(3+12*fall),new Color(244,56,6,116)*(.69f*t),
                    .65f+width*(1+5*fall),tone*t,.75f+.6f*width,
                    f<.65f ? new Color(255,253,207,239)*(.8f*t*ZenithMotion.Ease((.65f-f)/.22f)) : default);
                last=at;
            }
        }
        // Reproducible embers. No extra gameplay entities or dust spam.
        for(int i=0;i<18;i++){
            float k=((surge.Tick*2+i*13)%31)/31f;
            float y=(i%2==0?low-7:5-high)+(i%3-1)*6+MathF.Sin(k*8+i*3)*7-10*k;
            Vector2 spark=V(new Vector2(22-143*extension*k,y),d,gravity);
            float light=(1-k*k)*power;
            var axis=V(new Vector2(1f,.23f*MathF.Cos(age*.17f+i)),d,gravity);
            Ray(spark,axis,4+6*(i%3),2.1f,new Color(250,79,7,203)*(.65f*light));
            Ray(spark+axis*1.5f,axis,1.7f+2*(i%3),1.2f,new Color(255,223,93,245)*light);
        }
    }
    // Hold the apparition approximately still in world space while
    // the player takes the first three strides, then run together.
    public static Vector2 Vanguard(int age,int side,int g,float factor=1)
    {
        float lead=23+(age switch {0=>42,1=>32,2=>18,_=>0})*factor;
        return new Vector2(lead*side,(-9+5*ZenithMotion.Ease(age/5f))*g);
    }
    public void SunGuard(RushPose surge,int g,int tier,float time,int charge,float visibility=1f)
    {
        Parts.Clear();
        if(surge.Blaze<=0 || visibility<=0)return;
        int d=surge.Side;
        float age=surge.Tick;
        float light=visibility*surge.Out*(.48f+.43f*ZenithMotion.Ease((age+1)/3f));
        var pivot=Vanguard(surge.Tick,d,g,surge.Factor);
        const float size=.95f;
        Vector2 Edge(float moment,float reach){
            float t=ZenithMotion.Ease((moment-3)/16f);
            var grip=Vector2.Lerp(new Vector2(6,-10),new Vector2(18,2),t);
            var axis=MathHelper.Lerp(-1.36f,.97f,t).ToRotationVector2();
            return pivot+V(grip*size+axis*reach,d,g);
        }
        // Trace the blade tip through the previous cuts. The grip and
        // blade use the same pose function as the trail, also upside down.
        for(int j=0;j<9;j++){
            float t0=age-j*.94f, fade=1-j/10f;
            var start=Edge(t0,55);var end=Edge(t0-.94f,55);
            FlameLayers(start,end,1+7*fade,new Color(254,82,9,128)*(.68f*light*fade),
                1+1.6f*fade,new Color(255,219,93,240)*(light*fade));
            ThreadOfFire(Edge(t0,49),Edge(t0-.94f,49),1.1f,new Color(255,152,50,180)*(light*fade));
        }
        float lean=.16f+.18f*ZenithMotion.Ease((age-1)/5f);
        var at=Edge(age,0);
        var axis=Edge(age,1)-at;
        float angle=V(axis,d,g).ToRotation();
        Vector2 grip=V(at-pivot,d,g).RotatedBy(-lean)/size;
        int firstPlate=Parts.Count;
        Body(pivot,d,g,Math.Min(3,tier),time,size,lean,grip,angle-lean,1,false,light,charge);
        SolarPalette(firstPlate,Parts.Count,surge.Flame);
        SpiritLights(firstPlate,d,g,time+.18f,ChargeFire(surge),light);
        ThreadOfFire(at+axis*12,at+axis*54,1.55f,new Color(255,182,47,180)*light);
        float glint=1-Math.Clamp(MathF.Abs(age-11)/4,0,1);
        if(glint>0)Add(29,at+axis*54,.4f+.63f*glint,0,glint*light);
    }
    private static int SolarTone(float power) {
        int step=RushPose.SunStep(power);
        return step<=0 ? 0 : ((step&1)==0?9:RushPose.HalfSunBank)+(step+1)/2;
    }
    private void SolarPalette(int start,int end,float power) {
        int tone=SolarTone(power);
        if(tone==0)return;
        for(int j=start;j<end;j++){
            var part=Parts[j];
            if(part.Tile is >=0 and <=26 or 28 || part.Tile>=Halo&&part.Tile<SweepFrame)
                Parts[j]=part with {Palette=tone};
        }
    }

    private static WingBlade OpenRift(WingBlade original,Vector2 center,float mix,int pairs)
    {
        // Rotate by half a sector to leave the beam axis free of pinions.
        // From bottom to top, right bank at 90, 30, -30 degrees and
        // left at 150, 210, 270. Each blade occupies its own sector.
        // A four-blade booster occupies the four diagonal sockets.
        // Keep the middle of the beam free and the opposing rows level.
        int seat = pairs==2 && original.Index<3 ? original.Index+1 : original.Index;
        int rank=seat%3;
        float yaw=MathHelper.PiOver2+(seat<3?-rank:1+rank)*MathHelper.Pi/3f;
        // Stop carrying the wing bob through the final trigonometric
        // interpolation. Tiny rounding errors can move an integer Y by
        // a full pixel when the sprite batch snaps to the pixel grid.
        if(mix>=1f){
            float x=9f*MathF.Sqrt(3f);
            var point=seat switch {
                0=>new Vector2(0,18), 1=>new Vector2(x,9), 2=>new Vector2(x,-9),
                3=>new Vector2(-x,9), 4=>new Vector2(-x,-9), _=>new Vector2(0,-18)
            };
            return original with { Angle=yaw,Grip=center+point,Scale=1f,Light=.96f };
        }
        float angle=original.Angle+MathHelper.WrapAngle(yaw-original.Angle)*mix;
        Vector2 offset=original.Grip-center;
        float polar=offset.ToRotation()+MathHelper.WrapAngle(yaw-offset.ToRotation())*mix;
        return original with {
            Angle=angle,Grip=center+polar.ToRotationVector2()*MathHelper.Lerp(offset.Length(),18,mix),
            Scale=MathHelper.Lerp(original.Scale,1,mix),Light=MathHelper.Lerp(original.Light,.96f,mix)
        };
    }

    private static SpriteEffects Reflect(int side,int g)=>
        (side<0?SpriteEffects.FlipHorizontally:0)|(g<0?SpriteEffects.FlipVertically:0);

    public const int RiftEcho=StardustSeal+1;
    public const int EntranceLife=16;

    private void Wake(RushPose dash,int g,float mix)
    {
        int d=dash.Side;
        var flip=Reflect(d,g);
        float length=dash.Travel<0?dash.TraceLength():dash.Travel;
        if(length<=2)return;
        float beyond=dash.Travel<0?dash.TraceLength(dash.Gate+1):dash.Beyond;
        float entrance=beyond+dash.Span;
        float remain=dash.Gate<0?0:1-ZenithMotion.Ease((dash.Tick-dash.Gate-4f)/(EntranceLife-4));
        float opening=ZenithMotion.Ease((length-2)/84f);
        float gain=(.25f+.75f*mix)*dash.Out*opening;
        Vector2 At(float dist) {
            float elevation=dash.Span>0?Math.Clamp((dist-beyond)/dash.Span,0,1)*dash.Rise:0;
            return new Vector2(-dist*d,elevation-dash.Drop);
        }
        // Use the original taper at 168/216 brightness. In premultiplied
        // alpha the RGB must fade with alpha or the trails remain additive.
        void Print(float dist,float size,float light){
            if(light<.012f)return;
            Parts.Add(new Piece(RiftEcho,At(dist),new Vector2(RiftSize*size),
                MathHelper.PiOver4*d*g,flip,Color.White*(168f/255f*light)));
        }
        // Place the leading print behind the six-blade ring. The taper
        // leaves each pommel readable. Never extend ahead of the launch.
        float extent=Math.Min(length,356*dash.Factor);
        float gate=remain*ZenithMotion.Ease((entrance-12)/50f);
        float tail=Math.Max(extent,entrance*gate);
        if(tail>Pommel){
            for(int j=-1;j<=1;j++){
                float dist=j==0?tail:MathHelper.Lerp(Pommel,tail,.76f);
                var hilt=new Vector2(-d*Pommel,j*4*g);
                var back=At(dist)+new Vector2(0,j*9*g);
                var color=j==0?new Color(96,255,228,156):new Color(42,244,194,115);
                float k=(j==0?.42f:.57f)*gain;
                ThreadOfFire(back,hilt,1.15f+.65f*gate,color*k);
            }
        }
        for(int i=3;i>=0;i--){
            float slot=(104+84*i)*dash.Factor;
            float dist=Math.Min(length,slot);
            float exposure=ZenithMotion.Ease((length-slot+48)/58f);
            float apart=1-gate*(1-ZenithMotion.Ease((MathF.Abs(entrance-dist)-44)/45f));
            Print(dist,.92f-.075f*i,(.86f-.17f*i)*gain*exposure*apart);
        }
        // The entrance print stays at the take-off point even after the
        // crossing veil has lifted. It never inherits that veil's opacity.
        if(gate>.01f){
            float strength=.91f*gate*dash.Out;
            Print(entrance,1,strength);
            var center=At(entrance);
            for(int side=-1;side<=1;side+=2){
                var p=center+new Vector2(0,side*5);
                var q=center+new Vector2(-4*d,side*(11+7*(1-gate)));
                ThreadOfFire(p,q,1.35f,new Color(106,255,224,208)*strength);
            }
        }
    }
    private void RiftSword(RushPose dash,int g,float time,float mix)
    {
        int d=dash.Side;
        float alpha=mix*dash.Veil;
        float size=SwordExtent(mix);
        var at=new Vector2(-d*Pommel*(1-size),0);
        int shine=((int)(time*24f))&15;
        Parts.Add(new Piece(dash.Gilded?RiftGold:RiftSteel,at,new Vector2(size*RiftSize),
            MathHelper.PiOver4*d*g,Reflect(d,g),Color.White*alpha,dash.Gilded?shine:-1));
        var tip=at+new Vector2(d*SwordTip(size),0);
        float pulse=.5f+.5f*MathF.Sin(time*36f);
        Add(30,tip,.43f+.12f*pulse,0,alpha*.92f);
        // A pair of tightly swept leading edges and a short white point.
        ThreadOfFire(tip-new Vector2(d*3,0),tip+new Vector2(d*(7+4*pulse),0),1.2f,new Color(210,255,249,246)*alpha);
        for(int i=-1;i<=1;i+=2){
            var outer=tip+V(new Vector2(4,0),d,g);
            var bend=tip+V(new Vector2(-3,i*(6+pulse)),d,g);
            var tail=tip+V(new Vector2(-21-4*pulse,i*11),d,g);
            ThreadOfFire(outer,bend,2.9f,new Color(19,238,190,104)*(.56f*alpha));
            ThreadOfFire(outer,bend,1.05f,new Color(189,255,248,238)*alpha);
            ThreadOfFire(bend,tail,1.15f,new Color(47,248,196,217)*(.84f*alpha));
            ThreadOfFire(tail,tail-V(new Vector2(9,-2*i),d,g),1,new Color(51,253,205,166)*(.46f*alpha));
        }
        if(dash.Transit>0) {
            float t=1f-dash.Transit/(float)RushPose.Crossing;
            Ray(new Vector2(-d*Pommel,0),Vector2.UnitY,16+42*t,1.6f,
                new Color(165,255,230,166)*(1-t));
        }
    }
}
