// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace Launch;

// WPF tracks selected items by hash. Status and ranking change while a row is selected.
sealed class Entry(string path,string target,Port? port,ImageSource icon):System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    void Set(ref string field,string value,[System.Runtime.CompilerServices.CallerMemberName]string? property=null){
        if(field==value)return;
        field=value;
        PropertyChanged?.Invoke(this,new(property));
    }
    public string Path {get;}=path;
    public string Target {get;}=target;
    public Port? Port {get;}=port;
    public ImageSource Icon {get;}=icon;
    public string Label => System.IO.Path.GetFileNameWithoutExtension(Path);
    public string Name => Label.Split(" - ",2)[0];
    public string Variant => (Label.Split(" - ",2).ElementAtOrDefault(1)??"").Replace("Series X with Kerosene","Series X + Kerosene").Replace("Launcher",L.T("Лаунчер","Launcher"));
    string metric="",tip="",tone="#BAC1C6",detail=target;
    string status=port==null?L.T("Локальная","Local"):L.T("Проверка…","Checking…");
    public string Metric {get=>metric;set=>Set(ref metric,value);}
    public string StatsTip {get=>tip;set=>Set(ref tip,value);}
    public string Status {get=>status;set=>Set(ref status,value);}
    public string Tone {get=>tone;set=>Set(ref tone,value);}
    public string Detail {get=>detail;set=>Set(ref detail,value);}
    public Release? Latest;
    public string Description => Port?.Name switch {
        null when Label=="LMB - Kerosene" => L.T("Отдельный профиль LMB с Kerosene. Обновляется вручную.","Separate LMB profile with Kerosene. Update it manually."),
        "LMB Native" or "Tequila" or "Suspect" or "Vodka Continued" or "Mandy"=>Port.Guide,
        "Darner" => L.T("Запуск игры с сохранёнными настройками Darner. Нажми F1 в игре, чтобы изменить графику, DLSS, генерацию кадров и управление.","Launch with saved Darner settings. Press F1 in the game to change graphics, DLSS, frame generation and controls."),
        "LMB" => L.T("Larp More Better. Выбери параметры графики и проверь путь к игре в лаунчере.","Larp More Better. Set graphics and check the game folder in the launcher."),
        "Foxhound" => L.T("Открывает Foxhound для выбора профиля консоли и подготовки шейдеров. Профиль игры загружается из папки сборки.","Choose a console profile and prepare shaders in Foxhound. The title profile loads from the build folder."),
        "MiniXS" when Target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) => L.T("Хаб передаст MiniXS путь к игре из настроек.","The hub passes the game path from Settings to MiniXS."),
        "MiniXS" when Target.EndsWith("Kerosene.cmd") => L.T("Series X с трейнером Kerosene через ViceHook. Вывод 2560×1440, лимит 60 FPS, аппаратная трассировка выключена.","Series X with the Kerosene trainer via ViceHook. 2560×1440, 60 FPS cap, hardware ray tracing off."),
        "MiniXS" when Target.EndsWith("Series S.cmd") => L.T("Облегчённый профиль Series S. Вывод 2560×1440, лимит 60 FPS, аппаратная трассировка выключена.","Lightweight Series S profile. 2560×1440, 60 FPS cap, hardware ray tracing off."),
        "MiniXS" when Target.EndsWith(".cmd") => L.T("Профиль Series X с повышенной детализацией. Вывод 2560×1440, лимит 60 FPS, аппаратная трассировка выключена.","Detailed Series X profile. 2560×1440, 60 FPS cap, hardware ray tracing off."),
        "Vodka" when Target.EndsWith("launcher.exe") => L.T("Открывает меню Vodka. Перед запуском можно выбрать профиль консоли, настроить графику и подготовить шейдеры.","Open Vodka to select a console profile, configure graphics and prepare shaders."),
        "Vodka" when Target.EndsWith(".cmd") => L.T("Прямой запуск Series X в 2560×1440 с лимитом 60 FPS. Аппаратная трассировка и моды отключены.","Launch Series X at 2560×1440 with a 60 FPS cap. Hardware ray tracing and mods are off."),
        _ => L.T("Запуск файла  ·  ","Launch file  ·  ")+Target
    };
    public BuildId? Current;
    public Release? Next;
}
static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        try {
            if(args is ["--restart-hub",var pid] && int.TryParse(pid,out int id)) {
                try {
                    using var previous=Process.GetProcessById(id);
                    if(!previous.WaitForExit(20000))return 1;
                } catch(ArgumentException) {}
            }
            var app=new Application();
            if(args is ["--probe-hub"]) { _=new Main(); return 0; }
            if(args.Contains("--check")) {
                var win=new Main();
                win.Opacity=0;
                win.ShowInTaskbar=false;
                win.ShowActivated=false;
                win.Loaded+=async (_,_)=> {
                    await win.Check();
                    win.UpdateLayout();
                    File.WriteAllLines(Path.Combine(Port.Folder,"check.txt"),win.Report());
                    app.Shutdown();
                };
                return app.Run(win);
            }
            using var mutex=new System.Threading.Mutex(true,@"Local\VI-Hub-"+System.IO.Path.GetFileName(Port.Folder),out bool first);
            if(!first) {
                foreach(var other in Process.GetProcessesByName("GTA VI Hub"))
                    if(other.Id!=Environment.ProcessId && other.MainWindowHandle!=IntPtr.Zero) {
                        ShowWindow(other.MainWindowHandle,9);
                        SetForegroundWindow(other.MainWindowHandle);
                    }
                return 0;
            }
            var window=new Main();
            if(!window.preferences.SkipIntro) window.PrepareIntro();
            window.Loaded+=async (_,_)=>{ window.ApplyMetrics(); await window.StartupCheck(); await window.OfferMetrics(); };
            return app.Run(window);
        } catch(Exception e) {
            if(args.Contains("--check")) File.WriteAllText(Path.Combine(Port.Folder,"check.txt"),e.ToString());
            else MessageBox.Show(e.Message,"GTA VI Hub");
            return 1;
        }
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
}

