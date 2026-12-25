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

    private static readonly Vector2[] sealPoints=SealPoints();
    private static Vector2[] SealPoints()
    {
        var points=new Vector2[6];
        for(int i=0;i<points.Length;i++) points[i]=(i*MathHelper.Pi/3).ToRotationVector2()*SealRadius;
        return points;
    }
    private static Vector2 Vertex(Vector2 ring,int g,int i) => ring+V(sealPoints[i],1,g);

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
            var next=Node(j+1);
            end=Vector2.Lerp(start,next,u);
            // A deep violet edge keeps the line readable against bright terrain.
            // Both strokes and the travelling glint end at the same pen tip.
            Stroke(start,end,new Color(64,32,102),power*.23f,2.42f);
            Stroke(start,end,color,power*(.63f-.10f*beams),SealWidth);
            if (beams>0) {
                float head=(time*.46f+.19f*j)%1;
                float tail=Math.Max(0,head-.14f);
                if (tail<u) {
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
            // Adjacent filaments have a shared endpoint.
            var previous=b;
            for(int k=0;k<3;k++){
                var a=path(Math.Max(0,travel-.10f*(k+1)));
                Stroke(a,previous,color,power*(.94f-k*.18f),1.58f);
                previous=a;
            }
            if(j==0 || travel is >.08f and <.94f)
                Glint(b,Color.Lerp(color,Color.White,.28f),j==0?4:2.1f,power);
        }
        // The five ribbons meet at the existing halo. Only the exchange glints.
        Glint(ring,new Color(255,229,255),10,pulse.Join);
    }

    private void StarArc(Vector2 center,float radius,float start,float span,int gravity,Color tint,float alpha,
        int steps,float yScale=1,float width=1.1f)
    {
        if(alpha<=.01f || span<=0)return;
        Vector2 Point(float angle) => center+new Vector2(MathF.Cos(angle),gravity*yScale*MathF.Sin(angle))*radius;
        var prev=Point(start);
        for(int j=1;j<=steps;j++){
            var next=Point(start+span*j/steps);
            Stroke(prev,next,tint,alpha,width);
            prev=next;
        }
    }

    private void GatherStars(StarRite rite,Vector2 ring,int g,float visible)
    {
        int flight=rite.FlightTick;
        float travel=StardustClock.Sweep(flight);
        if(visible<=0 || travel<=0 && (!rite.Drawing || rite.Scatter==0))return;
        var start=Regalia.Local(rite.Source-rite.Player.Center,g);
        if(travel==0){
            float f=1-rite.Scatter/22f;
            for(int i=0;i<6;i++){
                var delta=(i*MathHelper.Pi/3+.38f).ToRotationVector2();
                var motes=start+delta*(5+18*ZenithMotion.Ease(f))+new Vector2(0,(7*f*f-3)*g);
                Stroke(motes-delta*3,motes,Pearl,(1-f)*visible);
                Glint(motes,i%2==0?Aether:Pearl,1.5f,(1-f)*visible);
            }
            return;
        }
        int batch=(flight-1)/StardustClock.Interval;
        var port=ring+V((MathHelper.PiOver2+(batch+1)*MathHelper.TwoPi/3).ToRotationVector2()*26,1,g);
        // Stagger the departure, never the arrival. Every streak reaches
        // one of the three ports on exactly the fourth, eighth or last mark.
        for(int j=0;j<13;j++){
            float u=Math.Clamp((travel-.016f*j)/(1-.016f*j),0,1);
            if(u<=0)continue;
            var bend=Vector2.Lerp(start,port,.55f)+new Vector2(42*MathF.Cos(batch+j),(-96+117*(j%5)/4f)*g);
            Vector2 Point(float q){
                float t=ZenithMotion.Ease((q-.04f)/.96f);
                return Vector2.Lerp(Vector2.Lerp(start,bend,t),Vector2.Lerp(bend,port,t),t);
            }
            var pos=Point(u);
            Stroke(Point(u-.043f),pos,j%4==0?Pearl:new Color(91,156,255),.60f*visible*Math.Min(1,u*8),1.05f);
            if(j%4==0)Glint(pos,j%8==0?Aether:Pearl,1.7f,.96f*visible);
            else Ray(pos,Vector2.UnitY,2,1,Aether*visible);
        }
    }

    private void DragonEye(Vector2 ring,int g,float eye,float full,float flash)
    {
        float height=10*full+2*flash;
        var navy=new Color(18,34,74);
        for(int y=0;y<=height;y++){
            float f=y/height;
            float span=f<.75f ? 32-22*f : 62*(1-f);
            Ray(ring+Vector2.UnitY*y,Vector2.UnitX,span,1.15f,navy*eye);
            if(y>0)Ray(ring-Vector2.UnitY*y,Vector2.UnitX,span,1.15f,navy*eye);
        }
        Span<Vector2> outline=stackalloc Vector2[] {
            new(-16,0),new(-7,-.81f),new(0,-1),new(9,-.71f),
            new(16,0),new(8,.72f),new(0,1),new(-8,.72f),new(-16,0)
        };
        var prev=ring+outline[0];
        for(int i=1;i<outline.Length;i++){
            var next=ring+outline[i]*new Vector2(1,height*g);
            Stroke(prev,next,Pearl,eye,2);
            prev=next;
        }
        StarArc(ring,8,0,MathHelper.TwoPi,g,Aether,eye,16,height*.1f);
        for(int i=-2;i<=2;i++)Ray(ring+Vector2.UnitX*i,Vector2.UnitY,(18-6*Math.Abs(i))*full,1.2f,Aether*eye);
        Glint(ring,Color.White,3+flash*5,eye);
    }

    // RC2/RC3 marks use pixel strokes, so the fractional charge changes
    // colour continuously without resampling a packed, glowing texture.
    private void DrawStarDial(StarRite rite,Vector2 ring,int g,float visible)
    {
        int age=rite.Age,charge=rite.Charge;
        float dial=visible*(age>=0?1-ZenithMotion.Ease(age/36f):Math.Min(1,charge/15f));
        if(dial>0)for(int i=0;i<12;i++){
            var a=V((MathHelper.PiOver2+i*MathHelper.Pi/6).ToRotationVector2(),1,g);
            var mark=ring+a*23;
            float q=age>=0 ? 1 : Math.Clamp((charge-30*i)/30f,0,1);
            Ray(mark,new Vector2(-a.Y,a.X),6,1.55f,Color.Lerp(new Color(83,100,152),Aether,q)*dial);
            if(q==1)Glint(mark,Pearl,1.55f,dial*.85f);
        }
    }

    private void StarCeremony(StarRite rite,Vector2 ring,Vector2 body,int d,int g,float carrier,float guardHeat)
    {
        int age=rite.Age,charge=rite.Charge;
        if(charge==0 && (rite.Spirit==null || age>=StarRite.CeremonyEnd))return;
        float visible=Math.Max(carrier,Math.Max(rite.Transfer,rite.Dial));
        if(visible<=.001f)return;
        float during=ZenithMotion.Ease((age-31)/30f)*(1-ZenithMotion.Ease((age-161)/35f));
        DrawStarDial(rite,ring,g,visible);
        GatherStars(rite,ring,g,visible);
        if(age<0){
            if(rite.Spirit!=null){
                float w=MathF.Sin(-age*MathHelper.Pi/ZenithDragon.End)*visible;
                StarArc(ring,27+3*w,0,MathHelper.TwoPi,g,Aether,.59f*w,32);
                Glint(ring,Aether,4,w);
            }
            return;
        }
        float full=ZenithMotion.Ease(age/12f);
        float eye=full*(1-ZenithMotion.Ease((age-65)/15f))*visible;
        float flash=MathF.Sin(MathHelper.Pi*Math.Clamp((age-39)/31f,0,1));
        if(eye>.01f)DragonEye(ring,g,eye,full,flash);
        if(during>.01f){
            StarArc(ring,17+13*during,0,MathHelper.TwoPi,g,Aether,.69f*during*visible,40);
            StarArc(ring,33+2*MathF.Sin(18+age*.05f),0,MathHelper.TwoPi,g,Pearl,.42f*during*visible,40);
        }
        float pulse=rite.Pulse;
        if(pulse>.03f){
            StarArc(ring,19+8*pulse,0,MathHelper.TwoPi,g,Aether,.58f*pulse*visible,32);
            Glint(V(new Vector2(-8,-12),d,g),Color.White,3,.79f*pulse*carrier);
        }
        // The staff is an independent spectral arm on the rear layer.
        // Dim it behind the foreground block without skipping a pose.
        d=rite.Spirit.GateSide;
        float fade=rite.StaffOpacity*(1-.48f*guardHeat);
        float arm=ZenithMotion.Ease(age/14f)*fade*carrier;
        if(arm<=0)return;
        float lift=ZenithMotion.Ease((age-17)/30f),sweep=ZenithMotion.Ease((age-ZenithDragon.Birth-1)/29f);
        float angle=MathHelper.Lerp(-.65f,-2.08f,lift)+1.58f*sweep;
        Vector2 shoulder=body+V(new Vector2(11,-10),d,g);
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
            var origin=ring+(i*MathHelper.TwoPi/19).ToRotationVector2()*23;
            var pos=Vector2.Lerp(origin,palm,t)-new Vector2(0,MathF.Sin(t*MathHelper.Pi)*(10+i%5*3)*g);
            Glint(pos,i%5!=0?Aether:Pearl,1.45f,arm);
        }
        float make=ZenithMotion.Ease((age-8)/27f)*rite.StaffOpacity;
        var axis=V(angle.ToRotationVector2(),d,g);
        if(make>0){
            var flip=d*g<0?SpriteEffects.FlipVertically:SpriteEffects.None;
            Parts.Add(new Piece(AstralStaff,palm,new Vector2(make,1),axis.ToRotation(),flip,Color.White*(arm*make)));
            var tip=palm+axis*(37*make)+V(new Vector2(0,3).RotatedBy(angle),d,g);
            Stroke(ring,tip,Aether,.78f*arm*flash);
            Glint(Vector2.Lerp(ring,tip,.5f),Color.White,3,arm*flash);
            Glint(tip,Aether,3+flash*3,arm*make);
        }
        Parts.Add(new Piece(28,palm,Vector2.One,axis.ToRotation(),SpriteEffects.None,Color.White*arm,Palette:StardustLight.Bank+8));
        if(rite.StaffOpacity<1)for(int j=0;j<18;j++)
            Glint(palm+(j*4.25f).ToRotationVector2()*(28*(1-rite.StaffOpacity)+j*.42f),Aether,1,MathF.Sin(rite.StaffOpacity*MathHelper.Pi)*carrier);
    }
}
