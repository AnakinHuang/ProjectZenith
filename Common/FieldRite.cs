using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace ProjectZenith.Common;

// One cell = a Terraria art pixel (two world pixels). All coordinates are
// relative to the wearer. The real player is drawn at the split, not stamped.
internal sealed partial class Ceremony
{
    internal int Front {get;private set;}
    internal static float RestVisibility(float t)=>1-.88f*Step(.005f,.14f,t)*(1-Step(.675f,.966f,t));
    internal void ComposeField(int style,int source,float time){
        Draws.Clear();Front=0;
        art=style;old=source;f=time;hue=Tints[art];
        tier=art switch{0=>1,1 or 2=>2,3=>3,4=>4,5 or 6=>5,7=>6,_=>7};
        opacity=Window(0,.103f,.843f,1);
        if(opacity<=0)return;
        // Old metal loosens into shards. The new tone catches up at the feet.
        P(60,0,-3,56+12*S(.18f,.54f),hue,.24f+.26f*Bell(.57f,.17f));
        P(60,0,-6,43,Ink,.65f);
        Ground(false);
        switch(tier){
            case 1: Copper();break;
            case 2: Eclipse();break;
            case 3: MoonCut();break;
            case 4: Rose();break;
            case 5: Joined();break;
            case 6: Temper();break;
            default: Constellation();break;
        }
        Shards();
        Front=Draws.Count;
        if(tier==2)Briar(true);
        if(tier==7)StarSerpent(true);
        Ground(true);
        Plates();
        Sash();
        Inlay();
    }

    private void Ground(bool front){
        float lift=S(.31f,.61f),outward=S(.628f,.898f);
        float w=Mix(9,24,S(0,.21f))+11*outward-7*Sin(lift*PI);
        float power=Window(.008f,.126f,.624f,.886f);
        if(power<.003f)return;
        int tint=f<.38f&&tier>1?Tints[old]:hue;
        for(int j=0;j<8;j++){
            float th=(j/8f+f*.38f)*TauF;
            if((Sin(th)>0)!=front)continue;
            float x=Cos(th)*w,y=11+Sin(th)*w*.16f;
            float a=power*(front?.75f:.5f);
            Arc(0,11,w,th-.32f,.64f,tint,a,1,.16f);
            if((j&1)==0)Glint(x,y,5.5f,tint,a);
        }
    }
    private void Shards(){
        for(int i=0;i<24;i++){
            float t=(f-.015f-.192f*Seed(i+53))/.44f;
            if(t<=0||t>=1)continue;
            float side=(i&1)==0?-1:1;
            float w=Step(.49f,1,t);
            float x=side*(6+(11+Seed(i)*19)*Sin(t*PI))*(1-w);
            float y=10-Seed(i+114)*19-(7+Seed(i+62)*17)*Sin(t*PI)+w*(i%3-1)*5;
            float a=Sin(PI*t)*.78f;
            int tint=t<.48f && tier>1?Tints[old]:hue;
            if(i%3==0)P(78,x,y,7+Seed(i+5)*4,tint,a,side*t*5.7f);
            else Bar(x,y,1,1+2*Seed(i+13),i%5==0?White:tint,a,side*(t-.5f)*2);
        }
    }
    private void Plates(){
        // Each pair brakes at its own joint, then yields to real armor.
        for(int part=0;part<3;part++){
            float stop=.5f+.06f*part,start=stop-.198f;
            if(f<start||f>=stop+.014f)continue;
            float weight=Window(start,start+.054f,stop-.033f,stop+.014f);
            float t=S(start+.027f,stop);
            float goal=part==0?3:part==1?7:4;
            float baseY=part==0?8:part==1?-3:-14;
            float width=part==0?5:7,height=part==0?8:part==1?7:5;
            float size=1+.21f*(1-t);
            for(int s=-1;s<=1;s+=2){
                float far=part==0?21:part==1?30:20;
                float x=s*Mix(far,goal,t);
                float y=baseY-(1-t)*(part==0?3:part==1?6:12)-Sin(t*PI)*3;
                float angle=s*(1-t)*(part==0?.32f:part==1?.48f:.82f);
                P(60,x,y,14,hue,.65f*weight);
                Put(256+art*3+part,x,y,width*size,height*size,White,weight,angle,0,128,s>0);
                Glint(x+s*width*.31f,y-height*.35f,5.3f,Pale,weight*.81f);
            }
        }
    }
    private void Sash(){
        // Wrap the narrow front half at three heights. Keep the visor readable.
        float a=Window(.28f,.411f,.59f,.693f);
        if(a<=0)return;
        for(int j=0;j<2;j++){
            float p=(f-.33f)*3.15f+j*.495f;
            for(int i=0;i<19;i++){
                float u=i/18f,k=p-u*.34f,angle=k*TauF;
                float v=Sin(angle);
                if(v<.12f)continue;
                float radius=13.5f-3*S(.48f,.64f);
                float x=Cos(angle)*radius,y=10-24*S(.452f,.65f)+v*2+4*u-2*j;
                float len=1.9f*Max(v,.51f);
                Bar(x,y,len,1,u<.21f?Pale:hue,a*(1-u)*.83f,0);
                if(i==0)Glint(x,y,7,hue,a);
            }
        }
    }
    private void Inlay(){
        // These three contacts use the exact timings in Ascension.Before.
        for(int i=0;i<3;i++){
            float contact=.50f+i*.06f;
            float dt=f-contact;
            float hit=Bell(contact,.042f);
            if(dt<-.133f || dt>.18f)continue;
            int y=i==0?7:i==1?-2:-11;
            float u=S(contact-.123f,contact),r=1-u;
            float reach=(i==0?8:i==1?11:8);
            for(int sign=-1;sign<=1;sign+=2){
                float x=(reach+r*(i==1?16:10))*sign;
                float v=y-r*(8+11*i);
                float a=Window(contact-.127f,contact-.08f,contact,contact+.047f);
                P(78,x,v,7+r*5,hue,a,sign*r*.9f);
                Glint(x,v,6+hit*4,hue,a);
                if(hit>0)Bar(x*.68f,y,reach*.84f,1,Pale,.85f*hit);
            }
            if(i==1)Glint(1,y,15,hue,hit*.96f);
            if(i==2)Glint(3,y,11,hue,hit*.91f);
        }
        float t=(f-.62f)/.288f;if(t<0||t>1)return;
        float spread=1-(1-t)*(1-t);
        for(int j=0;j<24;j++){
            float angle=(j+Seed(j+100)*.6f)*TauF/24;
            float len=9+spread*(14+Seed(j+42)*23);
            float x=len*Cos(angle),y=-4+Sin(angle)*len*.71f+t*t*5;
            float a=(1-t)*(1-t);
            Bar(x,y,1+(1-t)*5*Seed(j+38),1,j%3==0?Pale:hue,a,angle);
            if(j%4==1)Glint(x,y,7,hue,(1-t)*.84f);
        }
    }

