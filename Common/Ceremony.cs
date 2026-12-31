using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using static System.MathF;

namespace ProjectZenith.Common;

// The entire production is a deterministic, local draw list. Position and
// tint are evaluated from the tick, including after pausing the client.
internal readonly record struct Glyph(int Id,float X,float Y,float W,float H,float Rotation,int RGB,
    float Alpha,int Top=0,int Bottom=128,bool Flip=false);

internal sealed partial class Ceremony
{
    internal readonly List<Glyph> Draws=new(520);
    private int art,old,tier,hue;
    private float f,opacity;
    private bool hide;
    private float wingOpacity;
    internal static readonly int[] Tints={0xffab65,0xb67bff,0xff4c60,0xb287ff,0xffdc79,0xffbe57,0xc180ff,0x54ffbb,0x71edff};
    const int Pale=0xfff7d9,White=0xffffff,Gold=0xffc35f,Violet=0xbc7dff,Mint=0x5affbd,Ink=0x05091a;
    const float TauF=2*PI;
    internal static float Step(float a,float b,float t){
        float u=Math.Clamp((t-a)/(b-a),0,1);return u*u*(3-2*u);
    }
    private float S(float a,float b)=>Step(a,b,f);
    private float Window(float a,float b,float c,float d)=>S(a,b)*(1-S(c,d));
    private float Bell(float at,float width)=>MathF.Max(0,1-Abs(f-at)/width);
    private static float Mix(float a,float b,float t)=>a+(b-a)*t;
    private static float Seed(int i){
        uint u=unchecked((uint)(i+19)*0x9e3779b9u);
        u=unchecked((u^(u>>16))*0x85ebca6bu);return ((u^(u>>13))&65535)/65535f;
    }
    private void Put(int id,float x,float y,float w,float h,int c,float a=1,float r=0,int top=0,int bottom=128,bool flip=false){
        a=Math.Clamp(a*opacity,0,1);
        if(a<.004f||w<.05f||h<.05f||bottom<=top)return;
        Draws.Add(new(id,x,y,w,h,r,c,a,top,bottom,flip));
    }
    private void P(int id,float x,float y,float size,int c=White,float a=1,float r=0,bool flip=false)=>
        Put(id,x,y,size,size,c,a,r,0,128,flip);
    private void Bar(float x,float y,float w,float h,int c,float a=1,float r=0)=>Put(-1,x,y,w,h,c,a,r);
    private void Line(float x,float y,float u,float v,int c,float a,float w=1) =>
        Bar((x+u)*.5f,(y+v)*.5f,Sqrt((u-x)*(u-x)+(v-y)*(v-y))+.5f,w,c,a,Atan2(v-y,u-x));
    private void Glint(float x,float y,float scale,int c,float a=1,float turn=0){
        if(a<.01f)return;
        P(60,x,y,scale*2.3f,c,.6f*a);P(61,x,y,scale,c,a,turn);
        P(61,x,y,scale*.59f,White,a,turn);
    }
    private void Arc(float x,float y,float radius,float start,float sweep,int c,float a,float weight=1,float squash=1){
        if(a<.01f||sweep<=0)return;
        int steps=Math.Clamp((int)(radius*sweep/5),4,76);
        float u=x+radius*Cos(start),v=y+radius*Sin(start)*squash;
        for(int i=1;i<=steps;i++){
            float angle=start+sweep*i/steps,px=x+radius*Cos(angle),py=y+radius*Sin(angle)*squash;
            Line(u,v,px,py,c,a,weight);u=px;v=py;
        }
    }
    // Tip-to-guard length and blade axis from the registered pixel masters.
    // Mirror at the guard so that neither bank swings through an offset pivot.
    private static readonly float[] Span={145.668f,144.930f,157.487f,145.361f,134.088f,
        122.205f,155.181f,157.588f,153.547f,158.392f,156.592f,58.000f,152.651f,144.192f,150.988f};
    private static readonly float[] Axis={-.872137f,-.898833f,-.785398f,-.893088f,-1.005647f,
        -1.197070f,-.785398f,-.771700f,-.799096f,-.785398f,-.785398f,-1.570796f,-.760403f,-.880350f,-.854594f};
    private void Relic(int k,float x,float y,float len,float angle,float strength,bool flip=false){
        if(strength<=.004f)return;
        if(k is 0 or 1 or 3 or 4 or 5 or 13 or 14)flip=EdgePose.TurnOver(angle,flip?-1:1);
        float yaw=angle-(flip?PI-Axis[k]:Axis[k]);
        P(137+k,x,y,len*256/Span[k],White,strength,yaw,flip);
    }
    private void Sword(int id,float x,float y,float len,float angle,float alpha=1,bool reverse=false){
        int weapon=id switch{-1=>0,0=>10,5=>12,6=>13,7=>1,8=>14,_=>-1};
        if(id is 2 or 3 or 6 or 7 or 8)reverse=EdgePose.TurnOver(angle,reverse?-1:1);
        if(weapon>=0)Relic(weapon,x,y,len,angle,alpha,reverse);
        else if(alpha>.004f)P(20+id,x,y,len*(128f/(id==9?42.25f:49)),White,alpha,reverse?angle+PI:angle,reverse);
    }
    private void Burst(float when,float duration,int color,int n,float span){
        float t=(f-when)/duration;if(t<0||t>1)return;
        float a=1-t*t,e=1-(1-t)*(1-t)*(1-t);
        for(int i=0;i<n;i++){
            float r=TauF*(i+.66f*Seed(i+19))/n,d=span*(.35f+.8f*Seed(i))*e;
            float x=256+Cos(r)*d,y=133+Sin(r)*d*.69f+t*t*18;
            Bar(x,y,1+(14*Seed(i+4)+3)*(1-t),i%7==0?2:1,i%3==0?Pale:color,a,r);
        }
    }
    internal void Compose(int rank,int style,int source,float time,bool hidden=false,float wings=1f){
        Draws.Clear();tier=rank;art=style;old=source;f=time;hue=Tints[art];hide=hidden;wingOpacity=wings;
        opacity=Window(0,.092f,.86f,1);
        if(opacity<=0)return;
        P(60,256,142,375,hue,.42f);
        // Paint the sky without camera resampling. The architecture and
        // lamps share one integer origin for the entire sequence.
        Put(80+art,256,144,512,288,White,1);
        Lamplight(1f);
        Stars();
        P(60,256,132,194,hue,.15f);
        switch(rank){
            case 1: break;
            case 2: Overtake(); break;
            case 3: Nightfall(); break;
            case 4: Sanctuary(); break;
            case 5: Concord(); break;
            case 6: Smiths(); break;
            case 7: Firmament(); break;
        }
        float impact=Bell(.62f,.078f);
        float rise=S(.35f,.7f),bodyY=167-rise*13+Sin(f*TauF*2)*1.4f;
        float r=42+rise*29;
        float baseLight=tier==6?1-.9f*Window(.13f,.21f,.635f,.777f):1;
        Put(77,256,201,r*2.28f,r*.38f,hue,.85f*baseLight);
        Put(77,256,201,r*1.78f,r*.29f,Pale,.53f*baseLight);
        for(int i=0;i<8;i++){
            float th=i*PI/4+f*2;
            P(78,256+r*Cos(th),201+.15f*r*Sin(th),5,i%2==0?hue:Pale,.94f*baseLight);
        }
        float unveil=rank>=6?S(.669f,.802f):S(.53f,.73f);
        if(unveil>.001f)Crown(unveil);
        float person=rank==6?1-Window(.135f,.239f,.669f,.751f):1;
        if(rank==1)Ember();
        else if(tier==2)Corrode(bodyY);else Dress(bodyY,person);
        if(impact>0 && tier is 3 or 4){
            Glint(263,bodyY-13,21,hue,impact);
            P(60,256,147,134,hue,.27f*impact);
        }
        if(rank!=5)Burst(.612f,.26f,hue,rank==2?17:rank==7?70:37,rank==7?217:127);
        float iris=1-Window(0,.15f,.85f,1f);
        float mask=8+136*iris;
        Bar(256,mask*.5f,520,mask,Ink);
        Bar(256,288-mask*.5f,520,mask,Ink);
        Bar(256,mask,380*(1-iris),1,Gold,.38f);Bar(256,288-mask,380*(1-iris),1,Gold,.38f);
        for(int side=-1;side<=1;side+=2){
            float x=256+side*111;
            Bar(x,237,54,1,hue,.62f);Bar(x-side*31,237,4,4,Pale,.92f,PI/4);
        }
    }
    private void Stars(){
        for(int i=0;i<51;i++){
            float t=(Seed(i)+f*(.32f+Seed(i+78)))%1, a=Sin(PI*t);
            float x=Seed(i+312)*512+8*Sin(i+f*7),y=220-210*t;
            if(i%9==0)Glint(x,y,7+Seed(i)*11,hue,a*.94f);
            else Bar(x,y,1,i%4==0?4:1, i%3==0?White:hue,a*(.6f+.4f*Sin(i+f*31)),.18f);
        }
    }
    private void Dress(float y,float a){
        // The greaves, chest, then visor cross the same seam as the
        // actual player layers. Crop opaque rows, never tween two outlines.
        float change=S(.44f,.683f);
        int cut=(int)Round(97-66*change);
        float width=128/AscentCanvas.Unit;
        P(60,256,y,123,Ink,.93f*a);
        if(tier>1)Put(old,256,y,width,width,White,a,0,0,cut);
        Put(art,256,y,width,width,White,a,0,cut,128);
        if(f<=.68f&&f>.434f&&a>.2f){
            float edge=y+width*(cut-64)/128;
            float k=Sin(change*PI);
            Bar(256,edge,68*k,2,hue,.88f);Bar(256,edge,46*k,1,White);
            Glint(256+22*Sin(f*33),edge,19,hue,k);
        }
        P(40+art,256,y,width,hue,a*(tier==7?.21f:.46f)*Bell(.635f,.061f));
        Glint(262,y-8,14,hue,a*Bell(.75f,.07f));
    }
    private void Crown(float u){
        float y=(tier>=6?94:99)+10*(1-u)+2*Sin(f*10),a=tier==7?S(.682f,.778f):tier==6?S(.693f,.806f):S(.61f,.76f);
        int n=tier==4?0:Ascent.PairCount(tier);
        if(tier>=6)Put(136,256,y-9,146,136.875f,White,a);
        if(tier==3){
            // Two incomplete arcs. The full wheel first appears at Sanctum.
            float open=S(.61f,.75f);
            for(int j=0;j<2;j++){
                float start=j*PI+.18f;
                Arc(256,y,36,start,open*1.95f,0xb594fc,a*.97f,2);
                Arc(256,y,34,start,open*1.95f,0x6ff5eb,a*.85f,1);
                Glint(256+35*Cos(start+open*1.95f),y+35*Sin(start+open*1.95f),8,Pale,a);
            }
        }
        
        for(int j=0;j<n;j++)for(int side=-1;side<2;side+=2){
            float end=n==1?.72f:n==2?.77f-j*1.42f:.84f-j*.82f;
            float ray=Mix(1.47f,end,u)+.034f*Sin(f*14+j);
            if(side<0)ray=PI-ray;
            float x=256+Cos(ray)*43,h=y+Sin(ray)*43;
            float len=(32+(tier==7?29:24)*u)*(1+.05f*Sin(j+f*9));
            Sword(tier==7?9:art,x,h,len,ray,a*wingOpacity,side<0);
            Glint(x,h,15,hue,a*wingOpacity);
        }
        if(!hide)P(10+art,256,y,128/AscentCanvas.Unit,White,a*.91f);
    }
    private void Lamplight(float zoom){
        // Follow the exact camera transform of the painted window and lamps.
        for(int side=-1;side<=1;side+=2){
            void Blink(float dx,float y,int color,float span,float intensity){
                float x=256+side*dx*zoom;
                y=144+5*(zoom-1)+(y-144)*zoom;
                float a=.67f+.18f*Sin(24*f+dx)+.15f*Sin(45*f+y);
                P(60,x,y,span,color,intensity*a);
                Glint(x,y,span*.19f,color,a*intensity);
            }
            if(tier==1){
                for(int k=0;k<3;k++)Blink((115+20*k)/AscentCanvas.Unit,(21+k*12)/AscentCanvas.Unit,hue,42,.52f);
                for(int k=0;k<2;k++){
                    float x=136+k*60,y=155-k*26;
                    Blink(x,y,0xff8833,110,.74f);
                    for(int j=0;j<12;j++){
                        float t=(f*4.3f+Seed(32+j+k*10))%1;
                        float u=256+side*x*zoom+Sin(f*18+j)*9-11*t*side;
                        Bar(u,144+(y-144)*zoom-44*t,1,1+3*(1-t),Gold,Sin(PI*t),side*.23f);
                    }
                }
            }
            if(tier is 3 or 4 or 5){
                int color=tier==5?(side<0?Gold:Violet):hue;
                Blink(176,28,color,44,.62f);Blink(229,tier==4?36:44,color,55,.57f);
                for(int i=0;i<4;i++){
                    float k=S(.165f+.06f*i,.37f+.064f*i);
                    float x=(i switch {0=>130,1=>165.5f,2=>196.5f,_=>238});
                    float y=(i switch {0=>157,1=>135,2=>108,_=>106})-(tier==4?13:0);
                    Blink(x,y,color,61,k*(tier==4?.91f:.48f));
                }
            }
        }
    }
    // A single guard and a single tip drive both the weapon and its
    // ribbon. Evaluate the same analytic path at past ticks so the tail
    // follows the cutting edge even on the first frame after a pause.
    private readonly record struct Cut(Vector2 Grip,Vector2 Tip,float Yaw,float Length);
    private static Cut Stroke(float t,bool moon){
        if(!moon){
            float settle=Step(.035f,.13f,t),u=Step(.349f,.566f,t);
            float a=-.4f*(1-settle)-2.86f*u;
            float w=62-17*Step(.47f,.575f,t);
            Vector2 grip=new(224-22*(1-settle)+56*Sin(u*PI)-34*u,
                144-30*(1-settle)-48*u-32*Sin(u*PI));
            return new(grip,grip+new Vector2(Cos(a),Sin(a))*w,a,w);
        }
        // A shallow approach, a straight pass through the lunar diameter
        // and a deliberate follow-through beyond the far limb.
        float pull=Step(.064f,.28f,t),sweep=Step(.299f,.537f,t);
        float settleOut=Step(.497f,.65f,t);
        float x=177-25*pull+220*sweep-6*settleOut;
        float y=74-.358f*(x-256)-49*(1-pull)+11*settleOut;
        float yaw=-1.66f+1.06f*pull+.41f*sweep-1.19f*settleOut;
        float len=61+9*pull-10*settleOut;
        Vector2 tip=new(x,y);
        return new(tip-new Vector2(Cos(yaw),Sin(yaw))*len,tip,yaw,len);
    }
    private void Sweep(bool moon){
        float a=moon?Window(.02f,.137f,.591f,.718f):Window(.024f,.117f,.513f,.587f);
        if(a<=.001f)return;
        float active=moon?Window(.291f,.354f,.53f,.659f):Window(.338f,.401f,.532f,.616f);
        var pose=Stroke(f,moon);
        int deep=moon?0x5925be:0xbc4120,mid=moon?0xa06bff:0xff9036,bright=moon?0xddaaff:0xffdc69;
        if(active>.001f){
            Vector2 prev=pose.Tip;
            for(int i=1;i<=32;i++){
                float k=i/32f,h=1-k,clock=f-k*(moon?.11f:.092f);
                var past=Stroke(clock,moon);
                Vector2 edge=past.Tip;
                if((prev-edge).LengthSquared()>.006f){
                    float power=active*h;
                    Line(prev.X,prev.Y,edge.X,edge.Y,deep,power*.72f,2+11*h);
                    Line(prev.X,prev.Y,edge.X,edge.Y,mid,power*.96f,1+6*h);
                    Line(prev.X,prev.Y,edge.X,edge.Y,bright,active*(1-k*k),1.52f+1.1f*h);
                    if(i%4==1){
                        float lift=k*k*20;
                        Glint(edge.X,edge.Y-lift,5+7*Seed(27+i),Pale,active*(1-k*.52f));
                        Bar(edge.X+3,edge.Y+lift*.54f,1.45f,2,bright,active);
                    }
                    if(i>2){
                        var p=Vector2.Lerp(past.Tip,past.Grip,.34f);
                        var b=Vector2.Lerp(Stroke(clock+.003f,moon).Tip,Stroke(clock+.003f,moon).Grip,.34f);
                        Line(p.X,p.Y,b.X,b.Y,mid,power*.83f,1.1f);
                    }
                }
                prev=edge;
            }
        }
        P(60,(pose.Grip.X+pose.Tip.X)/2,(pose.Grip.Y+pose.Tip.Y)/2,68,bright,a*.51f);
        Sword(moon?3:0,pose.Grip.X,pose.Grip.Y,pose.Length,pose.Yaw,a);
        Glint(pose.Tip.X,pose.Tip.Y,15,bright,a*active);
    }
    private void Ember(){
        // Two complete strokes. Contact is measured at the lower face,
        // tilting around the hammer head, not the centre of the handle.
        float a=Window(.016f,.123f,.36f,.45f);
        float up=S(.359f,.5f),t=S(.064f,.159f)-S(.181f,.251f)+S(.251f,.326f);
        float face=77+49*t;
        P(60,256,146,164,0xff6022,a*.87f);
        P(71,256,165+29*up,111,White,a);
        Sweep(false);
        P(70,252+23*(1-t)+62*S(.326f,.423f),face-42*S(.326f,.416f),86,White,a*(1-S(.341f,.414f)),.74f*(1-t)+.59f*S(.366f,.487f));
        for(int j=0;j<2;j++){
            float strike=j==0?.159f:.326f;
            float d=(f-strike)/.19f;
            if(d<0||d>1)continue;
            float power=1-d*d;
            for(int i=0;i<30;i++){
                float yaw=-(.25f+2.64f*Seed(i+31*j)),speed=28+120*Seed(i+45);
                float x=252+speed*Cos(yaw)*d,sy=143+speed*Sin(yaw)*d+64*d*d;
                Bar(x,sy,1+(1-d)*7,1,i%4==0?Pale:hue,power,Atan2(128*d+speed*Sin(yaw),speed*Cos(yaw)));
            }
            Glint(252,143,54*(1-d),Pale,power);
            Put(77,252,143,146*d,22*d,Gold,power);
        }
        // The three pieces leave the forge separately. Each cut closes
        // on the very same source row and pivot as the completed suit.
        float y=167-S(.35f,.7f)*13+Sin(f*TauF*2)*1.4f;
        float w=128/AscentCanvas.Unit;
        for(int j=0;j<3;j++){
            float join=S(.392f+.058f*j,.526f+.052f*j);
            float x=256+(j==0?-81:j==1?81:0)*(1-join);
            float v=y-(j==2?44:13)*(1-join)-11*Sin(join*PI);
            float alpha=S(.397f+.063f*j,.464f+.06f*j);
            if(join>0&&join<1){
                float energy=Sin(join*PI),anchor=v+(j==0?24:j==1?6:-16);
                P(60,x,anchor,87,0xff9d36,energy*.81f);
                for(int i=0;i<5;i++){
                    float r=PI*Seed(i+j*26);
                    float dx=Cos(r)*(18+16*energy),dy=Sin(r)*(8+13*energy);
                    Bar(x+dx,anchor+dy,1.48f,2+4*energy,Gold,energy,r);
                }
            }
            P(j==0?9:j==1?19:49,x,v,w,White,alpha);
            Glint(x,v+1.2f*(j==0?19:j==1?4:-14),17,Gold,Bell(.519f+.056f*j,.024f));
        }
        Glint(264,y-15,22,0x79fff3,Bell(.67f,.064f));
    }
    private void Overtake(){
        bool blood=art==2;
        float a=Window(.01f,.15f,.6f,.81f);
        // A clean opening through the branches keeps the eclipse visible.
        P(60,256,70,227,hue,.5f*a);
        P(73,256,70,89,hue,a);
        float pulse=.5f+.5f*Cos(f*38);
        for(int i=0;i<8;i++){
            float t=i*PI/4+f*.5f;
            float r=40+2*Sin(f*24+i*4);
            Arc(256,70,r,t,.33f+.12f*Sin(i+24*f),i%3==0?Pale:hue,.33f*a,.6f);
        }
        for(int i=0;i<36;i++){
            float q=(Seed(i+10)+f*(blood?1.4f:.52f))%1;
            float x=20+Seed(i+997)*472+Sin(7*q+i)*(blood?2:10);
            float y=blood?235*q:230-207*q;
            float glow=Sin(PI*q)*a*(.42f+Seed(i+5)*.45f);
            if(blood) {
                float l=2+Seed(i+301)*10;
                Line(x,y,x-1,y-l,hue,glow*.72f,.7f);
                Put(62,x,y,2,3.2f,0xff7a76,glow);
            }else P(67,x,y,5+11*Seed(i),0xecbeff,glow,i+f*4);
        }
        // Three independent articulated branches on each bank. Keep the
        // pointed ends anchored to the silhouette, never to the visor itself.
        for(int i=0;i<3;i++)for(int side=-1;side<=1;side+=2){
            int k=side<0?i:(i==0?1:i==1?2:0);
            float delay=.037f*(i+(side<0?0:.75f));
            float enter=S(.04f+delay,.302f+delay);
            float leave=S(.527f+.027f*i,.725f+.026f*i);
            float alive=enter*(1-leave);
            if(alive<.003f)continue;
            float tipX=256+side*(Mix(278,14+i*2,alive)+2*Sin(i+side*f*16));
            float tipY=Mix(180-i*31+(side<0?-6:6),183-i*19,enter)+4*Sin(f*19+2*i+side);
            float tilt=side*((1-i)*(i==0?.10f:.277f)+.032f*Sin(15*f+side+i)+.031f*leave);
            float w=300+7*Sin(i+side+f*8);
            float h=(i==1?88:74)+3*Sin(i+side*f*15);
            float dx=side*w*(448f/1024f);
            float bright=a*Step(.015f,.19f,alive)*(1-.84f*leave);
            Put(160+(blood?3:0)+k,tipX+dx*Cos(tilt),tipY+dx*Sin(tilt),w,h,White,bright,tilt,0,128,side>0);
            P(60,tipX,tipY,24,hue,bright*.66f);
            Glint(tipX,tipY,6+3*pulse,hue,bright*.83f);
        }
        float glowIn=Window(.255f,.45f,.58f,.71f);
        P(60,256,158,137,hue,glowIn*.89f);
        for(int i=0;i<22;i++) {
            float q=(f*2+Seed(i+79))%1;
            float angle=TauF*Seed(i+232);
            float r=32+q*q*86;
            float x=256+Cos(angle)*r,y=153+Sin(angle)*r*.72f;
            P(blood?62:67,x,y,blood?2+Seed(i)*2:7+Seed(i)*7,hue,Sin(PI*q)*glowIn,angle+f*6);
        }
    }
    private void Corrode(float y){
        // The two silhouettes are replaced pixel by pixel in the atlas.
        // Use a uniform frame clock so every in-between survives 30 Hz.
        int frame=(int)(43*Math.Clamp((f-.23f)/.392f,0,1)+.5f);
        float size=64/AscentCanvas.Unit;
        P(166+(art==2?44:0)+frame,256,y,size,White);
        float t=Bell(.624f,.06f);
        Glint(265,y-24,14,hue,t);
    }
    private void Nightfall(){
        float a=Window(.014f,.139f,.595f,.759f),charge=S(.081f,.292f);
        const float y=74,diameter=89.33333f;
        P(60,256,y,188,0xc4a7ff,.66f*a);
        float opening=S(.418f,.564f);
        // The two pieces of the moon are complementary masks in the same
        // 67px sprite. Only separate them once the tip reaches the centre.
        if(f<.418f)P(74,256,y,diameter,White,a);
        else for(int s=-1;s<=1;s+=2){
            float d=opening*(7+opening*5);
            P(s<0?64:66,256+s*d*.358f,y+s*d,diameter,White,a);
        }
        float eclipse=Window(.107f,.281f,.349f,.449f);
        P(73,256+19-10*charge,y-12,diameter,0xb291ee,eclipse);
        for(int j=0;j<2;j++){
            float t=PI*j+charge*2+f*3;
            float radius=54+j*6+16*opening;
            float w=a*(1-opening);
            Arc(256,y,radius,t,1.83f,0xc6aeff,w*.76f,1);
            Glint(256+radius*Cos(t),y+radius*Sin(t),14,Pale,w);
        }
        float split=Window(.397f,.453f,.54f,.662f);
        if(split>0){
            float gain=S(.414f,.532f);
            for(int s=-1;s<=1;s+=2){
                float u=256+s*gain*86,v=y-.358f*(u-256);
                Line(256,y,u,v,0x9c63ff,split*.69f,7);
                Line(256,y,u,v,0xf6ecff,split,1.6f);
                Glint(u,v,12,Violet,split);
            }
        }
        for(int i=0;i<22;i++){
            float r=S(.416f+.066f*Seed(i+50),.661f);
            float x=256+(Seed(i)-.5f)*(52+113*r);
            float v=y-(x-256)*.358f+(Seed(i+72)-.5f)*116*r;
            P(78,x,v,3+10*Seed(i+85),i%3==0?White:Violet,Sin(PI*r),i+3*r);
        }
        Sweep(true);
    }
    private void Sanctuary(){
        // The dark rose receives four keys. The same four swords take the
        // final diagonal seats, so the count cannot double during the handoff.
        float window=Window(.023f,.148f,.498f,.661f);
        float lit=S(.203f,.398f),sweep=S(.104f,.415f),back=S(.493f,.751f);
        float y=Mix(88,100+2*Sin(f*10),back);
        float size=Mix(144,76,back);
        float pulse=Bell(.438f,.092f);
        P(60,256,y,221,Gold,.61f*window);
        for(int i=-2;i<=2;i++){
            float x=256+i*55;
            float k=S(.072f+.034f*Abs(i),.239f+.042f*Abs(i));
            float v=Mix(0,116+12*Abs(i),k);
            float strength=window*(.68f+.29f*Sin(12*f+i));
            Put(59,x,v/2,v,41,Gold,strength*.36f,PI/2);
            Line(x,0,x,v,0xffdc8b,.61f*strength,1.15f);
            Glint(x,v,14,Gold,strength);
        }
        P(72,256,y,size,White,window*(1-lit*.81f));
        P(155,256,y,size,White,window*lit);
        P(75,256,y,size*1.15f,White,window*(.38f+.62f*lit));
        float halo=Window(.504f,.648f,.884f,1.05f);
        Put(89,256,y-9,140,131.25f,White,halo);
        for(int j=0;j<2;j++)for(int side=-1;side<=1;side+=2){
            int n=j*2+(side==1?1:0);
            float key=Step(.085f+n*.047f,.23f+n*.047f,f);
            float appear=Step(.07f+n*.049f,.166f+n*.049f,f);
            float t=(j==0?.79f:-.61f)*(.57f+.43f*sweep);
            t=Mix(t,.77f-j*1.42f+.034f*Sin(f*14+j),back);
            if(side<0)t=PI-t;
            float r=Mix(92-48*key+15*S(.339f,.434f),43,back);
            float h=Mix(27+27*key,56,back);
            float x=256+Cos(t)*r,v=y+Sin(t)*r;
            float power=window*Sin(PI*key);
            Line(x,v,256+Cos(t)*25,y+Sin(t)*25,Pale,power,.9f);
            P(60,x,v,72,Gold,(pulse+.36f)*window*appear);
            float weight=appear*Mix(1,wingOpacity,back);
            Sword(4,x,v,h,t,weight,side<0);
            Glint(x,v,16+8*pulse,Gold,weight);
            Glint(x+h*Cos(t),v+h*Sin(t),24,Pale,pulse);
        }
        Glint(256,y,24+34*pulse,Gold,lit*window);
        for(int i=0;i<24;i++){
            float q=(f*1.07f+Seed(i+310))%1;
            float x=256+(i%2*2-1)*(64+Seed(i)*149+12*Sin(f*13+i));
            P(79,x,218*q,8+12*Seed(i+187),White,Sin(PI*q)*Window(.235f,.4f,.73f,.9f),.91f*Sin(i+q*9));
        }
    }
    private void Concord(){
        // The eight sparks are baked into the approved 48 frames. Dual
        // sword trails deliver the two colours to four seats before the
        // sparks travel. The crown, not a second circle, releases the light.
        float a=Window(.025f,.147f,.649f,.782f);
        float align=S(.086f,.294f),retreat=S(.573f,.78f);
        float clock=Math.Clamp((f-.139f)/.548f,0,1);
        int key=(int)(clock*47+.5f);
        float y=Mix(70,90+2*Sin(f*10),retreat);
        const float w=133.33333f;
        const float radius=w*21/64;
        float appear=S(.038f,.143f);
        float pulse=Bell(.529f,.057f);
        for(int side=-1;side<=1;side+=2){
            int tone=side<0?0xffbf56:0xc386ff;
            bool first=(side<0)==(art==5);
            float lag=first?0:.032f;
            float start=S(.037f+lag,.212f+lag);
            float x=256+side*(126-35*start+7*align-25*retreat);
            float sx=256+side*(169-22*align);
            float sy=70-12*align+5*Sin(f*7+side);
            P(60,sx,sy,103,tone,a*.67f);
            P(side<0?39:63,sx,sy,39,side<0?White:0xd9adff,a,side<0?0:-.5f+.62f*align);
            for(int i=0;i<8;i++){
                float b=i*PI/4+f*.95f*side;
                P(78,sx+Cos(b)*24,sy+Sin(b)*24,5,tone,.87f*a,b+PI/2);
            }
            float gy=168-21*start+3*Sin(PI*4*f+side)-30*retreat;
            float theta=-PI/2+side*(.26f*(1-start)-.12f+.39f*retreat);
            float span=68-25*retreat;
            Vector2 tip=new(x+span*Cos(theta),gy+span*Sin(theta));
            float power=Window(.095f+lag,.153f+lag,.241f+lag,.322f+lag);
            for(int branch=-1;branch<=1;branch+=2){
                float feed=S(.088f+lag,.213f+lag+.021f*branch);
                float echo=S(.493f,.607f);
                float charge=Window(.475f,.527f,.559f,.644f);
                float ax=256+side*radius*.7071f;
                float ay=y+branch*radius*.7071f;
                Vector2 origin=branch<0?tip:new Vector2(x,gy);
                Vector2 prev=origin;
                float light=power+.52f*charge;
                if(light<.004f)continue;
                for(int i=1;i<=16;i++){
                    float k=feed*i/16f;
                    var point=new Vector2(Mix(origin.X,ax,k),Mix(origin.Y,ay,k)+branch*12*Sin(PI*k));
                    float back=1-echo;
                    float intensity=.48f*power+.38f*charge+charge*Max(0,1-Abs(back-k)*5);
                    Line(prev.X,prev.Y,point.X,point.Y,tone,intensity,1.24f);
                    if(i==16)Glint(point.X,point.Y,18,tone,light);
                    prev=point;
                }
            }
            float weapon=a*(1-retreat);
            Sword(side<0?5:6,x,gy,span,theta,weapon,side>0);
            Glint(x,gy,13+19*pulse,tone,weapon);
            Glint(tip.X,tip.Y,14+12*pulse,tone,(power+pulse)*weapon);
        }
        P(60,256,y,162,Gold,.24f*appear);
        Put(89+key,256,y,w,w*.9375f,White,appear);
        P(60,256,y-radius,45,Gold,.64f*pulse);
        Glint(256,y-radius,17,Pale,.72f*pulse);
        for(int j=0;j<12;j++){
            float t=S(.515f,.664f),u=(j%2*2-1)*(13+Seed(j)*55)*t;
            P(78,256+u,y-radius+17*t*Seed(j+34)-14*Sin(t*PI),4+5*Seed(j+78),
                j%2==0?Gold:Violet,Sin(PI*t),u*.031f);
        }
    }
    private void Smiths(){
        // Two swords approach the broken edge. Their tips stay locked on
        // the fracture at the instant of welding, then the new blade draws up.
        float u=S(.115f,.385f),a=Window(.041f,.166f,.503f,.626f);
        float join=S(.33f,.516f),fuse=S(.475f,.558f),lift=S(.539f,.716f);
        float relic=Mix(185,155,S(.09f,.325f)),edge=relic-58;
        P(60,256,121,173,Mint,.42f*a);
        for(int side=-1;side<=1;side+=2){
            int i=side<0?5:6;
            float x=256+side*Mix(198,113,u),y=130+10*Sin(f*9);
            P(60,x,y,187,Tints[i],a*.57f);
            if(!hide)P(30+i,x,y,128/AscentCanvas.Unit,White,a,0,side>0);
            // The socket is measured on the naked wrist in actor cells
            // 35 / 36. Keep the hilt under the thumb through contact.
            int j=i-5;
            const float U=AscentCanvas.Unit;
            float hand=(Round(x*U)-side*47)/U,hy=(Round(y*U)-8)/U;
            float dx=256-hand,dy=edge-hy;
            float ray=Mix(-PI/2-side*.32f,Atan2(dy,dx),join);
            float reach=Mix(67,Sqrt(dx*dx+dy*dy),join);
            float grip=hand+7*Cos(ray),gy=hy+7*Sin(ray);
            float hold=a*(1-S(.483f,.544f));
            float turn=(ray+PI/2)*.36f;
            if(!hide)P(156+j,hand,hy,18/U,White,a,0,side>0);
            Sword(i,grip,gy,reach-7,ray,hold,side>0);
            // A wound haft runs through the open slot between thumb and
            // fingers. The front plate covers its two edges at all angles.
            if(!hide){
                Bar(hand,hy,19,4.4f,0x140e26,hold,ray);
                Bar(hand,hy,18,2.8f,j==0?0x823945:0x553275,hold,ray);
                for(int b=-2;b<=2;b++)
                    Bar(hand+3*b*Cos(ray),hy+3*b*Sin(ray),1.2f,3.2f,j==0?0xffd786:0xc399fd,hold,ray);
                P(158+j,hand,hy,18/U,White,a,turn,side>0);
            }
            if(fuse>0){
                float trail=Sin(PI*fuse)*a;
                float vx=Mix(grip,256,fuse),vy=Mix(gy,edge,fuse);
                Line(grip,gy,256,edge,Tints[i],trail*.71f,1.7f);
                Glint(vx,vy,18,Tints[i],trail);
            }
        }
        float iron=Window(.054f,.166f,.495f,.567f);
        P(60,256,relic-19,108,0xebc17c,.8f*iron);
        Relic(0,256,relic,58,-PI/2,iron);
        Glint(256,edge,7+12*join,Mint,iron*Window(.24f,.437f,.542f,.602f));
        for(int i=0;i<22;i++){
            float angle=TauF*Seed(i+140),t=S(.42f+.078f*Seed(i+72),.624f);
            float r=53*Seed(i+19)*t;
            Bar(256+r*Cos(angle),edge+r*Sin(angle),1+9*t,1,i%2==0?Gold:Violet,
                t>0?Sin(PI*t):0,angle);
        }
        float flash=Bell(.542f,.027f);
        Put(61,256,edge,360,34,Pale,flash);
        float rays=Window(.446f,.542f,.611f,.71f);
        for(int i=0;i<6;i++){
            float angle=i*PI/3+PI/6;
            float travel=S(.488f,.642f);
            float rad=12+97*travel;
            int tint=i%2==0?Violet:Gold;
            float px=256+Cos(angle)*rad,v=106+Sin(angle)*rad*.81f;
            Glint(px,v,15,tint,rays);
            P(78,px,v,16+19*travel,Mint,rays,angle+PI/2);
            for(int k=0;k<5;k++){
                float phi=angle-.056f*k;
                float j=rad-4*k;
                Line(256+Cos(phi)*j,106+Sin(phi)*j*.81f,256+Cos(phi+.056f)*(j+4),106+Sin(phi+.056f)*(j+4)*.81f,
                    k%2==0?Mint:tint,rays*(1-.15f*k),1.25f);
            }
        }
        P(153,256,104,131+40*join,White,rays*.94f,1.16f-join);
        float shrink=S(.63f,.686f);
        float bloom=Window(.519f,.568f,.637f,.684f);
        P(60,256,105,182,Mint,bloom*.75f);
        Sword(7,256,156+7*lift,61+51*S(.519f,.595f)-69*shrink,-PI/2,bloom);
        Glint(256,103,40,Pale,Bell(.551f,.042f));
    }
    private static readonly int[] Ingredients={10,2,9,8,5,7,6,3,4,1};
    private static readonly int[] Sparks={0,0x7bffd1,0xa598ff,0xffabef,0xff879b,0xc6f56f,
        0x8ae3ff,0xff8643,0xebbe73,0xff82da,0xffbf80};
    // Constant-distance wake along a Catmull-Rom guide. A detached
    // cinematic never summons a real minion, consumes a slot or emits hits.
    private static readonly Vector2[] Guide={
        new(-144,244),new(-48,204),new(53,158),new(144,178),
        new(247,211),new(363,195),new(449,143),new(438,76),
        new(353,38),new(253,49),new(151,35),new(69,86),
        new(91,155),new(151,159),new(184,119),new(236,94),new(300,83)
    };
    private static readonly Vector2[] Route=Trace();
    private static Vector2[] Trace(){
        var result=new List<Vector2>(1300){Guide[1]};
        Vector2 last=Guide[1];
        float spare=0;
        for(int i=1;i<Guide.Length-2;i++)for(int j=1;j<=48;j++){
            Vector2 p=Vector2.CatmullRom(Guide[i-1],Guide[i],Guide[i+1],Guide[i+2],j/48f);
            float d=Vector2.Distance(last,p);
            while(d+spare>=1){
                last=Vector2.Lerp(last,p,(1-spare)/d);
                result.Add(last);
                d=Vector2.Distance(last,p);
                spare=0;
            }
            spare+=d;
            last=p;
        }
        return result.ToArray();
    }
    private static Vector2 Along(float n){
        n=Math.Clamp(n,0,Route.Length-1);
        int k=(int)n;
        return Vector2.Lerp(Route[k],Route[Math.Min(k+1,Route.Length-1)],n-k);
    }
    private void Dragon(){
        if(f<.068f||f>.69f)return;
        int end=Route.Length-1;
        const int joints=19;
        const float gap=17.4f;
        float head=(f-.068f)/.421f*end;
        // Base links are behind the plates even as the tail curls back.
        for(int layer=0;layer<2;layer++)for(int i=joints;i>=0;i--){
            float z=head-gap*i;
            if(z<2||z>=end+83)continue;
            float a=Step(1,72,z)*(1-Step(end-8,end+83,z));
            float dist=Min(z,end);
            Vector2 v=Along(dist),d=Along(dist+8)-Along(dist-8);
            float angle=Atan2(d.Y,d.X);
            if(layer==0){
                if(i==0)continue;
                Vector2 b=Along(dist+gap);
                Line(v.X,v.Y,b.X,b.Y,0x100d31,a,11);
                Line(v.X,v.Y,b.X,b.Y,0x3f6ca8,a,7);
                Line(v.X,v.Y,b.X,b.Y,0x83fff0,.92f*a,2);
                if(i%3==0)P(60,v.X,v.Y,49,0x63caff,a*.37f);
                continue;
            }
            int tile=(i==0?0:i==joints?8:4)+(((int)(f*510/7)+i)&3);
            // Dissolve each scale into a point of light at the jaw.
            float dust=Step(end-32,end+31,z);
            float scale=1-.24f*(1-a)-.42f*dust;
            if(dust>0){
                float u=Mix(v.X,256,dust),w=Mix(v.Y,94,dust);
                Glint(u,w,9+9*dust,i%2==0?Pale:hue,Sin(PI*dust)*.96f);
            }
            P(tile<9?50+tile:30+tile-9,v.X,v.Y,64/AscentCanvas.Unit*scale,White,a*(1-dust),
                angle);
            if(i==0){
                float t=Window(.46f,.486f,.50f,.53f);
                Line(v.X+16*Cos(angle),v.Y+16*Sin(angle),256,94,hue,t,3f);
                Glint(v.X+16*Cos(angle),v.Y+16*Sin(angle),16,Pale,t);
            }
        }
    }
    // Ten swords fold in from two open arcs. Negative space at six
    // o'clock is reserved for the wearer all the way through the forge.
    private void Firmament(){
        const float y0=113,forge=94;
        float entry=Window(.035f,.158f,.327f,.489f);
        float spin=S(.08f,.462f);
        float focus=Window(.227f,.441f,.607f,.766f);
        Bar(256,143,522,290,0x040518,.52f*focus);
        for(int j=0;j<44;j++){
            float t=(Seed(j+441)+f*(.91f+Seed(j+395)*.95f))%1;
            float x=Seed(j+614)*610-96*t,y=-20+244*t;
            float s=(1+Seed(j)*3)*Sin(t*PI);
            Put(59,x,y,13*s,14,t>0.5f?0xd1aaff:0x83e9ff,entry*.83f*Sin(t*PI),-1.22f);
        }
        P(60,256,y0,290,0x554fef,.64f*entry);
        Put(152,256,y0,352,134,0x9bf2ff,entry*.78f);
        Dragon();
        for(int j=0;j<10;j++){
            int i=Ingredients[j],tone=Sparks[i],side=(j&1)*2-1;
            int order=j/2;
            float intro=S(.042f+order*.015f,.129f+order*.015f);
            float join=S(.279f+j*.013f,.373f+j*.013f);
            float angle=1.132f-order*.566f+.09f*Sin(f*10+.41f*order);
            float ux=side*151*Cos(angle),vy=54*Sin(angle);
            float r=(1-join)*(1+.42f*(1-intro));
            float x=256+ux*r+side*Sin(PI*join)*17;
            float y=Mix(y0+vy*r,forge,join)-Sin(PI*join)*31;
            float bright=intro*(1-Step(.55f,.95f,join));
            float pitch=angle-.35f*(1-intro)-.82f*join;
            float size=(i==10?30:i==1?47:40)*(1-.52f*join);
            float power=entry*(1-join);
            float bead=Bell(.373f+j*.013f,.032f);
            if(bead>0){
                Line(x,y,256,forge,tone,bead,1.55f);
                Glint(256,forge,10+bead*9,tone,bead);
            }
            if(power>0){
                float th=side<0?PI-angle:angle;
                Arc(256,y0,151,th-.236f,.472f,tone,power,.92f,.358f);
                Glint(256+Cos(th-.236f)*151,y0+Sin(th-.236f)*54,10,tone,power);
            }
            P(60,x,y,57,tone,.63f*bright);
            if(join>0&&join<1){
                float u=x,v=y,trail=Sin(PI*join);
                for(int k=1;k<=12;k++){
                    float t=join*(1-k/14f);
                    float bx=256+ux*(1-t)+side*Sin(PI*t)*17;
                    float by=Mix(y0+vy*(1-t),forge,t)-Sin(PI*t)*31;
                    Line(u,v,bx,by,tone,trail*(1-k/14f),1.85f);
                    if(k%4==1)Glint(bx,by,7,tone,trail);
                    u=bx;v=by;
                }
                Glint(x,y,15,tone,trail);
            }
            Relic(i,x,y,size,side<0?PI-pitch:pitch,bright,side<0);
        }
        float core=Window(.125f,.273f,.443f,.522f);
        P(153,256,forge,88,0xa5ebff,core*.83f,spin*.81f);
        P(78,256,forge,33,White,core);
        Glint(256,forge,20+23*spin,hue,Bell(.487f,.055f));
        float stamp=Window(.425f,.519f,.58f,.69f);
        P(60,256,70,203,0x8cd9ff,stamp*.62f);
        P(154,256,74,103+27*S(.453f,.576f),White,stamp*.82f,.53f*(1-S(.492f,.579f)));
        // The gem stays fixed. Grow upward one actual sword row at a time.
        // A reverse sweep draws the blade back into six moving spark paths.
        float forgeIn=S(.456f,.535f),transfer=S(.595f,.669f);
        int row=(int)Round(127-57*forgeIn*(1-transfer));
        float final=Window(.45f,.482f,.645f,.678f);
        Put(148,256,forge,256/AscentCanvas.Unit,256/AscentCanvas.Unit,White,final,0,row,128);
        float point=forge+(row-128)/AscentCanvas.Unit;
        Glint(256,point,21,Pale,final*(1-stamp*.62f));
        Glint(256,forge,12,Pale,final*.65f);
        float pulse=Bell(.528f,.023f);
        Put(61,256,forge,430,33,White,pulse*.92f);
        // Route light down both sides, leaving the crest and chest readable.
        for(int side=-1;side<2;side+=2){
            float lastX=256,lastY=forge;
            float surge=Window(.44f,.474f,.604f,.679f);
            for(int j=1;j<=26&&surge>0;j++){
                float t=j/26f,dx=Sin(t*PI)*(42+7*Sin(4*PI*t+f*16));
                float x=256+side*dx,y=forge+104*t;
                float flow=(f-.435f)*10.6f-t;
                float a=surge*Step(0,.25f,flow);
                Line(lastX,lastY,x,y,side<0?0x89fff6:0xad9dff,.63f*a,1.2f);
                if(flow>0&&flow<1.15f&&j%3==0)
                    Glint(x,y,10,hue,a*(.45f+.48f*Cos(flow*TauF)));
                lastX=x;lastY=y;
            }
        }
        for(int i=0;i<6;i++){
            int side=i%2*2-1,j=i/2;
            float pop=S(.587f+.014f*j,.734f+.014f*j);
            float a=Window(.573f+.014f*j,.63f+.012f*j,.745f,.806f)*wingOpacity;
            float end=.84f-j*.82f;
            float r=12+85*Sin(pop*PI)+31*pop;
            float open=S(.669f,.802f);
            float wing=Mix(1.47f,end,open)+.034f*Sin(f*14+j);
            float th=Mix(end-.48f,wing,Step(.61f,1,pop));
            float u=256+side*Cos(th)*r,v=forge+Sin(th)*r+
                pop*(10*(1-open)+2*Sin(f*10));
            int c=Sparks[Ingredients[i]];
            Glint(u,v,19,c,a);
            for(int k=0;k<6;k++){
                float b=th-.04f*k*(1-pop);
                P(78,256+side*Cos(b)*(r-3*k),forge+Sin(b)*(r-3*k),
                    11-k,White,a*(1-.14f*k),side*b+PI/2);
            }
        }
        // Expanding parallax streaks are peripheral, keeping the visor clear.
        float canopy=Window(.642f,.761f,.81f,.922f);
        for(int i=0;i<18;i++){
            float r=PI*2*i/18;
            float x=256+182*Cos(r),y=111+90*Sin(r);
            float angle=Atan2(y-110,x-256);
            Put(59,x,y,100,36,i%2==0?0x5ff5ff:0xb690ff,.47f*canopy,angle+PI);
            Glint(x,y,18,i%3==0?Pale:hue,canopy*.73f);
        }
        float expansion=Window(.516f,.586f,.76f,.855f);
        for(int j=0;j<72;j++){
            float phase=(Seed(j+211)+3.1f*f)%1;
            float theta=TauF*Seed(j+719),d=58+231*phase*phase;
            float b=Sin(phase*PI)*expansion*Step(-218,-190,-(113+Sin(theta)*d*.59f));
            float x=256+Cos(theta)*d,y=113+Sin(theta)*d*.59f;
            Put(59,x,y,6+phase*49,6+Seed(j)*10,j%2==0?Pale:0x95eaff,b*.78f,Atan2(-.59f*Sin(theta),-Cos(theta)));
        }
    }
}
