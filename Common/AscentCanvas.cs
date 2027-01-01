using System;
using System.IO;
using System.IO.Compression;
using static System.MathF;
namespace ProjectZenith.Common;

// One playfield pixel per equipment texel. We sample into one managed
// framebuffer, so no game render target, device reset hook or GPU readback
// is required. Each active client uploads at most one small frame per tick.
internal sealed class AscentCanvas
{
    internal const int Width=384, Height=216;
    internal const float Unit=Width/512f;
    internal readonly uint[] Pixels;
    private readonly int stride,rows;
    internal const int HalfShade=256+9*3;
    private readonly Tile[] tiles=new Tile[HalfShade+2];
    private readonly record struct Tile(int Width,int Height,uint[] Pixels);

    // Decode the canonical plates once. Pixels of a source tile are read-only.
    // Cutouts, shadow halves, framebuffers and projection state stay per canvas.
    private static Tile[] source;
    internal static void ResetSource()=>source=null;
    internal static AscentCanvas Open(Func<byte[]> read,int width=Width,int height=Height)
        =>new(source??=Decode(read()),width,height);
    internal AscentCanvas(byte[] data,int width=Width,int height=Height):this(Decode(data),width,height){}
    private static Tile[] Decode(byte[] data){
        var tiles=new Tile[256];
        using var stream=new DeflateStream(new MemoryStream(data,false),CompressionMode.Decompress);
        using var rd=new BinaryReader(stream);
        if(rd.ReadUInt32()!=0x35415a50)throw new InvalidDataException("PZA5");
        for(int i=0;i<256;i++){
            int w=rd.ReadUInt16(),h=rd.ReadUInt16();
            if(w==0||h==0||w>512||h>256)throw new InvalidDataException("Cinematic tile");
            var pixels=new uint[w*h];
            var bytes=System.Runtime.InteropServices.MemoryMarshal.AsBytes(pixels.AsSpan());
            stream.ReadExactly(bytes);
            tiles[i]=new(w,h,pixels);
        }
        return tiles;
    }
    private AscentCanvas(Tile[] plates,int width,int height){
        stride=width;rows=height;
        Pixels=new uint[stride*rows];
        Array.Copy(plates,tiles,plates.Length);
        if(width==2*FieldProjection.Side){
            for(int i=0;i<9;i++){
                // Cut half-plates from the matching costume, never the face.
                // The opposite side uses the same piece with a mirrored UV.
                int key=256+3*i;
                Cut(key,i,54,76,10,16);
                Cut(key+1,i,44,55,14,14);
                Cut(key+2,i,i==0?54:50,i==0?38:i>=7?32:35,14,10);
            }
            // The shadow is offset before contact. Evaluate the same diagonal
            // in lunar coordinates to keep the two cut lines coincident.
            Tile disc=tiles[73];
            var upper=new uint[disc.Pixels.Length];var lower=new uint[disc.Pixels.Length];
            for(int row=0;row<disc.Height;row++)for(int col=0;col<disc.Width;col++){
                float x=((col+.5f)/disc.Width-.5f)*Ceremony.MoonSide+Ceremony.ShadeX;
                float y=((row+.5f)/disc.Height-.5f)*Ceremony.MoonSide+Ceremony.ShadeY;
                int j=row*disc.Width+col;
                (y+Ceremony.MoonSlope*x<0?upper:lower)[j]=disc.Pixels[j];
            }
            tiles[HalfShade]=new(disc.Width,disc.Height,upper);
            tiles[HalfShade+1]=new(disc.Width,disc.Height,lower);
        }
        void Cut(int key,int src,int x,int y,int w,int h){
            var cut=new uint[w*h];var t=tiles[src];
            for(int row=0;row<h;row++)
                Array.Copy(t.Pixels,(y+row)*t.Width+x,cut,row*w,w);
            tiles[key]=new(w,h,cut);
        }
    }