    // I. Copper feathers fold inward, then echo the first short sword.
    private void Copper(){
        float fan=Window(.035f,.236f,.48f,.711f);
        for(int s=-1;s<=1;s+=2)for(int j=0;j<4;j++){
            float u=S(.034f+j*.035f,.259f+j*.023f);
            float t=S(.366f+j*.036f,.504f+j*.031f);
            float x=s*(8+(19-j*2.4f)*u-11*t);
            float y=4+5*j-u*(26+1.2f*j)+t*(11-2*j);
            float p=s*(.71f+j*.13f-.84f*t);
            P(60,x,y,22,0xff9649,fan*u*.4f);
            P(79,x,y,25-j*2,j%2==0?0xffcc8a:White,fan*u,p,s<0);
            Glint(x+s*5,y-7,7,Gold,Bell(.255f+j*.04f,.055f));
        }
        float swing=S(.32f,.502f);
        float a=Window(.06f,.197f,.448f,.567f);
        float theta=-PI*.89f+swing*PI*.87f;
        float px=Cos(theta)*19,py=-14+Sin(theta)*17;
        if(swing>0)Arc(0,-14,26,-2.82f,2.73f*swing,hue,a*.93f,1,.93f);
        Sword(0,px,py,15,theta+1.34f,a);
        Glint(px,py,5,Gold,a*.71f);
        for(int i=0;i<3;i++)Glint(0,7-9*i,14,Gold,Bell(.5f+.06f*i,.056f));
    }

