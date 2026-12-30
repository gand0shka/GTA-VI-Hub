// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System.Globalization;
namespace Launch;

internal static class L
{
    internal static bool En { get; set; }
    internal static string T(string ru,string en)=>En?en:ru;
}

public partial class Main
{
    void SetLanguage(string? language)
    {
        L.En=language==null ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="ru" : language=="en";
        CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(L.En?"en-US":"ru-RU");
        Resources["Ui14"]=L.T("Нажми или перетащи, чтобы выбрать сборку","Click or drag to select a build");
        Resources["Ui15"]=L.T("Сборки","Builds");
        Resources["Ui16"]=L.T("Каталог","Catalog");
        Resources["Ui17"]=L.T("Проверить версии","Check updates");
        Resources["Ui18"]=L.T("Добавить сборку","Add build");
        Resources["SaveScope"]=L.T("Операции с сохранениями выполняются сразу.","Changes to save files take effect immediately.");
        Resources["GeneralTitle"]=L.T("Общие","General");
        Resources["VisualTitle"]=L.T("Оформление","Appearance");
        Resources["FilesTitle"]=L.T("Сохранения","Saves");
        Resources["NetworkTitle"]=L.T("Обновления","Updates");
        Resources["LanguageTitle"]=L.T("Язык интерфейса","Language");
        Resources["StartTitle"]=L.T("Запуск","Startup");
        Resources["Ui19"]=L.T("Настройки","Settings");
        Resources["Ui20"]=L.T("А–Я","A–Z");
        Resources["Ui21"]=L.T("По названию","By name");
        Resources["Ui22"]=L.T("Рейтинг","Score");
        Resources["Ui23"]=L.T("Оценка PortWatch Lab по убыванию","Highest PortWatch Lab score first");
        Resources["Ui24"]=L.T("Средний FPS на эталонном ПК","Average FPS on the reference PC");
        Resources["Ui25"]=L.T("Стабильность","Stability");
        Resources["Ui26"]=L.T("Сначала меньше вылетов в час","Fewest crashes per hour first");
        Resources["Ui27"]=L.T("Обновить PortWatch","Refresh PortWatch");
        Resources["Ui28"]=L.T("Открыть независимый рейтинг actiVIty в браузере","Open actiVIty rankings in your browser");
        Resources["Ui29"]=L.T("Выбери сборку в каталоге или добавь свой файл","Choose a build from the catalog or add your own file");
        Resources["Ui30"]=L.T("Что нового","What's new");
        Resources["Ui31"]=L.T("Обновить","Update");
        Resources["Ui32"]=L.T("Убрать из списка","Remove");
        Resources["Ui33"]=L.T("Убрать ярлык из хаба","Remove shortcut from the hub");
        Resources["Ui34"]=L.T("Запустить","Launch");
        Resources["Ui35"]=L.T("Назад","Back");
        Resources["Ui36"]=L.T("Каталог сборок","Build catalog");
        Resources["Ui37"]=L.T("Отмена","Cancel");
        Resources["Ui38"]=L.T("Сохранить","Save");
        Resources["Ui39"]=L.T("Проверить","Check");
        Resources["Ui40"]=L.T("Выбрать папку","Select folder");
        Resources["Ui41"]=L.T("Папка игры","Game folder");
        Resources["Ui42"]=L.T("Создать копию","Back up");
        Resources["Ui43"]=L.T("Общие сохранения","Shared saves");
        Resources["Ui44"]=L.T("Тема оформления","Theme");
        Resources["Ui45"]=L.T("Пальмы","Palms");
        Resources["Ui46"]=L.T("Ночной берег","Night coast");
        Resources["Ui47"]=L.T("Шоссе","Highway");
        Resources["Ui48"]=L.T("3 секунды","3 seconds");
        Resources["Ui49"]=L.T("5 секунд","5 seconds");
        Resources["Ui50"]=L.T("Длительность заставки","Intro duration");
        Resources["Ui51"]=L.T("Нажми для просмотра со звуком","Click to preview with sound");
        Resources["Ui52"]=L.T("Открывать GTA VI Hub при входе в Windows","Start GTA VI Hub when I sign in to Windows");
        Resources["DirectRetryLabel"]=L.T("Повторять запросы обновлений без прокси при сбое","Retry failed update requests without a proxy");
        Resources["DirectRetryHint"]=L.T("При прямой проверке версий и загрузке файлов серверы увидят ваш IP-адрес.","Version and download servers can see your IP address on direct connections.");
        Resources["ShareStatsLabel"]=L.T("Делиться статистикой запусков","Share launch statistics");
        Resources["StatsInfo"]=StatsInfo;
        Resources["PreviewLabel"]=L.T("Получать тестовые сборки","Include pre-release builds");
        Resources["PreviewHint"]=L.T("Показывать Alpha, Beta и RC в каталоге и обновлениях. Установка только вручную.","Show Alpha, Beta and RC in the catalog and updates. Manual installation only.");
        Resources["Ui53"]=L.T("Пропускать заставку хаба и звук запуска","Skip intro and startup sound");
        Resources["Ui54"]=L.T("По-русски","Russian");
        Resources["Ui55"]=L.T("Оригинал","Original");
        Resources["Ui56"]=L.T("Перевести","Translate");
        Resources["Ui57"]=L.T("Перевод публичных заметок через Google, при сбое — MyMemory","Translate public notes into Russian via Google or MyMemory");
        Resources["Ui58"]=L.T("Закрыть","Close");
        Resources["Ui59"]=L.T("Установить обновление","Install update");
        Resources["Ui60"]=L.T("Вернуть прогресс до подключения","Restore progress from before linking");
        Resources["ManageText"]=L.T("Управление","Manage");
        Resources["ManagerBack"]=L.T("Назад","Back");
    }
}
