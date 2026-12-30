// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Launch;

internal static partial class SharedSaves
{
    internal static readonly string Root=Path.Combine(Port.Root,"Shared-GTA6-Saves");
    internal static readonly string[] Parts=["saves","storage"];
    static readonly string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    internal static string Folder(Port p)
    {
        string home=p.Name switch {
            "Darner"=>Path.Combine(Local,"darner"),
            "Foxhound"=>Path.Combine(Local,"victory"),
            _=>p.DirectoryPath
        };
        return Path.Combine(home,"data","7952987A");
    }
    static bool Link(string path)=>new DirectoryInfo(path).LinkTarget!=null;
    internal static bool Connected(string dir)=>Parts.All(n=>{
        var path=Path.Combine(dir,n);
        return Directory.Exists(path) && Link(path) &&
            string.Equals(Directory.ResolveLinkTarget(path,true)?.FullName,Path.Combine(Root,n),StringComparison.OrdinalIgnoreCase);
    });
    static void Plain(string path)
    {
        if(Link(path)||File.Exists(path))throw new IOException(L.T("Проверь нестандартный путь: ","Check this path: ")+path);
    }
    static IEnumerable<string> Files(string dir)
    {
        Plain(dir);
        if(!Directory.Exists(dir))yield break;
        foreach(var path in Directory.EnumerateFileSystemEntries(dir)){
            var attr=File.GetAttributes(path);
            if(attr.HasFlag(FileAttributes.ReparsePoint))throw new IOException(L.T("Вложенная ссылка: ","Nested link: ")+path);
            if(attr.HasFlag(FileAttributes.Directory)){
                foreach(var file in Files(path))yield return file;
            }else yield return path;
        }
    }
    internal static int Slots(string dir)=>Files(Path.Combine(dir,"saves"))
        .Where(f=>Path.GetFileName(f)=="manifest")
        .Select(f=>Directory.GetParent(f)?.Parent?.Name)
        .Where(n=>n?.StartsWith("SARC")==true).Distinct().Count();
    static string Hash(string path){
        using var stream=File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
    static void Snapshot(string source,string dest,string suffix="")
    {
        foreach(var part in Parts){
            Directory.CreateDirectory(Path.Combine(dest,part));
            var from=Path.Combine(source,part+suffix);
            foreach(var file in Files(from)){
                var copy=Path.Combine(dest,part,Path.GetRelativePath(from,file));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(file,copy);
                if(Hash(copy)!=Hash(file))throw new IOException(L.T("Не удалось сверить копию: ","Could not verify copy: ")+file);
            }
        }
    }
    internal static void Idle()
    {
        foreach(var name in new[]{"darner","MiniXS","victory","Foxhound","vodka","vodka-launcher","larp","larp-znver5","larp-launcher","game_scarlett_master","tequila","tequila-launcher","vodka-continued","vodka-continued-launcher","mandy-launcher","leonida","Suspect-Launcher"})
            if(Process.GetProcessesByName(name).Length!=0)throw new IOException(L.T("Сначала закрой ","Close ")+name+L.T(" и игру."," and the game first."));
    }
    static void Junction(string path,string target)
    {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe")){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true
        };
        info.Environment["HUB_LINK"]=path;
        info.Environment["HUB_DEST"]=target;
        foreach(string arg in new[]{"-NoProfile","-NonInteractive","-Command",
            "$ErrorActionPreference='Stop'; New-Item -ItemType Junction -Path $env:HUB_LINK -Target $env:HUB_DEST | Out-Null"})
            info.ArgumentList.Add(arg);
        using var job=Process.Start(info)!;
        var error=job.StandardError.ReadToEnd();
        job.WaitForExit();
        if(job.ExitCode!=0)throw new IOException(L.T("Не удалось подключить ","Could not link ")+path+" "+error);
    }
    internal static string Physical(string dir)
    {
        var path=Path.GetPathRoot(dir)!;
        foreach(var part in dir[path.Length..].Split(Path.DirectorySeparatorChar)){
            path=Path.Combine(path,part);
            if(Directory.Exists(path)&&Link(path))path=Directory.ResolveLinkTarget(path,true)!.FullName;
        }
        return path;
    }
    const string Marker=".hub-save-link";
    internal static string? Previous(string dir)
    {
        var marker=Path.Combine(dir,Marker);
        var id=File.Exists(marker)?File.ReadAllText(marker):
            Directory.EnumerateDirectories(dir,"*.before-*")
                .Select(Path.GetFileName)
                .Where(n=>n!.StartsWith("saves.before-")||n.StartsWith("storage.before-"))
                .Select(n=>n!.Split(".before-")[1]).OrderDescending(StringComparer.Ordinal).FirstOrDefault();
        if(id==null || !System.Text.RegularExpressions.Regex.IsMatch(id,@"^\d{8}-\d{6}-[a-f0-9]{8}\z"))return null;
        var saves=Path.Combine(dir,"saves.before-"+id);
        return Files(saves).Any(f=>Path.GetFileName(f)=="manifest" &&
            Directory.GetParent(f)?.Parent?.Name.StartsWith("SARC")==true)?id:null;
    }

