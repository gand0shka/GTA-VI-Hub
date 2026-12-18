// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Launch;

internal record LabRow(bool Archived,int Reports,double? Score,double? Fps,double? Crashes)
{
    internal double? Value(int sort)=>sort switch {1=>Score,2=>Fps,3=>Crashes,_=>null};
    internal string Label(int sort)=>Archived?"Нет свежих тестов":Value(sort)==null?"Нет данных":sort switch {
        1=>$"{Score:0.#}/100",2=>$"{Fps:0.#} FPS",3=>$"{Crashes:0.##} выл./ч",_=>""};
    internal string Tip=>(Archived?"Нет свежих тестов. Ниже приведены прошлые результаты.\n":"")+$"PortWatch Lab · RT включена · отчётов: {Reports}\nРейтинг: {Score?.ToString("0.#")??"—"} · FPS: {Fps?.ToString("0.#")??"—"} · вылетов/ч: {Crashes?.ToString("0.##")??"—"}\nОценка проекта, без разделения версий и профилей.";
}

internal record LabBoard(DateTimeOffset Updated,Dictionary<string,LabRow> Rows)
{
    internal static LabBoard Parse(string json)
    {
        using var doc=JsonDocument.Parse(json);
        var root=doc.RootElement;
        var builds=root.GetProperty("builds");
        var rows=new Dictionary<string,LabRow>();
        foreach(var (name,id) in new[]{("Darner","darner"),("Foxhound","foxhound"),("MiniXS","minixs"),("LMB","larp-more-better"),("Vodka","vodka")}){
            if(!builds.TryGetProperty(id,out var build))continue;
            bool archived=build.GetProperty("status").GetString()=="retired";
            if(!build.TryGetProperty("modes",out var modes)||!modes.TryGetProperty("on",out var mode))continue;
            double? Number(string key)=>mode.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Number&&
                v.TryGetDouble(out var n)&&double.IsFinite(n)&&n>=0?n:null;
            int reports=(int)(Number("reports")??0);
            if(reports>0)rows[name]=new(archived,reports,Number("score"),Number("fps"),Number("crashesPerHour"));
        }
        if(rows.Count==0)throw new InvalidDataException();
        return new(root.GetProperty("updated").GetDateTimeOffset(),rows);
    }
}

public partial class Main
{
    static readonly HttpClient LabHttp=new(){Timeout=TimeSpan.FromSeconds(10),MaxResponseContentBufferSize=4000000};
    LabBoard? board;
    bool labBusy;
    int sortMode;
    Button[] SortButtons=>[ByName,ByLab,ByFps,ByStability];

    void InitRanking()
    {
        foreach(var (button,index) in SortButtons.Select((b,i)=>(b,i)))
            button.Click+=async (_,_)=>await Rank(index);
        ActivityTracker.Click+=async (_,_)=>{
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://activity.wtf/"){UseShellExecute=true}); }
            catch(Exception){ await Prompt("Не удалось открыть браузер","Адрес трекера — https://activity.wtf/"); }
        };
        RefreshLab.Click+=async (_,_)=>await Rank(sortMode==0?1:sortMode,true);
        LabLabel.ToolTip="PortWatch Lab · RT включена. Эталонный ПК уровня RTX 4070 и Ryzen 7 7700X, 1440p с масштабированием до 4K. Без свежих тестов сборка остаётся вне рейтинга. Это не влияет на проверку обновлений.";
    }

    async Task Rank(int mode,bool reload=false)
    {
        if(labBusy||installing||checking)return;
        bool failed=false;
        if(mode!=0 && (board==null||reload||DateTimeOffset.UtcNow-board.Updated>TimeSpan.FromHours(6))){
            labBusy=true;
            State();
            LabLabel.Text="Загружаю PortWatch…";
            try {
                board=LabBoard.Parse(await LabHttp.GetStringAsync("https://portwatch-vi.xyz/data/community.json"));
            } catch(Exception e){System.Diagnostics.Debug.WriteLine(e);failed=true;}
            finally {labBusy=false;}
        }
        sortMode=board==null?0:mode;
        var selected=Selected;
        OrderEntries();
        if(failed)LabLabel.Text=board==null?"PortWatch недоступен":LabLabel.Text+" · старая сводка";
        for(int i=0;i<items.Count;i++)((Border)Ticks.Children[i]).ToolTip=items[i].Label;
        Builds.Items.Refresh();
        Builds.SelectedItem=selected;
        if(selected!=null)Builds.ScrollIntoView(selected);
        State();
    }

    void OrderEntries()
    {
        foreach(var (b,i) in SortButtons.Select((b,i)=>(b,i))){
            b.SetResourceReference(Control.BackgroundProperty,i==sortMode?"Accent":"KeyFace");
            b.SetResourceReference(Control.ForegroundProperty,i==sortMode?"Ink":"TextColor");
        }
        LabLabel.Text=sortMode==0?"PortWatch Lab":$"PortWatch · {board!.Updated.LocalDateTime:dd.MM}";
        LabRow? Row(Entry e)=>sortMode==0?null:board?.Rows.GetValueOrDefault(e.Port?.Name??"");
        foreach(var item in items){
            var row=Row(item);
            item.Metric=sortMode==0?"":row?.Label(sortMode)??"Нет данных";
            item.StatsTip=row?.Tip??"Нет замеров PortWatch Lab";
        }
        var sorted=items.OrderBy(e=>Row(e) switch {null=>2,{Archived:true}=>1,var r=>r.Value(sortMode)==null?2:0})
            .ThenBy(e=>Row(e) is {Archived:false} r?r.Value(sortMode)*(sortMode==3?1:-1):null)
            .ThenBy(e=>e.Label,StringComparer.CurrentCultureIgnoreCase).ToArray();
        items.Clear();
        items.AddRange(sorted);
    }
}
