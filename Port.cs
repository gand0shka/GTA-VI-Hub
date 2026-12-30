// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.IO.Compression;

namespace Launch;

sealed record BuildId(Version Core,string Stage="",int Number=0):IComparable<BuildId>
{
    static int Rank(string stage)=>stage switch { "alpha"=>0,"beta"=>1,"rc"=>2,_=>3 };
    public int CompareTo(BuildId? other) {
        if(other==null)return 1;
        int n=Core.CompareTo(other.Core);
        if(n!=0)return n;
        n=Rank(Stage).CompareTo(Rank(other.Stage));
        return n!=0?n:Number.CompareTo(other.Number);
    }
    public override string ToString()=>Stage==""?Core.ToString():$"{Core}-{Stage}.{Number}";
    public static bool TryParse(string? text,out BuildId result) {
        result=null!;
        var m=Regex.Match(text??"", @"^[vV]?(\d+(?:\.\d+){1,3})(?:-(alpha|beta|rc)[.-]?(\d+))?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        if(!m.Success || !Version.TryParse(m.Groups[1].Value,out var core))return false;
        int number=0;
        if(m.Groups[3].Success && !int.TryParse(m.Groups[3].Value,out number))return false;
        result=new(core,m.Groups[2].Value.ToLowerInvariant(),number);
        return true;
    }
}
record Release(BuildId Version, Uri Url, string Hash, long Size, string Notes = "", string Tag = "",bool MetadataOnly=false);
partial record Port(string Name, string Relative, string Repo, string Asset, string Original, string Fingerprint)
{
    internal static readonly string Folder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
    internal static readonly string Root = Directory.GetParent(Folder)!.FullName;
    internal const string GameName="game_scarlett_master.exe";
    internal static string? Game;
    internal static bool ValidGame(string? folder) => !string.IsNullOrWhiteSpace(folder)
        && Path.IsPathFullyQualified(folder) && File.Exists(Path.Combine(folder,GameName));
    internal bool InGame => Name=="Darner" && Game!=null;
    internal string? DetectedExe;
    public string Exe => InGame ? Path.Combine(Game!,Asset) : DetectedExe??Path.Combine(Root,Relative);
    internal static void DetectPorts()
    {
        foreach(var port in All.Where(p=>p.Name is "Foxhound" or "Vodka")) {
            port.DetectedExe=null;
            if(File.Exists(port.Exe))continue;
            try {
                var files=Directory.EnumerateDirectories(Root,port.Name+"*")
                    .Where(dir=>Path.GetFileName(dir).Equals(port.Name,StringComparison.OrdinalIgnoreCase)
                        || Regex.IsMatch(Path.GetFileName(dir),"^"+port.Name+@"-v[0-9.]+$",RegexOptions.IgnoreCase))
                    .Select(dir=>Path.Combine(dir,Path.GetFileName(port.Relative))).Where(File.Exists).Take(2).ToArray();
                if(files.Length==1)port.DetectedExe=files[0];
            } catch(Exception e) when(e is IOException or UnauthorizedAccessException){Debug.WriteLine(e);}
        }
    }
    internal string StageRoot => InGame ? DirectoryPath : Root;
    internal void ValidateDestination()
    {
        if(Name=="Darner") {
            if(!ValidGame(Game))throw new IOException(L.T("Выбери папку игры в настройках.","Select the game folder in Settings."));
        } else if(Game!=null) {
            var rel=Path.GetRelativePath(Game,DirectoryPath);
            if(!Path.IsPathRooted(rel) && rel!=".." && !rel.StartsWith(@"..\"))
                throw new IOException(L.T("Перенеси папку хаба за пределы папки игры.","Move the hub outside the game folder."));
        }
    }
    public string DirectoryPath => Path.GetDirectoryName(Exe)!;
    internal string Source => Github ? "GitHub" :
        Repo.StartsWith("github/") ? L.T("Зеркало GTA HUB","GTA HUB mirror") : "GTA HUB";
    public bool Github => IsLmb || Name is "Tequila" or "Mandy" or "Suspect" or "GTA VI Hub";
    public static readonly Port[] All = {
        new("Tequila",@"Tequila\tequila-launcher.exe","recompdev/tequila","tequila-win64.zip","",""),
        new("Vodka Continued",@"Vodka-Continued\vodka-continued-launcher.exe","ClemEsBot1/vodka-continued","vodka-continued-win64.zip","",""),
        new("Suspect",@"Suspect\Suspect-Launcher.exe","DKSus17/Suspect","Suspect-Launcher.exe","",""),
        new("Mandy",@"Mandy\mandy-launcher.exe","MandyFR/mandy","mandy-win64.zip","",""),
        new("LMB Native",@"LMB-Native\larp-launcher.exe","larp-more-better/larp-more-better","lmb.zip","",""),
        new("LMB",@"LMB\larp-launcher.exe","larp-more-better/larp-more-better","lmb.zip","",""),
        new("Darner", @"Darner\darner.exe","TrustNo1/Darner","darner.exe","2026.12.16.03","F67F8126A127C9384F79D2CAA042D4B720AB6F855879ABF397562E6A0BB02435"),
        new("MiniXS",@"MiniXS\MiniXS.exe","github/Androtim--MiniVI","MiniXS.exe","2.2.1","4B449AF4ED1EC949A95CC10D3236E14208C269F391FF5DD54030F4C98E47E584"),
        new("Foxhound",@"Foxhound-v0.8.3.5\Foxhound.exe","github/readmet3xt-lab--foxhound","foxhound-windows-x64.zip","0.8.3.5","67F7BD86701A588FD7DF55D333B9CB48776DAD85FB20CBC9618BA40C435E291A"),
        new("Vodka",@"Vodka-v0.7.7\vodka.exe","skuza/vodka","vodka-win64.zip","0.7.7","185F9C0A669D08FD0C0A15D0C1CEE5BC3661D1EEAE5AAADB870FB01C43A14185")
    };
    public bool Matches(string target)
    {
        if (string.Equals(Exe,target,StringComparison.OrdinalIgnoreCase)) return true;
        if (Name=="Vodka" && string.Equals(target,Path.Combine(DirectoryPath,"vodka-launcher.exe"),StringComparison.OrdinalIgnoreCase)) return true;
        if (!string.Equals(Path.GetDirectoryName(target),Root,StringComparison.OrdinalIgnoreCase)) return false;
        return Name switch {
            "MiniXS" => Path.GetFileName(target) is "MiniXS Series S.cmd" or "MiniXS Series X.cmd" or "MiniXS Series X - Kerosene.cmd",
            "Vodka" => Path.GetFileName(target)=="Vodka Series X.cmd",
            _ => false
        };
    }

    static readonly string UserAgent = "VI-Hub/"+typeof(Port).Assembly.GetName().Version!.ToString(3);
    static readonly HttpClient Http = new() { Timeout=TimeSpan.FromMinutes(6), DefaultRequestHeaders = {{"User-Agent",UserAgent}} };
    static string Digest(string path)
    {
        using var stream=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
    string Stamp => Path.Combine(Folder,Name+".version");
    string LauncherPath=>Name=="Vodka"?Path.Combine(DirectoryPath,"vodka-launcher.exe"):Exe;
    internal BuildId? LauncherVersion()
    {
        if((Name!="Vodka" && !PortableLauncher) || !File.Exists(LauncherPath))return null;
        var info=FileVersionInfo.GetVersionInfo(LauncherPath);
        var product=info.ProductVersion?.Split('+')[0];
        return BuildId.TryParse(product,out var id) || BuildId.TryParse(info.FileVersion,out id)?id:null;
    }
    // A launcher version alone must never authorize overwriting a modified engine.
    internal async Task<BuildId?> RecognizeLauncherUpdate(BuildId candidate,Release latest)
    {
        if(Name!="Vodka" && !PortableLauncher)return null;
        var release=latest.Version==candidate?latest:await FetchRelease(null,false,candidate);
        if(release.MetadataOnly || release.Size==0 || release.Version!=candidate)return null;
        var archive=Path.Combine(StageRoot,".hub-verify-"+Guid.NewGuid().ToString("N")+".zip");
        try {
            await DownloadVerified(Name,release,archive,new Progress<string>()).ConfigureAwait(false);
            using var zip=ZipFile.OpenRead(archive);
            var enginePath=Name=="Vodka"?Exe:Path.Combine(DirectoryPath,Engine!);
            using var engine=File.OpenRead(enginePath);
            using var launcher=File.OpenRead(LauncherPath);
            string? Match(string name,Stream installed) {
                var entry=zip.GetEntry(name);
                if(entry==null || entry.Length!=installed.Length || entry.Length>300_000_000)return null;
                using var stream=entry.Open();
                var hash=SHA256.HashData(installed);
                return hash.SequenceEqual(SHA256.HashData(stream))?Convert.ToHexString(hash):null;
            }
            var engineHash=Match(Path.GetFileName(enginePath),engine);
            var launcherHash=Match(Path.GetFileName(LauncherPath),launcher);
            if(engineHash==null || launcherHash==null)return null;
            var digest=Name=="Vodka"?engineHash:launcherHash;
            var temp=Stamp+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllLines(temp,[candidate.ToString(),digest]);
                File.Move(temp,Stamp,true);
            } finally { File.Delete(temp); }
            return candidate;
        } finally { File.Delete(archive); }
    }
    public BuildId? Installed()
    {
        var hash=Digest(Exe);
        if(hash==Fingerprint) return new(Version.Parse(Original));
        if(File.Exists(Stamp) && File.ReadAllLines(Stamp) is [var version,var saved] && saved==hash)
            return BuildId.TryParse(version,out var id)?id:null;
        return null;
    }
    internal static volatile bool AllowDirectRetry;
    static readonly HttpClient DirectMetadata=new(new SocketsHttpHandler { UseProxy=false, AllowAutoRedirect=false, UseCookies=false }) {
        DefaultRequestHeaders={{"User-Agent",UserAgent}}
    };
    static async Task<string> Metadata(string url,System.Threading.CancellationToken token)
    {
        using var first=System.Threading.CancellationTokenSource.CreateLinkedTokenSource(token);
        first.CancelAfter(TimeSpan.FromSeconds(5));
        try {return await Http.GetStringAsync(url,first.Token);}
        catch(Exception e) when(AllowDirectRetry && !token.IsCancellationRequested &&
            e is HttpRequestException {StatusCode:null} or OperationCanceledException or IOException){
            using var response=await OpenAsset(new Uri(url),true,token,metadata:true);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(token);
        }
    }

    async Task<Release> ResolveRelease(BuildId? local,bool previews,BuildId? exact)
    {
        if(Name!="Vodka")return await QueryRelease(local,previews,exact);
        foreach(var server in new[]{"git.gtahub.st","git.vodka.build"}){
            try{return await QueryRelease(local,previews,exact,server);}
            catch(Exception e) when(e is HttpRequestException or OperationCanceledException or JsonException or InvalidDataException or IOException){}
        }
        if(local==null || exact!=null)throw new InvalidDataException(L.T("Официальный пакет Vodka недоступен","Official Vodka package unavailable"));
        return await QueryRelease(local,previews,null,mirror:true);
    }

    public async Task<Release> Latest(BuildId? local,bool previews=false)
    {
        var result=await FetchRelease(local,previews,null);
        // Never overwrite a classic, possibly modded installation with the native runtime.
        if(Name=="LMB" && result.Version.Core>=new Version(0,9))return result with {MetadataOnly=true};
        return result;
    }
    async Task<Release> FetchRelease(BuildId? local,bool previews,BuildId? exact)
    {
        for(int attempt=0;;attempt++) {
            try { return await ResolveRelease(local,previews,exact); }
            catch(HttpRequestException e) when(Github && !previews && e.StatusCode is System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.TooManyRequests) {
                return await WebRelease(local);
            }
            catch(Exception error) when(attempt<2 && (error is TaskCanceledException or HttpRequestException or JsonException)) {
                if(error is HttpRequestException {StatusCode: System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.NotFound}) throw;
                await Task.Delay(500*(attempt+1));
            }
        }
    }
    string[] PackageNames(string tag) => IsLmb
        ? [$"LarpMoreBetter-{tag.TrimStart('v','V')}.zip",$"larp-more-better-{tag}-universal.zip"]
        : [Asset];
    // Public release pages remain available when a shared IP exhausts the API quota.
    internal async Task<Release> WebRelease(BuildId? local)
    {
        using var limit=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(25));
        var token=limit.Token;
        string root=$"https://github.com/{Repo}/releases";
        using var page=await Http.GetAsync(root+"/latest",token);
        page.EnsureSuccessStatusCode();
        var final=page.RequestMessage!.RequestUri!;
        string tag=final.Segments.Last();
        if(!final.AbsoluteUri.Equals(root+"/tag/"+tag,StringComparison.OrdinalIgnoreCase) ||
           !Regex.IsMatch(tag,@"^v?\d+(\.\d+){1,3}$") || !BuildId.TryParse(tag,out var version))
            throw new InvalidDataException(L.T("Не удалось определить стабильный релиз GitHub.","No stable GitHub release found."));
        string html=await page.Content.ReadAsStringAsync(token);
        var body=Regex.Match(html,@"<div[^>]*class=""[^""]*markdown-body[^""]*""[^>]*>(.*?)</div>",RegexOptions.Singleline);
        string notes=System.Net.WebUtility.HtmlDecode(Regex.Replace(body.Groups[1].Value,"<[^>]+>"," ")).Trim();
        if(notes.Length==0)notes=final.AbsoluteUri;
        var assets=await Http.GetStringAsync(root+"/expanded_assets/"+tag,token);
        var name=PackageNames(tag).FirstOrDefault(n=>assets.Contains("href=\""+new Uri($"{root}/download/{tag}/{n}").AbsolutePath+"\"",StringComparison.OrdinalIgnoreCase))
            ??throw new InvalidDataException(L.T("Нет полного пакета для ","No full package for ")+Name+" "+tag);
        var url=new Uri($"{root}/download/{tag}/{name}");
        if(local!=null && version.CompareTo(local)<=0)return new(version,url,"",0,notes,tag);
        var row=assets.Split("</li>").SingleOrDefault(x=>x.Contains("href=\""+url.AbsolutePath+"\"",StringComparison.OrdinalIgnoreCase));
        var digest=Regex.Match(row??"",@">sha256:([a-fA-F0-9]{64})<");
        if(!digest.Success)throw new InvalidDataException(L.T("GitHub не показал SHA-256 для ","GitHub did not provide SHA-256 for ")+name);
        using var request=new HttpRequestMessage(HttpMethod.Head,url);
        using var response=await Http.SendAsync(request,token);
        response.EnsureSuccessStatusCode();
        var size=response.Content.Headers.ContentLength??0;
        if(size is <=0 or >1073741824 || response.RequestMessage?.RequestUri?.Scheme!="https")
            throw new InvalidDataException(L.T("Не удалось проверить размер ZIP.","Could not verify ZIP size."));
        return new(version,url,digest.Groups[1].Value.ToUpperInvariant(),size,notes,tag);
    }
    async Task<Release> QueryRelease(BuildId? local,bool previews,BuildId? exact,string? server=null,bool mirror=false)
    {
        using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(Name=="Vodka"?14:15));
        var host=server??(Github?"api.github.com":"git.gtahub.st");
        var api="https://"+host+(Github?"/repos/":"/api/v1/repos/");
        var suffix=exact!=null?"/tags/"+(Name=="Vodka Continued"?"vodka-continued-":"v")+exact:previews?(Github?"?per_page=50":"?limit=50"):"/latest";
        var json=await Metadata(api+(mirror?"github/git.vodka.build--skuza--vodka":Repo)+"/releases"+suffix,timeout.Token);
        using var doc=JsonDocument.Parse(json);
        JsonElement root=default;
        BuildId? version=null;
        foreach(var item in previews?doc.RootElement.EnumerateArray().ToArray():new[]{doc.RootElement}) {
            if(item.GetProperty("draft").GetBoolean())continue;
            var name=item.GetProperty("tag_name").GetString();
            var number=Name=="Vodka Continued" && name?.StartsWith("vodka-continued-",StringComparison.Ordinal)==true ? name["vodka-continued-".Length..] : name;
            if(!BuildId.TryParse(number,out var id) || NativeLmb && id.Core<new Version(0,9))continue;
            if(exact!=null ? id!=exact : !previews && (item.GetProperty("prerelease").GetBoolean() || id.Stage!=""))continue;
            if(version!=null && id.CompareTo(version)<=0)continue;
            if(previews && !mirror && !item.GetProperty("assets").EnumerateArray().Any(a=>PackageNames(name!).Contains(a.GetProperty("name").GetString())))continue;
            root=item;
            version=id;
        }
        if(version==null)throw new InvalidDataException(L.T("Нет подходящей сборки","No matching build"));
        var tag=root.GetProperty("tag_name").GetString()!;
        if(mirror)return new(version,new Uri("https://git.vodka.build/skuza/vodka/releases"),"",0,root.GetProperty("body").GetString()??"",tag,true);
        var files=root.GetProperty("assets").EnumerateArray().ToArray();
        var asset=PackageNames(tag).Select(n=>files.SingleOrDefault(x=>x.GetProperty("name").GetString()==n))
            .FirstOrDefault(x=>x.ValueKind==JsonValueKind.Object);
        if(asset.ValueKind!=JsonValueKind.Object)throw new InvalidDataException(L.T("Нет полного пакета для ","No full package for ")+Name+" "+tag);
        var url=new Uri(asset.GetProperty("browser_download_url").GetString()!);
        var expected=new Uri($"https://{(Github?"github.com":host)}/{Repo}/releases/download/{tag}/{asset.GetProperty("name").GetString()}");
        if(url!=expected || url.UserInfo.Length!=0 || !url.IsDefaultPort) throw new InvalidDataException(L.T("Адрес загрузки изменился","Download URL changed"));
        var notes=root.GetProperty("body").GetString()??"";
        if(local!=null && version.CompareTo(local)<=0) return new(version,url,"",0,notes,tag);
        string hash;
        if(Github) hash=asset.GetProperty("digest").GetString()?.Replace("sha256:","")??"";
        else if(Name is "Vodka" or "Vodka Continued") {
            var folder=new Uri($"https://{host}/{Repo}/releases/download/{tag}/");
            if(url!=new Uri(folder,Asset))throw new InvalidDataException(L.T("Изменился путь Vodka","Vodka path changed"));
            var sums=await Metadata(new Uri(folder,"SHA256SUMS.txt").AbsoluteUri,timeout.Token);
            var matches=Regex.Matches(sums,@"(?m)^([a-fA-F0-9]{64})[ \t]+\*?"+Regex.Escape(Asset)+@"[ \t]*\r?$");
            hash=matches.Count==1?matches[0].Groups[1].Value:"";
        }
        else if(Name=="MiniXS") {
            string sha=await Metadata(url+".sha256",timeout.Token);
            hash=Regex.Match(sha.Trim(),@"^[a-fA-F0-9]{64}\b").Value;
        } else {
            var body=root.GetProperty("body").GetString()!;
            hash=Regex.Match(body,Regex.Escape(Asset)+@"[^\r\n]{0,60}?\b([0-9a-f]{64})\b",RegexOptions.IgnoreCase).Groups[1].Value;
            if(hash=="" && Name=="Darner" && Regex.Matches(body,@"\b[0-9a-fA-F]{64}\b").Count==1)
                hash=Regex.Match(body,@"\b[0-9a-fA-F]{64}\b").Value;
        }
        if(!Regex.IsMatch(hash,"^[0-9a-fA-F]{64}$")) throw new InvalidDataException(L.T("Нет проверяемой SHA-256","No verifiable SHA-256"));
        return new(version,url,hash.ToUpperInvariant(),asset.GetProperty("size").GetInt64(),notes,tag);
    }
    public Task Download(Release release,string path,IProgress<string> progress,System.Threading.CancellationToken cancel=default)
        =>DownloadVerified(Name,release,path,progress,cancel);

