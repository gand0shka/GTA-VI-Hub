// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using System.Windows.Threading;

namespace Launch;

internal static partial class SharedSaves
{
    internal static string History(Port port)=>Path.Combine(Port.Root,"Hub Auto Saves",Connected(Folder(port))?"Shared":port.Name);

    internal static void AutoBackup(Port port)
    {
        Idle();
        var dir=Folder(port);
        var source=Connected(dir)?Root:dir;
        // Older portable Vodka installations may keep their data in a
        // previous version directory. Back up only that known layout.
        if(port.Name=="Vodka" && source==dir){
            var physical=Physical(dir);
            if(!physical.Equals(dir,StringComparison.OrdinalIgnoreCase) &&
               System.Text.RegularExpressions.Regex.IsMatch(Path.GetRelativePath(Port.Root,physical),
                 @"^Vodka-v[0-9.]+\\data\\7952987A$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                source=physical;
        }
        Plain(source);
        Port.SafeFolder(source);
        if(!Parts.Any(p=>Files(Path.Combine(source,p)).Any()))return;
        var history=History(port);
        Plain(Path.GetDirectoryName(history)!);
        Plain(history);
        Port.SafeFolder(history);
        var stamp=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff");
        var tmp=Path.Combine(history,"pending-"+Guid.NewGuid().ToString("N"));
        Snapshot(source,tmp);
        File.WriteAllText(Path.Combine(tmp,".hub-auto"),stamp);
        Directory.Move(tmp,Path.Combine(history,stamp));
        foreach(var old in Directory.EnumerateDirectories(history,"????????-??????-???????")
            .Where(d=>!Link(d)&&File.Exists(Path.Combine(d,".hub-auto")) &&
                File.ReadAllText(Path.Combine(d,".hub-auto"))==Path.GetFileName(d))
            .OrderByDescending(d=>d,StringComparer.Ordinal).Skip(5).ToArray()){
            _=Files(old).Count();
            Directory.Delete(old,true);
        }
    }
}

public partial class Main
{
    internal record Usage(long Starts,DateTimeOffset Last,long Seconds);
    readonly Dictionary<string,Usage> usage=new(StringComparer.OrdinalIgnoreCase);
    readonly string statsFile=Path.Combine(Port.Folder,"sessions.json");
    readonly Dictionary<string,(Port? Port,Process? Process,DateTime Until)> watching=new();
    readonly DispatcherTimer monitor=new(){Interval=TimeSpan.FromSeconds(2)};
    string statsError="";
    long lastTick;
    int ticks;
    bool dirty;

    void StartTracking()
    {
        try {
            if(File.Exists(statsFile))
                foreach(var kv in JsonSerializer.Deserialize<Dictionary<string,Usage>>(File.ReadAllText(statsFile))!)
                    usage[kv.Key]=kv.Value;
        }catch(Exception e){statsError=e.Message;}
        monitor.Tick+=(_,_)=>Track();
        Closed+=(_,_)=>{monitor.Stop();WriteStats();};
    }

    void WriteStats()
    {
        if(!dirty || statsError.Length>0)return;
        try{
            File.WriteAllText(statsFile+".tmp",JsonSerializer.Serialize(usage));
            File.Move(statsFile+".tmp",statsFile,true);
            dirty=false;
        }catch(Exception e){statsError=e.Message;}
    }

    void RecordLaunch(Entry item,Process? process)
    {
        var key=item.Label;
        usage[key]=new((usage.GetValueOrDefault(key)?.Starts??0)+1,DateTimeOffset.Now,usage.GetValueOrDefault(key)?.Seconds??0);
        dirty=true;
        WriteStats();
        if(item.Port!=null){
            process?.Dispose();
            process=null;
            foreach(var pair in watching.Where(p=>p.Value.Port==item.Port).ToArray())watching.Remove(pair.Key);
        }
        if(watching.Remove(key,out var old))old.Process?.Dispose();
        watching[key]=(item.Port,process,DateTime.UtcNow.AddMinutes(10));
        if(!monitor.IsEnabled){lastTick=Environment.TickCount64;monitor.Start();}
    }

    static bool ActiveGame(Port p)
    {
        string[] names=p.Name switch{
            "Foxhound"=>["victory"],
            "LMB"=>["larp","larp-znver5"],
            "LMB Native"=>["larp"],
            "Tequila" or "Mandy" or "Vodka Continued"=>[Path.GetFileNameWithoutExtension(p.Engine!)],
            _=>[Path.GetFileNameWithoutExtension(p.Exe)]
        };
        bool active=false;
        foreach(var name in names)
            foreach(var proc in Process.GetProcessesByName(name))
                using(proc)try{
                    var folder=Path.GetDirectoryName(proc.MainModule?.FileName);
                    active|=string.Equals(folder,p.Name=="LMB"?Path.Combine(p.DirectoryPath,"bin"):p.DirectoryPath,StringComparison.OrdinalIgnoreCase);
                }catch(Exception e){Debug.WriteLine(e);}
        return active;
    }

    void Track()
    {
        var now=Environment.TickCount64;
        long elapsed=Math.Clamp((now-lastTick)/1000,0,4);
        lastTick+=elapsed*1000;
        if(now-lastTick>4000)lastTick=now;
        foreach(var (key,watch) in watching.ToArray()){
            bool active;
            try {active=watch.Port is {} port?ActiveGame(port):watch.Process is {HasExited:false};}
            catch(Exception e){Debug.WriteLine(e);active=false;}
            if(active){
                usage[key]=usage[key] with {Seconds=usage[key].Seconds+elapsed};
                dirty=true;
                watching[key]=(watch.Port,watch.Process,DateTime.UtcNow.AddSeconds(12));
            }else if(DateTime.UtcNow>watch.Until){
                watching.Remove(key);
                watch.Process?.Dispose();
            }
        }
        if(watching.Count==0)monitor.Stop();
        if(++ticks%5==0||!monitor.IsEnabled)WriteStats();
    }
}
