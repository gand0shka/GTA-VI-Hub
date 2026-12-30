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
    static readonly Version HubBuild=typeof(Main).Assembly.GetName().Version!;
    static readonly Version HubCurrent=Version.Parse(HubBuild.ToString(3));
    static readonly Port HubSource=new("GTA VI Hub",HubExe,"gand0shka/GTA-VI-Hub","GTA-VI-Hub-win-x64.zip","","");
    Release? available;
    CancellationTokenSource? hubCancel;

    void InitHubUpdate()
    {
        HubVersion.Text="GTA VI Hub  "+HubBuild.ToString(HubBuild.Revision==0?3:4);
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
        HubState.ToolTip=null;
        HubState.Text=L.T("Проверяю GitHub…","Checking GitHub…");
        try {
            var release=await HubSource.Latest(new BuildId(HubCurrent));
            available=release.Version.Core>HubCurrent?release:null;
            HubUpdate.Content=available==null?L.T("Проверить","Check"):L.T("Обновить хаб","Update hub");
            HubState.Text=available==null?L.T("Установлена последняя версия","Up to date"):(L.En?$"Available {release.Tag} · {release.Size/1048576d:F1} MB":$"Доступна {release.Tag} · {release.Size/1048576d:F1} МБ");
            if(available!=null) {
                UpdateDot.Visibility=Visibility.Visible;
                Options.ToolTip=L.T("Настройки · обновить хаб до ","Settings · update hub to ")+release.Tag;
            }
            else {
                UpdateDot.Visibility=Visibility.Collapsed;
                Options.SetResourceReference(ToolTipProperty,"Ui19");
            }
        } catch(Exception e) {
            HubState.Text=L.T("Не удалось проверить GitHub. Повтори позже.","Could not check GitHub. Try again later.");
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
            await Prompt(L.T("Обновление хаба","Hub update"),L.T("Запусти GTA VI Hub.exe из папки программы.","Run GTA VI Hub.exe from the application folder."));return;
        }
        if(!await Prompt(L.T("Обновить хаб до ","Update hub to ")+release.Tag+"?",
            L.T("Хаб перезапустится. Сохранённые настройки и ярлыки останутся на месте. Несохранённые изменения настроек будут потеряны.\n\n","The hub will restart. Saved settings and shortcuts will stay in place. Unsaved changes will be lost.\n\n")+release.Notes,L.T("Обновить","Update"),cancelLabel:startupOffer?L.T("Позже","Later"):L.T("Отмена","Cancel")))return;
        if(startupOffer)OpenSettings();
        NetworkTab.IsChecked=true;
        SettingsNav.IsEnabled=false;
        installing=true;
        State();
        SaveSettings.IsEnabled=CancelSettings.IsEnabled=PickGame.IsEnabled=false;
        var stage=Path.Combine(Port.Folder,".hub-"+Guid.NewGuid().ToString("N"));
        bool done=false;
        using var cancel=new CancellationTokenSource();
        try {
            Directory.CreateDirectory(stage);
            hubCancel=cancel;
            HubUpdate.Content=L.T("Отменить","Cancel");
            var zip=Path.Combine(stage,HubSource.Asset);
            await Port.DownloadVerified(L.T("хаба","hub"),release,zip,new Progress<string>(s=>{
                if(hubCancel==cancel)HubState.Text=s;
            }),cancel.Token);
            cancel.Token.ThrowIfCancellationRequested();
            hubCancel=null;
            HubUpdate.IsEnabled=false;
            HubState.Text=L.T("Проверяю новую версию…","Verifying new version…");
            await Task.Run(()=>ReplaceHub(stage,zip,release.Version.Core));
            done=true;
        } catch(OperationCanceledException) when(cancel.IsCancellationRequested) {
            HubState.Text=L.T("Загрузка отменена","Download canceled");
        } catch(Exception e) {
            HubState.Text=L.T("Обновление не установлено","Update not installed");
            await Prompt(L.T("Ошибка обновления","Update failed"),e.GetBaseException().Message);
        } finally {
            hubCancel=null;
            try {Directory.Delete(stage,true);}catch(Exception e){Debug.WriteLine(e);}
            installing=false;
            SettingsNav.IsEnabled=SaveSettings.IsEnabled=CancelSettings.IsEnabled=PickGame.IsEnabled=HubUpdate.IsEnabled=true;
            HubUpdate.Content=L.T("Обновить хаб","Update hub");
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
                var entry=archive.GetEntry(name)??throw new InvalidDataException(L.T("Нет файла ","Missing file ")+name);
                if(entry.Length<=0 || entry.Length>(name==HubExe?300_000_000:8_000_000))throw new InvalidDataException(name);
                entry.ExtractToFile(Path.Combine(stage,name));
            }
        }
        var fresh=Path.Combine(stage,HubExe);
        var version=FileVersionInfo.GetVersionInfo(fresh);
        if(new Version(version.FileMajorPart,version.FileMinorPart,version.FileBuildPart)!=expected)
            throw new InvalidDataException(L.T("Версия EXE не совпадает с релизом.","EXE version does not match the release."));
        using var test=Process.Start(new ProcessStartInfo(fresh,"--probe-hub"){WorkingDirectory=stage,UseShellExecute=false});
        if(test==null || !test.WaitForExit(30000) || test.ExitCode!=0)throw new IOException(L.T("Самопроверка хаба не прошла.","Hub self-test failed."));
        var backup=Directory.CreateDirectory(Path.Combine(Port.Folder,"Hub-backup-"+HubCurrent+"-"+Guid.NewGuid().ToString("N")[..8])).FullName;
        var undo=new System.Collections.Generic.Stack<Action>();
        try {
            foreach(var name in names){
                var live=Path.Combine(Port.Folder,name);
                var old=Path.Combine(backup,name);
                if(File.Exists(live)){
                    if(File.GetAttributes(live).HasFlag(FileAttributes.ReparsePoint))throw new IOException(L.T("Ссылка вместо ","Unexpected link at ")+name);
                    File.Move(live,old);
                    undo.Push(()=>File.Move(old,live));
                }
                var file=Path.Combine(stage,name);
                File.Move(file,live);
                undo.Push(()=>File.Move(live,file));
            }
            using var next=Process.Start(new ProcessStartInfo(Path.Combine(Port.Folder,HubExe),"--restart-hub "+Environment.ProcessId)
                {WorkingDirectory=Port.Folder,UseShellExecute=false});
            if(next==null || next.WaitForExit(1000))throw new IOException(L.T("Не удалось перезапустить хаб.","Could not restart hub."));
        } catch {
            while(undo.TryPop(out var revert))revert();
            throw;
        }
    }
}