    // II. Separate branches: red rises in thorned waves, purple closes in spirals.
    private void Eclipse(){
        float a=Window(.02f,.133f,.453f,.632f),lift=S(.092f,.451f);
        float y=-29-8*lift;
        P(60,0,y,48,hue,a*.88f);P(73,0,y,25,hue,a);
        float moon=Bell(.503f,.134f);
        Arc(0,y,14,-PI/2,TauF*S(.036f,.38f),hue,a,.95f);
        Glint(0,y,7+moon*16,hue,a*(.24f+.7f*moon));
        Briar(false);
    }
    private void Briar(bool front){
        bool blood=art==2;
        int deep=blood?0x370c25:0x1a0d36;
        int rim=blood?0xff7085:0xb692ff;
        int n=front?2:5;
        for(int s=-1;s<=1;s+=2)for(int j=0;j<n;j++){
            float t=S(.055f+.04f*j+(front?.18f:0),.52f+.02f*j);
            float a=Window(.052f+.04f*j,.21f+.05f*j,.54f+j*.021f,.729f+j*.016f);
            if(t<=0||a<=0)continue;
            float prevX=0,prevY=0;
            for(int k=0;k<=30;k++){
                float u=k*t/30;
                float dx=front?Mix(26,6,u):Mix(9+j*5,7,u);
                float wave=Sin((u*2.07f+f*1.9f)*PI+j*1.25f+s*.54f);
                float x=s*(dx+(blood?4:8)*wave*Sin(PI*u));
                float y=front?Mix(8-j*3,-3-j*9,u)+wave*3:
                    Mix(11,-33-j*.9f,u)+(blood?1.9f:3.7f)*wave;
                if(k>0){
                    float thick=1.08f+1.72f*(1-u);
                    Line(prevX,prevY,x,y,deep,a,thick);
                    Line(prevX+s*.71f,prevY,x+s*.71f,y,rim,a*.78f,.79f);
                    if((k+j)%7==1 && k<26){
                        float size=1+3.3f*(1-u);
                        if(blood)Line(x,y,x+s*size,y-size,0xd5324b,a,1);
                        else P(67,x+s*size,y,6.4f,0xe0b3ff,a,s*.55f);
                    }
                }
                prevX=x;prevY=y;
            }
            Glint(prevX,prevY,5,hue,.82f*a);
        }
    }

