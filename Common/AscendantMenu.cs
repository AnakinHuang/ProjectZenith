using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Diagnostics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using ReLogic.Graphics;
using Terraria.ModLoader;
using static System.MathF;

namespace ProjectZenith.Common;

// MenuLoader owns selection, buttons, UI scale, music and persistence. The
// gallery has its own clock and never looks up a player, NPC or world state.
[Autoload(Side=ModSide.Client)]
public sealed class AscendantMenu : ModMenu {
    public override string DisplayName => "Project Zenith · 天顶计划";
    private readonly TitleScene scene=new();
    private long start;
    public override void OnSelected()=>start=Stopwatch.GetTimestamp();
    public override void OnDeselected()=>start=0;
    public override bool PreDrawLogo(SpriteBatch batch,ref Vector2 logoPosition,ref float logoRotation,
        ref float logoScale,ref Color drawColor){
        if(start==0)OnSelected();
        double secs=(Stopwatch.GetTimestamp()-start)/(double)Stopwatch.Frequency;
        scene.Paint(batch,Main.screenWidth,Main.screenHeight,secs,Main.menuMode==0,logoPosition.Y);
        return false;
    }
    public override void Unload()=>scene.Clear();
}

internal readonly record struct TitleCue(int Rank,int Face,int Form,bool Released,int Phase,int Cycle){
    internal const int FormLength=120,Stage=5*FormLength,Loop=Stage*7;
    internal static TitleCue At(long ticks){
        int frame=(int)(ticks%Loop);
        int rank=7-frame/Stage,phase=frame%Stage;
        // Alternate the two branch looks between complete visits. The
        // Keeper's VIII and VII share the first five-form player pass.
        bool alternate=(ticks/Loop&1)!=0;
        int face=Ascension.Art(rank,alternate,!alternate);
        return new(rank,face,1+phase/FormLength,rank==7&&phase<Stage/2,phase,frame);
    }
}

internal sealed partial class TitleScene {
    private readonly CelestialRig guardian=new();
    private Texture2D sheet,dragon,sky,charts,sparks,sigils,lights;
    private Texture2D steel;
    private SpriteBatch b;
    private int width,height;
    private float t,s;
    private uint tick;
    private TitleCue cue;
    private const float Pi2=2*PI;
    private static readonly Color[] Light=[Color.White,new(255,165,82),new(68,255,208),
        new(248,122,255),new(108,204,255),new(255,94,128)];
    private static Texture2D Load(string key)=>ModContent.Request<Texture2D>(
        "ProjectZenith/"+key,AssetRequestMode.ImmediateLoad).Value;
    internal void Clear(){b=null;solvent=sheet=dragon=sky=charts=sparks=sigils=lights=null;solarSeal=nebulaSeal=starsSeal=redSeal=redMist=details=steel=glints=null;}
    private static Color Add(Color c,float a)=>new Color(c.R/255f*a,c.G/255f*a,c.B/255f*a,0f);
    private static Vector2 Polar(float a,float len)=>new(Cos(a)*len,Sin(a)*len);
    private static Vector2 RoundPoint(Vector2 pos)=>new(Round(pos.X),Round(pos.Y));
    private static float Frac(float n)=>n-Floor(n);
    private static float Noise(int index){
        uint u=unchecked((uint)(index+31)*0x9e3779b9u);
        u=unchecked((u^(u>>16))*0x85ebca6bu);
        return ((u^(u>>13))&65535)/65535f;
    }
    private void Haze(Vector2 p,float w,float h,Color color,float a){
        if(a<=.003f)return;
        b.Draw(sheet,p,new Rectangle(1280,1050,128,128),Add(color,a),0,new Vector2(64),new Vector2(w,h)/128,SpriteEffects.None,0);
    }
    private void Stroke(Vector2 p,Vector2 end,float thickness,Color ink){
        Vector2 line=end-p;
        b.Draw(sheet,p,new Rectangle(1344,1114,1,1),ink,Atan2(line.Y,line.X),new Vector2(0,.5f),
            new Vector2(line.Length(),Max(1,thickness)),SpriteEffects.None,0);
    }
    private void Star(Vector2 p,float len,Color color,float a,float turn=0){
        if(a<.02f)return;
        Vector2 d=Polar(turn,len);
        Vector2 q=new(-d.Y*.67f,d.X*.67f);
        Haze(p,len*5,len*5,color,a*.40f);
        Stroke(p-d,p+d,len*.13f,Add(color,a*.78f));
        Stroke(p-q,p+q,len*.13f,Add(color,a*.78f));
        Stroke(p-d*.32f,p+d*.32f,len*.21f,Add(Color.White,a));
    }