    internal static string Disconnect(string dir,string? restore)
    {
        Idle();
        Plain(Root);
        if(!Connected(dir))throw new IOException(L.T("Подключение изменилось. Проверь пути.","Link changed. Check the paths."));
        if(restore!=null && Previous(dir)!=restore)throw new IOException(L.T("Прежний профиль недоступен.","Previous profile unavailable."));
        string id=DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..8];
        var backups=Path.Combine(Port.Root,"Save Backups");
        Plain(backups);
        var backup=Path.Combine(backups,id);
        Snapshot(Root,backup);
        var stage=Path.Combine(dir,".detach-"+id);
        if(Path.Exists(stage))throw new IOException(L.T("Временная папка занята.","Temporary folder in use."));
        Snapshot(restore==null?backup:dir,stage,restore==null?"":".before-"+restore);
        if(Slots(stage)==0)throw new IOException(L.T("Нет сохранений для переноса.","No saves to transfer."));
        Idle();
        if(!Connected(dir))throw new IOException(L.T("Подключение изменилось.","Link changed."));
        var undo=new Stack<Action>();
        try {
            foreach(var part in Parts){
                var live=Path.Combine(dir,part);
                var hold=Path.Combine(stage,part+".link");
                var local=Path.Combine(stage,part);
                Directory.Move(live,hold);
                undo.Push(()=>Directory.Move(hold,live));
                Directory.Move(local,live);
                undo.Push(()=>Directory.Move(live,local));
            }
        } catch {
            while(undo.TryPop(out var revert))revert();
            throw;
        }
        foreach(var part in Parts)Directory.Delete(Path.Combine(stage,part+".link"));
        Directory.Delete(stage);
        return backup;
    }
    internal static string Sync(string? dir,bool create)
    {
        Idle();
        Plain(Root);
        var source=create?dir!:Root;
        if(create && Path.Exists(Root))throw new IOException(L.T("Общая папка уже существует.","Shared folder already exists."));
        if(Slots(source)==0)throw new IOException(L.T("Не найдены слоты игры.","No save slots found."));
        string id=DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..8];
        var backups=Path.Combine(Port.Root,"Save Backups");
        Plain(backups);
        var backup=Path.Combine(backups,id);
        Snapshot(source,backup);
        if(dir==null)return backup;
        if(!create)Snapshot(dir,Path.Combine(backup,"previous-local"));
        if(create){
            var stage=Path.Combine(backups,"pending-"+id);
            Snapshot(backup,stage);
            Directory.Move(stage,Root);
        }
        Directory.CreateDirectory(dir);
        Idle();
        var undo=new Stack<Action>();
        try {
            foreach(var part in Parts){
                var live=Path.Combine(dir,part);
                var old=live+".before-"+id;
                Plain(live);
                if(Directory.Exists(live)){
                    Directory.Move(live,old);
                    undo.Push(()=>Directory.Move(old,live));
                }
                Junction(live,Path.Combine(Root,part));
                undo.Push(()=>{if(Link(live))Directory.Delete(live);});
            }
            if(!Connected(dir))throw new IOException(L.T("Пути сохранений не совпадают.","Save paths do not match."));
            var marker=Path.Combine(dir,Marker);
            var temp=marker+"-"+id;
            File.WriteAllText(temp,id);
            File.Move(temp,marker,true);
        }catch{
            while(undo.TryPop(out var revert))revert();
            throw;
        }
        return backup;
    }
}

