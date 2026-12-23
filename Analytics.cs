// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md.
using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Launch;

public partial class Main
{
    const string MetricsUrl="https://gta-vi-hub-stats.vpodrepnui.workers.dev/v1/event";
    static readonly HttpClient MetricsClient=new(new SocketsHttpHandler {
        AllowAutoRedirect=false,UseCookies=false
    }) { Timeout=TimeSpan.FromSeconds(6) };
    CancellationTokenSource? metrics;
    static string StatsInfo=>L.T(
        "Помоги узнать, сколько установок активно и какие сборки запускают чаще. Хаб отправит случайный ID установки, версию хаба и события запуска хаба и известных сборок. Срок хранения — 30 дней. Cloudflare обрабатывает IP при подключении. В базе нет IP, путей и сейвов. Отключить можно в настройках.",
        "Help count active installations and popular builds. The hub sends a random installation ID, hub version and launch events for the hub and known builds. Records are kept for 30 days. Cloudflare processes IPs on connection. No IPs, paths or saves in the database. Opt out in Settings.");

    static string? StatsKey(bool enabled,string? previous)=>enabled
        ? (Guid.TryParseExact(previous,"N",out var id)?id:Guid.NewGuid()).ToString("N") : null;

    internal void ApplyMetrics()
    {
        if(preferences.ShareStats!=true || !Guid.TryParseExact(preferences.StatsId,"N",out _)){
            metrics?.Cancel();
            metrics?.Dispose();
            metrics=null;
        } else if(metrics==null){
            metrics=new();
            _=CountEvent("hub");
        }
    }

    async Task CountEvent(string? kind)
    {
        if(metrics==null || preferences.ShareStats!=true ||
            kind is not ("hub" or "Darner" or "Foxhound" or "LMB" or "MiniXS" or "Vodka"))return;
        try{
            var json=JsonSerializer.Serialize(new {id=preferences.StatsId,version=HubCurrent.ToString(3),@event=kind});
            using var body=new StringContent(json,Encoding.UTF8,"application/json");
            using var response=await MetricsClient.PostAsync(MetricsUrl,body,metrics.Token).ConfigureAwait(false);
        }catch(Exception e) when(e is HttpRequestException or OperationCanceledException or IOException){}
    }

    internal async Task OfferMetrics()
    {
        if(preferences.ShareStats!=null)return;
        while(IsLoaded && (Intro.IsVisible || pendingDialog!=null || !Library.IsEnabled || checking || installing || labBusy))
            await Task.Delay(200);
        if(!IsLoaded || preferences.ShareStats!=null || !IsActive)return;
        try{
            if(File.Exists(config) && JsonSerializer.Deserialize<Preferences>(File.ReadAllText(config))!=preferences)return;
            bool allow=await Prompt(L.T("Делиться статистикой?","Share usage statistics?"),StatsInfo,
                L.T("Разрешить","Allow"),cancelLabel:L.T("Нет, спасибо","No thanks"));
            if(!IsLoaded)return;
            var next=preferences with {ShareStats=allow,StatsId=StatsKey(allow,null)};
            File.WriteAllText(config+".tmp",JsonSerializer.Serialize(next));
            File.Move(config+".tmp",config,true);
            preferences=next;
            ApplyMetrics();
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){}
    }
}