    // III. Use the same two lunar faces as the full-screen sequence. Both
    // the moon and its shadow part on the line reached by the real sword.
    internal const float MoonSlope=.358f, MoonSide=26, ShadeX=-5, ShadeY=-2;
    private void MoonCut(){
        const int Lilac=0xd3a7ff, Ice=0x88fff1;
        float rise=S(.025f,.255f);
        float y=-24-10*rise;
        float a=Window(.013f,.095f,.517f,.742f);
        float phase=S(.086f,.245f);
        float turn=-2.91f+2.72f*S(.188f,.42f);
        // Intersect the radial blade ray with y = centre - slope * x.
        float hit=turn<-.61f ? (y+4)*Cos(turn)/(Sin(turn)+MoonSlope*Cos(turn)) : 46;
        float edge=Math.Clamp(hit,-22,43);
        float cut=Window(.268f,.298f,.375f,.486f);
        float open=S(.328f,.455f);
        float echo=S(.397f,.605f);
        float flash=Bell(.304f,.046f);
        P(60,0,-24-9*rise,50,hue,a*.81f);
        float shade=Window(.028f,.114f,.358f,.544f);
        if(hit<12){
            P(74,0,y,MoonSide,0xc5b5ff,a);
            P(73,Mix(-18,ShadeX,phase),y+ShadeY,MoonSide,0xc497ff,shade);
        }else{
            for(int side=-1;side<=1;side+=2){
                float drift=S(.485f,.724f);
                float x=side*Round(3*open-13*drift);
                float v=y+side*Round(6*open)-(side<0?4:0)*drift;
                int face=side<0?64:66, shadow=AscentCanvas.HalfShade+(side<0?0:1);
                float glow=Bell(.503f,.085f);
                P(face,x,v,MoonSide,0xe1cfff,a);
                P(shadow,x+ShadeX,v+ShadeY,MoonSide,0xc497ff,shade);
                // A single bright pixel row traces each lip of the opening.
                float length=10.2f-1.8f*drift;
                Line(x-length,v+MoonSlope*length,x+length,v-MoonSlope*length,
                    side<0?Lilac:Ice,(.75f+.25f*glow)*a,.95f);
                Glint(x+side*length,v-side*MoonSlope*length,5+4*glow,side<0?Lilac:Ice,a*.87f);
            }
        }
        // A violet incision travels behind the leading edge. Leave the middle
        // dark between the two passes so the two separated halves read clearly.
        if(cut>0){
            float l=-24+31*S(.363f,.482f),r=Min(edge,29);
            if(r>l){
                Line(l,y-l*MoonSlope,r,y-r*MoonSlope,0x8739ff,cut*.52f,3.4f);
                Line(l,y-l*MoonSlope,r,y-r*MoonSlope,0xffeeff,cut,1.1f);
                Glint(r,y-r*MoonSlope,8+4*flash,Lilac,cut);
            }
        }
        Glint(0,y,17,Lilac,flash);
        for(int i=0;i<16;i++){
            float t=S(.318f+.043f*Seed(i+13),.565f+.092f*Seed(i+17));
            if(t==0||t==1)continue;
            int side=i%2==0?-1:1;
            float u=(Seed(i+52)-.5f)*20;
            float x=u+(Seed(i+32)-.5f)*33*t;
            float v=y-u*MoonSlope+side*t*(7+Seed(i+23)*(side<0?15:6));
            P(78,x,v,3+4*Seed(i),i%3==0?White:Violet,Sin(t*PI)*.93f,i+side*3*t);
        }
        // Keep the R9 sword arcs and the original reveal clock.
        for(int i=0;i<2;i++){
            float lead=i==0?S(.188f,.42f):echo;
            float fade=i==0?Window(.085f,.183f,.412f,.519f):Window(.363f,.428f,.571f,.695f);
            float theta0=-2.91f+2.72f*(i==0?lead:1-lead);
            int color=i==0?0xcc9aff:0x7fffea;
            for(int j=21;j>=0;j--){
                float t=j/22f;
                float theta=theta0+(i==0?-1:1)*t*1.6f*Sin(lead*PI);
                float radius=39-7*t;
                float k=(1-t)*fade;
                float vx=radius*Cos(theta),vy=-4+radius*Sin(theta);
                Bar(vx,vy,3.4f,1.1f,color,k,theta+PI/2);
                if(j%2==0)Line(vx,vy,vx-14*Cos(theta),vy-14*Sin(theta),color,k*.38f,2);
            }
            float x=15*Cos(theta0),v=-4+15*Sin(theta0);
            Sword(3,x,v,24,theta0,fade*(i==0?1:.84f),i!=0);
            Glint(39*Cos(theta0),-4+39*Sin(theta0),10,color,fade);
        }
        float pass=Window(.433f,.476f,.516f,.583f);
        if(pass>0){
            float x=Mix(23,-24,S(.443f,.553f));
            float end=Min(25,x+19);
            Line(x,y-MoonSlope*x,end,y-MoonSlope*end,Ice,pass*.87f,1.25f);
            Glint(x,y-MoonSlope*x,10,Ice,pass);
        }
    }

    // IV. Four lit keys, with visible breaks between the four golden arcs.
    private void Rose(){
        float a=Window(.023f,.139f,.576f,.834f);
        float light=S(.155f,.42f),pull=S(.486f,.712f);
        float y=-16+11*pull;
        P(60,0,y,70,Gold,a*.56f);
        P(72,0,y,40-13*pull,White,a*(1-light*.87f));
        P(155,0,y,40-13*pull,White,a*light);
        for(int j=0;j<4;j++){
            float t=S(.033f+j*.044f,.231f+j*.043f);
            float theta=PI*(.25f+j*.5f)+.63f*(1-t);
            float radius=Mix(16,23,t)-8*pull;
            float x=radius*Cos(theta),v=y+radius*Sin(theta);
            Arc(0,y,radius,theta-.56f,.997f*t,Ink,t*a,2.7f);
            Arc(0,y,radius,theta-.56f,.997f*t,Gold,t*a,1);
            Sword(4,x,v,14,theta,a*t,(j==1||j==2));
            Glint(x,v,7+7*Bell(.2f+.052f*j,.075f),Pale,a*t);
        }
        for(int s=-1;s<=1;s+=2)for(int i=0;i<3;i++){
            float k=S(.09f+i*.036f,.446f+i*.026f);
            float x=s*(15+i*7);
            float v=-54+(59-i*6)*k;
            Line(x,v,x,v-12,Gold,a*Sin(PI*k)*.66f,1);
            Glint(x,v,9,Pale,a*Sin(PI*k));
        }
    }