public partial class Main
{
    void RefreshSaves()
    {
        SaveRows.Children.Clear();
        BackupSaves.IsEnabled=false;
        try {
            bool shared=Directory.Exists(SharedSaves.Root);
            int slots=SharedSaves.Slots(SharedSaves.Root);
            BackupSaves.IsEnabled=slots>0;
            SaveHint.Text=shared?(L.En?$"Shared slots: {slots}. Only play one build at a time.":$"Слотов в общей папке: {slots}. Играй только в одной сборке за раз."):
                L.T("Выбери сборку с нужным прогрессом, затем подключи остальные.","Choose the build with your progress, then link the others.");
            foreach(var p in Port.All.Where(p=>File.Exists(p.Exe)&&p.ManagedData).OrderBy(p=>p.Name)){
                var dir=SharedSaves.Folder(p);
                var row=new DockPanel {Margin=new Thickness(0,6,0,0),ToolTip=dir};
                var button=new Button {MinWidth=135,Height=34};
                DockPanel.SetDock(button,Dock.Right);
                row.Children.Add(button);
                var text=new TextBlock {VerticalAlignment=VerticalAlignment.Center,Text=p.Name};
                row.Children.Add(text);
                SaveRows.Children.Add(row);
                try {
                    bool linked=SharedSaves.Connected(dir);
                    int local=linked?0:SharedSaves.Slots(dir);
                    button.Content=linked?L.T("Отключить","Unlink"):shared?L.T("Подключить","Link"):L.T("Сделать общей","Use as shared");
                    button.IsEnabled=linked || (shared?slots>0:local>0);
                    if(linked){text.Text+=L.T("  ·  общие","  ·  shared");text.SetResourceReference(TextBlock.ForegroundProperty,"Accent");}
                    else text.Text+=local==0?L.T("  ·  нет слотов","  ·  no slots"):(L.En?$"  ·  local slots: {local}":$"  ·  своих слотов: {local}");
                    button.Click+=async (_,_)=>await SaveAction(p,linked);
                }catch(Exception e){button.IsEnabled=false;button.Content=L.T("Проверить путь","Check path");row.ToolTip=e.Message;}
            }
        }catch(Exception e){SaveHint.Text=e.Message;}
    }

    async Task SaveAction(Port? port,bool detach=false)
    {
        if(installing || checking || pendingDialog!=null)return;
        if(port!=null && !port.ManagedData){RefreshSaves();return;}
        var path=port==null?null:SharedSaves.Folder(port);
        bool create=!Directory.Exists(SharedSaves.Root);
        string? restore=null;
        if(detach && port!=null && path!=null) {
            try {
                var physical=SharedSaves.Physical(path);
                var alias=Port.All.FirstOrDefault(p=>p!=port && File.Exists(p.Exe) && p.ManagedData &&
                    string.Equals(physical,SharedSaves.Physical(SharedSaves.Folder(p)),StringComparison.OrdinalIgnoreCase));
                if(alias!=null){
                    await Prompt(L.T("Общая папка данных","Shared data folder"),port.Name+L.T(" и "," and ")+alias.Name+L.T(" используют одну папку данных. Отдельное отключение затронет обе сборки. Сначала раздели их папки данных."," use the same data folder. Unlinking affects both builds. Separate their data folders first."));
                    return;
                }
                var previous=SharedSaves.Previous(path);
                string details=L.T("По умолчанию сборка получит отдельную копию текущего прогресса. Остальные сборки продолжат играть с общими сохранениями.","By default this build gets a separate copy of the current progress. Other builds keep using shared saves.");
                details+=previous==null?L.T("\n\nПрежних слотов не найдено.","\n\nNo previous slots found."):L.T("\n\nПоставь галочку, чтобы вместо текущих слотов вернуть прежние от ","\n\nCheck the box to restore previous slots from ")+previous[6..8]+"."+previous[4..6]+"."+previous[..4]+".";
                if(!await Prompt(L.T("Отключить ","Unlink ")+port.Name+"?",details,L.T("Отключить","Unlink"),restore:previous!=null))return;
                if(RestoreLocal.IsChecked==true)restore=previous;
            }catch(Exception e){await Prompt(L.T("Ошибка проверки","Check failed"),e.Message);return;}
        }
        if(!detach && port!=null && !await Prompt(create?L.T("Создать общие сохранения?","Create shared saves?"):L.T("Подключить ","Link ")+port.Name+"?",
            (create?L.T("За основу будет взят прогресс ","Use progress from ")+port.Name+".":L.T("Прогресс этой сборки заменится общим. Слоты не объединяются.","Shared progress will replace this build's progress. Slots will not merge."))+
            "\n\n"+path+L.T("\n\nСтарые файлы сохранятся отдельно. После подключения изменения и удаления видны всем подключённым сборкам. Закрой игру и лаунчеры.","\n\nOld files will be saved separately. Changes and deletions affect all linked builds. Close the game and launchers."),L.T("Продолжить","Continue")))return;
        installing=true;
        State();
        SettingsPane.IsEnabled=false;
        SaveHint.Text=L.T("Проверяю файлы и создаю копию…","Checking files and creating backup…");
        string title,message;
        try {
            string backup=await Task.Run(()=>detach?SharedSaves.Disconnect(path!,restore):SharedSaves.Sync(path,create));
            title=detach?L.T("Сохранения отключены","Saves unlinked"):port==null?L.T("Копия создана","Backup created"):L.T("Сохранения подключены","Saves linked");
            message=L.T("Резервная копия проверена.\n","Backup verified.\n")+backup;
        }catch(Exception e){title=L.T("Операция не завершена","Operation incomplete");message=e.GetBaseException().Message;}
        finally {
            SettingsPane.IsEnabled=true;
            installing=false;
            State();
            RefreshSaves();
        }
        await Prompt(title,message);
    }
}