    internal void Paint(SpriteBatch batch,int w,int h,double elapsed,bool main,float anchorY){
        if(w<=0||h<=0)return;
        if(sheet==null){
            sky=Load("Remnant/Sanctum/Veil");charts=Load("Remnant/Sanctum/Chart");
            sparks=Load("Remnant/Sanctum/Sparks");dragon=Load("Art/ZenithDragon");
            lights=Load("Art/ArmorLights");sigils=Load("Art/Sigils");
            solvent=Solvent();
            solventFrame=VisibleFrame(solvent);
            sheet=Load("Art/TitleCompany");
        }
        b=batch;width=w;height=h;
        long ticks=(long)(elapsed*60);
        tick=(uint)ticks;t=(float)(elapsed%10080);cue=TitleCue.At(ticks);
        float mid=w*.5f,split=Min(.290f*w,.56f*h);
        // Reserve the centre for tML, even in a small 4:3 window.
        float inner=split-Min(174,mid*.32f)-5,outer=mid-split-8;
        s=Max(.50f,Min(h/358f,Min(outer/99f,inner/98f)));
        Stars();
        if(main){
            float y=h*.525f+Min(34,h*.027f);
            float phase=cue.Phase/(float)TitleCue.Stage;
            float breath=Sin(2*Pi2*phase)+.29f*Sin(6*Pi2*phase);
            float drive=.5f+.5f*Cos(5*Pi2*phase);
            Vector2 left=new(mid-split,y+(5.0f*breath-2.6f*drive)*s);
            Vector2 right=new(mid+split,y+height*.046f+3.8f*s*Sin(2*Pi2*phase-.7f));
            Color light=Light[cue.Form];
            float flare=1-Ceremony.Step(0,17,cue.Phase%TitleCue.FormLength);
            float shift=Max(1-Ceremony.Step(0,22,cue.Phase),Ceremony.Step(580,600,cue.Phase));
            Haze(left,288*s,350*s,light,.12f+.04f*drive);
            Haze(right,224*s,266*s,RiteArt.Hue(cue.Rank),.15f);
            Wind(left,light,drive);
            Climb(left,light,drive);
            Passage(right);
            Memory(right.X,anchorY);
            Haze(left,158*s,280*s,light,flare*.23f);
            if(shift>0){
                Haze(left,47*s,424*s,new Color(150,231,255),.20f*shift);
                Haze(right,47*s,424*s,new Color(255,210,127),.20f*shift);
            }
        }
        Header(anchorY,main);
        b=null;
    }