public partial class Main:Window
{
    readonly dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
    readonly List<Entry> items=new();
    bool checking,installing;
    Entry? Selected=>Builds.SelectedItem as Entry;
    System.Media.SoundPlayer? chime;
    Storyboard? playing;
    bool previewLocked;
    void InitIntro()
    {
        Intro.MouseDown+=(_,e)=>{e.Handled=true;if(!previewLocked) FinishIntro();};
        PreviewKeyDown+=(_,e)=>{
            if(!Intro.IsVisible)return;
            e.Handled=true;
            if(!previewLocked) FinishIntro();
        };
        Closed+=(_,_)=>FinishIntro();
    }
    internal void PrepareIntro()
    {
        Intro.Visibility=Visibility.Visible;
        Loaded+=(_,_)=>PlayIntro();
    }
    void PlayIntro(bool isPreview=false)
    {
        if(playing!=null)return;
        Intro.Visibility=Visibility.Visible;
        previewLocked=isPreview;
        Landscape.Scene=preview;
        var sequence=new Storyboard();
        void Animate(string target,string property,double from,double to,double start,double span,double ease=0){
            var anim=new DoubleAnimation(from,to,TimeSpan.FromSeconds(span*introSeconds)){
                BeginTime=TimeSpan.FromSeconds(start*introSeconds),DecelerationRatio=ease
            };
            Storyboard.SetTargetName(anim,target);
            Storyboard.SetTargetProperty(anim,new PropertyPath(property));
            sequence.Children.Add(anim);
        }
        Animate("Landscape","Progress",0,1,0,1);
        Animate("Landscape","Opacity",0,1,0,.13);
        Animate("BootMark","Opacity",0,1,.43,.105);
        Animate("MarkShift","Y",12,0,.43,.16,1);
        Animate("Caption","Opacity",0,1,.54,.11);
        Animate("Intro","Opacity",1,0,.87,.13);
        playing=sequence;
        sequence.Completed+=(_,_)=>{if(playing==sequence) FinishIntro();};
        sequence.Begin(this,true);
        try {
            var sound=Application.GetResourceStream(new Uri($"pack://application:,,,/GTA%20VI%20Hub;component/Intro-{preview}-{introSeconds}.wav"));
            chime=new System.Media.SoundPlayer(sound.Stream);
            chime.Load();
            chime.Play();
        } catch(Exception error) { Debug.WriteLine(error); }
    }
    void FinishIntro()
    {
        previewLocked=false;
        Intro.Visibility=Visibility.Collapsed;
        playing?.Remove(this);
        playing=null;
        if(chime==null) return;
        chime.Stop();
        chime.Stream?.Dispose();
        chime.Dispose();
        chime=null;
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        SetTaskbarTheme(preview);
        ApplyCaption();
    }

