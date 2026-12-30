# GTA VI Hub

Менеджер сборок и сохранений GTA VI для Windows. Выберите сборку в списке или перетащите указатель на шкале магнитолы. Хаб запомнит ярлыки, проверит версии и перед запуском сделает копию сохранений для поддерживаемых сборок.

[Скачать для Windows x64](https://github.com/gand0shka/GTA-VI-Hub/releases/latest/download/GTA-VI-Hub-win-x64.zip) · [Новые сборки](#каталог) · [English guide](#english-quick-start) · [Все релизы](https://github.com/gand0shka/GTA-VI-Hub/releases)

> **RU · Дисклеймер**
>
> GTA VI Hub — независимый неофициальный проект. Он не связан с Rockstar Games или Take-Two Interactive и не получил от них официального одобрения или спонсорской поддержки. Все товарные знаки принадлежат их владельцам. Хаб не содержит и не распространяет файлы игры. Для запуска игры нужна собственная, законно приобретённая копия.
>
> **EN · Disclaimer**
>
> GTA VI Hub is an independent, unofficial project. It is not affiliated with, endorsed by, or sponsored by Rockstar Games or Take-Two Interactive. All trademarks belong to their respective owners. The hub does not include or distribute game files. Users are responsible for obtaining their own legal copy of the game.

## Что нового в 1.1.15

В каталоге появились **Tequila, Vodka Continued, LMB Native, Mandy и Suspect**. Darner и MiniXS тоже доступны. Обновление хаба сохраняет ваши ярлыки и настройки. Каждую сборку можно установить отдельно.

- **Каталог.** Перед загрузкой видны источник, версия, размер и подсказка для первого запуска. Если сборка уже есть в библиотеке, нажмите **Показать**, чтобы перейти к ней. Кнопка **Добавить в хаб** вернёт ярлык найденной установки.
- **Настройки.** Вкладки сверху разделяют общие параметры, оформление, сохранения и обновления. В низком окне шапка сворачивается, чтобы оставить место для настроек и управления.
- **Список сборок.** Выбранная строка остаётся активной, пока хаб получает версии. Рейтинг PortWatch различает новые проекты. У классической LMB и LMB Native разные записи в библиотеке.
- **Что нового.** Хаб оформляет заголовки, списки и фрагменты кода в описаниях релизов. Для ряда версий есть короткие русские сводки, которые открываются без запроса к переводчику.
- **Управление.** Хаб быстрее подсчитывает размер кэша. Если папка связана с другим каталогом или закрыта для чтения, хаб пропускает её и показывает остальные доступные действия.

<p align="center">
  <a href="docs/screenshots/library.png"><img src="docs/screenshots/library.png" width="640" alt="Хаб 1.1.15 в теме «Пальмы». Семь сборок по рейтингу PortWatch, выбран Darner"></a>
</p>

<details>
<summary>Скриншоты 1.1.15 на русском · каталог, настройки, сохранения и управление</summary>

| [Каталог и размеры загрузок](docs/screenshots/catalog.png) | [Оформление и заставки](docs/screenshots/settings.png) |
| --- | --- |
| [![Все семь сборок в каталоге](docs/screenshots/catalog.png)](docs/screenshots/catalog.png) | [![Вкладка «Оформление» с тремя темами](docs/screenshots/settings.png)](docs/screenshots/settings.png) |
| [Общие сохранения](docs/screenshots/saves.png) | [Статистика, откат и очистка](docs/screenshots/manage.png) |
| [![Подключение и отключение общих сохранений](docs/screenshots/saves.png)](docs/screenshots/saves.png) | [![Управление сборкой Tequila](docs/screenshots/manage.png)](docs/screenshots/manage.png) |
| [Проверка обновлений](docs/screenshots/updates.png) | [Что нового в Tequila](docs/screenshots/tequila.png) |
| [![Версия хаба, тестовые сборки и сетевые настройки](docs/screenshots/updates.png)](docs/screenshots/updates.png) | [![Краткое описание Tequila 1.0.0 на русском](docs/screenshots/tequila.png)](docs/screenshots/tequila.png) |

Снимки сделаны в отдельном профиле. Слоты и история запусков демонстрационные. Версии и рейтинг меняются со временем. В библиотеке показана и тестовая версия Vodka Continued, а чистый каталог по умолчанию предлагает стабильные выпуски.

</details>

## Быстрый старт

1. Скачайте [GTA VI Hub для Windows x64](https://github.com/gand0shka/GTA-VI-Hub/releases/latest/download/GTA-VI-Hub-win-x64.zip). В архиве уже есть .NET.
2. Распакуйте весь ZIP в отдельную папку с правом записи и запустите **GTA VI Hub.exe**.
3. Откройте **Настройки → Общие**, выберите папку с `game_scarlett_master.exe` и нажмите **Сохранить**. На этой же вкладке можно сменить язык.
4. Откройте **Каталог** для загрузки сборки или нажмите **Добавить сборку**, чтобы выбрать свой файл.

## Каталог

Откройте **Каталог**, нажмите **Скачать** и проверьте источник и папку перед подтверждением. Хаб сверяет размер и SHA-256, распаковывает поддерживаемые файлы и добавляет ярлык. Запускайте установленную сборку из библиотеки. Игровые файлы и сторонние сборки в ZIP хаба не входят.

| Сборка | Что устанавливает хаб | Что сделать при первом запуске |
| --- | --- | --- |
| [Tequila](https://github.com/recompdev/tequila/releases) | Лаунчер и движок в папке `Tequila`. Можно выбрать Classic или Native. | Во вкладке **Play** проверьте папку игры, в **Runtimes** — библиотеки. В Native при первом запуске потребуется подготовка шейдеров. |
| [Vodka Continued](https://git.gtahub.st/ClemEsBot1/vodka-continued/releases) | Отдельная ветка Vodka в папке `Vodka-Continued`. У неё собственные настройки и обновления. | Проверьте **Play** и **Runtimes**. При желании подключите общий прогресс в хабе. Оригинальная Vodka останется на месте. |
| [LMB Native](https://github.com/larp-more-better/larp-more-better/releases) | Лаунчер и инструменты подготовки LMB 0.9 и новее в `LMB-Native`. Классическая LMB 0.8 остаётся отдельно. | В **Native Setup** выберите исходную папку игры, проверьте свободное место и дождитесь создания пакетов текстур. |
| [Mandy](https://github.com/MandyFR/mandy/releases) | Полный пакет для Windows в папке `Mandy`, включая `mandy-launcher.exe` и `leonida.exe`. | Проверьте папку установки в лаунчере и укажите путь к игре, если он ещё не выбран. |
| [Suspect](https://github.com/DKSus17/Suspect/releases) | Только `Suspect-Launcher.exe`. | В лаунчере выберите папку и установите движок Classic или Native. Suspect сам управляет сохранениями. |
| [Darner](https://git.gtahub.st/TrustNo1/Darner/releases) | `darner.exe` в папке игры рядом с `game_scarlett_master.exe`. | Дайте хабу доступ на запись в папку игры. В игре нажмите **F1** для настройки графики и управления. |
| MiniXS | `MiniXS.exe` в отдельной папке. Собственные CMD-профили продолжают работать. | Выберите папку игры в хабе. При запуске хаб передаст её команде `play`. |

### Если сборка уже установлена

- **В библиотеке → Показать** откроет нужную строку. **На диске → Добавить в хаб** создаст ярлык. Для своей папки используйте **Добавить сборку**. Хаб не заменяет занятую папку при новой установке.
- Классические LMB, Vodka и Foxhound остаются доступными через существующие ярлыки. Если для исходной Vodka доступен только номер на зеркале, хаб покажет его без скачивания пакета.
- Если лаунчер Tequila, Mandy, Vodka или Vodka Continued обновился самостоятельно, хаб может скачать соответствующий архив и сравнить оба EXE. При совпадении он запоминает версию без переустановки.

Перед обновлением нажмите **Что нового**. Для полного перевода по запросу хаб отправляет публичный текст релиза в Google Translate или MyMemory.

В **Настройки → Обновления** можно включить **Получать тестовые сборки**. Это добавит Alpha, Beta и RC в каталог и проверку версий. Каждая установка требует подтверждения. Сам хаб обновляется только до стабильных версий.

Проверка контрольной суммы подтверждает соответствие пакета данным источника. Перед запуском стороннего ПО проверьте его происхождение.

### Расположение файлов

Пример расположения файлов. Папка игры может быть на другом диске.

```text
Hub/GTA VI Hub.exe
Game/game_scarlett_master.exe
Game/darner.exe
LMB/larp-launcher.exe
MiniXS/MiniXS.exe
LMB-Native/larp-launcher.exe
Tequila/tequila-launcher.exe
Mandy/mandy-launcher.exe
Suspect/Suspect-Launcher.exe
Vodka-Continued/vodka-continued-launcher.exe
Vodka-v0.7.7/vodka.exe
```

Ярлыки из других папок тоже можно запускать. Проверка обновлений зависит от пути, распознавания версии и доступности сторонних серверов.

Игры, сторонние сборки и сохранения в репозиторий не входят.

## Свои ярлыки

Нажмите **Добавить сборку** и выберите файл EXE, CMD, BAT или ярлык LNK. Хаб хранит ярлыки рядом со своим EXE. Кнопка **Управление → Убрать из списка** перемещает ярлык в папку Removed. Файлы сборки и сохранения остаются на месте.

## Обновление хаба

При запуске хаб проверяет стабильные релизы на GitHub. Если есть новая версия, появится описание изменений. Нажмите **Обновить** или **Позже**. При выборе «Позже» предложение повторится при следующем запуске.

Для ручной проверки откройте **Настройки → Обновления → Проверить**. Если хаб уже нашёл обновление, рядом с шестерёнкой появится отметка. Сначала сохраните изменения настроек, затем нажмите **Обновить хаб**. Хаб сверит размер и SHA-256, проверит запуск нового EXE, сохранит предыдущие файлы в папке `Hub-backup-…` и перезапустится.

Для версий до 1.1.2 закройте хаб и распакуйте ZIP поверх предыдущей версии вручную. При переходе с 1.1.0, если Darner остался в отдельной папке, укажите папку игры и установите Darner через каталог. Старые файлы останутся на месте.

## Управление сборкой

Выберите сборку и нажмите **Управление**. Время считается по процессу, пока открыт хаб, включая загрузку и паузы. Запуски, последнее время старта и длительность хранятся локально в sessions.json по имени ярлыка. Для пользовательских ярлыков может учитываться время оболочки.

- Для сборок с известным путём к сохранениям перед запуском хаб копирует saves и storage в **Hub Auto Saves** рядом с папкой хаба и проверяет SHA-256. Хранятся пять последних копий для каждого источника. Подключённые сборки используют общую историю. Если сделать копию не удалось, хаб спрашивает, запускать ли без неё.
- Откат доступен после обновления сборки через хаб 1.1.8 или новее. Закройте игру и лаунчеры. Если файлы изменены вручную, хаб отменит откат.
- Отметьте нужные кэши, журналы и архивы и проверьте пути перед удалением. Кэш придётся собрать заново. Удаление архива исключает откат к этой версии. Старые архивы из одного EXE Darner и MiniXS доступны только для очистки.

## Общие сохранения

Закройте игру и лаунчеры. Откройте **Настройки → Сохранения**. Нажмите **Сделать общей** у сборки с нужным прогрессом, затем **Подключить** у каждой из остальных. Если общая папка уже есть, сначала проверьте число слотов. Наведите курсор на строку, чтобы увидеть путь.

Для Darner хаб проверяет папку данных в LocalAppData. Для MiniXS, LMB и портативных лаунчеров он использует папку `data/7952987A` внутри сборки. LMB Native появляется здесь, когда папка данных уже создана. Если у лаунчера выбран нестандартный путь, сначала проверьте его. Suspect управляет сохранениями самостоятельно. Папки saves и storage подключаются через соединения NTFS к Shared-GTA6-Saves рядом с хабом. Графические настройки остаются отдельными.

**Слоты не объединяются.** При подключении общий прогресс становится активным. Копии лежат в Save Backups, прежние папки остаются с суффиксом `.before-…`. Изменения и удаления общие. Запускайте по одной сборке и делайте копию перед импортом или заменой сохранений.

### Отключение общих сохранений

Закройте игру и лаунчеры. В разделе **Настройки → Сохранения** нажмите **Отключить** рядом с нужной сборкой. По умолчанию она получит отдельную копию текущего прогресса. Чтобы восстановить её собственные слоты, отметьте **Вернуть прогресс до подключения**. Этот вариант доступен, если хаб нашёл прежние локальные слоты в папке `saves.before-…`. Перед переключением хаб проверяет резервную копию общего прогресса.

Если две сборки используют одну и ту же папку данных целиком, хаб блокирует одиночное отключение, чтобы сохранить подключение второй сборки.

## Сравнение сборок

В библиотеке выберите **Рейтинг**, **FPS** или **Стабильность**. Хаб запрашивает [сводку PortWatch Lab](https://portwatch-vi.xyz/data/community.json) при выборе сортировки. Данные об установленных сборках и компьютере не отправляются. Кнопка со стрелкой обновляет сводку, **А–Я** возвращает сортировку по названию.

Сравниваются отчёты с включённой трассировкой лучей. Рейтинг и FPS идут по убыванию, вылеты в час — по возрастанию. Наведите указатель на показатель, чтобы увидеть число отчётов. Дата сводки указана по местному времени. Профили одной сборки получают общую оценку. FPS относится к эталонной конфигурации трекера, результат на вашем ПК может отличаться.

«Нет свежих тестов» означает, что PortWatch исключил сборку из текущего сравнения. Она может по-прежнему получать обновления. Кнопка [actiVIty ↗](https://activity.wtf/) открывает независимый рейтинг в браузере. У него своя методика, поэтому его оценки учитываются только на сайте. При отсутствии замеров хаб показывает «Нет данных». При сбое сети сохраняется последняя загруженная в этом сеансе сводка.

## Сборка из исходников

На Windows с установленным [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) откройте PowerShell в папке проекта и выполните

```powershell
dotnet publish .\Launch.csproj -c Release -o ..\Hub
& "..\Hub\GTA VI Hub.exe"
```

Для запуска на другом ПК перенесите папку Hub целиком и установите .NET 10 Desktop Runtime. Выберите папку с правом записи.

## English quick start

GTA VI Hub manages Windows build shortcuts, checks for updates and backs up supported saves before launch. The game and third-party builds are separate downloads.

1. [Download the Windows x64 ZIP](https://github.com/gand0shka/GTA-VI-Hub/releases/latest/download/GTA-VI-Hub-win-x64.zip), extract it to a writable folder outside the game directory and run **GTA VI Hub.exe**.
2. Open **Settings → General** to choose your language and the folder containing `game_scarlett_master.exe`. Select **Save**.
3. Use **Catalog** for a new build or **Add build** for an existing EXE, CMD, BAT or LNK. Select a row or drag the radio dial, then click **Launch**.

### What's new in 1.1.15

- Five new catalog entries join Darner and MiniXS. Each entry has first-run instructions. **Show in list** selects an installed build. **Add to hub** restores a missing shortcut for a detected installation.
- Settings now has four tabs across the top. **General** covers language, startup and game location. **Appearance** controls the theme and intro. **Saves** manages shared progress. **Updates** has the hub version, preview channel and network options.
- Background checks preserve your selection. **Score**, **FPS** and **Stability** sort supported builds using [PortWatch Lab](https://portwatch-vi.xyz/data/community.json). Figures describe community tests on a reference system. A build can still receive updates when there are no recent tests.
- **What's new** formats headings, lists and code. Release notes open in their original language in English mode. Some releases include a built-in Russian summary. Requesting a full translation sends the public notes to Google Translate or MyMemory.
- **Manage** calculates cache sizes faster. Linked and inaccessible cache folders are skipped so you can still review the other cleanup and rollback options.

<details>
<summary>English screenshots · library, catalog, settings, shared saves and build management</summary>

| [Tequila in the library](docs/screenshots/coast.png) | [PortWatch FPS comparison](docs/screenshots/road.png) |
| --- | --- |
| [![Tequila selected in the Night coast theme](docs/screenshots/coast.png)](docs/screenshots/coast.png) | [![LMB Native selected in the Highway theme](docs/screenshots/road.png)](docs/screenshots/road.png) |
| [Build catalog](docs/screenshots/catalog-en.png) | [Themes and startup](docs/screenshots/settings-en.png) |
| [![Seven catalog entries with download sizes](docs/screenshots/catalog-en.png)](docs/screenshots/catalog-en.png) | [![Theme previews in Appearance](docs/screenshots/settings-en.png)](docs/screenshots/settings-en.png) |
| [Shared saves](docs/screenshots/saves-en.png) | [Manage a build](docs/screenshots/manage-en.png) |
| [![Link and unlink save folders](docs/screenshots/saves-en.png)](docs/screenshots/saves-en.png) | [![Session history, backups, rollback and cleanup](docs/screenshots/manage-en.png)](docs/screenshots/manage-en.png) |

[Hub updates and pre-release settings](docs/screenshots/updates-en.png) · Captured in 1.1.15 with sample save slots and session history. Versions and scores can change. The library includes a preview build. The catalog defaults to stable releases.

</details>

### Catalog and first launch

| Build | What you get | First step |
| --- | --- | --- |
| [Tequila](https://github.com/recompdev/tequila/releases) | Launcher and engine with Classic and Native modes. | Check **Play** for the game path and **Runtimes** for dependencies. Allow time for shader preparation in Native. |
| [Vodka Continued](https://git.gtahub.st/ClemEsBot1/vodka-continued/releases) | A separate fork in `Vodka-Continued` with its own settings and updates. | Check **Play** and **Runtimes**. You can keep original Vodka and link saves separately. |
| [LMB Native](https://github.com/larp-more-better/larp-more-better/releases) | LMB 0.9 and newer in `LMB-Native`, alongside classic LMB. | In **Native Setup**, select your game files and check available disk space before building texture packs. |
| [Mandy](https://github.com/MandyFR/mandy/releases) | Windows package with `mandy-launcher.exe` and `leonida.exe`. | Confirm the installation folder and game path in the launcher. |
| [Suspect](https://github.com/DKSus17/Suspect/releases) | The Suspect launcher. | Choose a destination and install Classic or Native in the launcher. Suspect manages its own saves. |
| [Darner](https://git.gtahub.st/TrustNo1/Darner/releases) | `darner.exe` beside `game_scarlett_master.exe` in the game folder. | Allow write access to this folder. Press **F1** in game for settings. |
| MiniXS | A separate MiniXS folder. Existing CMD profiles still work. | Choose your game location in the hub. It passes the path to `play`. |

### Updates and saves

Use **Settings → Updates → Check** to check for a new hub version. **Include pre-release builds** adds Alpha, Beta and RC packages to build checks. Installations require confirmation. Hub releases stay on the stable channel.

The hub checks package size and SHA-256. Review the source before running third-party software. After a launcher updates Tequila, Mandy, Vodka or Vodka Continued, the hub can verify both executables against the matching release archive and recognize the version without reinstalling. Existing classic LMB, original Vodka and Foxhound shortcuts are retained. For original Vodka, the mirror can supply version details only.

Select a build and open **Manage** to see launch counts, last launch and process time while the hub is open. Loading screens and pauses count. Custom shortcuts may track the launcher. Local history is stored in `sessions.json`.

- The hub keeps five verified pre-launch backups per supported save location in **Hub Auto Saves** beside the hub folder. Linked saves share one history.
- Close games and launchers before rollback or cleanup. Rollback requires a verified archive from a build update made with Hub 1.1.8 or later. Deleting that archive removes the rollback option.
- In **Settings → Saves**, select **Use as shared** for the source build, then **Link** the others. Linking makes the shared slots active. It does not merge them. Only run one build at a time. **Unlink** copies the current shared progress or lets you restore the original slots when available. Save operations take effect immediately.
- LMB Native appears once its data folder exists. For portable launchers, use the standard data folder for shared saves and automatic backups. Suspect manages its saves outside the hub.

## Форки и лицензия

Код и оригинальные материалы GTA VI Hub с этого коммита распространяются по [GNU GPL версии 3](LICENSE) (только версия 3) с дополнительным условием по разделу 7(b). Сторонние материалы сохраняют свои лицензии.

При распространении оригинала или изменённой версии сохраните следующее указание авторства вместе с адресом проекта в соответствующих материалах или в юридических уведомлениях программы.

> GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub

Для форка удобно оставить эту строку в README. При распространении готовой программы также предоставьте соответствующий исходный код согласно разделу 6 GPLv3.

### License and attribution

Copyright (c) 2026 gand0shka

GTA VI Hub's original code and materials are licensed under the GNU General Public License, version 3 only, with the following additional term under section 7(b). Third-party materials remain under their respective licenses.

**Additional term under section 7(b).** When conveying these materials or modified versions of them, preserve the following author attribution, including the project URL, in those materials or in the Appropriate Legal Notices displayed by works containing them.

> GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub

See [LICENSE](LICENSE) for the full GPLv3 terms, including the warranty disclaimer and the requirements for conveying object code.

## Статистика запусков / Usage statistics

RU · Отправка выключена до согласия. При согласии хаб отправляет на Cloudflare Workers случайный ID установки, версию хаба и тип события (открытие хаба или запуск Darner, Foxhound, LMB, MiniXS, Vodka). ID хранится в hub-settings.json. Отключение в настройках удаляет локальный ID и прекращает отправку. При повторном включении создаётся новый ID.

Сервер хранит в D1 дневные счётчики за 30 календарных дней по UTC. Cloudflare обрабатывает IP при подключении. Код хаба не передаёт имена, пути, сейвы и идентификаторы оборудования, сервер не записывает IP в D1. Закрытая панель показывает агрегаты по согласившимся установкам. Один человек может использовать несколько установок.

EN · Reporting is off until you opt in. The hub sends a random installation ID, hub version and event type (opening the hub or launching Darner, Foxhound, LMB, MiniXS or Vodka) to Cloudflare Workers. Opting out in Settings stops reporting and removes the ID from hub-settings.json. Opting in again creates a new ID.

D1 stores daily counters for 30 UTC calendar days. Cloudflare processes connection IPs. The hub sends no names, paths, saves or hardware IDs, and the worker stores no IPs in D1. The private dashboard counts consenting installations. One person may use several installations.

## Повтор без прокси / Direct retries

RU · В настройках можно включить «Повторять запросы обновлений без прокси при сбое». По умолчанию хаб использует системное подключение. Если включить повтор, после сетевой ошибки хаб может обратиться к серверам версий и загрузок напрямую. Они увидят IP прямого соединения. Проверки HTTPS, размера и SHA-256 сохраняются.

EN · “Retry failed update requests without a proxy” is off by default. Enabling it allows the hub to contact version and download servers directly after a connection failure. These servers will see your direct IP address. HTTPS, size and SHA-256 checks still apply.
