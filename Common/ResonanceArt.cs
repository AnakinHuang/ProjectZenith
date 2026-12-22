using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

public sealed partial class CelestialRig
{
    internal const int AstralStaff = 1024;
    private static readonly Color Pearl=new(255,232,177), Aether=new(129,240,255);
    // Two triangles joined at their lower crossing. Each of the eighteen
    // equal subsegments is traversed exactly once, in either direction.
    private static readonly Vector2[] corners = {
        new(-.5f,.8660254f),new(-.5f,-.8660254f),new(1,0),new(0,.57735027f),
        new(.5f,.8660254f),new(.5f,-.8660254f),new(-1,0),new(0,.57735027f),new(-.5f,.8660254f)
    };
    private static readonly int[] steps = {3,3,2,1,3,3,2,1};

    private const float SealRadius=57f, SealWidth=1.32f;

    private static Vector2 Vertex(Vector2 ring,int g,int i) =>
        ring+V((i*MathHelper.Pi/3).ToRotationVector2()*SealRadius,1,g);

    private void Glint(Vector2 point,Color color,float size,float gain)
    {
        if(gain<.01f)return;
        Ray(point,Vector2.UnitY,size*2+1,1,color*gain);
        Ray(point,Vector2.UnitX,size*1.7f,1,color*gain);
        Ray(point,Vector2.UnitX,1.45f,1.45f,Color.White*gain);
    }
    private void Stroke(Vector2 a,Vector2 b,Color color,float gain,float width=.82f)
    {
        var v=b-a;
        if(v.LengthSquared()>.1f && gain>.006f)Ray((a+b)*.5f,v,v.Length()+.25f,width,color*gain);
    }

    public void OuterSeal(Vector2 ring,int g,float ink,float visibility,Vector2 hand,float beams,float time,int closure=0,float gain=1)
    {
        if(ink<=0 || visibility<=0)return;
        Vector2 Node(int j)=>ring+V(corners[j]*SealRadius,1,g);
        float cursor=18*ink, power=visibility*ZenithMotion.Ease(ink*32);
        var end=Node(0);
        var color=new Color(218,166,255);
        for(int j=0;j<8 && cursor>0;j++){
            Vector2 start=Node(j);
            float u=Math.Min(1,cursor/steps[j]);
            end=Vector2.Lerp(start,Node(j+1),u);
            // A deep violet edge keeps the line readable against bright terrain.
            // Both strokes and the travelling glint end at the same pen tip.
            Stroke(start,end,new Color(64,32,102),power*.23f,2.42f);
            Stroke(start,end,color,power*(.63f-.10f*beams),SealWidth);
            if (beams>0) {
                float head=(time*.46f+.19f*j)%1;
                float tail=Math.Max(0,head-.14f);
                if (tail<u) {
                    var next=Node(j+1);
                    Stroke(Vector2.Lerp(start,next,tail),Vector2.Lerp(start,next,Math.Min(head,u)),
                        new Color(255,240,255),.94f*power*beams,SealWidth);
                }
            }
            if(j!=3 && j!=7)Glint(start,Pearl,1.8f,power*.84f);
            cursor-=steps[j];
        }
        if(ink<1)Glint(end,Color.White,3,power);
        if(closure>0 && closure<26) {
            float u=closure/26f;
            float burst=MathF.Sin(MathHelper.Pi*u)*power;
            Glint(ring,Pearl,6*burst,burst);
            for (int i=0;i<18;i++) {
                var axis=(MathHelper.TwoPi*i/18).ToRotationVector2();
                Ray(ring+axis*(21+36*u),new Vector2(-axis.Y,axis.X),6+8*u,1,Pearl*(.4f*burst));
            }
        }
        if(beams<=0 || gain<=0)return;
        float tick=time*60f%30;
        for(int i=0;i<6;i++){
            Vector2 a=Vertex(ring,g,i);
            float travel=((tick+30-10*(i%3))%30)/30;
            float pair=ZenithMotion.Ease(beams*1.8f-.4f*(i%3));
            float light=pair*power*gain*(.31f+.69f*MathF.Pow(MathF.Sin(MathHelper.Pi*travel),2));
            Stroke(a,hand,color,.32f*light,1.25f);
            for(int k=0;k<3;k++){
                float u=(travel+k/3f)%1;
                Stroke(Vector2.Lerp(a,hand,Math.Max(0,u-.092f)),Vector2.Lerp(a,hand,u),
                    k==0?Pearl:color,(k==0?.98f:.57f)*light,1.55f);
            }
        }
        Glint(hand,Pearl,2+2*MathF.Sin(MathHelper.Pi*tick/30),power*beams*gain);
    }

