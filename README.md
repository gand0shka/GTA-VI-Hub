# GTA VI Hub

Хаб для Windows, который собирает ярлыки разных сборок и профилей запуска в одном окне. Сборку можно выбрать в списке или перетаскиванием указателя на шкале магнитолы. В настройках есть три темы со своими иконками, заставками и звуком.

> **RU · Дисклеймер**
>
> GTA VI Hub — независимый неофициальный проект. Он не связан с Rockstar Games или Take-Two Interactive и не получил от них официального одобрения или спонсорской поддержки. Все товарные знаки принадлежат их владельцам. Хаб не содержит и не распространяет файлы игры. Для запуска игры нужна собственная, законно приобретённая копия.
>
> **EN · Disclaimer**
>
> GTA VI Hub is an independent, unofficial project. It is not affiliated with, endorsed by, or sponsored by Rockstar Games or Take-Two Interactive. All trademarks belong to their respective owners. The hub does not include or distribute game files. Users are responsible for obtaining their own legal copy of the game.

[Скачать для Windows x64](https://github.com/gand0shka/GTA-VI-Hub/releases/latest/download/GTA-VI-Hub-win-x64.zip) · [Все релизы](https://github.com/gand0shka/GTA-VI-Hub/releases)

<p align="center">
  <img src="docs/screenshots/library.png" width="680" alt="Библиотека GTA VI Hub в теме «Пальмы» с выбранной сборкой Darner">
</p>

<details>
<summary>Ещё 4 скриншота — каталог, настройки и другие темы</summary>

| Каталог сборок | Настройки и общие сохранения |
| :---: | :---: |
| [![Каталог с версиями и размерами загрузок](docs/screenshots/catalog.png)](docs/screenshots/catalog.png) | [![Настройки хаба, сохранений и заставки](docs/screenshots/settings.png)](docs/screenshots/settings.png) |
| **Ночной берег** | **Шоссе** |
| [![MiniXS Series X в теме «Ночной берег»](docs/screenshots/coast.png)](docs/screenshots/coast.png) | [![LMB в теме «Шоссе»](docs/screenshots/road.png)](docs/screenshots/road.png) |

Снимки версии 1.1.5 с демонстрационными данными. Нажмите на изображение, чтобы открыть его в полном размере.

</details>

## Быстрый старт

1. Скачайте [GTA VI Hub для Windows x64](https://github.com/gand0shka/GTA-VI-Hub/releases/latest/download/GTA-VI-Hub-win-x64.zip). В архиве уже есть .NET.
2. Распакуйте весь ZIP в отдельную папку с правом записи и запустите **GTA VI Hub.exe**.
3. Выберите папку с `game_scarlett_master.exe`. Путь можно изменить в настройках хаба.
4. Откройте **Каталог** для загрузки сборки или нажмите **Добавить сборку**, чтобы выбрать свой файл.

## Отключение общих сохранений

Закройте игру и лаунчеры. В настройках нажмите **Отключить** рядом с нужной сборкой. По умолчанию она получит отдельную копию текущего прогресса. Чтобы восстановить её собственные слоты, отметьте **Вернуть прогресс до подключения**. Этот вариант доступен, если хаб нашёл прежние локальные слоты в папке saves.before-… . Перед переключением хаб проверяет резервную копию общего прогресса.

Если две сборки используют одну и ту же папку данных целиком, хаб блокирует одиночное отключение, чтобы сохранить подключение второй сборки.

## Обновление хаба

При запуске хаб проверяет стабильные релизы на GitHub. Если GitHub API отвечает 403 или 429, хаб проверяет обновления GTA VI Hub и LMB через страницы релизов GitHub. Для загрузки по-прежнему нужны размер файла и контрольная сумма SHA-256. Если доступна новая версия, после заставки и проверки сборок хаб покажет изменения и предложит **Обновить** или отложить установку. Нажмите **Позже**, чтобы продолжить работу. До следующего запуска предложение не повторится. Для ручной установки нажмите стрелку вместо шестерёнки и выберите **Обновить хаб**. Перед подтверждением сохраните изменения настроек. ZIP проверяется по SHA-256 из GitHub. После самопроверки хаб сохраняет предыдущие файлы в Hub-backup-… и перезапускается. Для установки нужна запись в папку хаба.

В версиях до 1.1.2 закройте хаб и распакуйте ZIP поверх предыдущей версии вручную.

## Управление сборкой

Выберите сборку и нажмите **Управление**. Время считается по процессу, пока открыт хаб, включая загрузку и паузы. Запуски, последнее время старта и длительность хранятся локально в sessions.json по имени ярлыка. Для пользовательских ярлыков может учитываться время оболочки.

- Перед запуском сборки из каталога хаб копирует saves и storage в **Hub Auto Saves** рядом с папкой хаба и проверяет SHA-256. Хранятся пять последних копий для каждого источника. Подключённые сборки используют общую историю. Если сделать копию не удалось, хаб спрашивает, запускать ли без неё.
- Откат доступен после обновления сборки через хаб 1.1.8 или новее. Закройте игру и лаунчеры. Если файлы изменены вручную, хаб отменит откат.
- Отметьте нужные кэши, журналы и архивы и проверьте пути перед удалением. Кэш придётся собрать заново. Удаление архива исключает откат к этой версии. Старые архивы из одного EXE Darner и MiniXS доступны только для очистки.
- Чтобы сменить язык, откройте настройки, выберите **Русский** или **English** и сохраните. По умолчанию хаб использует русский для русской локали Windows и английский для остальных.

## Общие сохранения

Закройте игру и лаунчеры. В настройках хаба выберите **Общие сохранения**. Нажмите **Сделать общей** у сборки с нужным прогрессом, затем **Подключить** у каждой из остальных. Если общая папка уже есть, сначала проверьте число слотов. Наведите курсор на строку, чтобы увидеть путь.

Хаб работает со стандартными папками data/7952987A для Darner и Foxhound в LocalAppData (darner и victory), а для MiniXS, LMB и Vodka в каталогах сборок. При нестандартном пути проверьте его перед подключением. Папки saves и storage связываются через соединения NTFS с Shared-GTA6-Saves рядом с хабом. Графические настройки остаются отдельными.

**Слоты не объединяются.** При подключении общий прогресс становится активным. Копии лежат в Save Backups, прежние папки остаются с суффиксом .before-… . Изменения и удаления общие. Запускайте по одной сборке и делайте копию перед импортом или заменой сохранений.

## Сравнение сборок

В библиотеке выберите **Рейтинг**, **FPS** или **Стабильность**. Хаб запрашивает [сводку PortWatch Lab](https://portwatch-vi.xyz/data/community.json) при выборе сортировки. Данные об установленных сборках и компьютере не отправляются. Кнопка со стрелкой обновляет сводку, **А–Я** возвращает сортировку по названию.

Сравниваются отчёты с включённой трассировкой лучей. Рейтинг и FPS идут по убыванию, вылеты в час — по возрастанию. Наведите указатель на показатель, чтобы увидеть число отчётов. Дата сводки указана по местному времени. Профили одной сборки получают общую оценку. FPS относится к эталонной конфигурации трекера, результат на вашем ПК может отличаться.

«Нет свежих тестов» означает, что PortWatch исключил сборку из текущего сравнения. Она может по-прежнему получать обновления. Кнопка [actiVIty ↗](https://activity.wtf/) открывает независимый рейтинг в браузере. У него своя методика, поэтому его оценки учитываются только на сайте. При отсутствии замеров хаб показывает «Нет данных». При сбое сети сохраняется последняя загруженная в этом сеансе сводка.

## Каталог

В настройках включите **Получать тестовые сборки**, чтобы видеть предварительные версии в каталоге и при проверке обновлений. По умолчанию доступны только стабильные версии. Установка требует подтверждения. Сам хаб обновляется только до стабильных версий.

После обновления через лаунчер Vodka хаб при следующей проверке скачивает архив этой версии для сверки обоих EXE. При совпадении он запоминает версию без переустановки.

Darner доступен через GTA HUB, MiniXS и Foxhound через зеркала GTA HUB, LMB через GitHub, Vodka через GTA HUB или git.vodka.build. Если официальный пакет недоступен, для уже установленной версии хаб покажет номер с зеркала без возможности скачать файл. Хаб показывает источник, версию и размер файла. Нажмите **Скачать** и проверьте папку в окне подтверждения. Разместите хаб отдельно от игры, в папке с правом записи. Для Darner также нужна запись в папку игры.

| Сборка | Установка и первый запуск |
| --- | --- |
| [Darner](https://git.gtahub.st/TrustNo1/Darner/src/branch/main/docs/setup-and-quickstart.md) | Хаб помещает только `darner.exe` рядом с `game_scarlett_master.exe`. Существующий EXE можно добавить без замены. |
| [MiniXS](https://github.com/Androtim/MiniXS) | Отдельная папка. При запуске из хаба команда `play` получает полный путь к игре. Собственные CMD-профили запускаются как раньше. |
| Foxhound | В отдельной папке остаются Foxhound.exe и victory.exe. В окне Foxhound укажите Game folder. Для полного профиля нужны отдельные файлы profile.toml и bcpack-tables.bin. См. README.txt в архиве. |
| [LMB](https://github.com/larp-more-better/larp-more-better) | Larp More Better. Отдельная папка LMB и собственный лаунчер. При установке хаб записывает путь игры в game-dir.txt. При желании подключите общие сохранения через настройки хаба. |
| [Vodka](https://github.com/skuza-oss/vodka) | В отдельной папке остаются оба EXE. В лаунчере выберите папку на вкладке Play и проверьте Runtimes. |

**Переход с 1.1.0.** Закройте хаб и распакуйте новый архив поверх него. Если Darner остался в отдельной папке, выберите игру и установите Darner через каталог. Стандартный ярлык переключится на новую копию. Старые файлы останутся на месте.

После загрузки хаб сверяет размер и SHA-256 с данными источника, распаковывает поддерживаемые файлы и добавляет ярлык. Проверка целостности не гарантирует безопасность стороннего ПО. Запускать сборку нужно вручную. Игровые файлы, профили игр и дополнительные компоненты могут потребоваться отдельно.

Если папка уже занята, хаб не заменит её. Для распознанной установки без ярлыка выберите **Добавить в хаб**.

## Сборка из исходников

На Windows с установленным [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) откройте PowerShell в папке проекта и выполните

```powershell
dotnet publish .\Launch.csproj -c Release -o ..\Hub
& "..\Hub\GTA VI Hub.exe"
```

Для запуска на другом ПК перенесите папку Hub целиком и установите .NET 10 Desktop Runtime. Выберите папку с правом записи.

## Свои ярлыки

Нажмите **Добавить сборку** и выберите файл EXE, CMD, BAT или ярлык LNK. Хаб хранит ярлыки рядом со своим EXE. Кнопка **Управление → Убрать из списка** перемещает ярлык в папку Removed. Файлы сборки и сохранения остаются на месте.

## Проверка обновлений

Пример расположения файлов. Папка игры может быть на другом диске.

```text
Hub/GTA VI Hub.exe
Game/game_scarlett_master.exe
Game/darner.exe
LMB/larp-launcher.exe
MiniXS/MiniXS.exe
Foxhound-v0.8.3.5/Foxhound.exe
Vodka-v0.7.7/vodka.exe
```

Ярлыки из других папок тоже можно запускать. Проверка обновлений зависит от пути, распознавания версии и доступности сторонних серверов. Перед обновлением можно посмотреть список изменений. По запросу на перевод текст изменений отправляется в Google Translate или MyMemory.

Игры, сторонние сборки и сохранения в репозиторий не входят.

## English quick start

[Download the Windows x64 ZIP](https://github.com/gand0shka/GTA-VI-Hub/releases/latest/download/GTA-VI-Hub-win-x64.zip), extract it to a writable folder outside the game directory and run **GTA VI Hub.exe**. To switch languages, open Settings, choose **Русский** or **English** and save. Choose **Catalog** to install a build or **Add build** to use an existing shortcut. Release notes are shown in their original language by default in English mode.

After a Vodka launcher update, the next check downloads the matching release ZIP to verify both executables. Matching versions are recorded without reinstalling. Vodka updates come from GTA HUB or git.vodka.build. If neither provides a verified package, the hub can show the mirror version for an installed build. Mirror downloads are disabled. Enable **Include pre-release builds** in Settings to see previews in the catalog and update checks. This is off by default. Installation requires confirmation. Hub updates stay on the stable channel.

Select a build and open **Manage** to see launch counts, last launch and process time while the hub is open. Loading screens and pauses count. Custom shortcuts may track the launcher. Stats stay in sessions.json on your PC.

- The hub keeps five verified pre-launch backups per save location for supported builds in **Hub Auto Saves** beside the hub folder. Linked saves share one history.
- Close games and launchers before rollback or cleanup. Rollback requires a verified archive from a build update made with Hub 1.1.8 or later.
- Review paths before deleting anything. Caches will rebuild and deleted versions cannot be restored from the hub.
- To enable shared saves, go to Settings, select **Use as shared** on the build with your progress, then **Link** the others. Slots are replaced, not merged. Play one build at a time.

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