    internal static async Task DownloadVerified(string label,Release release,string path,IProgress<string> progress,System.Threading.CancellationToken cancel=default)
    {
        using var timeout=System.Threading.CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromMinutes(8));
        var token=timeout.Token;
        bool direct=false;
        for(int attempt=1;;attempt++){
            token.ThrowIfCancellationRequested();
            try {
                await DownloadOnce(label,release,path,progress,token,direct);
                return;
            } catch(Exception ex) when(attempt<4 && !token.IsCancellationRequested && RetryDownload(ex)) {
                if((ex is HttpRequestException {StatusCode:null} or EndOfStreamException or OperationCanceledException)
                    && AllowDirectRetry && DirectAssetHost(release.Url))direct=!direct;
                if(direct)progress.Report(L.En?"Retrying without proxy":"Повторная загрузка без прокси");
                else progress.Report(L.En?$"Retrying download · {attempt+1}/4":$"Повторная загрузка · {attempt+1}/4");
                await Task.Delay(1000 << (attempt-1),token);
            }
        }
    }
    static bool RetryDownload(Exception ex)=>ex switch {
        HttpRequestException e=>e.StatusCode==null || (int)e.StatusCode is 408 or 429 or >=500 and <=599,
        OperationCanceledException or EndOfStreamException=>true,
        _=>false
    };
    static bool DirectAssetHost(Uri u)=>u.Scheme=="https" && u.IsDefaultPort && u.UserInfo.Length==0 &&
        u.Host is "git.gtahub.st" or "lucia.st" or "git.vodka.build" or "api.github.com" or "github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com";