    private readonly record struct StreamPulse(int Age,Color Tint,float Travel,float Power)
    {
        public bool Inward => Age<TwinStreams.Duration/2;
        public float Join => 1-ZenithMotion.Ease(MathF.Abs(Age-TwinStreams.Duration/2)/14f);
        public static StreamPulse Sample(TwinStreams drink)
        {
            int age=drink.Age;
            if (age<0 || age>=TwinStreams.Duration) return default;
            var red=new Color(255,58,83);var cyan=new Color(47,185,255);
            var start=drink.FromLife?red:cyan;var end=drink.FromLife?cyan:red;
            var color=Color.Lerp(start,end,ZenithMotion.Ease((age-TwinStreams.Leg)/(float)TwinStreams.Exchange));
            int local=age<TwinStreams.Duration/2 ? age : age-TwinStreams.Return;
            float travel=ZenithMotion.Ease(local/(float)(TwinStreams.Leg-1));
            float power=ZenithMotion.Ease((age+1)/6f)*ZenithMotion.Ease((TwinStreams.Duration-age)/8f);
            return new StreamPulse(age,color,travel,power);
        }
    }

    private void StreamRays(StreamPulse pulse,Vector2 ring,int g,Vector2 hand,float visibility)
    {
        float power=pulse.Power*visibility;
        if (power<=.006f) return;
        // First let the hand reach the six vertices, then let them light the core.
        float t=pulse.Travel;
        float radial=ZenithMotion.Ease((pulse.Age-(pulse.Inward?17:38))/16f);
        float core=power*ZenithMotion.Ease((pulse.Age-10)/10f)*ZenithMotion.Ease((61-pulse.Age)/10f);
        for(int i=0;i<6;i++){
            var node=Vertex(ring,g,i);
            var from=pulse.Inward ? hand : node;
            var to=pulse.Inward ? node : hand;
            var tip=Vector2.Lerp(from,to,t);
            Stroke(from,to,pulse.Tint,power*.56f,1.16f);
            Stroke(Vector2.Lerp(from,to,Math.Max(0,t-.27f)),tip,pulse.Tint,power,1.68f);
            Stroke(Vector2.Lerp(from,to,Math.Max(0,t-.095f)),tip,
                Color.Lerp(pulse.Tint,Color.White,.6f),power*.74f,.85f);
            if (i==0 || Vector2.DistanceSquared(tip,hand)>9)
                Glint(tip,Color.Lerp(pulse.Tint,Color.White,.42f),2.7f,power);
            if (core>.006f) {
                Stroke(node,ring,pulse.Tint,.68f*core,1.18f);
                Vector2 point=Vector2.Lerp(node,ring,pulse.Inward ? radial : 1-radial);
                if (i==0 || Vector2.DistanceSquared(point,ring)>9)
                    Glint(point,pulse.Tint,3.1f,core);
            }
        }
    }

