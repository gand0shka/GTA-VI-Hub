// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json;

namespace Launch;

public partial class Main
{
    void DetectGame()
    {
        Port.Game=preferences.GameFolder;
        if(Port.ValidGame(Port.Game))return;
        foreach(var path in Directory.EnumerateFiles(Port.Folder,"*.lnk")) {
            try {
                string target=shell.CreateShortcut(path).TargetPath;
                if(!Path.GetFileName(target).Equals("darner.exe",StringComparison.OrdinalIgnoreCase))continue;
                var parent=Path.GetDirectoryName(target);
                if(Port.ValidGame(parent)){ Port.Game=parent;return; }
            } catch(Exception e){Debug.WriteLine(e);}
        }
        Port.Game=new[]{Port.Folder,Port.Root,Path.Combine(Port.Root,"Darner")}.FirstOrDefault(Port.ValidGame);
    }

    async Task<string?> ChooseGame()
    {
        var picker=new Microsoft.Win32.OpenFolderDialog { Title=L.T("Папка с ","Folder containing ")+Port.GameName,
            InitialDirectory=Port.ValidGame(Port.Game)?Port.Game!:Port.Root };
        while(picker.ShowDialog(this)==true) {
            if(Port.ValidGame(picker.FolderName))return picker.FolderName;
            await Prompt(L.T("Игра не найдена","Game not found"),L.T("Выбери папку, где лежит ","Select the folder containing ")+Port.GameName+".");
        }
        return null;
    }

    async Task<bool> EnsureGame()
    {
        if(Port.ValidGame(Port.Game))return true;
        if(!await Prompt(L.T("Где установлена игра?","Where is the game installed?"),L.T("Выбери папку с ","Choose the folder containing ")+Port.GameName+L.T(". Хаб запомнит её для запуска и новых установок. Изменить путь можно в настройках.",". The hub remembers it for launches and new installs. You can change it in Settings."),L.T("Выбрать папку","Select folder")))return false;
        if(await ChooseGame() is not string path)return false;
        try {
            var next=preferences with { GameFolder=path };
            File.WriteAllText(config+".tmp",JsonSerializer.Serialize(next));
            File.Move(config+".tmp",config,true);
            preferences=next;
            Port.Game=path;
            ReadLinks(null);
            return true;
        } catch(Exception e){await Prompt(L.T("Ошибка сохранения","Could not save"),e.Message);return false;}
    }

    internal async Task StartupCheck()
    {
        var hubCheck=CheckHub();
        if(!Port.ValidGame(Port.Game)) {
            while(Intro.IsVisible && IsLoaded)await Task.Delay(50);
            if(!IsLoaded)return;
            await EnsureGame();
        }
        if(!IsLoaded)return;
        await Task.WhenAll(hubCheck,Check());
        await OfferHubUpdate();
    }

    internal static ProcessStartInfo DirectStart(string target)
    {
        var info=new ProcessStartInfo(target){ UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(target)! };
        if(!Port.ValidGame(Port.Game))throw new IOException(L.T("Выбери папку игры в настройках.","Select the game folder in Settings."));
        if(Path.GetFileName(target).Equals("MiniXS.exe",StringComparison.OrdinalIgnoreCase)) {
            info.ArgumentList.Add("play");
            info.ArgumentList.Add(Path.Combine(Port.Game!,Port.GameName));
            info.Environment["LARP_GAME_DIR"]=Port.Game;
        } else info.Environment["DARNER_GAME_DIR"]=Port.Game;
        return info;
    }
}
