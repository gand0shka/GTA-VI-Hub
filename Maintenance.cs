// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace Launch;

internal record RestorePoint(string Before,string After,string Location,Dictionary<string,string?> Previous,Dictionary<string,string?> Installed);
internal record CleanItem(string Path,string Label,long Bytes,bool Old=false,bool Legacy=false);

partial record Port
{
    internal string Archive=>Path.Combine(StageRoot,"Archive - old builds");
    const string Manifest=".hub-update.json";
    internal static void SafeFolder(string path)
    {
        if(!string.Equals(SharedSaves.Physical(path),path,StringComparison.OrdinalIgnoreCase) ||
           new DirectoryInfo(path).LinkTarget!=null)
            throw new IOException(L.T("Проверь ссылку в пути ","Check link in path ")+path);
    }

    static IEnumerable<string> Walk(string path)
    {
        var attr=File.GetAttributes(path);
        if(attr.HasFlag(FileAttributes.ReparsePoint))throw new IOException(L.T("Ссылка в папке ","Unexpected link ")+path);
        if(!attr.HasFlag(FileAttributes.Directory)){yield return path;yield break;}
        foreach(var child in Directory.EnumerateFileSystemEntries(path))
            foreach(var file in Walk(child))yield return file;
    }

    static string? FingerprintAt(string path)
    {
        if(!Path.Exists(path))return null;
        if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))throw new IOException(path);
        if(File.Exists(path))return Digest(path);
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach(var file in Walk(path).OrderBy(n=>n,StringComparer.Ordinal)){
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(path,file)+"\0"+Digest(file)));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    bool Allowed(string key)
    {
        if(string.IsNullOrEmpty(key)||key!=Path.GetFileName(key)||key.Contains(':')||key.TrimEnd(' ','.')!=key)return false;
        if(PortableLauncher || NativeLmb)return PackagePart(key);
        return Name switch {
            "Vodka"=>key is "vodka.exe" or "vodka-launcher.exe" or "SDL3.dll" or "CHANGELOG.md" or "README.md" or "shader-replace",
            "Foxhound"=>key is "Foxhound.exe" or "victory.exe",
            "LMB"=>key is "bin" or "larp-launcher.exe" or "BUILD.txt" or "SHA256SUMS.txt" or ".gitignore" or ".gitattributes" or "README.txt" or "recomplauncher.json"
                || key.EndsWith(".cmd") || key.EndsWith(".md") || key.StartsWith("LICENSE") || key.StartsWith("THIRD-PARTY"),
            _=>key==Asset
        };
    }

    internal RestorePoint? Point(string path)
    {
        SafeFolder(path);
        var file=Path.Combine(path,Manifest);
        if(!File.Exists(file) || new FileInfo(file).LinkTarget!=null)return null;
        var point=JsonSerializer.Deserialize<RestorePoint>(File.ReadAllText(file));
        if(point==null || point.Location!=DirectoryPath || !BuildId.TryParse(point.Before,out var before) ||
           !BuildId.TryParse(point.After,out var after) || before.CompareTo(after)>=0 ||
           !Path.GetFileName(path).StartsWith(Name+" "+point.Before+" ",StringComparison.Ordinal) ||
           point.Previous==null || point.Installed==null ||
           !point.Previous.ContainsKey(Path.GetFileName(Exe)) ||
           !point.Previous.Keys.ToHashSet().SetEquals(point.Installed.Keys) ||
           !point.Previous.Keys.All(Allowed))return null;
        return point;
    }

    internal IEnumerable<string> Archives()
    {
        SafeFolder(Archive);
        if(!Directory.Exists(Archive))yield break;
        foreach(var d in Directory.EnumerateDirectories(Archive,Name+" *").OrderByDescending(Directory.GetCreationTimeUtc))
        {
            RestorePoint? point;
            try{point=Point(d);}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){continue;}
            if(point!=null)yield return d;
        }
    }

    internal void Rollback(string path)
    {
        ValidateDestination();
        SharedSaves.Idle();
        SafeFolder(DirectoryPath);
        if(!Archives().Contains(path))throw new InvalidDataException();
        var point=Point(path)!;
        if(Installed()?.ToString()!=point.After)throw new IOException(L.T("Версия изменилась","Version changed"));
        var live=DirectoryPath;
        foreach(var key in point.Previous.Keys){
            if(FingerprintAt(Path.Combine(live,key))!=point.Installed[key] ||
               FingerprintAt(Path.Combine(path,key))!=point.Previous[key])
                throw new IOException(L.T("Файл изменился. Откат отменён. ","File changed. Rollback canceled. ")+key);
        }
        static void Move(string from,string to){
            if(Directory.Exists(from))Directory.Move(from,to);
            else File.Move(from,to);
        }
        var hold=Path.Combine(Archive,"pending-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(hold);
        var undo=new Stack<Action>();
        void Swap(string a,string b){Move(a,b);undo.Push(()=>Move(b,a));}
        try{
            foreach(var key in point.Previous.Keys){
                var current=Path.Combine(live,key);
                Swap(current,Path.Combine(hold,key));
                if(point.Previous[key]!=null)Swap(Path.Combine(path,key),current);
            }
            Swap(Path.Combine(path,Manifest),Path.Combine(hold,Manifest));
            File.WriteAllLines(Stamp+".tmp",[point.Before,Digest(Exe)]);
            File.Move(Stamp+".tmp",Stamp,true);
        }catch{
            while(undo.TryPop(out var revert))revert();
            throw;
        }
        try{Directory.Delete(path);Directory.Delete(hold,true);}catch(IOException){}
    }

    // Windows already reports file lengths during directory enumeration.
    // Avoid a separate attributes/length query for every compiled pipeline.
    static long TreeBytes(DirectoryInfo dir)
    {
        long size=0;
        foreach(var entry in dir.EnumerateFileSystemInfos()){
            if((entry.Attributes & FileAttributes.ReparsePoint)!=0)
                throw new IOException(L.T("Ссылка в папке ","Unexpected link ")+entry.FullName);
            size=checked(size+(entry is DirectoryInfo sub?TreeBytes(sub):((FileInfo)entry).Length));
        }
        return size;
    }

    internal List<CleanItem> CleanupList(List<string>? skipped=null)
    {
        var result=new List<CleanItem>();
        // A junction is not a cache owned by this installation. Skip that one
        // directory without hiding rollback or the remaining cleanup choices.
        void Add(string dir,string label,bool logs=false,bool old=false){
            try {
                if(!Directory.Exists(dir))return;
                SafeFolder(dir);
                long size=logs?LogFiles(dir).Sum(file=>new FileInfo(file).Length):TreeBytes(new DirectoryInfo(dir));
                if(size>0)result.Add(new(dir,label,size,old));
            } catch(Exception e) when(e is IOException or UnauthorizedAccessException) {
                System.Diagnostics.Debug.WriteLine(e);
                skipped?.Add(label);
            }
        }
        if(ManagedData) {
            var home=Directory.GetParent(SharedSaves.Folder(this))!.Parent!.FullName;
            foreach(var cache in new[]{"cache","cache-next","cache-v06"})
                foreach(var part in new[]{"shaders","pipelines"})
                    Add(Path.Combine(home,cache,part),(part=="shaders"?L.T("Шейдеры","Shaders"):L.T("Пайплайны","Pipelines"))+" · "+cache);
            Add(Path.Combine(home,"logs"),L.T("Журналы","Logs"),logs:true);
        }
        foreach(var d in Archives())Add(d,Path.GetFileName(d),old:true);
        if(Name is "Darner" or "MiniXS"){
            foreach(var root in new[]{Archive,Path.Combine(Root,"Archive - old builds")}.Distinct(StringComparer.OrdinalIgnoreCase)){
                if(!Directory.Exists(root))continue;
                SafeFolder(root);
                foreach(var d in Directory.EnumerateDirectories(root,Name+" *")){
                    if(!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(d),
                        "^"+Name+@" \d+(?:\.\d+){1,3} \d{8}-\d{6}-\d{3}$"))continue;
                    if(new DirectoryInfo(d).LinkTarget!=null)continue;
                    SafeFolder(d);
                    if(Directory.GetFileSystemEntries(d) is [var only] && File.Exists(only) &&
                        Path.GetFileName(only).Equals(Asset,StringComparison.OrdinalIgnoreCase) && new FileInfo(only).LinkTarget==null)
                        result.Add(new(d,Path.GetFileName(d),new FileInfo(only).Length,false,true));
                }
            }
        }
        return result;
    }

    static IEnumerable<string> LogFiles(string dir)=>Directory.EnumerateFiles(dir)
        .Where(f=>(f.EndsWith(".log",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".log.err",StringComparison.OrdinalIgnoreCase))
            && new FileInfo(f).LinkTarget==null);

    internal void Clean(CleanItem[] chosen)
    {
        SharedSaves.Idle();
        var allowed=CleanupList();
        foreach(var item in chosen){
            if(!allowed.Contains(item))throw new IOException(L.T("Список файлов изменился","File list changed"));
            SafeFolder(item.Path);
            if(item.Legacy){
                File.Delete(Path.Combine(item.Path,Asset));
                Directory.Delete(item.Path);
                continue;
            }
            if(item.Old){
                var point=Point(item.Path)!;
                if(Directory.EnumerateFileSystemEntries(item.Path).Any(p=>Path.GetFileName(p)!=Manifest &&
                    !point.Previous.ContainsKey(Path.GetFileName(p))) ||
                    point.Previous.Any(kv=>FingerprintAt(Path.Combine(item.Path,kv.Key))!=kv.Value))
                    throw new IOException(L.T("Содержимое архива изменилось","Archive contents changed"));
            }
            if(Path.GetFileName(item.Path)=="logs"){
                foreach(var file in LogFiles(item.Path))File.Delete(file);
            }else{
                if(TreeBytes(new DirectoryInfo(item.Path))!=item.Bytes)throw new IOException(L.T("Содержимое папки изменилось","Folder contents changed"));
                Directory.Delete(item.Path,true);
            }
        }
    }
}
