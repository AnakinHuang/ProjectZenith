using System;
using System.Diagnostics;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Opt-in, client only. Report frame intervals, not GPU times or FPS claims.
internal static class DrawMetrics {
    private static readonly bool enabled=Environment.GetEnvironmentVariable("PZ_PERF")=="1";
    private static readonly double[] samples=enabled?new double[600]:null;
    private static long previous,allocated,bytes,peak,hits,misses,evictions,uploads;
    private static int count;
    private static double wait,worst;
    private static string slowest;
    private static readonly bool trace=enabled&&Environment.GetEnvironmentVariable("PZ_PERF_PAGES")=="1";
    private static readonly System.Text.StringBuilder pages=trace?new(8192):null;
    internal static long PageStart()=>trace?Stopwatch.GetTimestamp():0;
    internal static void PageEvent(long stamp,long frame,string kind,string key){
        if(!trace||stamp==0||pages.Length>32768)return;
        long us=(long)Stopwatch.GetElapsedTime(stamp).TotalMicroseconds;
        pages.Append(frame).Append(',').Append(kind).Append(',').Append(us).Append(',').Append(key).Append('|');
    }
    internal static long Start()=>enabled?Stopwatch.GetTimestamp():0;
    internal static void Hit(){if(enabled)hits++;}
    internal static void Upload(int size){
        if(!enabled)return;
        uploads++;bytes+=size;peak=Math.Max(peak,bytes);
    }
    internal static void Release(long size){
        if(!enabled)return;
        bytes-=size;evictions++;
    }
    internal static void Wait(long start,string key){
        if(!enabled)return;
        var t=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        misses++;wait+=t;
        if(t>worst){worst=t;slowest=key;}
    }
    internal static void Frame(Mod mod){
        if(!enabled)return;
        long now=Stopwatch.GetTimestamp();
        if(previous==0)allocated=GC.GetTotalAllocatedBytes();
        else samples[count++]=Stopwatch.GetElapsedTime(previous,now).TotalMilliseconds;
        previous=now;
        if(count==samples.Length)Flush(mod);
    }
    internal static void Flush(Mod mod){
        if(!enabled||count==0)return;
        long next=GC.GetTotalAllocatedBytes();
        Array.Sort(samples,0,count);
        double P(int percentile)=>samples[(count*percentile-1)/100];
        mod.Logger.Info(FormattableString.Invariant($"PZ_PERF frames={count} p95_ms={P(95):F2} p99_ms={P(99):F2} hits={hits} sync={misses} wait_ms={wait:F2} max_ms={worst:F2} slowest={slowest} private_pages_bytes={bytes} peak_bytes={peak} uploads={uploads} evictions={evictions} process_alloc_delta={next-allocated}"));
        if(trace&&pages.Length>0){mod.Logger.Info("PZ_PAGES "+pages.ToString());pages.Clear();}
        allocated=next;count=0;hits=misses=evictions=uploads=0;
        wait=worst=0;slowest=null;peak=bytes;
    }
}