    // Each memory has two beats. The first change also hands VIII's
    // gilded sword to VII, without resetting the player's five-form clock.
    internal const int Beat=TitleCue.Stage/2;
    internal static string Verse(TitleCue mark,bool cn){
        int ix=mark.Cycle/Beat;
        return ix switch {
            0=>cn?"我在旅途尽头等你。":"I waited at journey’s end.",
            1=>cn?"还记得替你挡刀的我吗？":"Remember who took the blow?",
            2=>cn?"那一战，你守左边。":"You held the left flank.",
            3=>cn?"右边，就交给了我。":"You trusted me with the right.",
            4 when mark.Face==6=>cn?"那晚，我只见到半轮月亮。":"I saw only half the moon.",
            4=>cn?"那天，我只见到半轮太阳。":"I saw only half the sun.",
            5=>cn?"另一半，映在你的剑上。":"Your blade held the other half.",
            6=>cn?"盾上有三道裂痕。":"Three cracks in my shield.",
            7=>cn?"每一道，都替你挨了一剑。":"Three blows you never felt.",
            8=>cn?"长夜里，我听见剑鸣。":"A blade rang out in the dark.",
            9=>cn?"这回，是你挡在我身前。":"This time, you shielded me.",
            10 when mark.Face==2=>cn?"那场雨，是绯红色的。":"The rain fell crimson.",
            10=>cn?"那场雨，是深紫色的。":"The rain fell violet.",
            11=>cn?"落在掌心，还是一样凉。":"Just as cold on my palm.",
            12=>cn?"你第一次握住铜短剑时，":"When you first held a copper blade,",
            _=>cn?"我就已经站在你身后了。":"I was already at your back."
        };
    }
    internal static (float opacity,float rise) Drift(int age){
        float enter=Ceremony.Step(0,46,age),leave=Ceremony.Step(Beat-52,Beat-1,age);
        return (enter*(1-leave),10*(1-enter)-10*leave+3.5f-7f*age/Beat);
    }
    private void Memory(float x,float anchorY){
        (float a,float dy)=Drift(cue.Phase%Beat);
        if(a<.004f)return;
        bool cn=JourneyText.CN;
        string words=Verse(cue,cn);
        float pad=Min(width-x-14,x-width*.5f-32);
        float k=Min(Math.Clamp(height/720f,.72f,1.84f),2*pad/FontAssets.MouseText.Value.MeasureString(words).X);
        if(k<=0)return;
        float headerBottom=Min(anchorY+.015f*height,height*.158f)+57*LogoScale;
        float y=Max(height*.298f,headerBottom+20*k);
        var pt=RoundPoint(new Vector2(x,y+dy*k));
        var ornament=RoundPoint(new Vector2(x,y+Min(24*k,height*.034f)));
        Color gold=new(245,192,116),ice=new(133,235,247);
        Haze(pt,276*k,65*k,new Color(82,96,186),.16f*a);
        for(int side=-1;side<=1;side+=2){
            Vector2 d=new(side*k,0);
            float reach=Min(69,pad/k)*(.50f+.50f*a);
            Stroke(ornament+d*7,ornament+d*reach,1.2f*k,Add(gold,.65f*a));
            Stroke(ornament+d*7,ornament+d*18,k,Add(ice,.66f*a));
            Star(ornament+d*reach,2.75f*k,gold,.84f*a);
        }
        Star(ornament,6.5f*k,ice,a*(.91f+.09f*Sin(2.6f*t)),MathHelper.PiOver2);
        VerseInk(b,words,pt,k,a);
    }
    internal static void VerseInk(SpriteBatch batch,string words,Vector2 pt,float k,float alpha){
        var font=FontAssets.MouseText.Value;
        Vector2 center=font.MeasureString(words)*.5f;
        // MouseText's baseline includes the descender and accent clearance.
        pt.Y+=k*(JourneyText.CN?5f:3f);
        void Ink(float offset,Color ink)=>batch.DrawString(font,words,pt+Vector2.UnitY*offset,ink*alpha,
            0,center,k,SpriteEffects.None,0);
        Ink(2*k,new Color(6,6,30));
        Ink(0,new Color(255,232,182));
    }
    private float LogoScale=>Min(Min(width/420f,height/365f),Math.Clamp(Round(height/462f*2)*.5f,1.45f,2.25f));

    private void Layer(Texture2D tile,float x,float y,Color tint,int edge){
        int sx=(int)Round(x)%edge,sy=(int)Round(y)%edge;
        if(sx>0)sx-=edge;if(sy>0)sy-=edge;
        for(int j=sy;j<height;j+=edge)
            for(int i=sx;i<width;i+=edge)b.Draw(tile,new Rectangle(i,j,edge,edge),null,tint);
    }
    private void Stars(){
        // Same four passes as the moving sky outside the arena, anchored
        // to the viewport so changing the window size keeps the centre.
        int side=512*Math.Clamp((height+270)/570,1,3);
        float x=width*.5f,y=height*.5f,px=side/512f;
        float shine=.5f+.5f*Cos(t*17*Pi2/60);
        Layer(sky,x+6*t*px,y-3*t*px,Color.White,side);
        Layer(charts,x-1.5f*t*px,y,Color.White*(.88f+.1f*Sin(t*Pi2/6)),side);
        Layer(sparks,x+10*t*px,y-7.5f*t*px,new Color(189,229,255)*(.12f+.49f*shine),side);
        Layer(sparks,x-(177+5*t)*px,y+(129-10*t)*px,new Color(239,198,255)*(.42f-.32f*shine),side);
        for(int j=0;j<18;j++){
            float f=Frac(t*(.075f+.07f*Noise(j+1))+Noise(j+21));
            float reach=width*(.17f+.32f*Noise(64+j));
            Vector2 p=new(x+(j%2==0?1:-1)*reach,height*(.04f+.9f*Noise(j+43)+.038f*f));
            Star(p,Max(3,height*.008f)*(1.28f-Abs(f-.5f)),j%3==0?new Color(255,222,160):new Color(131,236,255),Pow(Sin(f*PI),6)*.67f);
        }
    }

