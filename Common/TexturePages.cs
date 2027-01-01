using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Only our private, packaged pages are disposable. Never dispose an asset
// from tML, a content pack, an equip slot or the native frame cache.
[Autoload(Side=ModSide.Client)]
public sealed class TexturePages : ModSystem {
    private sealed class Page(string key,int look) {
        internal readonly string Key=key;
        internal readonly int Look=look;
        internal Texture2D Owned;
        internal Asset<Texture2D> Managed;
        internal long Last,Requested;
        internal bool Queued;
    }

    private const string Root="Remnant/Sanctum/";
    private static readonly Dictionary<string,Page> pages=new();
    private static readonly Dictionary<(int,string),Page> costume=new();
    // A delayed party wipe may replay an old DrawData snapshot. Associate
    // the page with its retired texture without keeping that texture alive.
    private static readonly ConditionalWeakTable<Texture2D,Page> snapshots=new();
    private static readonly Queue<Page> queue=new();
    private static readonly long[] worn=new long[14];
    private static readonly string[] pose=Names(Root+"Pose",8);
    private static readonly string[] rise=Names(Root+"Arrival/Sheet",10);
    private static readonly string[] fall=Names(Root+"Farewell/Fall",11);
    private static readonly string[] basic=["Faces","Panoply","Celestial","Held"];
    private static readonly string[] wings=["Pinion","Folded"];
    private static readonly bool engineOnly=Environment.GetEnvironmentVariable("PZ_ENGINE_ASSETS")=="1";
    private static Mod owner;
    private static GraphicsDevice device;
    private static long frame;
    private static bool managed;
    private static long switched;
    private static Page pending;
    private static Task<RawPage> worker;
    private static string[] Names(string prefix,int count){
        var names=new string[count];
        for(int i=0;i<count;i++)names[i]=prefix+i;
        return names;
    }

    public override void Load(){
        owner=Mod;
        Main.OnPreDraw+=Pump;
    }

    public override void Unload(){
        Main.OnPreDraw-=Pump;
        // No scheduled work ever calls back into the game thread.
        if(worker!=null){
            try{worker.GetAwaiter().GetResult();}
            catch(Exception e){Mod.Logger.Debug(e);}
        }
        worker=null;pending=null;
        var release=pages.Values.Where(p=>p.Owned!=null).Select(p=>p.Owned).ToArray();
        Main.QueueMainThreadAction(()=>{foreach(var t in release)t.Dispose();});
        DrawMetrics.Flush(Mod);
        snapshots.Clear();queue.Clear();pages.Clear();costume.Clear();Array.Clear(worn);
        device=null;owner=null;frame=0;managed=false;
        AscentCanvas.ResetSource();
    }

    private static Page Find(string key,int look=0){
        if(!pages.TryGetValue(key,out var page))pages.Add(key,page=new(key,look));
        return page;
    }

    private static Page Material(int look,string name){
        if(!costume.TryGetValue((look,name),out var page))
            costume[(look,name)]=page=Find($"Art/Ascent/S{look}/{name}",look);
        return page;
    }

    internal static Texture2D Skin(int look,string key)=>Get(Material(look,key));
    internal static Texture2D Image(string path)=>Get(Find(path));
    internal static Texture2D Resolve(Texture2D recorded)=>
        recorded!=null&&snapshots.TryGetValue(recorded,out var page)?Get(page):recorded;
    internal static Texture2D Pose(int index)=>Image(pose[index]);
    internal static Texture2D Opening(int index)=>Image(rise[index]);
    internal static Texture2D Ending(int index)=>Image(fall[index]);

    // Keep only the per-frame page mask in the timeline. A late join can
    // start at any frame. Resolve its textures before changing render targets.
    internal sealed class Timeline {
        private readonly Func<int,Texture2D> image;
        private readonly uint[] required;
        private readonly Point[] bounds;
        private readonly Texture2D[] sheets;
        internal Timeline(int count,int length,Func<int,Texture2D> source){
            if(count is <1 or >32)throw new InvalidDataException("Timeline page count");
            image=source;
            required=new uint[length];
            bounds=new Point[count];
            sheets=new Texture2D[count];
        }
        internal void Check(int index,Rectangle r){
            if((uint)index>=(uint)bounds.Length||r.Width<=0||r.Height<=0)
                throw new InvalidDataException("Timeline region");
            ref var p=ref bounds[index];
            p.X=Math.Max(p.X,r.Right);
            p.Y=Math.Max(p.Y,r.Bottom);
        }
        internal void Mark(int frame,int page)=>required[frame]|=1u<<page;
        internal void Bind(int frame){
            for(uint mask=required[frame];mask!=0;mask&=mask-1){
                int i=System.Numerics.BitOperations.TrailingZeroCount(mask);
                var t=image(i);
                if(t.Width<bounds[i].X||t.Height<bounds[i].Y)
                    throw new InvalidDataException("Timeline sheet bounds");
                sheets[i]=t;
            }
        }
        internal Texture2D this[int index]=>sheets[index];
    }

