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

internal static class SharedSaves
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
        if(Link(path)||File.Exists(path))throw new IOException("Проверь нестандартный путь: "+path);
    }
    static IEnumerable<string> Files(string dir)
    {
        Plain(dir);
        if(!Directory.Exists(dir))yield break;
        foreach(var path in Directory.EnumerateFileSystemEntries(dir)){
            var attr=File.GetAttributes(path);
            if(attr.HasFlag(FileAttributes.ReparsePoint))throw new IOException("Вложенная ссылка: "+path);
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
    static void Snapshot(string source,string dest)
    {
        foreach(var part in Parts){
            Directory.CreateDirectory(Path.Combine(dest,part));
            foreach(var file in Files(Path.Combine(source,part))){
                var copy=Path.Combine(dest,Path.GetRelativePath(source,file));
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(file,copy);
                if(Hash(copy)!=Hash(file))throw new IOException("Не удалось сверить копию: "+file);
            }
        }
    }
    static void Idle()
    {
        foreach(var name in new[]{"darner","MiniXS","victory","Foxhound","vodka","vodka-launcher","larp","larp-znver5","larp-launcher","game_scarlett_master"})
            if(Process.GetProcessesByName(name).Length!=0)throw new IOException("Сначала закрой "+name+" и игру.");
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
        if(job.ExitCode!=0)throw new IOException("Не удалось подключить "+path+" "+error);
    }
    internal static string Sync(string? dir,bool create)
    {
        Idle();
        Plain(Root);
        var source=create?dir!:Root;
        if(create && Path.Exists(Root))throw new IOException("Общая папка уже существует.");
        if(Slots(source)==0)throw new IOException("Не найдены слоты игры.");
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
            if(!Connected(dir))throw new IOException("Пути сохранений не совпадают.");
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
            SaveHint.Text=shared?$"Слотов в общей папке: {slots}. Играй только в одной сборке за раз.":
                "Выбери сборку с нужным прогрессом, затем подключи остальные.";
            foreach(var p in Port.All.Where(p=>File.Exists(p.Exe))){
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
                    button.Content=linked?"Подключено":shared?"Подключить":"Сделать общей";
                    button.IsEnabled=!linked && (shared?slots>0:local>0);
                    if(linked)text.SetResourceReference(TextBlock.ForegroundProperty,"Accent");
                    else text.Text+=local==0?"  ·  нет слотов":$"  ·  своих слотов: {local}";
                    button.Click+=async (_,_)=>await SaveAction(p);
                }catch(Exception e){button.IsEnabled=false;button.Content="Проверить путь";row.ToolTip=e.Message;}
            }
        }catch(Exception e){SaveHint.Text=e.Message;}
    }

    async Task SaveAction(Port? port)
    {
        if(installing || checking || pendingDialog!=null)return;
        var path=port==null?null:SharedSaves.Folder(port);
        bool create=!Directory.Exists(SharedSaves.Root);
        if(port!=null && !await Prompt(create?"Создать общие сохранения?":"Подключить "+port.Name+"?",
            (create?"За основу будет взят прогресс "+port.Name+".":"Прогресс этой сборки заменится общим. Слоты не объединяются.")+
            "\n\n"+path+"\n\nСтарые файлы сохранятся отдельно. После подключения изменения и удаления видны всем подключённым сборкам. Закрой игру и лаунчеры.","Продолжить"))return;
        installing=true;
        State();
        SettingsPane.IsEnabled=false;
        SaveHint.Text="Проверяю файлы и создаю копию…";
        string title,message;
        try {
            string backup=await Task.Run(()=>SharedSaves.Sync(path,create));
            title=port==null?"Копия создана":"Сохранения подключены";
            message="Резервная копия проверена.\n"+backup;
        }catch(Exception e){title="Операция не завершена";message=e.GetBaseException().Message;}
        finally {
            SettingsPane.IsEnabled=true;
            installing=false;
            State();
            RefreshSaves();
        }
        await Prompt(title,message);
    }
}