    // A single lookup per theme. The calendar, recipes and combat art are
    // independent of whether the optional item is available on this client.
    private Texture2D solvent;
    private Rectangle solventFrame;
    // Crop the optional item once. Fully transparent resource packs fall
    // back to the same solvent that is in the Workshop wordmark.
    private static Rectangle VisibleFrame(Texture2D texture){
        if(texture==null)return default;
        int w=texture.Width,h=texture.Height,left=w,right=-1,top=h,bottom=-1;
        var pixels=new Color[w*h];
        texture.GetData(pixels);
        for(int i=0;i<pixels.Length;i++){
            if(pixels[i].A<16)continue;
            int x=i%w,y=i/w;
            left=Math.Min(left,x);top=Math.Min(top,y);
            right=Math.Max(right,x);bottom=Math.Max(bottom,y);
        }
        return left<=right?new Rectangle(left,top,right-left+1,bottom-top+1):default;
    }
    internal static bool FindSolvent(out ModItem item)=>
        ModContent.TryFind<ModItem>("CalamityMod","MeldBlob",out item);
    private static Texture2D Solvent(){
        if(Main.dedServ||!FindSolvent(out var item))return null;
        Main.instance.LoadItem(item.Type);
        return TextureAssets.Item[item.Type].Value;
    }
    // Unpadded cells from WorkshopTitle in ArmorForm order (Solar to Empyrean).
    private static readonly Rectangle[] Materials=[
        new(900,1270,60,60),new(964,1270,50,55),new(1028,1270,35,55),
        new(1092,1270,55,55),new(1156,1270,50,46)
    ];
    internal static (Rectangle source,bool live,float size,float offset,float opacity) Material(
        TitleCue mark,Rectangle optional){
        bool live=mark.Form==(int)ArmorForm.Empyrean&&optional.Width>0&&optional.Height>0;
        Rectangle r=live?optional:Materials[mark.Form-1];
        // The original logo has a 50 x 46 solvent centred between its two
        // words. Uniform scaling preserves the narrow nebula silhouette.
        float size=Min(50f/r.Width,46f/r.Height);
        // Only the current form can appear, including on the exact change
        // tick. The outgoing and incoming halves share the form's clock.
        int age=mark.Phase%TitleCue.FormLength;
        const int roll=10;
        float slide=1-Ceremony.Step(0,roll,age)-Ceremony.Step(TitleCue.FormLength-1-roll,TitleCue.FormLength-1,age);
        return (r,live,size,5*slide,1-.58f*Abs(slide));
    }

    private void Header(float anchorY,bool main){
        float z=LogoScale;
        if(!main)z=Min(z,1.5f);
        Vector2 p=RoundPoint(new(width*.5f,Min(anchorY+.015f*height,height*.158f)-4+2*Sin(t*1.5f)));
        float pulse=.5f+.5f*Sin(2*t);
        Color cool=new(131,229,229),warm=new(227,201,137);
        Haze(p,420*z,137*z,new Color(103,102,217),.14f);
        var (r,live,size,offset,opacity)=Material(cue,solventFrame);
        Vector2 jewel=RoundPoint(p+Vector2.UnitY*(offset*z));
        bool meld=cue.Form==(int)ArmorForm.Empyrean;
        Color glow=meld?new Color(202,119,254):Light[cue.Form];
        Haze(jewel,76*z,76*z,glow,.33f+.14f*pulse);
        var word=new Rectangle(900,1050,264,80);
        b.Draw(sheet,p+Vector2.UnitY*z*2,word,new Color(5,6,22),0,new Vector2(132,40),z,SpriteEffects.None,0);
        b.Draw(sheet,p,word,Color.White,0,new Vector2(132,40),z,SpriteEffects.None,0);
        var art=live?solvent:sheet;
        Vector2 origin=new(r.Width*.5f,r.Height*.5f);
        b.Draw(art,jewel+Vector2.UnitY*(z*2),r,new Color(5,6,22)*opacity,0,origin,size*z,SpriteEffects.None,0);
        b.Draw(art,jewel,r,Color.White*opacity,0,origin,size*z,SpriteEffects.None,0);
        float shine=425*Frac(t/7.5f)-51;
        for(int i=-5;i<=5;i++){
            int x=(int)shine+i*4;
            if(x<0||x>260)continue;
            b.Draw(sheet,p,new Rectangle(900+x,1170,4,80),Add(new Color(162,229,255),.32f*(1-Abs(i)/6f)),
                0,new Vector2(132-x,40),z,SpriteEffects.None,0);
        }
        Vector2 line=p+Vector2.UnitY*46*z;
        b.Draw(sheet,line,new Rectangle(900,1140,368,22),Color.White,0,new Vector2(184,11),z,SpriteEffects.None,0);
        for(int j=-1;j<2;j++){
            Vector2 at=line+Vector2.UnitX*(j*171*z);
            Star(at,6*z,j<0?cool:warm,.36f+.23f*Cos(t*1.55f+j*1.8f));
        }
    }
}