    void ApplyCaption()
    {
        if (SystemParameters.HighContrast) return;
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if(hwnd==IntPtr.Zero) return;
        static int Native(Color color) => color.R | (color.G << 8) | (color.B << 16);
        void SetColor(int attribute, int value) =>
            DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int));

        SetColor(20, 1);          // Immersive dark mode
        SetColor(35, Native((Color)Resources["TitleColor"]));
        SetColor(36, 0xF5F5F5);   // Text
        SetColor(34, Native(((SolidColorBrush)Resources["Line"]).Color));
    }

    public Main()
    {
        InitializeComponent();
        InitIntro();
        InitDialogs();
        InitPanels();
        InitCompactLayout();
        DetectGame();
        Port.DetectPorts();
        InitRadio();
        InitCatalog();
        InitHubUpdate();
        InitRanking();
        BackupSaves.Click+=async (_,_)=>await SaveAction(null);
        MaxHeight=SystemParameters.WorkArea.Height;

        Builds.SelectionChanged+=(_,_)=>{
            State();
            if(Selected!=null) Builds.ScrollIntoView(Selected);
        };
        Refresh.Click+=async (_,_)=>await Check();
        UpdateBuild.Click+=(_,_)=>OpenNotes();
        Launch.Click+=(_,_)=>Run(Selected);
        AddBuild.Click+=async (_,_)=>await Add();
        Manage.Click+=async (_,_)=>await ShowManager();
        ManagerBack.Click+=(_,_)=>ClosePanel();
        RemoveBuild.Click+=async (_,_)=>{
            await Remove();
            if(Selected==null)ClosePanel();
        };
        StartTracking();
        Closing+=(_,e)=>{
            if(DialogLayer.IsVisible){ e.Cancel=true; FinishDialog(false); }
            else if(installing){ e.Cancel=true; _=Prompt(L.T("Идёт установка","Installation in progress"),L.T("Дождись завершения установки, затем закрой хаб.","Wait for installation to finish before closing the hub.")); }
        };
        ReadLinks(null);
    }
    [System.Runtime.InteropServices.DllImport("shell32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern uint ExtractIconEx(string file,int index,IntPtr large,IntPtr small,uint count);
    ImageSource Logo(string file,string label)
    {
        if(File.Exists(file) && Path.GetExtension(file).Equals(".exe",StringComparison.OrdinalIgnoreCase)) {
            try {
                using var icon=ExtractIconEx(file,-1,IntPtr.Zero,IntPtr.Zero,0) is >0 and <65536 ? System.Drawing.Icon.ExtractAssociatedIcon(file) : null;
                var generic=System.Drawing.SystemIcons.Application;
                if(icon!=null && !SameIcon(icon,generic))
                    return System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            } catch {}
        }
        
        var name=label.Split(" - ")[0].Trim();
        var color=Color.FromRgb(192,202,204);
        var drawing=new DrawingGroup();
        using(var dc=drawing.Open()){
            dc.DrawRoundedRectangle(new SolidColorBrush(color),null,new Rect(0,0,40,40),8,8);
            var initials=new string(name.Where(char.IsUpper).Take(2).ToArray());
            if(initials.Length==0) initials=StringInfo.GetNextTextElement(name).ToUpperInvariant();
            var text=new FormattedText(initials,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Bahnschrift"),19,Brushes.Black,1);
            dc.DrawText(text,new Point(20-text.Width/2,19-text.Height/2));
        }
        return new DrawingImage(drawing);
    }
    static bool SameIcon(System.Drawing.Icon a,System.Drawing.Icon b)
    {
        using var left=a.ToBitmap();
        using var right=b.ToBitmap();
        if(left.Size!=right.Size) return false;
        for(int x=0;x<left.Width;x++)
            for(int y=0;y<left.Height;y++) if(left.GetPixel(x,y)!=right.GetPixel(x,y)) return false;
        return true;
    }
    void InitRadio()
    {
        for(int i=0;i<52;i++)
            MinorTicks.Children.Add(new Border {
                Width=1, BorderThickness=new Thickness(0,1,0,1),
                BorderBrush=Brushes.LightSlateGray, SnapsToDevicePixels=true
            });
        void Step(int direction)
        {
            if(items.Count==0 || installing || !Library.IsEnabled) return;
            int current=Builds.SelectedIndex;
            Builds.SelectedIndex=current<0 ? (direction>0?0:items.Count-1)
                : (current+direction+items.Count)%items.Count;
        }
        Radio.PreviewMouseWheel+=(_,e)=>{
            if(e.Delta==0)return;
            Step(-Math.Sign(e.Delta));
            e.Handled=true;
        };
        PreviewKeyDown+=(_,e)=>{
            if(!Library.IsEnabled || Intro.IsVisible || Keyboard.Modifiers!=ModifierKeys.None ||
                e.Key is not (Key.Left or Key.Right)) return;
            Step(e.Key==Key.Right?1:-1);
            e.Handled=true;
        };
        double start=0,offset=0;
        int IndexAt(double x)=>Math.Clamp((int)(x/Dial.ActualWidth*items.Count),0,items.Count-1);
        Dial.MouseLeftButtonDown+=(_,e)=>{
            if(items.Count==0 || !Library.IsEnabled || installing)return;
            Dial.Focus();
            start=e.GetPosition(Dial).X;
            double distance=start-(Needle.X+Tune.Width/2);
            offset=Selected!=null && Math.Abs(distance)<=8 ? distance : 0;
            Dial.CaptureMouse();
            e.Handled=true;
        };
        Dial.MouseMove+=(_,e)=>{
            if(!Dial.IsMouseCaptured)return;
            if(e.LeftButton!=MouseButtonState.Pressed || items.Count==0){Dial.ReleaseMouseCapture();return;}
            double x=e.GetPosition(Dial).X;
            if(!IsTuning){
                if(Math.Abs(x-start)<SystemParameters.MinimumHorizontalDragDistance)return;
                IsTuning=true;
                Dial.Cursor=Cursors.SizeWE;
                Needle.BeginAnimation(TranslateTransform.XProperty,null);
                Tune.Visibility=Visibility.Visible;
            }
            x-=offset;
            Needle.X=Math.Clamp(x-Tune.Width/2,0,Dial.ActualWidth-Tune.Width);
            int index=IndexAt(x);
            if(Builds.SelectedIndex!=index) Builds.SelectedIndex=index;
        };
        Dial.MouseLeftButtonUp+=(_,e)=>{
            if(!Dial.IsMouseCaptured)return;
            if(items.Count>0 && Library.IsEnabled && !installing)
                Builds.SelectedIndex=IndexAt(IsTuning?e.GetPosition(Dial).X-offset:start);
            Dial.ReleaseMouseCapture();
            e.Handled=true;
        };
        Dial.LostMouseCapture+=(_,_)=>{
            bool dragged=IsTuning;
            IsTuning=false;
            if(dragged && Selected!=null) Builds.ScrollIntoView(Selected);
            Dial.Cursor=Cursors.Hand;
            DisplayStation(Builds.SelectedIndex);
            PositionNeedle();
        };
        Dial.SizeChanged+=(_,_)=>PositionNeedle();
    }
    public static readonly DependencyProperty IsTuningProperty =
        DependencyProperty.Register(nameof(IsTuning),typeof(bool),typeof(Main),new PropertyMetadata(false));
    public bool IsTuning {
        get => (bool)GetValue(IsTuningProperty);
        private set => SetValue(IsTuningProperty,value);
    }
    void DisplayStation(int index)
    {
        var entry=index>=0 && index<items.Count?items[index]:null;
        Station.Text=entry?.Name??"GTA VI Hub";
        StationVariant.Text=entry?.Variant??"";
        StationVariant.Visibility=StationVariant.Text.Length>0?Visibility.Visible:Visibility.Collapsed;
        Station.FontSize=StationVariant.Visibility==Visibility.Visible?23:27;
        Channel.Text=entry==null?"":(index+1).ToString("00");
    }
    void PositionNeedle()
    {
        if(IsTuning)return;
        bool visible=Tune.Visibility==Visibility.Visible;
        Tune.Visibility=Selected==null?Visibility.Hidden:Visibility.Visible;
        if(Selected==null || items.Count==0 || Dial.ActualWidth<=0)return;
        MoveNeedle(Dial.ActualWidth*(Builds.SelectedIndex+.5)/items.Count,visible);
    }
    void MoveNeedle(double center,bool smooth)
    {
        double target=Math.Clamp(center-Tune.Width/2,0,Math.Max(0,Dial.ActualWidth-Tune.Width));
        if(smooth && (double)Needle.GetAnimationBaseValue(TranslateTransform.XProperty)==target)return;
        double from=Needle.X;
        Needle.BeginAnimation(TranslateTransform.XProperty,null);
        Needle.X=target;
        if(!smooth || !SystemParameters.ClientAreaAnimation || Math.Abs(target-from)<1)return;
        var glide=new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(190)){
            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop
        };
        Needle.BeginAnimation(TranslateTransform.XProperty,glide);
    }
    void ReadLinks(string? selected)
    {
        items.Clear();
        foreach(var path in Directory.GetFiles(Port.Folder,"*.lnk").OrderBy(Path.GetFileName)) {
            string target="",icon="";
            try {
                dynamic link=shell.CreateShortcut(path);
                target=link.TargetPath;
                icon=link.IconLocation;
            } catch {}
            var port=Port.All.FirstOrDefault(p=>p.Matches(target));
            string source=icon.Split(',')[0];
            if(!File.Exists(source)) source=target;
            items.Add(new Entry(path,target,port,Logo(source,Path.GetFileNameWithoutExtension(path))));
        }
        OrderEntries();
        Ticks.Children.Clear();
        foreach(var item in items)
            Ticks.Children.Add(new Border { Width=1, Height=14, Background=Brushes.Silver, ToolTip=item.Label });
        Builds.ItemsSource=items;
        Builds.Items.Refresh();
        Builds.SelectedItem=items.FirstOrDefault(i=>i.Path==selected);
        if(Selected!=null) Builds.ScrollIntoView(Selected);
        State();
    }
    void State()
    {
        SortBar.IsEnabled=!installing && !checking && !labBusy;
        Options.IsEnabled=!installing;
        if(!installing)SaveSettings.IsEnabled=!checking;
        News.IsEnabled=Selected?.Latest!=null && !installing && !checking;
        CountLabel.Text=items.Count.ToString();
        DisplayStation(Builds.SelectedIndex);

        Radio.IsEnabled=items.Count>0 && !installing && Library.IsEnabled;
        PositionNeedle();
        Empty.Visibility=items.Count==0?Visibility.Visible:Visibility.Collapsed;
        Launch.IsEnabled=Selected!=null && !installing && (!checking || Port.ValidGame(Port.Game));
        Manage.IsEnabled=!labBusy && Selected!=null && !installing && !checking;
        RemoveBuild.IsEnabled=Selected!=null && !installing && !checking;
        Catalog.IsEnabled=Refresh.IsEnabled=AddBuild.IsEnabled=!checking && !installing;
        if(labBusy)Options.IsEnabled=Refresh.IsEnabled=Catalog.IsEnabled=AddBuild.IsEnabled=RemoveBuild.IsEnabled=News.IsEnabled=false;
        UpdateBuild.ToolTip = installing ? L.T("Идёт установка","Installation in progress") : checking ? L.T("Проверяю обновления…","Checking for updates…") :
            Selected == null ? L.T("Выбери сборку","Select a build") : Selected.Port == null ? L.T("Для этой сборки источник обновлений не настроен","No update source for this build") :
            Selected.Next != null ? (L.En?$"View changes for {Selected.Port.Name} {Selected.Next.Version}":$"Посмотреть изменения {Selected.Port.Name} {Selected.Next.Version}") : Selected.Detail;
        Builds.IsEnabled=!installing;
        UpdateBuild.IsEnabled=Selected?.Next!=null && !checking && !installing && !labBusy;
        if(!installing) {
            Info.Text=Selected?.Detail??(checking?L.T("Проверяю обновления…","Checking for updates…"):"");
            Info.ToolTip=Info.Text;
        }
    }
    internal IEnumerable<string> Report()=>items.Select(i=>$"{File.Exists(i.Target)} {i.Label} {i.Status} {i.Detail} {i.Icon.GetType().Name}");
    void RefreshRows()
    {
        // Mutable row text notifies WPF directly. Do not rebuild list containers
        // while the player is selecting, scrolling or dragging the dial.
        if(!installing){Info.Text=Selected?.Detail??(checking?L.T("Проверяю обновления…","Checking for updates…"):"");Info.ToolTip=Info.Text;}
    }
    internal async Task Check()
    {
        if(checking || installing) return;
        checking=true;
        State();
        foreach(var item in items.Where(i=>i.Port!=null)) {
            item.Status=L.T("Проверка…","Checking…");
            item.Next=null;
            item.Latest=null;
            item.Tone="#BAC1C6";
            item.Detail=L.T("Проверяю обновления…","Checking for updates…");
        }
        RefreshRows();
        await Task.WhenAll(items.Where(i=>i.Port!=null).GroupBy(i=>i.Port!).Select(async group=>{
            var port=group.Key;
            BuildId? local=null;
            BuildId? candidate=null;
            string DisplayVersion() => local==null?"":port.Format(local);
            try {
                local=await Task.Run(port.Installed);
                if(local==null)candidate=port.LauncherVersion();
                foreach(var i in group)i.Current=local;
                foreach(var item in group) {
                    item.Status=candidate!=null?"v"+candidate+"  …":local==null?L.T("Проверка…","Checking…"):"v"+DisplayVersion()+"  …";
                    item.Detail=port.Name+L.T(" · Проверяю обновления…"," · Checking for updates…");
                }
                RefreshRows();
                var latest=await port.Latest(local,preferences.Previews);
                if(candidate!=null) {
                    foreach(var item in group)item.Detail=port.Name+L.T(" · Сверяю с архивом версии "," · Checking files against release ")+candidate;
                    RefreshRows();
                    local=await Task.Run(()=>port.RecognizeLauncherUpdate(candidate,latest));
                }
                if(local==null && port.Asset.EndsWith(".exe") && await Task.Run(()=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(port.Exe))))==latest.Hash) local=latest.Version;
                foreach(var i in group) {
                    i.Latest=latest;
                    i.Current=local;
                    i.Next=!latest.MetadataOnly && local!=null && latest.Version.CompareTo(local)>0 ? latest:null;
                    string display=DisplayVersion();
                    i.Status=local==null?L.T("Сверить версию","Check version"):i.Next!=null?"↑ "+port.Format(latest.Version):"v"+display;
                    i.Tone=i.Next!=null?"#F2C885":"#C2CACC";
                    i.Detail=local==null?(L.En?$"File modified manually. Latest release {latest.Version}":$"Файл изменён вручную. Последний релиз {latest.Version}"):i.Next!=null?(L.En?$"{port.Name}  {display} → {port.Format(latest.Version)}   ·   {latest.Size/1048576.0:F1} MB":$"{port.Name}  {display} → {port.Format(latest.Version)}   ·   {latest.Size/1048576.0:F1} МБ"):(L.En?$"{port.Name}  {display}   ·   Up to date":$"{port.Name}  {display}   ·   Обновлений нет");
                    if(latest.MetadataOnly && port.Name=="LMB"){
                        i.Detail=L.T("Классическая LMB · Начиная с 0.9 новая версия устанавливается отдельно через каталог","Classic LMB · From 0.9 onward install LMB Native separately from the catalog");
                    }else if(latest.MetadataOnly){
                        i.Detail=L.En?$"Vodka {display} · GTA HUB mirror v{latest.Version} · Official package unavailable":$"Vodka {display} · Зеркало GTA HUB v{latest.Version} · Официальный пакет недоступен";
                    } else i.Detail+="   ·   "+port.Source;
                    if(candidate!=null && local==null)i.Detail=port.Name+L.T(" · Файлы не совпадают с релизом "," · Files do not match release ")+candidate;
                }
            } catch(Exception e) {
                foreach(var i in group) {
                    i.Status=local==null?L.T("Ошибка файла","File error"):"v"+DisplayVersion()+"  ⚠"; i.Tone="#FFB690";
                    i.Detail=port.Name+" · "+(local==null?L.T("Проверка файла","Checking file"):L.T("Обновления не проверены","Update check failed"))+" · "+(e is TaskCanceledException?L.T("Истекло время ожидания","Request timed out"):e.GetBaseException().Message);
                    if(candidate!=null && local==null)i.Status="v"+candidate+"  ⚠";
                }
            }
            RefreshRows();
        }));
        checking=false;
        State();
    }
    async Task Install()
    {
        if(Selected is not { Port:Port port, Next:Release release, Current:BuildId version } || installing || checking) return;
        if(!await Prompt(L.T("Обновить сборку?","Update build?"),(L.En?$"Version {port.Format(version)} → {port.Format(release.Version)} for all profiles.\nSource — {release.Url.Host}\n\nPrevious files will be saved in Archive - old builds.":$"Версия {port.Format(version)} → {port.Format(release.Version)} для всех профилей.\nИсточник — {release.Url.Host}\n\nПредыдущие файлы сохранятся в папке Archive - old builds."),L.T("Обновить","Update"),Selected)) return;
        var chosen=Selected.Path;
        string stage=Path.Combine(port.StageRoot,"update-"+Guid.NewGuid().ToString("N"));
        installing=true;
        State();
        try {
            Directory.CreateDirectory(stage);
            string package=Path.Combine(stage,port.Asset);
            Info.Text=L.T("Соединение…","Connecting…");
            await port.Download(release,package,new Progress<string>(s=>Info.Text=s));
            Info.Text=L.T("Проверка и установка…","Verifying and installing…");
            await Task.Run(()=>port.Apply(package,release,version,stage));
            ReadLinks(chosen);
        } catch(Exception ex) {await Prompt(L.T("Ошибка обновления","Update failed"),ex.Message,null,Selected);}
        finally {
            try{if(Directory.Exists(stage))Directory.Delete(stage,true);}catch{}
            installing=false;
            await Check();
        }
    }
    void LaunchRow(object sender,MouseButtonEventArgs e)
    {
        if(e.ChangedButton!=MouseButton.Left || sender is not ListBoxItem {Content:Entry row})return;
        e.Handled=true;
        Builds.SelectedItem=row;
        Run(row);
    }
    async void Run(Entry? item)
    {
        if(item==null || !ReferenceEquals(item,Selected) || installing || !Library.IsEnabled) return;
        try {
            bool direct=Port.All.Any(p=>p.Name is "MiniXS" or "Darner" &&
                (string.Equals(item.Target,p.Exe,StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(item.Target,Path.Combine(Port.Root,p.Relative),StringComparison.OrdinalIgnoreCase)));
            direct=direct && string.IsNullOrWhiteSpace((string?)shell.CreateShortcut(item.Path).Arguments);
            if(direct) {
                if(checking && !Port.ValidGame(Port.Game))return;
                if(!await EnsureGame())return;
            }
            if(item.Port is {ManagedData:true} port){
                installing=true;
                State();
                Info.Text=L.T("Создаю копию сохранений…","Backing up saves…");
                try { await Task.Run(()=>SharedSaves.AutoBackup(port)); }
                catch(Exception error){
                    if(!await Prompt(L.T("Копия не создана","Backup failed"),error.Message,
                        L.T("Запустить без копии","Launch without backup"),item))return;
                } finally {installing=false;State();}
            }
            if(!ReferenceEquals(item,Selected) || !File.Exists(item.Target))throw new IOException(L.T("Проверь выбранную сборку и её ярлык.","Check the selected build and its shortcut."));
            var process=Process.Start(direct?DirectStart(item.Target):new ProcessStartInfo(item.Path){UseShellExecute=true});
            RecordLaunch(item,process);
            _=CountEvent(item.Port?.Name);
        }
        catch(Exception ex){_=Prompt(L.T("Не удалось запустить сборку","Could not launch build"),ex.Message,null,item);}
    }
    async Task Add()
    {
        var dialog=new Microsoft.Win32.OpenFileDialog {Multiselect=true,DereferenceLinks=false,Filter=L.T("Сборки|*.exe;*.cmd;*.bat;*.lnk","Builds|*.exe;*.cmd;*.bat;*.lnk")};
        if(dialog.ShowDialog(this)!=true)return;
        string? selected=null;
        try {
            foreach(var file in dialog.FileNames) {
                string name=Path.GetFileNameWithoutExtension(file);
                selected=Path.Combine(Port.Folder,name+".lnk");
                if(string.Equals(selected,file,StringComparison.OrdinalIgnoreCase))continue;
                for(int n=2;File.Exists(selected);n++) selected=Path.Combine(Port.Folder,$"{name} ({n}).lnk");
                if(file.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)) File.Copy(file,selected);
                else {
                    dynamic link=shell.CreateShortcut(selected);
                    link.TargetPath=file;
                    link.WorkingDirectory=Path.GetDirectoryName(file);
                    link.Save();
                }
            }
        } catch(Exception e){await Prompt(L.T("Не удалось добавить сборку","Could not add build"),e.Message);}
        ReadLinks(selected);
        await Check();
    }
    async Task Remove()
    {
        if(Selected is not Entry item || checking || installing) return;
        if(!await Prompt(L.T("Убрать сборку из списка?","Remove build from list?"),L.T("Ярлык переместится в папку Removed. Файлы сборки и сохранения останутся на месте.","The shortcut will move to Removed. Build files and saves will stay in place."),L.T("Убрать из списка","Remove"),item)) return;
        try {
            string archive=Directory.CreateDirectory(Path.Combine(Port.Folder,"Removed")).FullName;
            if(File.GetAttributes(archive).HasFlag(FileAttributes.ReparsePoint)) throw new IOException(L.T("Проверь каталог Removed","Check the Removed folder"));
            string dest=Path.Combine(archive,item.Label+".lnk");
            if(File.Exists(dest)) dest=Path.Combine(archive,item.Label+" "+Guid.NewGuid()+".lnk");
            File.Move(item.Path,dest);

            items.Remove(item);
            if(Ticks.Children.Count>0) Ticks.Children.RemoveAt(Ticks.Children.Count-1);
            for(int i=0;i<items.Count;i++)((Border)Ticks.Children[i]).ToolTip=items[i].Label;
            Builds.Items.Refresh();
            Builds.SelectedIndex=-1;
            State();
        } catch(Exception e){await Prompt(L.T("Не удалось убрать сборку","Could not remove build"),e.Message,null,item);}
    }
}