    private static bool Packs()=>Main.AssetSourceController?.ActiveResourcePackList?.EnabledPacks.Any()==true;
    private static void CheckDevice(){
        var g=Main.instance.GraphicsDevice;
        if(device==g)return;
        switched=frame;
        // Once a device changes, stay on tML's recreation path for this load.
        managed|=engineOnly||device!=null||Packs();
        device=g;
    }

    private static Texture2D Get(Page page){
        CheckDevice();
        page.Last=frame;
        if(page.Look>0)worn[page.Look]=frame;
        if(!managed&&page.Owned?.IsDisposed==true){managed=true;switched=frame;}
        if(!managed&&page.Owned!=null){
            DrawMetrics.Hit();
            return page.Owned;
        }
        if(page.Managed?.IsLoaded==true){
            DrawMetrics.Hit();
            return page.Managed.Value;
        }
        var start=DrawMetrics.Start();
        if(!managed&&page.Managed==null){
            if(pending==page)Finish(true);
            else {
                try{Upload(page,RawPage.Read(owner,page.Key));}
                catch(Exception e){Fallback(page,e);}
            }
        }
        if(page.Owned==null||managed){
            page.Managed??=Request(page,AssetRequestMode.ImmediateLoad);
            if(!page.Managed.IsLoaded)page.Managed.Wait();
        }
        DrawMetrics.Wait(start,page.Key);
        return managed||page.Owned==null?page.Managed.Value:page.Owned;
    }

    private static Asset<Texture2D> Request(Page page,AssetRequestMode mode)=>
        ModContent.Request<Texture2D>("ProjectZenith/"+page.Key,mode);

    private static void Warm(Page p){
        p.Last=p.Requested=frame;
        if((!managed&&p.Owned!=null)||p.Managed!=null||p.Queued||p==pending)return;
        p.Queued=true;queue.Enqueue(p);
    }

    // First-use order comes from Rise.bin and Fall.bin. Page indices in
    // the asset tables stay stable. Always rebind the actual frame on draw.
    private static void Warm(string[] names,ReadOnlySpan<int> order){
        foreach(var index in order)Warm(Find(names[index]));
    }
    private static void WarmOpening()=>Warm(rise,[7,0,5,8,2,4,9,1,6,3]);

    private static void Outfit(int look,string[] keys){
        if(look<=0||look>=worn.Length)return;
        worn[look]=frame;
        foreach(var key in keys)Warm(Material(look,key));
    }

    private static void Predict(){
        int stage=DuelField.Running?DuelField.Stage:DuelHud.PendingStage;
        if(DuelField.Running&&!DuelField.Member(Main.myPlayer)&&!DuelField.LocalEntrant)stage=0;
        if((uint)stage>8)stage=0;
        if(stage is >0 and <8){
            Warm(Find("Remnant/TrialAtlas"));
            Warm(Find("Remnant/BladeViews"));
        }
        // Rush has no lobby. Its last countdown provides the same head start.
        if(stage==8||ZenithArrival.Warming||(!DuelField.Running&&RushFinale.Last)){
            WarmOpening();
            if(stage==8){
                Warm(pose,[0,3,7,4,1,2,5,6]);
                if(DuelField.Fighting)Warm(fall,[0,1,4,6,7,8,9,10,2,5,3]);
            }
        }else if(RemnantDesk.PreviewFinal){
            Warm(Find(pose[0]));Warm(Find(pose[3]));
            // A cancelled preview must not pin all ten engine-owned pages.
            if(!managed)WarmOpening();
        }
        if(stage>=4&&DuelField.Fighting)Warm(Find("Art/EmpyreanWell"));
        foreach(var p in Main.ActivePlayers){
            var s=p.GetModPlayer<ZenithPlayer>();
            if(s.Helm||s.Plate||s.Boots||s.Full)Outfit(CelestialArt.Look(s.Rank,s.BloodHead),basic);
            if(s.Wings&&s.WingRank>=2)Outfit(CelestialArt.Look(s.WingRank,s.BloodWing),wings);
            for(int i=0;i<=2;i++){
                if(p.armor[i+10]?.ModItem is Items.ZenithGear v)
                    Outfit(CelestialArt.Look(v.Rank,v.Crimson),basic);
                if(p.armor[i]?.ModItem is Items.ZenithGear w)
                    Outfit(CelestialArt.Look(w.Rank,w.Crimson),basic);
            }
            var rogue=p.GetModPlayer<EmpyreanPlayer>();
            if((s.Full&&s.Rank>=4&&rogue.View.Wear>0)||rogue.Well.Visible){
                Warm(Find("Art/EmpyreanWell"));Warm(Find("Art/EmpyreanCorona"));
            }
        }
    }