    // All source coordinates use 12 fractional bits. Rotation and mirror
    // are folded into two fixed strides, shared by the game and replay.
    internal readonly record struct Stamp(int Id,int Left,int Right,int Top,int Bottom,
        int U,int V,int DU,int DV,int EU,int EV,int RGB,int Opacity,int First,int Last);
    internal Stamp Project(Glyph g,float unit=Unit,float originX=0,float originY=0){
        int id=g.Id<0?255:g.Id;
        Tile tile=tiles[id];
        float w=g.W*unit,h=g.H*unit;
        float x=g.X*unit+originX,y=g.Y*unit+originY;
        if(id==255){
            w=Max(1.02f,w);h=Max(1.02f,h);
            if(g.Rotation==0){
                // In particular, a single bright horizontal line must stay
                // one row high while moving over an even coordinate.
                w=Max(1,Round(w));h=Max(1,Round(h));
                x=Round(x-w/2)+w/2;y=Round(y-h/2)+h/2;
            }
        }else{
            x=Round(x);y=Round(y);
            w=Max(1,Round(w));h=Max(1,Round(h));
        }
        float c=Cos(g.Rotation),s=Sin(g.Rotation);
        float rx=(Abs(c)*w+Abs(s)*h)*.5f,ry=(Abs(s)*w+Abs(c)*h)*.5f;
        int l=Math.Clamp((int)Floor(x-rx),0,stride),r=Math.Clamp((int)Ceiling(x+rx),0,stride);
        int t=Math.Clamp((int)Floor(y-ry),0,rows),b=Math.Clamp((int)Ceiling(y+ry),0,rows);
        float sx=(g.Flip?-1:1)*tile.Width/w,sy=tile.Height/h;
        static int Q(float a)=>(int)Round(a*4096f);
        float dx=l+.5f-x,dy=t+.5f-y;
        int first=g.Top,last=g.Bottom==128?0:g.Bottom;
        return new(id,l,r,t,b,Q(.5f*tile.Width+(c*dx+s*dy)*sx)-(g.Flip?1:0),
            Q(.5f*tile.Height+(c*dy-s*dx)*sy),Q(c*sx),Q(-s*sy),Q(s*sx),Q(c*sy),
            g.RGB,(int)Round(g.Alpha*255),first,last);
    }

    internal void Clear()=>Array.Fill(Pixels,0xff170c06u);
    internal void Render(in Stamp p){
        if(p.Opacity==0||p.Right<=p.Left||p.Bottom<=p.Top)return;
        Tile tile=tiles[p.Id];
        int end=p.Last==0?tile.Height:Math.Min(tile.Height,p.Last);
        int rr=p.RGB>>16,gg=p.RGB>>8&255,bb=p.RGB&255;
        int u0=p.U,v0=p.V;
        for(int y=p.Top;y<p.Bottom;y++,u0+=p.EU,v0+=p.EV){
            int u=u0,v=v0;
            int stop=y*stride+p.Right;
            for(int n=y*stride+p.Left;n<stop;n++,u+=p.DU,v+=p.DV){
                int i=u>>12,j=v>>12;
                if((uint)i>=(uint)tile.Width||j<p.First||j>=end)continue;
                uint ink=tile.Pixels[j*tile.Width+i];
                if(ink<0x01000000)continue;
                if(p.RGB==0xffffff&&p.Opacity==255&&ink>=0xff000000){Pixels[n]=ink;continue;}
                int a=((int)(ink>>24)*p.Opacity+127)/255;
                uint dst=Pixels[n];
                int inv=255-a;
                int red=(((int)(ink&255)*rr+127)/255*a+(int)(dst&255)*inv+127)/255;
                int green=(((int)(ink>>8&255)*gg+127)/255*a+(int)(dst>>8&255)*inv+127)/255;
                int blue=(((int)(ink>>16&255)*bb+127)/255*a+(int)(dst>>16&255)*inv+127)/255;
                // Source-over in premultiplied RGBA. The opaque cinema stays
                // opaque, while the two local layers leave the world visible.
                int alpha=a+((int)(dst>>24)*inv+127)/255;
                Pixels[n]=(uint)(red|(green<<8)|(blue<<16)|(alpha<<24));
            }
        }
    }
    internal void PaintField(Ceremony scene){
        Array.Clear(Pixels);
        for(int i=0;i<scene.Draws.Count;i++){
            bool front=i>=scene.Front;
            int x0=front ? FieldProjection.Side : 0;
            Stamp p=Project(scene.Draws[i],1,x0+FieldProjection.X,FieldProjection.Y);
            // Restrict wide diagonal stamps to their own half of the texture.
            int skip=Math.Max(0,x0-p.Left);
            p=p with { Left=p.Left+skip,Right=Math.Min(p.Right,x0+FieldProjection.Side),
                U=p.U+skip*p.DU,V=p.V+skip*p.DV };
            Render(p);
        }
    }
    internal void Paint(Ceremony scene){
        Clear();
        foreach(var g in scene.Draws)Render(Project(g));
    }
}
