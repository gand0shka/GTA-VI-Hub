// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace Launch;

public partial class Main
{
    internal record Preferences(int Theme=0,bool SkipIntro=false,int IntroSeconds=3,string? GameFolder=null,string? Language=null,bool Previews=false,bool? ShareStats=null,string? StatsId=null,bool DirectRetry=false);
    internal Preferences preferences=new();
    readonly string config=Path.Combine(Port.Folder,"hub-settings.json");
    readonly string startup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"GTA VI Hub.lnk");
    int preview;
    Brush originalBanner=null!;
    static Color ColorOf(string hex)=>(Color)ColorConverter.ConvertFromString(hex);
    void Theme(int index)
    {
        preview=index;
        SetTaskbarTheme(index);
        Icon=System.Windows.Media.Imaging.BitmapFrame.Create(new Uri($"pack://application:,,,/GTA%20VI%20Hub;component/VI{index}.ico"));
        string accent=index switch {1=>"#81DFD1",2=>"#FFBB6A",_=>"#FFA6A1"};
        string row=index switch {1=>"#233538",2=>"#393027",_=>"#392C30"};
        string background="#181B1E", panel="#222629",button="#303539",hover="#363B3F";
        string muted="#BAC1C6",line="#454B4E",title="#171A1C",end=accent;
        Resources["Base"]=new SolidColorBrush(ColorOf(background));
        Resources["Panel"]=new SolidColorBrush(ColorOf(panel));
        Resources["ControlFill"]=new SolidColorBrush(ColorOf(button));
        Resources["Hover"]=new SolidColorBrush(ColorOf(hover));
        Resources["Line"]=new SolidColorBrush(ColorOf(line));
        Resources["Muted"]=new SolidColorBrush(ColorOf(muted));
        Resources["TextColor"]=Brushes.WhiteSmoke;
        Resources["Ink"]=new SolidColorBrush(ColorOf("#101419"));
        Resources["Glow"]=ColorOf(accent);
        Resources["Halo"]=ColorOf(row);
        Resources["Tail"]=ColorOf(end);
        Resources["TitleColor"]=ColorOf(title);
        ApplyCaption();
        Resources["SelectedRow"]=new SolidColorBrush(ColorOf(row));
        Resources["Accent"]=new SolidColorBrush(ColorOf(accent));
        Resources["Sunset"]=Resources["Accent"];
        Banner.Background=index==0?originalBanner:new LinearGradientBrush(ColorOf(background),ColorOf(index==1?"#276690":"#E77D46"),12);
        Palms.Visibility=index==0?Visibility.Visible:Visibility.Collapsed;
        Coast.Visibility=index==1?Visibility.Visible:Visibility.Collapsed;
        Road.Visibility=index==2?Visibility.Visible:Visibility.Collapsed;
        Theme0.IsChecked=index==0;
        Theme1.IsChecked=index==1;
        Theme2.IsChecked=index==2;
    }
    int introSeconds=3;
    void ChooseDuration(int duration)
    {
        introSeconds=duration==5?5:3;
        foreach(var button in new[]{ShortIntro,LongIntro}){
            bool active=(button==ShortIntro)==(introSeconds==3);
            button.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty,active?"Accent":"KeyFace");
            button.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty,active?"Ink":"TextColor");
        }
    }
    void InitPanels()
    {
        originalBanner=Banner.Background;
        InitNavigation();
        try {
            if(File.Exists(config) && JsonSerializer.Deserialize<Preferences>(File.ReadAllText(config)) is { Theme: >=0 and <=2 } saved)
                preferences=saved;
        } catch(Exception e) when(e is IOException or JsonException or UnauthorizedAccessException) { }
        Port.AllowDirectRetry=preferences.DirectRetry;
        SetLanguage(preferences.Language);
        Theme(preferences.Theme);
        ChooseDuration(preferences.IntroSeconds);

        ShortIntro.Click+=(_,_)=>{clicks=0;ChooseDuration(3);PlayIntro(true);};
        LongIntro.Click+=(_,_)=>{clicks=0;ChooseDuration(5);PlayIntro(true);};
        long firstClick=0;
        object? lastTheme=null;
        foreach(var choice in new[]{Theme0,Theme1,Theme2}){
            choice.Click+=(sender,_)=>{
                long now=Environment.TickCount64;
                if(clicks==0 || sender!=lastTheme || now-firstClick>1800){
                    lastTheme=sender;
                    firstClick=now;
                    clicks=0;
                }
                if(++clicks==5){
                    clicks=0;
                    PlayIntro(true);
                }
            };
        }
        Loaded+=(_,_)=>SyncDesktopIcon();
        PickGame.Click+=async (_,_)=>{
            if(await ChooseGame() is string path) GamePath.Text=path;
        };
        Options.Click+=(_,_)=>OpenSettings();
        Theme0.Checked+=(_,_)=>{ if(preview!=0) Theme(0); };
        Theme1.Checked+=(_,_)=>{ if(preview!=1) Theme(1); };
        Theme2.Checked+=(_,_)=>{ if(preview!=2) Theme(2); };
        CancelSettings.Click+=(_,_)=>ClosePanel();
        SaveSettings.Click+=(_,_)=>SavePreferences();
        News.Click+=(_,_)=>OpenNotes();
        Back.Click+=(_,_)=>ClosePanel();
        ConfirmUpdate.Click+=async (_,_)=>{ClosePanel();await Install();};
        Russian.Click+=(_,_)=>{translation?.Cancel();ShowText(summary);};
        Original.Click+=(_,_)=>{translation?.Cancel();ShowText(source);};
        Translate.Click+=async (_,_)=>await TranslateNotes();
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape && !Library.IsEnabled && !installing && pendingDialog==null) {e.Handled=true; ClosePanel();}
        };
        Closed+=(_,_)=>translation?.Cancel();
    }
    void ClosePanel()
    {
        translation?.Cancel(); translation=null;
        if(SettingsPane.IsVisible) Theme(preferences.Theme);
        ManagePane.Visibility=CatalogPane.Visibility=SettingsPane.Visibility=NotesPane.Visibility=Visibility.Collapsed;
        Library.IsEnabled=true;
        Options.Focus();
    }
    async void SavePreferences()
    {
        try {
            string? game=GamePath.Text==L.T("Не выбрана","Not selected")?null:GamePath.Text;
            var changed=game!=Port.Game;
            if(changed && !Port.ValidGame(game))throw new IOException(L.T("В папке нет ","Folder does not contain ")+Port.GameName);
            var next=new Preferences(preview,SkipIntro.IsChecked==true,introSeconds,game,English.IsChecked==true?"en":"ru",PreviewBuilds.IsChecked==true,
                ShareStats.IsChecked==true,StatsKey(ShareStats.IsChecked==true,preferences.StatsId),DirectRetry.IsChecked==true);
            bool channelChanged=next.Previews!=preferences.Previews || next.DirectRetry!=preferences.DirectRetry;
            bool languageChanged=L.En!=(English.IsChecked==true);
            File.WriteAllText(config+".tmp",JsonSerializer.Serialize(next));
            if(AutoStart.IsChecked==true && !startupAtOpen) {
                dynamic shortcut=shell.CreateShortcut(startup);
                shortcut.TargetPath=Environment.ProcessPath!;
                shortcut.WorkingDirectory=Port.Folder;
                shortcut.Save();
            } else if(AutoStart.IsChecked==false && startupAtOpen && File.Exists(startup)) {
                dynamic shortcut=shell.CreateShortcut(startup);
                if(!string.Equals((string)shortcut.TargetPath,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))
                    throw new IOException(L.T("Ярлык автозапуска ведёт к другому приложению.","Startup shortcut points to another app."));
                File.Delete(startup);
            }
            File.Move(config+".tmp",config,true);
            preferences=next;
            Port.AllowDirectRetry=next.DirectRetry;
            ApplyMetrics();
            Port.Game=game;
            SyncDesktopIcon();
            ClosePanel();
            if(languageChanged){
                SetLanguage(next.Language);
                HubState.Text=available==null?"":available.Tag;
                HubUpdate.Content=available==null?L.T("Проверить","Check"):L.T("Обновить хаб","Update hub");
                Options.ToolTip=L.T("Настройки","Settings");
                LabLabel.ToolTip=LabHint();
                OrderEntries();
            }
            if(changed||languageChanged||channelChanged){ReadLinks(Selected?.Path);await Check();}
        } catch(Exception e){_=Prompt(L.T("Ошибка сохранения","Could not save"),e.Message);}
    }

    static readonly Dictionary<string,string> Summaries=new() {
        ["Darner v2026.12.30.01"]="• При первом запуске Darner заново подготовит шейдеры. Это займёт больше времени, чем обычно.\n\n• Авторы устранили одну из причин вылета с ошибкой «device removed» при реконструкции лучей. Также исправили падение FPS рядом с зеркалами и артефакты на стекле и коже.\n\n• В 4K с генерацией кадров радар и текст должны оставаться чёткими.",
        ["Tequila v1.0.0"]="• В режиме Native при первом запуске Tequila заново создаст render.pack. Это займёт несколько минут. В Classic сохранится кэш, обновятся только изменённые шейдеры.\n\n• Переходы между уровнями детализации деревьев и объектов стали плавнее. На скорости текстуры дольше сохраняют детали.",
        ["Mandy v2.2.5"]="• При первом запуске Mandy заново подготовит часть шейдеров. В режиме Native это может занять несколько минут.\n\n• Исправили зависание при загрузке из-за нехватки оперативной памяти и вылет в одном из игровых скриптов. Восстановили запуск на встроенной графике.",
        ["LMB Native v0.9.1"]="• Убрали тёмные следы за движущимися машинами и белые точки на стенах и полу при реконструкции лучей. Вернули резкость текстур на глянцевых поверхностях.\n\n• Кэш версии 0.9.0 совместим. При первом запуске обновится один пайплайн.",
        ["Suspect v3.2.1"]="• В Native исправили мерцание асфальта под машиной при взгляде назад. Если базовая частота ниже 20 FPS, меню F1 предупредит о возможных артефактах генерации кадров.\n\n• В Classic изменения касаются только генерации кадров MVFG.",
        ["Vodka Continued vodka-continued-1.1.5"]="• Исправили вылет после подготовки шейдеров в режиме Native и рост потребления памяти во время игры.\n\n• Первый запуск займёт больше времени. Native заново подготовит шейдеры.",
        ["Vodka Continued vodka-continued-1.1.6-beta.1"]="• Это тестовая версия. Для обычной игры авторы рекомендуют стабильную 1.1.5.\n\n• В режиме Native снизили нагрузку на процессор при отрисовке кадра и исправили ошибки в отображении воды, генерации кадров и трассировке лучей.",
        ["Darner v2026.12.16.03"]="• Заставка и звук при запуске меняются в зависимости от подключённого геймпада Xbox или PlayStation.\n\n• Назначения клавиш, кнопки и макросы геймпада можно переносить отдельно через F1 → Настройки. Они также входят в общий экспорт.\n\n• Исправили прыжок по Shift, взаимодействие с объектами и управление телефоном.\n\n• Убрали тёмные прямоугольники, которые появлялись при изменении затемнения.",
        ["Foxhound v0.8.3.5"]="• Исправили передачу профиля игры в Foxhound. Для этой версии в комплект профиля входят три файла, включая список пайплайнов.\n\n• Сократили задержки при первом запуске с пустым кэшем пайплайнов.\n\n• Для части настроек вернули значения из версии 0.8.2.",
        ["MiniXS v2.2.1"]="• Исправили постепенный рост потребления видеопамяти в долгих сессиях, в том числе при смене одежды и татуировок.\n\n• Снизили приоритет фоновой распаковки ресурсов, чтобы уменьшить рывки при переходах на шестиядерных процессорах.\n\n• Сократили временные выделения памяти при отправке команд на GPU.\n\n• Кэш версии 2.2.0 совместим с этим выпуском.",
        ["Vodka v0.7.7"]="• После перехода с 0.7.6 потребуется однократная пересборка шейдеров и пайплайнов. Существующую папку кэша стоит сохранить.\n\n• В тестах автора на RTX 3070 частота кадров в доме Джейсона и центре города выросла примерно на 6%.\n\n• Поддержка Radeon остаётся экспериментальной."
    };
    string source="",summary="",full="",cachePath="";
    const string DarnerRu="""
Новое

• При запуске тема заставки и звук зависят от того, какой геймпад подключён — Xbox или PlayStation.

• В F1 → Настройки появились экспорт и импорт управления. Назначения клавиш, кнопки геймпада и макросы можно сохранить отдельно в darner-controls-export.ini. Обе команды также доступны вверху страницы «Управление».

• Общий экспорт и импорт настроек теперь учитывают и кнопки геймпада, комбинации и макросы.

Исправления

• В раскладке Darner Shift больше не вызывает прыжок. В игре снова работают Q, E, F (взаимодействие) и R (убрать телефон).

• При изменении затемнения под тёмными блоками теперь сохраняется исходный градиент игры. Чтобы вернуть прежний режим, задайте DARNER_POSTFX_GUIDE=0.
""";
    CancellationTokenSource? translation;
    void OpenNotes()
    {
        if(Selected is not {Latest:Release release,Port:Port port} item || checking || installing) return;
        var key=port.Name+" "+release.Tag;
        NotesTitle.Text=L.T("Что нового  ·  ","What's new  ·  ")+port.Name+" v"+port.Format(release.Version);
        source=release.Notes.Trim();
        if(source.Length==0) source=L.T("Автор не опубликовал описание релиза.","No release notes from the author.");
        summary=Summaries.GetValueOrDefault(key,"");
        Russian.Visibility=summary.Length>0?Visibility.Visible:Visibility.Collapsed;
        Russian.Content=L.T("Кратко на русском","Russian summary");
        var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(key+"\n"+source)));
        cachePath=Path.Combine(Port.Folder,"translations",hash+".ru.txt");
        full="";
        if(key=="Darner v2026.12.16.03" && source.Contains("DARNER_POSTFX_GUIDE=0")){
            int suffix=source.IndexOf("sha256",StringComparison.OrdinalIgnoreCase);
            full=DarnerRu+(suffix<0?"":"\n\n"+source[suffix..]);
        } else try { if(File.Exists(cachePath)) full=File.ReadAllText(cachePath); } catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        Translate.IsEnabled=release.Notes.Length>0;
        Translate.Content=L.T("Перевести полностью","Translate to Russian");
        ConfirmUpdate.Visibility=item.Next!=null?Visibility.Visible:Visibility.Collapsed;
        Library.IsEnabled=false;
        NotesPane.Visibility=Visibility.Visible;
        ShowText(!L.En && summary.Length>0?summary:source);
        Back.Focus();
    }
    void ShowText(string value)
    {
        RenderNotes(value);
    }
    static readonly HttpClient Translator=new(){Timeout=TimeSpan.FromSeconds(15)};
    static async Task<string> FetchTranslation(string chunk,bool backup,CancellationToken token)
    {
        var url=backup?"https://api.mymemory.translated.net/get?langpair=en%7Cru&q=":
            "https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=ru&dt=t&q=";
        using var json=JsonDocument.Parse(await Translator.GetStringAsync(url+Uri.EscapeDataString(chunk),token));
        var root=json.RootElement;
        var text=new StringBuilder();
        if(backup){
            if(root.GetProperty("responseStatus").ToString()!="200") throw new HttpRequestException();
            text.Append(System.Net.WebUtility.HtmlDecode(root.GetProperty("responseData").GetProperty("translatedText").GetString()));
        }else foreach(var part in root[0].EnumerateArray()) text.Append(part[0].GetString());
        if(string.IsNullOrWhiteSpace(text.ToString())) throw new InvalidDataException();
        return text.ToString();
    }
    async Task TranslateNotes()
    {
        if(full.Length>0){ShowText(full);return;}
        using var request=new CancellationTokenSource();
        translation=request;
        Translate.IsEnabled=false;
        Translate.Content=L.T("Перевожу…","Translating…");
        try {
            var output=new StringBuilder();
            bool backup=false;
            var remaining=source;
            while(remaining.Length>0){
                request.Token.ThrowIfCancellationRequested();
                int n=Math.Min(440,remaining.Length);
                while(Encoding.UTF8.GetByteCount(remaining.AsSpan(0,n))>480) n-=16;
                if(n<remaining.Length){
                    int split=remaining.LastIndexOf('\n',n-1);
                    if(split<50) split=remaining.LastIndexOf(' ',n-1);
                    if(split>0)n=split+1;
                    if(char.IsHighSurrogate(remaining[n-1]))n--;
                }
                var chunk=remaining[..n];
                remaining=remaining[n..];
                if(string.IsNullOrWhiteSpace(chunk)){output.Append(chunk);continue;}
                if(chunk.TrimStart().StartsWith("sha256",StringComparison.OrdinalIgnoreCase)){output.Append(chunk).Append(remaining);break;}
                var plain=chunk.Replace("**","").Trim();
                string result;
                try {result=await FetchTranslation(plain,backup,request.Token);}
                catch(Exception) when(!backup && !request.IsCancellationRequested){
                    backup=true;
                    result=await FetchTranslation(plain,true,request.Token);
                }
                output.Append(result.Trim()).Append(chunk[chunk.TrimEnd().Length..]);
            }
            request.Token.ThrowIfCancellationRequested();
            full=output.ToString();
            ShowText(full);
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
                File.WriteAllText(cachePath+".tmp",full);
                File.Move(cachePath+".tmp",cachePath,true);
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        } catch(Exception) when(request.IsCancellationRequested) {
        } catch(Exception) {
            ShowText(L.T("Не удалось получить полный перевод. Попробуй позже.\n\n","Full translation unavailable. Try again later.\n\n")+(summary.Length>0?summary:source));
        } finally {
            if(translation==request) {
                translation=null;
                Translate.IsEnabled=true;
                Translate.Content=L.T("Перевести полностью","Translate to Russian");
            }
        }
    }
    int clicks;
    bool startupAtOpen;
    void OpenSettings()
    {
        English.IsChecked=L.En;
        RussianLanguage.IsChecked=!L.En;
        clicks=0;
        ChooseDuration(preferences.IntroSeconds);
        RefreshSaves();
        GamePath.Text=Port.Game??L.T("Не выбрана","Not selected");
        DirectRetry.IsChecked=preferences.DirectRetry;
        ShareStats.IsChecked=preferences.ShareStats==true;
        SkipIntro.IsChecked=preferences.SkipIntro;
        PreviewBuilds.IsChecked=preferences.Previews;
        startupAtOpen=File.Exists(startup);
        AutoStart.IsChecked=startupAtOpen;
        Library.IsEnabled=false;
        SettingsPane.Visibility=Visibility.Visible;
        var initial=available!=null?NetworkTab:GeneralTab;
        initial.IsChecked=true;
        initial.Focus();
        SettingsScroll.ScrollToHome();
    }
}