    private void Streams(StreamPulse pulse,Vector2 ring,Vector2 body,int d,int g,float carry)
    {
        if(pulse.Power<=0)return;
        var (_,color,travel,power)=pulse;
        Vector2 heart=V(new Vector2(1,-5),d,g);
        Vector2 bend=Vector2.Lerp((ring+heart)*.5f,body,carry);
        bool back=pulse.Inward;
        for(int j=-2;j<=2;j++){
            Vector2 path(float s) {
                float t=back?s:1-s;
                var pos=Vector2.Lerp(Vector2.Lerp(heart,bend,t),Vector2.Lerp(bend,ring,t),t);
                return pos+V(new Vector2(j*8.5f*MathF.Sin(MathHelper.Pi*t),j*3*MathF.Sin(6.28f*t)),d,g);
            }
            var b=path(travel);
            // Short curved ribbons, with a lighter leading filament.
            for(int k=0;k<3;k++){
                var a=path(Math.Max(0,travel-.10f*(k+1)));
                Stroke(a,path(Math.Max(0,travel-.10f*k)),color,power*(.94f-k*.18f),1.58f);
            }
            if(j==0 || travel is >.08f and <.94f)
                Glint(b,Color.Lerp(color,Color.White,.28f),j==0?4:2.1f,power);
        }
        // The five ribbons meet at the existing halo. Only the exchange glints.
        Glint(ring,new Color(255,229,255),10,pulse.Join);
    }

