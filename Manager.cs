// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;

namespace Launch;

public partial class Main
{
    static string Size(long bytes)=>bytes>=1073741824?$"{bytes/1073741824d:0.##} "+L.T("ГБ","GB"):bytes>=1048576?$"{bytes/1048576d:0.#} "+L.T("МБ","MB"):$"{Math.Ceiling(bytes/1024d)} "+L.T("КБ","KB");
    async Task ShowManager()
    {
        if(Selected is not Entry item||installing||checking)return;
        Library.IsEnabled=false;
        ManagePane.Visibility=Visibility.Visible;
        ManagedTitle.Text=item.Label;
        ManagerBack.Focus();
        ManagerScroll.ScrollToHome();
        ManagerRows.Children.Clear();
        ManagerStatus.ToolTip=null;
        ManagerStatus.Text=statsError;
        TextBlock Text(string text,string color="Muted",int size=14){
            var block=new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
            block.SetResourceReference(TextBlock.ForegroundProperty,color);
            return block;
        }
        Button Row(string title,string description,string? action=null){
            var row=new DockPanel{Margin=new Thickness(0,10,0,10)};
            var button=new Button{Content=action,MinWidth=128,Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center};
            if(action!=null){DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);}
            var stack=new StackPanel();
            stack.Children.Add(Text(title,"TextColor",17));
            var note=Text(description);
            note.Margin=new Thickness(0,4,0,0);
            stack.Children.Add(note);
            row.Children.Add(stack);
            var border=new Border{Child=row,BorderThickness=new Thickness(0,0,0,1)};
            border.SetResourceReference(Border.BorderBrushProperty,"Line");
            ManagerRows.Children.Add(border);
            return button;
        }
        var stats=usage.GetValueOrDefault(item.Label);
        var duration=TimeSpan.FromSeconds(stats?.Seconds??0);
        string last=stats?.Last.LocalDateTime.ToString("g")??"—";
        Row(L.T("Запусков","Launches")+"  "+(stats?.Starts??0)+"     ·     "+L.T("В игре","Play time")+$"  {(int)duration.TotalHours}:{duration.Minutes:00}:{duration.Seconds:00}",
            L.T("Последний запуск","Last launch")+"  "+last+"\n"+L.T("Время процесса при открытом хабе, включая загрузки и паузы.","Process time while the hub is open, including loading and pauses."));
        if(item.Port is not {} p){
            Row(L.T("Свой ярлык","Custom shortcut"),L.T("Хаб отслеживает запущенный процесс. Управление файлами доступно для сборок каталога.","Tracks the launched process. File management is available for catalog builds."));
            return;
        }
        try{
            if(p.ManagedData){
                var path=SharedSaves.History(p);
                var open=Row(L.T("Копии перед запуском","Pre-launch backups")+(SharedSaves.Connected(SharedSaves.Folder(p))?L.T(" · общие"," · shared"):""),
                    L.T("Хаб хранит пять последних копий сохранений. Первая появится после запуска с сохранениями.","Keeps the last five backups. The first is made when you launch with existing saves."),L.T("Открыть папку","Open folder"));
                open.IsEnabled=Directory.Exists(path);
                open.ToolTip=path;
                open.Click+=async (_,_)=>{
                    try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
                    catch(Exception e){await Prompt(L.T("Не удалось открыть папку","Cannot open folder"),e.Message);}
                };
            }else Row(L.T("Сохранения","Saves"),L.T("Папку сохранений определяет лаунчер. Хаб её не меняет.","This launcher controls its save folder. Hub leaves it untouched."));
            var waiting=Text(L.T("Считаю размер файлов…","Checking file sizes…"));
            ManagerRows.Children.Add(waiting);
            var skipped=new List<string>();
            List<CleanItem> list;
            bool active;
            try {list=await Task.Run(()=>p.CleanupList(skipped));}
            catch(Exception) when(!ManagerRows.Children.Contains(waiting)||!ManagePane.IsVisible){return;}
            finally {active=ManagerRows.Children.Contains(waiting);ManagerRows.Children.Remove(waiting);}
            if(!active||!ManagePane.IsVisible||Selected!=item)return;
            if(skipped.Count>0){
                ManagerStatus.Text=L.T("Папки по ссылкам или без доступа пропущены","Skipped linked or inaccessible folders");
                ManagerStatus.ToolTip=string.Join("\n",skipped);
            }
            var previous=list.FirstOrDefault(c=>c.Old && p.Point(c.Path)?.After==item.Current?.ToString());
            if(previous!=null){
                var version=p.Point(previous.Path)!.Before;
                if(BuildId.TryParse(version,out var id))version=p.Format(id);
                var undo=Row(L.T("Предыдущая версия","Previous version")+"  "+version,L.T("Для всех профилей этой сборки.","Applies to all profiles of this build."),L.T("Откатить","Roll back"));
                undo.Click+=async (_,_)=>{
                    if(await Prompt(L.T("Вернуть версию ","Restore version ")+version+"?",L.T("Закрой игру и лаунчеры. Текущие файлы сборки будут заменены.","Close the game and launchers. Current build files will be replaced."),L.T("Откатить","Roll back"),item))
                        await Maintain(()=>p.Rollback(previous.Path),true);
                };
            }else Row(L.T("Откат версии","Rollback"),L.T("Будет доступен после обновления этой сборки через хаб.","Available after you update this build through the hub."));
            var clean=Row(L.T("Очистка","Cleanup"),list.Count==0?L.T("Нет файлов для очистки.","Nothing to clean."):L.T("Кэш соберётся заново. Удаление старой версии отключит откат к ней.","Caches will rebuild. Removing an old version prevents rollback to it."),L.T("Очистить","Clean"));
            clean.IsEnabled=false;
            var choices=new List<CheckBox>();
            CleanItem[] Picks()=>choices.Where(c=>c.IsChecked==true).Select(c=>(CleanItem)c.Tag).ToArray();
            foreach(var entry in list){
                var box=new CheckBox{Content=entry.Label+"    ·    "+Size(entry.Bytes),ToolTip=entry.Path,Tag=entry,Margin=new Thickness(0,10,0,0)};
                box.SetResourceReference(Control.ForegroundProperty,"TextColor");
                choices.Add(box);
                ManagerRows.Children.Add(box);
                box.Click+=(_,_)=>{
                    var sum=Picks().Sum(c=>c.Bytes);
                    clean.IsEnabled=Picks().Length>0;
                    ManagerStatus.Text=clean.IsEnabled?L.T("Выбрано  ","Selected  ")+Size(sum):"";
                };
            }
            clean.Click+=async (_,_)=>{
                var picks=Picks();
                if(picks.Length>0 && await Prompt(L.T("Удалить безвозвратно ","Permanently delete ")+Size(picks.Sum(c=>c.Bytes))+"?",
                    string.Join("\n",picks.Select(c=>c.Path)),L.T("Удалить","Delete"),item))
                    await Maintain(()=>p.Clean(picks),false);
            };
        }catch(Exception e){ManagerStatus.Text=e.Message;}
    }

    async Task Maintain(Action action,bool rollback)
    {
        if(installing)return;
        installing=true;
        State();
        ManagePane.IsEnabled=false;
        ManagerStatus.Text=L.T("Обрабатываю файлы…","Working on files…");
        string? error=null;
        try{await Task.Run(action);}
        catch(Exception e){error=e.Message;}
        finally{installing=false;ManagePane.IsEnabled=true;State();}
        if(error!=null)await Prompt(L.T("Проверь файлы","Check files"),error);
        if(rollback){ClosePanel();await Check();}
        else await ShowManager();
    }
}