    // V. The full 48-cell closure, including the two streams into the crown.
    private void Joined(){
        float align=S(.035f,.245f),dock=S(.609f,.831f);
        float a=Window(.01f,.116f,.685f,.795f);
        float y=-15+8*dock,w=72-23*dock;
        int key=(int)Round(47*Clamp01((f-.132f)/.485f));
        for(int s=-1;s<=1;s+=2){
            int tone=s<0?0xffc153:0xc98aff;
            float y0=-28+3*s*Sin(f*8),x=s*(40-11*align);
            float active=a*(1-dock);
            P(60,x,y0,28,tone,.71f*active);
            P(s<0?39:63,x,y0,13,White,active);
            float theta=-PI/2-s*(.31f*(1-align)+.06f);
            Sword(s<0?5:6,x,0,20,theta,active,s>0);
            for(int j=0;j<7;j++){
                float t=Clamp01((f-.092f-j*.012f+((s<0)==(art==5)?.021f:0))/.427f);
                float q=x*(1-t),v=y0+(y-23-y0)*t-8*Sin(PI*t);
                Glint(q,v,j==0?8:4,tone,active*Sin(PI*t)*(1-j*.112f));
            }
        }
        P(60,0,y,74,Gold,a*.36f);
        Put(89+key,0,y,w,w*.9375f,White,a);
        float crown=y-w*21/64;
        Glint(0,crown,8+13*Bell(.619f,.058f),Pale,a);
        float lit=S(.594f,.682f);
        if(lit>0&&lit<1)Line(0,crown,0,Mix(crown,-12,lit),Gold,Sin(lit*PI),1.5f);
    }
    private static float Clamp01(float t)=>Math.Clamp(t,0,1);

    // VI. The two true blades meet the break. Green metal rises from the weld.
    private void Temper(){
        float a=Window(.025f,.168f,.426f,.528f);
        float pull=S(.117f,.399f),rise=S(.45f,.63f),returning=S(.642f,.831f);
        float y=-24;
        Relic(0,0,y,14,-PI/2,a);
        for(int s=-1;s<=1;s+=2){
            int color=s<0?Gold:Violet;
            float x=s*(42-23*pull),v=-3-17*pull;
            float theta=Atan2(y-8-v,-x),len=20+3*pull;
            Sword(s<0?5:6,x,v,len,theta,a,s>0);
            for(int j=0;j<6;j++){
                float q=Clamp01((f-.157f-j*.024f)/.268f);
                Glint(s*(32-31*q),-5-27*q-15*Sin(q*PI),6,color,Sin(q*PI)*a);
            }
            float spark=Window(.368f,.474f,.51f,.659f);
            for(int j=0;j<11;j++){
                float t=S(.373f+j*.004f,.63f);
                float q=(j-5)*.235f;
                float r=(10+Seed(j+217)*25)*t;
                Bar(s*r*Cos(q),-31+r*Sin(q),2+4*(1-t),1,j%3==0?Pale:color,spark,q*s);
            }
        }
        P(153,0,-31,36+16*rise,0x9effce,Window(.311f,.427f,.519f,.676f),.75f*(1-rise));
        Glint(0,-31,22,Mint,Bell(.435f,.089f));
        float show=Window(.426f,.515f,.653f,.797f);
        float grip=-20+10*returning;
        float length=9+20*rise-15*returning;
        P(60,0,grip-10,42,Mint,show*.86f);
        Sword(7,0,grip,length,-PI/2,show);
        Glint(0,grip-length,10,Pale,show);
        for(int s=-1;s<=1;s+=2)for(int j=0;j<3;j++){
            float t=S(.541f+.029f*j,.722f+.032f*j);
            float theta=s*(-1.01f+j*.87f)+(s<0?PI:0);
            float r=14+t*19;
            Glint(r*Cos(theta),-7+r*Sin(theta),10,Mint,Sin(PI*t));
        }
    }

