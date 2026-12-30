// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Launch;

partial record Port
{
    internal string Format(BuildId id)=>Name=="Darner" && id.Stage=="" && id.Core.Revision>=0
        ? $"{id.Core.Major}.{id.Core.Minor:00}.{id.Core.Build:00}.{id.Core.Revision:00}" : id.ToString();
    internal bool Legacy => Name is "Foxhound" or "LMB" or "Vodka";
    internal bool NativeLmb => Name=="LMB Native";
    internal bool IsLmb => Name=="LMB" || NativeLmb;
    internal bool PortableLauncher => Name is "Tequila" or "Vodka Continued" or "Mandy";
    internal string? Engine => Name switch {
        "Tequila"=>"tequila.exe",
        "Vodka Continued"=>"vodka-continued.exe",
        "Mandy"=>"leonida.exe",
        _=>null
    };
    internal string Guide => Name switch {
        "Darner"=>L.T("Устанавливается в папку игры. Настройки графики и управления открываются по F1.","Installs in the game folder. Press F1 in game for graphics and controls."),
        "MiniXS"=>L.T("Получает путь к игре из настроек хаба.","Uses the game folder from Hub settings."),
        "LMB Native"=>L.T("Отдельная установка LMB 0.9 и новее. В Native Setup укажи исходную папку игры и проверь место для пакетов текстур.","Separate install for LMB 0.9 and newer. In Native Setup, choose the source game folder and check free space for texture packs."),
        "LMB"=>L.T("Прежняя версия Larp More Better. Для версии 0.9 и новее выбери LMB Native в каталоге.","Earlier Larp More Better release. For 0.9 and later choose LMB Native in the catalog."),
        "Vodka"=>L.T("Исходная Vodka. Версия Continued работает отдельно и сохраняет свои настройки.","Original Vodka. The Continued fork runs separately with its own settings."),
        "Vodka Continued"=>L.T("Отдельная версия Vodka. Проверь папку игры на вкладке Play и библиотеки в Runtimes.","Independent Vodka fork. Check the game folder under Play and dependencies under Runtimes."),
        "Tequila"=>L.T("Лаунчер Tequila с выбором движка. Путь к игре настраивается в Play, библиотеки — в Runtimes.","Tequila launcher with engine selection. Choose the game folder under Play and check dependencies in Runtimes."),
        "Suspect"=>L.T("Лаунчер с режимами Classic и Native. Выбери папку и установи нужный движок в лаунчере.","Launcher for Classic and Native. Select a folder and install your preferred engine in the launcher."),
        "Mandy"=>L.T("При первом запуске проверь папку установки Mandy и укажи путь к игре.","Check the Mandy install location and choose the game folder on first launch."),
        "Foxhound"=>L.T("Профиль игры устанавливается отдельно.","The title profile is installed separately."),
        _=>""
    };

