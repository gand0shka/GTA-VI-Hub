// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Launch;

public partial class Main
{
    CancellationTokenSource? activeDownload;

    void InitCatalog()
    {
        Catalog.Click+=(_,_)=>{
            Library.IsEnabled=false;
            CatalogPane.Visibility=Visibility.Visible;
            FillCatalog();
            CatalogBack.Focus();
        };
        CatalogBack.Click+=(_,_)=>{
            if(activeDownload!=null) activeDownload.Cancel();
            else if(!installing) ClosePanel();
        };
    }

    void FillCatalog()
    {
        CatalogRows.Children.Clear();
        CatalogStatus.Text=L.T("Darner устанавливается в папку игры. Остальные сборки — рядом с папкой хаба.","Darner installs in the game folder. Other builds install beside the hub folder.");
        foreach(var port in Port.All) {
            var present=File.Exists(port.Exe);
            var linked=present && items.Any(i=>i.Port==port && File.Exists(i.Target));
            var action=new Button {
                Content=linked?L.T("В библиотеке","In library"):present?L.T("Добавить в хаб","Add to hub"):L.T("Скачать","Download"),
                IsEnabled=!linked, MinWidth=148, VerticalAlignment=VerticalAlignment.Center
            };
            var row=new DockPanel();
            DockPanel.SetDock(action,Dock.Right);
            row.Children.Add(action);
            var text=new StackPanel { Margin=new Thickness(0,0,12,0) };
            var title=new TextBlock { Text=port.Name, FontSize=20, FontWeight=FontWeights.Medium };
            title.SetResourceReference(TextBlock.ForegroundProperty,"Accent");
            text.Children.Add(title);
            var source=port.Github?"GitHub":port.Repo.StartsWith("github/")?L.T("Зеркало GTA HUB","GTA HUB mirror"):"GTA HUB";
            var detail=new TextBlock { TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0) };
            detail.SetResourceReference(TextBlock.ForegroundProperty,"Muted");
            text.Children.Add(detail);
            string hint=port.Name switch {
                "Darner" => Port.ValidGame(Port.Game)?Port.Game!:L.T("Перед установкой выбери папку игры","Select a game folder before installing"),
                "MiniXS" => L.T("Запуск с путём к игре из настроек хаба","Uses the game folder from Settings"),
                "LMB" => L.T("Larp More Better · отдельный лаунчер и собственные настройки","Larp More Better · standalone launcher with its own settings"),
                "Foxhound" => L.T("Выбери Game folder в Foxhound. Профиль игры поставляется отдельно.","Set Game folder in Foxhound. The title profile is distributed separately."),
                _ => L.T("В Vodka выбери папку на вкладке Play и проверь Runtimes.","In Vodka, select the folder under Play and check Runtimes.")
            };
            text.Children.Add(new TextBlock {Text=hint,ToolTip=hint,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});
            row.Children.Add(text);
            var border=new Border { Child=row, Padding=new Thickness(18), Margin=new Thickness(0,0,0,8), CornerRadius=new CornerRadius(10) };
            border.SetResourceReference(BackgroundProperty,"Panel");
            CatalogRows.Children.Add(border);
            if(present) {
                detail.Text=source+L.T(" · Уже установлена"," · Installed");
                action.Click+=async (_,_)=>await GetBuild(port,null);
            } else {
                action.IsEnabled=false;
                detail.Text=source+L.T(" · Проверяю версию…"," · Checking version…");
                _=LoadRelease();
            }
            async Task LoadRelease()
            {
                action.IsEnabled=false;
                action.Click-=Retry;
                try {
                    var release=await port.Latest(null);
                    detail.Text=(L.En?$"{source} · {release.Tag} · {release.Size/1048576d:F1} MB":$"{source} · {release.Tag} · {release.Size/1048576d:F1} МБ");
                    action.Content=L.T("Скачать","Download");
                    action.Click+=async (_,_)=>await GetBuild(port,release);
                } catch(Exception e) {
                    detail.Text=source+" · "+(e is OperationCanceledException?L.T("Время ожидания истекло","Request timed out"):e.GetBaseException().Message);
                    action.Content=L.T("Повторить","Retry");
                    action.Click+=Retry;
                }
                action.IsEnabled=true;
            }
            void Retry(object sender,RoutedEventArgs e)=>_=LoadRelease();
        }
    }

    async Task GetBuild(Port port,Release? release)
    {
        if(installing || checking)return;
        if(port.Name is "Darner" or "MiniXS" or "LMB" && !Port.ValidGame(Port.Game)) {
            if(!await EnsureGame())return;
            FillCatalog();
            if(File.Exists(port.Exe))release=null;
            else if(release==null)return;
        }
        if(release!=null && !await Prompt(L.T("Скачать ","Download ")+port.Name+"?",
            (L.En?$"{release.Tag} · {release.Size/1048576d:F1} MB\n{release.Url.Host} / {port.Repo}\n\nInstall folder\n{port.DirectoryPath}\n\nThe hub verifies SHA-256 and adds a shortcut. The build will not launch automatically.":$"{release.Tag} · {release.Size/1048576d:F1} МБ\n{release.Url.Host} / {port.Repo}\n\nПапка установки\n{port.DirectoryPath}\n\nХаб проверит SHA-256 и добавит ярлык. Сборка не запустится автоматически."),L.T("Скачать","Download")))return;
        installing=true;
        State();
        CatalogRows.IsEnabled=false;
        var stage=Path.Combine(port.StageRoot,".hub-"+Guid.NewGuid().ToString("N"));
        bool added=false;
        try {
            if(release!=null) {
                port.ValidateDestination();
                if(Path.Exists(port.InGame?port.Exe:port.DirectoryPath))
                    throw new IOException(L.T("Папка уже занята. Чтобы сохранить её содержимое, выбери существующий EXE через «Добавить сборку» или переименуй папку.","Folder already in use. Select the existing EXE via Add build or rename the folder."));
                Directory.CreateDirectory(stage);
                var package=Path.Combine(stage,port.Asset);
                using var cancel=new CancellationTokenSource();
                activeDownload=cancel;
                CatalogBack.Content=L.T("Отменить","Cancel");
                CatalogStatus.Text=L.T("Подключаюсь к ","Connecting to ")+release.Url.Host+"…";
                await port.Download(release,package,new Progress<string>(s=>{
                    if(activeDownload==cancel) CatalogStatus.Text=s;
                }),cancel.Token);
                cancel.Token.ThrowIfCancellationRequested();
                activeDownload=null;
                CatalogBack.IsEnabled=false;
                CatalogStatus.Text=L.T("Проверяю файлы и устанавливаю ","Verifying and installing ")+port.Name+"…";
                await Task.Run(()=>port.InstallNew(package,release,stage));
            }
            if(!File.Exists(port.Exe)) throw new FileNotFoundException(L.T("Файл сборки не найден.","Build file not found."),port.Exe);
            string target=port.Name=="Vodka"?Path.Combine(port.DirectoryPath,"vodka-launcher.exe"):port.Exe;
            if(!File.Exists(target))target=port.Exe;
            var path=items.FirstOrDefault(i=>string.Equals(i.Target,target,StringComparison.OrdinalIgnoreCase))?.Path;
            if(path==null && port.InGame) {
                var old=items.FirstOrDefault(i=>i.Label=="Darner" && string.Equals(i.Target,Path.Combine(Port.Root,port.Relative),StringComparison.OrdinalIgnoreCase));
                if(old!=null) {
                    dynamic legacy=shell.CreateShortcut(old.Path);
                    if(string.IsNullOrEmpty((string?)legacy.Arguments)) {
                        legacy.TargetPath=target;
                        legacy.WorkingDirectory=port.DirectoryPath;
                        legacy.Save();
                        path=old.Path;
                    }
                }
            }
            if(path==null) {
                var name=target.EndsWith("vodka-launcher.exe")?"Vodka - Launcher":port.Name;
                path=Path.Combine(Port.Folder,name+".lnk");
                for(int n=2;Path.Exists(path);n++)path=Path.Combine(Port.Folder,$"{name} ({n}).lnk");
                dynamic link=shell.CreateShortcut(path);
                link.TargetPath=target;
                link.WorkingDirectory=port.DirectoryPath;
                link.Save();
            }
            ReadLinks(path);
            ClosePanel();
            added=true;
        } catch(OperationCanceledException) when(activeDownload?.IsCancellationRequested==true) {
            CatalogStatus.Text=L.T("Загрузка отменена","Download canceled");
        } catch(Exception e) {
            await Prompt(L.T("Ошибка установки","Installation failed"),e.GetBaseException().Message);
            FillCatalog();
        } finally {
            activeDownload=null;
            try { if(Directory.Exists(stage))Directory.Delete(stage,true); } catch(IOException){} catch(UnauthorizedAccessException){}
            CatalogRows.IsEnabled=CatalogBack.IsEnabled=true;
            CatalogBack.Content=L.T("Назад","Back");
            installing=false;
            State();
        }
        if(added)await Check();
    }
}