    private static Vector2 Coil(float t){
        float theta=Mix(2.51f,2.51f+TauF*1.16f,t);
        float radius=44-12*t;
        float weld=Step(.795f,1,t);
        return new(Mix(radius*Cos(theta),0,weld),
            Mix(-6-20*t+(15+3*t)*Sin(theta),-34,weld));
    }
    private void StarSerpent(bool front){
        // The head crosses the foreground once near the feet. Foreground
        // links are restricted to the lower arc, outside the player's face.
        const int lastLink=14;
        for(int i=lastLink;i>=0;i--){
            float u=(f-.035f)/.448f-i*.0214f;
            if(u<0||u>=1)continue;
            var v=Coil(u);var b=Coil(Min(1,u+.0214f));
            var d=Coil(Min(1,u+.011f))-Coil(Max(0,u-.011f));
            bool near=v.Y>4 && u<.79f;
            if(front!=near)continue;
            float a=Step(0,.059f,u)*(1-Step(.891f,.998f,u));
            int tile=(i==0?0:i==lastLink?8:4)+((i+(int)(f*270/7))&3);
            float angle=Atan2(d.Y,d.X);
            if(i!=0){
                Line(v.X,v.Y,b.X,b.Y,0x152449,a,4.7f);
                Line(v.X,v.Y,b.X,b.Y,0x91ebff,a,1.8f);
            }
            if(i%3==0)P(60,v.X,v.Y,21,0x519cff,a*.63f);
            P(tile<9?50+tile:30+tile-9,v.X,v.Y,(i==0?32:23)*(.71f+.29f*a),White,a,angle);
            if(i==0)Glint(v.X+7*Cos(angle),v.Y+7*Sin(angle),8,0xb9fdff,.84f*a);
        }
    }
    private void Constellation(){
        float a=Window(.027f,.167f,.419f,.661f);
        const float anvil=-25;
        Put(152,0,-19,92,40,0xabe8ff,a*.81f);
        StarSerpent(false);
        P(60,0,anvil,42,0x7baaff,a*.64f);
        for(int j=0;j<10;j++){
            int k=Ingredients[j],tone=Sparks[k],s=(j&1)*2-1;
            float start=S(.033f+j*.009f,.117f+j*.009f);
            float fold=S(.269f+j*.014f,.369f+j*.014f);
            if(fold>=1 || start<=0)continue;
            float theta=.947f-j/2*.52f+.116f*Sin(f*14);
            float dx=s*37*Cos(theta),dy=18*Sin(theta);
            float x=dx*(1-fold),y=anvil+dy*(1-fold)-8*Sin(fold*PI);
            float alpha=start*(1-Step(.48f,1,fold));
            float size=(k==10?10:14)*(1-.51f*fold);
            float yaw=theta-.4f*(1-start)-fold*1.17f;
            P(60,x,y,16,tone,alpha*.72f);
            if(fold>0){
                Line(x,y,dx,anvil+dy,tone,.72f*Sin(fold*PI),1.2f);
                Glint(x,y,9,tone,Sin(fold*PI));
            }
            Relic(k,x,y,size,s>0?yaw:PI-yaw,alpha,s<0);
        }
        float t=S(.473f,.589f),release=S(.639f,.764f);
        float k0=Window(.433f,.518f,.694f,.843f);
        P(60,0,-34,59,0x63faff,.76f*k0);
        P(154,0,-35,38+13*t,White,.81f*k0,(1-t)*.84f);
        Glint(0,anvil,18,Pale,Bell(.478f,.053f));
        // The registered, symmetric Zenith. Reveal from the guard to the tip.
        int row=127-(int)Round(57*t*(1-release));
        Put(148,0,anvil,129,129,White,Window(.468f,.522f,.729f,.787f),0,row,150);
        Glint(0,anvil+(row-128)*.5f,9,Pale,k0);
        for(int j=0;j<6;j++){
            float q=S(.568f+j*.009f,.782f+j*.008f);
            float theta=TauF*j/6;
            int color=j%2==0?0x86ffff:0xd8afff;
            for(int i=0;i<9;i++){
                float v=Max(0,q-i*.022f);
                float x=Cos(theta)*Sin(PI*v)*27;
                float y=Mix(anvil,-2,v)+Sin(theta)*16*Sin(PI*v);
                Glint(x,y,i==0?10:4,color,Sin(q*PI)*(1-i*.106f));
            }
        }
    }
}