    private static void Upload(Page p,RawPage raw){
        var texture=new Texture2D(device,raw.Width,raw.Height);
        try{texture.SetData(raw.Pixels);}
        catch{texture.Dispose();throw;}
        if(p.Look>0)snapshots.Add(texture,p);
        p.Owned=texture;
        DrawMetrics.Upload(raw.Pixels.Length);
    }

    private static void Fallback(Page p,Exception error){
        owner.Logger.Warn($"Using the engine reader for {p.Key}: {error.Message}");
        p.Managed=Request(p,AssetRequestMode.AsyncLoad);
    }

    private static void Finish(bool required){
        var p=pending;
        var task=worker;
        pending=null;worker=null;
        try{
            var raw=task.GetAwaiter().GetResult();
            if(!managed&&p.Managed==null&&(required||frame-p.Requested<=16))
                Upload(p,raw);
        }catch(Exception e){if(!managed)Fallback(p,e);}
    }

    private static void Pump(GameTime time){
        frame++;
        CheckDevice();
        if(!managed&&frame%30==1&&Packs()){managed=true;switched=frame;}
        DrawMetrics.Frame(owner);
        if(frame%6==1&&!Main.gameMenu)Predict();
        if(worker!=null&&worker.IsCompleted)Finish(false);
        while(worker==null&&queue.TryDequeue(out var p)){
            p.Queued=false;
            if(p.Managed!=null||(!managed&&p.Owned!=null)||frame-p.Requested>16||Main.gameMenu)continue;
            if(managed)p.Managed=Request(p,AssetRequestMode.AsyncLoad);
            else {
                pending=p;
                worker=Task.Run(()=>RawPage.Read(owner,p.Key));
            }
            break;
        }
        if(frame%30==0)Sweep();
    }

    private static void Sweep(){
        foreach(var p in pages.Values){
            var t=p.Owned;
            if(t==null)continue;
            // Rendered frames, not update ticks. All visible players, old
            // transition ranks, wings and vanity slots extend a look's lease.
            long last=p.Look==0?p.Last:Math.Max(p.Last,worn[p.Look]);
            if(managed){
                if(frame-switched<2)continue;
            }else {
                long grace=Main.gameMenu?120:900;
                if(!Main.gameMenu&&p.Look>0){
                    int newer=0;
                    foreach(long touched in worn)if(touched>last)newer++;
                    if(newer>=3)grace=120;
                }
                if(frame-last<grace)continue;
            }
            p.Owned=null;
            DrawMetrics.Release(4L*t.Width*t.Height);
            t.Dispose();
        }
    }

    private readonly record struct RawPage(int Width,int Height,byte[] Pixels) {
        // Same version, dimensions and premultiplied RGBA bytes as tML's
        // RawImgReader. Independent package stream, at most one read ahead.
        internal static RawPage Read(Mod mod,string path){
            using var input=mod.GetFileStream(path+".rawimg",true);
            using var reader=new BinaryReader(input);
            if(reader.ReadInt32()!=1)throw new InvalidDataException(path);
            int w=reader.ReadInt32(),h=reader.ReadInt32();
            if(w<=0||h<=0||w>16384||h>16384)throw new InvalidDataException(path);
            var bytes=GC.AllocateUninitializedArray<byte>(checked(w*h*4));
            input.ReadExactly(bytes);
            return new(w,h,bytes);
        }
    }
}