    static async Task<HttpResponseMessage> OpenAsset(Uri url,bool direct,System.Threading.CancellationToken token,bool metadata=false)
    {
        for(int hop=0;hop<=5;hop++){
            if(direct && !DirectAssetHost(url))throw new HttpRequestException("Unexpected redirect host");
            using var request=new HttpRequestMessage(HttpMethod.Get,url);
            request.Headers.Accept.ParseAdd(metadata?"*/*":"application/octet-stream");
            if(direct && !AllowDirectRetry)throw new OperationCanceledException();
            var response=await (direct?DirectMetadata:Http).SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token);
            if(!direct || (int)response.StatusCode is not (301 or 302 or 303 or 307 or 308))return response;
            using(response){
                var next=response.Headers.Location??throw new HttpRequestException("Missing redirect URL");
                url=new Uri(url,next);
            }
        }
        throw new HttpRequestException("Too many redirects");
    }
    static async Task DownloadOnce(string label,Release release,string path,IProgress<string> progress,System.Threading.CancellationToken token,bool direct)
    {
        using var response=await OpenAsset(release.Url,direct,token);
        response.EnsureSuccessStatusCode();
        if(response.RequestMessage?.RequestUri?.Scheme!="https" || release.Size is <=0 or > 1073741824) throw new InvalidDataException(L.T("Проверь размер и источник","Check size and source"));
        await using var input=await response.Content.ReadAsStreamAsync(token);
        await using var output=File.Create(path);
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] buffer=new byte[131072];
        int last=-1, count;
        while(true) {
            try { count=await input.ReadAsync(buffer,token); }
            catch(IOException ex) { throw new HttpRequestException(ex.Message,ex); }
            if(count==0)break;
            if(output.Position+count>release.Size) throw new InvalidDataException(L.T("Превышен размер файла","File size exceeded"));
            await output.WriteAsync(buffer.AsMemory(0,count),token);
            hash.AppendData(buffer,0,count);
            int pct=(int)(output.Position*100/release.Size);
            if(last!=pct) { progress.Report((L.En?$"Downloading {label} · {pct}%":$"Загрузка {label} · {pct}%")); last=pct; }
        }
        if(output.Position!=release.Size)
            throw new EndOfStreamException(L.T("Загрузка прервана до получения всего файла.","Download ended before the entire file arrived."));
        if(Convert.ToHexString(hash.GetHashAndReset())!=release.Hash)
            throw new InvalidDataException(L.T("Ошибка проверки SHA-256","SHA-256 mismatch"));
    }
    public void InstallNew(string package, Release release, string stage)
    {
        if (Digest(package)!=release.Hash || new FileInfo(package).Length!=release.Size)
            throw new InvalidDataException(L.T("Проверка загрузки не пройдена.","Download verification failed."));
        if(release.MetadataOnly)throw new InvalidDataException();
        var payload=Extract(package,stage,release.Version,true).Payload;
        string temp=Path.Combine(stage,"stamp");
        File.WriteAllLines(temp,[release.Version.ToString(),Digest(Path.Combine(payload,Path.GetFileName(Exe)))]);
        ValidateDestination();
        if(InGame) File.Move(Path.Combine(payload,Asset),Exe);
        else Directory.Move(payload,DirectoryPath);
        try { File.Move(temp,Stamp,true); }
        catch {
            if(InGame) File.Move(Exe,Path.Combine(payload,Asset));
            else Directory.Move(DirectoryPath,payload);
            throw;
        }
    }

    (string Payload,List<string> Keys) Extract(string package,string stage,BuildId version,bool first=false)
    {
        var payload=Path.Combine(stage,"payload");
        Directory.CreateDirectory(payload);
        var keys=new List<string>();
        if(Asset.EndsWith(".zip")) {
            using var zip=ZipFile.OpenRead(package);
            long total=0;
            foreach(var entry in zip.Entries) {
                var key=entry.FullName.Replace('\\','/');
                if(IsLmb) {
                    var prefix=key.IndexOf('/');
                    if(prefix<0 || !Regex.IsMatch(key[..prefix],@"^(?:larp-more-better-v[0-9.]+-universal|LarpMoreBetter-\d+(?:\.\d+){1,3})$"))throw new InvalidDataException(L.T("Изменилась структура LMB","LMB package layout changed"));
                    key=key[(prefix+1)..];
                    if(key.Length==0)continue;
                    if(!first && key is "bindings.ini" or "options.ini" or "controls.ini" or "env.ini" or "game-dir.txt")continue;
                    if(key.StartsWith("data/",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException(L.T("Неожиданные данные LMB","Unexpected LMB data"));
                }
                if((PortableLauncher || NativeLmb) && !PackagePart(key.Split('/')[0]))throw new InvalidDataException(L.T("Неизвестный компонент пакета ","Unexpected package component ")+key);
                if(key.StartsWith("/") || key.Contains("//") || !Regex.IsMatch(key,@"^[\w. ()+\-/]+$") || key.Split('/').Any(s=>s==".."||s.TrimEnd(' ','.')!=s))
                    throw new InvalidDataException(L.T("Недопустимый путь ZIP","Invalid ZIP path"));
                if(entry.Name.Length==0) continue;
                bool extra=first && (key is "LICENSE" or "THIRD_PARTY_NOTICES.md" or "README.txt" || key.StartsWith("licenses/") || key.StartsWith("scripts/") || key.StartsWith("linux/"));
                if(!extra && Name=="Foxhound" && key is not ("Foxhound.exe" or "victory.exe")) continue;
                if(!extra && Name=="Vodka" && key is not ("vodka.exe" or "vodka-launcher.exe" or "SDL3.dll" or "CHANGELOG.md" or "README.md") && !key.StartsWith("shader-replace/")) continue;
                if((total+=entry.Length)>1500000000) throw new InvalidDataException(L.T("Слишком большой архив","Archive too large"));
                var path=Path.Combine(payload,key);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                entry.ExtractToFile(path);
                keys.Add(key);
            }
            if(Name=="Vodka" && (!keys.Contains("vodka-launcher.exe") || !keys.Any(k=>k.StartsWith("shader-replace/")))) throw new InvalidDataException(L.T("Неполный комплект Vodka","Incomplete Vodka package"));
            if(Name=="Foxhound" && !keys.Contains("victory.exe")) throw new InvalidDataException(L.T("Проверь структуру Foxhound","Check Foxhound package"));
        } else {
            File.Copy(package,Path.Combine(payload,Asset));
            keys.Add(Asset);
        }
        if(!keys.Contains(Path.GetFileName(Exe))) throw new InvalidDataException(L.T("Нет EXE","Missing EXE"));
        if(Name=="Vodka") {
            keys.RemoveAll(x=>x.StartsWith("shader-replace/"));
            keys.Add("shader-replace");
        }
        if(Name=="LMB") {
            if(version.Core>=new Version(0,9))throw new InvalidDataException(Guide);
            if(!keys.Contains("bin/larp.exe"))throw new InvalidDataException(L.T("Не найден bin/larp.exe","Missing bin/larp.exe"));
            keys.RemoveAll(x=>x.StartsWith("bin/"));
            if(keys.Any(x=>x.Contains('/') || x.Equals("data",StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException(L.T("Проверь структуру LMB","Check LMB package"));
            keys.Add("bin");
            if(first && ValidGame(Game))File.WriteAllText(Path.Combine(payload,"game-dir.txt"),Game!);
        }
        if(PortableLauncher || NativeLmb){
            if(NativeLmb)CheckNativePackage(payload,keys,version);
            if(PortableLauncher){
                if(!keys.Contains(Engine!) || !keys.Any(k=>k.StartsWith("shader-replace/")))
                    throw new InvalidDataException(L.T("Неполный комплект файлов ","Incomplete package for ")+Name);
                if(first)PreparePortable(payload);
            }
            keys=keys.Select(k=>k.Split('/')[0]).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        return (payload,keys);
    }
    public void Apply(string package,Release release,BuildId current,string stage)
    {
        ValidateDestination();
        if(Digest(package)!=release.Hash || new FileInfo(package).Length!=release.Size || Installed()!=current || release.Version.CompareTo(current)<=0)
            throw new InvalidDataException(L.T("Файлы изменились. Повтори проверку.","Files changed. Check again."));
        if(release.MetadataOnly)throw new InvalidDataException();
        var (payload,keys)=Extract(package,stage,release.Version);
        foreach(var key in keys.Where(x=>x.EndsWith(".exe"))) {
            if(Process.GetProcessesByName(Path.GetFileNameWithoutExtension(key)).Length>0)
                throw new IOException(L.T("Закрой ","Close ")+key+L.T(" перед обновлением"," before updating"));
        }
        SharedSaves.Idle();
        SafeFolder(Archive);
        SafeFolder(DirectoryPath);
        if(!keys.All(Allowed))throw new InvalidDataException(L.T("Неизвестный файл в обновлении","Unrecognized update file"));
        var backup=Path.Combine(Archive,Name+" "+current+" "+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(backup);
        var undo=new Stack<Action>();
        void Move(string from,string to) {
            if(Directory.Exists(from)) Directory.Move(from,to);
            else File.Move(from,to);
        }
        try {
            foreach(var key in keys) {
                var live=Path.Combine(DirectoryPath,key);
                var old=Path.Combine(backup,key);
                var file=Path.Combine(payload,key);
                if(Path.Exists(live)) {
                    if(File.GetAttributes(live).HasFlag(FileAttributes.ReparsePoint)) throw new IOException(L.T("Ссылка вместо файла ","Unexpected file link: ")+key);
                    Move(live,old);
                    undo.Push(()=>Move(old,live));
                }
                Move(file,live);
                undo.Push(()=>Move(live,file));
            }
            var saved=new RestorePoint(current.ToString(),release.Version.ToString(),DirectoryPath,
                keys.ToDictionary(k=>k,k=>FingerprintAt(Path.Combine(backup,k))),
                keys.ToDictionary(k=>k,k=>FingerprintAt(Path.Combine(DirectoryPath,k))));
            var manifest=Path.Combine(backup,Manifest);
            File.WriteAllText(manifest,JsonSerializer.Serialize(saved));
            undo.Push(()=>File.Delete(manifest));
            File.WriteAllLines(Stamp+".tmp",[release.Version.ToString(),Digest(Exe)]);
            File.Move(Stamp+".tmp",Stamp,true);
        } catch {
            while(undo.TryPop(out var revert)) revert();
            throw;
        }
    }
}