    // Only operate on the hub's known data layout. A launcher may be pointed at
    // an unrelated directory, even after it was originally installed by the hub.
    internal bool ManagedData {
        get {
            if(Name=="Suspect")return false;
            if(NativeLmb)return Directory.Exists(Path.Combine(DirectoryPath,"data","7952987A"));
            if(!PortableLauncher && Name!="Vodka")return true;
            var config=Path.Combine(DirectoryPath,"launcher-config.json");
            if(!File.Exists(config))return Name=="Vodka";
            try {
                var info=new FileInfo(config);
                if(info.LinkTarget!=null || info.Length>4_000_000)return false;
                using var doc=JsonDocument.Parse(File.ReadAllBytes(config));
                var path=doc.RootElement.GetProperty("paths").GetProperty("dataDir").GetString();
                return path!=null && Path.IsPathFullyQualified(path) &&
                    Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)).Equals(Path.Combine(DirectoryPath,"data"),StringComparison.OrdinalIgnoreCase);
            } catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException or ArgumentException or NotSupportedException) { return false; }
        }
    }

    void PreparePortable(string payload)
    {
        if(Name=="Tequila")File.WriteAllText(Path.Combine(payload,"tequila-portable.txt"),"");
        if(Name=="Vodka Continued")File.WriteAllText(Path.Combine(payload,"vodka-portable.txt"),"");
        if(!ValidGame(Game))return;
        var paths=new Dictionary<string,string>{
            ["gameDir"]=Game!,
            [Name=="Mandy"?"leonidaExe":"larpExe"]=Path.Combine(DirectoryPath,Engine!),
            ["dataDir"]=Path.Combine(DirectoryPath,"data"),
            ["cacheDir"]=Path.Combine(DirectoryPath,"cache")
        };
        var settings=new Dictionary<string,object>{{"paths",paths}};
        if(Name=="Mandy")settings["installDir"]=DirectoryPath;
        File.WriteAllText(Path.Combine(payload,"launcher-config.json"),JsonSerializer.Serialize(settings));
    }

    bool PackagePart(string key) => (Name,key) switch {
        ("LMB Native","larp-launcher.exe" or "release-manifest.json" or "bin" or "D3D12" or "tools" or "dstorage.dll" or "dstoragecore.dll" or "SDL3.dll" or "THIRD-PARTY.txt" or "README.txt")=>true,
        ("LMB Native" or "Mandy","msvcp140.dll" or "vcruntime140.dll" or "vcruntime140_1.dll")=>true,
        ("Mandy","mandy-launcher.exe" or "leonida.exe" or "pipeline-recipes.bin" or "macos")=>true,
        ("Tequila","tequila.exe" or "tequila-launcher.exe" or "ATTRIBUTION.md")=>true,
        ("Vodka Continued","vodka-continued.exe" or "vodka-continued-launcher.exe")=>true,
        ("Vodka Continued" or "Tequila","native" or "CHANGELOG.md" or "README.md")=>true,
        ("Vodka Continued" or "Mandy","linux")=>true,
        ("Vodka Continued" or "Tequila" or "Mandy","licenses" or "scripts" or "shader-replace")=>true,
        ("Vodka Continued" or "Tequila" or "Mandy" or "LMB Native","LICENSE")=>true,
        _=>false
    };

    // A native LMB archive provides an engine builder. larp.exe is generated
    // from the user's own source folder by the launcher, never by the hub.
    static void CheckNativePackage(string payload,List<string> keys,BuildId expected)
    {
        const string manifest="release-manifest.json";
        var file=new FileInfo(Path.Combine(payload,manifest));
        if(!file.Exists || file.Length>4_000_000)throw new InvalidDataException(L.T("Нет манифеста LMB Native.","Missing LMB Native manifest."));
        using var doc=JsonDocument.Parse(File.ReadAllBytes(file.FullName));
        var root=doc.RootElement;
        if(root.GetProperty("package_format").GetString()!="moonshot-v1" ||
           !BuildId.TryParse(root.GetProperty("version").GetString(),out var version) || version!=expected)
            throw new InvalidDataException(L.T("Версия или формат LMB не совпадают.","LMB version or package format mismatch."));
        var remaining=keys.Where(k=>k!=manifest).ToHashSet(StringComparer.Ordinal);
        foreach(var part in root.GetProperty("files").EnumerateObject()){
            if(!remaining.Remove(part.Name))throw new InvalidDataException(L.T("Состав LMB не совпадает с манифестом.","LMB file list does not match the manifest."));
            string path=Path.Combine(payload,part.Name);
            if(new FileInfo(path).Length!=part.Value.GetProperty("size").GetInt64() ||
               !Digest(path).Equals(part.Value.GetProperty("sha256").GetString(),StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(L.T("Не совпадает файл LMB ","LMB file mismatch ")+part.Name);
        }
        if(remaining.Count!=0 || !keys.Any(k=>k.StartsWith("bin/")) || !keys.Any(k=>k.StartsWith("tools/")))
            throw new InvalidDataException(L.T("Неполный комплект LMB Native.","Incomplete LMB Native package."));
    }
}
