// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Launch;

public partial class Main
{
    const string HubExe="GTA VI Hub.exe";
    static readonly Version HubCurrent=Version.Parse(typeof(Main).Assembly.GetName().Version!.ToString(3));
    static readonly Port HubSource=new("GTA VI Hub",HubExe,"gand0shka/GTA-VI-Hub","GTA-VI-Hub-win-x64.zip","","");
    Release? available;
    CancellationTokenSource? hubCancel;

    void InitHubUpdate()
    {
        HubVersion.Text="GTA VI Hub  "+HubCurrent;
        HubUpdate.Click+=async (_,_)=>{
            if(hubCancel!=null){hubCancel.Cancel();return;}
            if(available is {} release)await Upgrade(release);
            else await CheckHub();
        };
    }

    internal async Task CheckHub()
    {
        if(!HubUpdate.IsEnabled || installing)return;
        HubUpdate.IsEnabled=false;
        HubState.Text="Проверяю GitHub…";
        try {
            var release=await HubSource.Latest(HubCurrent);
            available=release.Version>HubCurrent?release:null;
            HubUpdate.Content=available==null?"Проверить":"Обновить хаб";
            HubState.Text=available==null?"Установлена последняя версия":$"Доступна {release.Tag} · {release.Size/1048576d:F1} МБ";
            if(available!=null) {
                Options.Content="↑";
                Options.FontFamily=FontFamily;
                Options.ToolTip="Настройки · обновить хаб до "+release.Tag;
            }
        } catch(Exception e) {
            HubState.Text="Не удалось проверить GitHub. Повтори позже.";
            HubState.ToolTip=e.Message;
        } finally {HubUpdate.IsEnabled=true;}
    }

    bool offered;

    async Task OfferHubUpdate()
    {
        if(available==null || offered)return;
        while(IsLoaded && !offered && (Intro.IsVisible || pendingDialog!=null || !Library.IsEnabled || checking || installing || labBusy))
            await Task.Delay(150);
        if(IsLoaded && !offered && available is {} release)await Upgrade(release,true);
    }

    async Task Upgrade(Release release,bool startupOffer=false)
    {
        if(installing || checking)return;
        offered=true;
        if(!string.Equals(Environment.ProcessPath,Path.Combine(Port.Folder,HubExe),StringComparison.OrdinalIgnoreCase)){
            await Prompt("Обновление хаба","Запусти GTA VI Hub.exe из папки программы.");return;
        }
        if(!await Prompt("Обновить хаб до "+release.Tag+"?",
            "Хаб перезапустится. Сохранённые настройки и ярлыки останутся на месте. Несохранённые изменения настроек будут потеряны.\n\n"+release.Notes,"Обновить",cancelLabel:startupOffer?"Позже":"Отмена"))return;
        if(startupOffer)OpenSettings();
        installing=true;
        State();
        SaveSettings.IsEnabled=CancelSettings.IsEnabled=PickGame.IsEnabled=false;
        var stage=Path.Combine(Port.Folder,".hub-"+Guid.NewGuid().ToString("N"));
        bool done=false;
        using var cancel=new CancellationTokenSource();
        try {
            Directory.CreateDirectory(stage);
            hubCancel=cancel;
            HubUpdate.Content="Отменить";
            var zip=Path.Combine(stage,HubSource.Asset);
            await Port.DownloadVerified("хаба",release,zip,new Progress<string>(s=>{
                if(hubCancel==cancel)HubState.Text=s;
            }),cancel.Token);
            cancel.Token.ThrowIfCancellationRequested();
            hubCancel=null;
            HubUpdate.IsEnabled=false;
            HubState.Text="Проверяю новую версию…";
            await Task.Run(()=>ReplaceHub(stage,zip,release.Version));
            done=true;
        } catch(OperationCanceledException) when(cancel.IsCancellationRequested) {
            HubState.Text="Загрузка отменена";
        } catch(Exception e) {
            HubState.Text="Обновление не установлено";
            await Prompt("Ошибка обновления",e.GetBaseException().Message);
        } finally {
            hubCancel=null;
            try {Directory.Delete(stage,true);}catch(Exception e){Debug.WriteLine(e);}
            installing=false;
            SaveSettings.IsEnabled=CancelSettings.IsEnabled=PickGame.IsEnabled=HubUpdate.IsEnabled=true;
            HubUpdate.Content="Обновить хаб";
            State();
        }
        if(done)Application.Current.Shutdown();
    }

    internal static void ReplaceHub(string stage,string zip,Version expected)
    {
        string[] names=[HubExe,"HubTheme0.ico","HubTheme1.ico","HubTheme2.ico","README.md","LICENSE",
            "netcore-LICENSE.TXT","netcore-THIRD-PARTY-NOTICES.TXT","windowsdesktop-LICENSE"];
        using(var archive=ZipFile.OpenRead(zip)){
            foreach(var name in names){
                var entry=archive.GetEntry(name)??throw new InvalidDataException("Нет файла "+name);
                if(entry.Length<=0 || entry.Length>(name==HubExe?300_000_000:8_000_000))throw new InvalidDataException(name);
                entry.ExtractToFile(Path.Combine(stage,name));
            }
        }
        var fresh=Path.Combine(stage,HubExe);
        var version=FileVersionInfo.GetVersionInfo(fresh);
        if(new Version(version.FileMajorPart,version.FileMinorPart,version.FileBuildPart)!=expected)
            throw new InvalidDataException("Версия EXE не совпадает с релизом.");
        using var test=Process.Start(new ProcessStartInfo(fresh,"--probe-hub"){WorkingDirectory=stage,UseShellExecute=false});
        if(test==null || !test.WaitForExit(30000) || test.ExitCode!=0)throw new IOException("Самопроверка хаба не прошла.");
        var backup=Directory.CreateDirectory(Path.Combine(Port.Folder,"Hub-backup-"+HubCurrent+"-"+Guid.NewGuid().ToString("N")[..8])).FullName;
        var undo=new System.Collections.Generic.Stack<Action>();
        try {
            foreach(var name in names){
                var live=Path.Combine(Port.Folder,name);
                var old=Path.Combine(backup,name);
                if(File.Exists(live)){
                    if(File.GetAttributes(live).HasFlag(FileAttributes.ReparsePoint))throw new IOException("Ссылка вместо "+name);
                    File.Move(live,old);
                    undo.Push(()=>File.Move(old,live));
                }
                var file=Path.Combine(stage,name);
                File.Move(file,live);
                undo.Push(()=>File.Move(live,file));
            }
            using var next=Process.Start(new ProcessStartInfo(Path.Combine(Port.Folder,HubExe),"--restart-hub "+Environment.ProcessId)
                {WorkingDirectory=Port.Folder,UseShellExecute=false});
            if(next==null || next.WaitForExit(1000))throw new IOException("Не удалось перезапустить хаб.");
        } catch {
            while(undo.TryPop(out var revert))revert();
            throw;
        }
    }
}