    private void StarCeremony(StarRite rite,Vector2 ring,Vector2 body,int d,int g,float carry,float visible,float guardHeat)
    {
        int age=rite.Age,charge=rite.Charge;
        if(visible<=0 || (charge==0 && (age==-1 && rite.Spirit==null || age>=StarRite.CeremonyEnd)))return;
        float dial=visible*(age>=0?1-ZenithMotion.Ease(age/36f):Math.Min(1,charge/15f));
        if(dial>0)for(int i=0;i<12;i++){
            var a=V((MathHelper.PiOver2+i*MathHelper.Pi/6).ToRotationVector2(),1,g);
            var mark=ring+a*23;
            float q=age>=0 ? 1 : Math.Clamp((charge-30*i)/30f,0,1);
            Ray(mark,new Vector2(-a.Y,a.X),6,1.55f,Color.Lerp(new Color(83,100,152),Aether,q)*dial);
            if(q==1)Glint(mark,Pearl,1.55f,dial*.85f);
        }
        int flight=rite.FlightTick;
        float travel=StardustClock.Sweep(flight);
        if(rite.Drawing && rite.Scatter>0 && travel==0){
            var hit=Regalia.Local(rite.Source-rite.Player.Center,g);
            float f=1-rite.Scatter/22f;
            for(int i=0;i<6;i++){
                var delta=(i*MathHelper.Pi/3+.38f).ToRotationVector2();
                var motes=hit+delta*(5+18*ZenithMotion.Ease(f))+new Vector2(0,(7*f*f-3)*g);
                Stroke(motes-delta*3,motes,Pearl,(1-f)*visible);
                Glint(motes,i%2==0?Aether:Pearl,1.5f,(1-f)*visible);
            }
        }
        if(travel>0){
            var start=Regalia.Local(rite.Source-rite.Player.Center,g);
            for(int j=0;j<13;j++){
                Vector2 destination=ring+V(((flight-1)/StardustClock.Interval*MathHelper.TwoPi/3+j*.13f).ToRotationVector2()*22,1,g);
                Vector2 mid=(start+destination)*.5f+new Vector2(MathF.Cos(j*5)*31,(-96+j%5*28)*g);
                Vector2 Point(float u){
                    float t=ZenithMotion.Ease((u-.016f*j)/(1-.016f*j));
                    return Vector2.Lerp(Vector2.Lerp(start,mid,t),Vector2.Lerp(mid,destination,t),t);
                }
                var pos=Point(travel);
                var tint=j%4==0 ? Pearl : Aether;
                Stroke(Point(travel-.045f),pos,tint,.64f*visible);
                Glint(pos,tint,j%4==0?2:1,visible);
            }
        }
        if(age<0) {
            if(rite.Spirit!=null) Glint(ring,Aether,4,MathF.Sin(-age*MathHelper.Pi/ZenithDragon.End)*visible);
            return;
        }
        float eye=ZenithMotion.Ease((age+1)/12f)*(1-ZenithMotion.Ease((age-ZenithDragon.Birth)/15f))*visible;
        float flash=MathF.Sin(MathHelper.Pi*Math.Clamp((age-39)/32f,0,1));
        if(eye>0) {
            Vector2 last=ring+new Vector2(15,0);
            for(int i=1;i<=16;i++){
                float t=i*MathHelper.Pi/8;
                var point=ring+new Vector2(MathF.Cos(t)*15,MathF.Sin(t)*(8+flash*2)*eye);
                Stroke(last,point,Pearl,eye,1.45f);
                last=point;
            }
            Ray(ring,Vector2.UnitY,15*eye,3,new Color(36,129,225)*eye);
            Ray(ring,Vector2.UnitY,12*eye,1.25f,Aether*eye);
            Glint(ring,Color.White,3+flash*3,eye);
        }
        // The staff is an independent spectral arm on the rear layer.
        // Dim it behind the foreground block without skipping a pose.
        float fade=rite.StaffOpacity*(1-.48f*guardHeat);
        float arm=ZenithMotion.Ease(age/14f)*fade*visible;
        if(arm<=0)return;
        float lift=ZenithMotion.Ease((age-17)/30f),sweep=ZenithMotion.Ease((age-ZenithDragon.Birth-1)/29f);
        float angle=MathHelper.Lerp(-.65f,-2.08f,lift)+1.58f*sweep;
        Vector2 shoulder=body+V(new Vector2(10,-10),d,g);
        Vector2 palm=body+V(new Vector2(34-10*lift+12*sweep,-9-31*lift+21*sweep),d,g);
        Vector2 elbow=Vector2.Lerp(shoulder,palm,.54f)+V(new Vector2(5,4),d,g);
        void Limb(Vector2 a, Vector2 b,int tile){
            var diff=b-a;
            Stroke(a,b,Aether,.38f*arm,6);
            Parts.Add(new Piece(tile,(a+b)*.5f,new Vector2(diff.Length()/18,1),diff.ToRotation(),
                SpriteEffects.None,Color.White*(.75f*arm),Palette:StardustLight.Bank+7));
        }
        Limb(shoulder,elbow,17);Limb(elbow,palm,15);
        for(int i=0;i<19;i++){
            float t=(age-4-i%7*2)/22f;
            if(t<=0 || t>=1)continue;
            var origin=ring+(i*MathHelper.TwoPi/19).ToRotationVector2()*21;
            var pos=Vector2.Lerp(origin,palm,t)-new Vector2(0,MathF.Sin(t*MathHelper.Pi)*(10+i%5*3)*g);
            Glint(pos,i%5!=0?Aether:Pearl,1.45f,arm);
        }
        float make=ZenithMotion.Ease((age-8)/27f);
        var axis=V(angle.ToRotationVector2(),d,g);
        if(make>0){
            var flip=d*g<0?SpriteEffects.FlipVertically:SpriteEffects.None;
            Parts.Add(new Piece(AstralStaff,palm,new Vector2(make,1),axis.ToRotation(),flip,Color.White*(arm*make)));
            var tip=palm+axis*(37*make)+V(new Vector2(0,3).RotatedBy(angle),d,g);
            Stroke(ring,tip,Aether,.78f*arm*flash);
            Glint(tip,Aether,3+flash*3,arm*make);
        }
        Parts.Add(new Piece(28,palm,Vector2.One,axis.ToRotation(),SpriteEffects.None,Color.White*arm,Palette:StardustLight.Bank+8));
        if(fade<1)for(int j=0;j<12;j++)
            Glint(palm+(j*4.25f).ToRotationVector2()*(28*(1-fade)+j*.42f),Aether,1,MathF.Sin(fade*MathHelper.Pi));
    }
}
