# Разработка RPGMod

Рабочая среда, сборка, отладочные команды, инструменты и частые проблемы. По архитектуре смотрите [ARCHITECTURE.md](ARCHITECTURE.md), по балансу — [BALANCE.md](BALANCE.md), по проверкам в игре — [TESTING.md](TESTING.md), по текстам — [LOCALIZATION.md](LOCALIZATION.md), по выпуску — [RELEASE.md](RELEASE.md).

## 1. Требования

| Что | Версия | Зачем |
| --- | --- | --- |
| tModLoader | 1.4.4 (stable) | Сборка мода в игре (Workshop → Develop Mods → Build + Reload), запуск, все проверки в игре |
| Terraria | 1.4.4 | Устанавливается вместе с tModLoader |
| .NET SDK | 8.0.x | `dotnet build`; CI-задача `build` использует `dotnet-version: 8.0.x` |
| Node.js | 18+ (в CI — Node 20) | Скрипты `tools/icons`, `tools/ci`, генератор README |
| npm | вместе с Node | Установка зависимостей: `pngjs@7.0.0` (tools/icons), `hjson@3.2.2` (tools/ci) |
| Git | любой | Проверка «README актуален», работа CI |
| Calamity Mod | опционально | Только для проверки режима с Calamity: класс Разбойник, Хитрость, пробуждение классов |

Node нужен **только** для инструментов репозитория. Ни сборка, ни запуск мода его не требуют.

| Задача | Что ставить | Команда |
| --- | --- | --- |
| Иконки (`process.js`, `check.js`, `check-v2.js`, `preview.js`) | `pngjs@7.0.0` в `tools/icons` | `npm ci --prefix tools/icons` |
| Проверка локализации (вариант для CI) | `hjson@3.2.2` в `tools/ci` | `npm ci --prefix tools/ci` |
| Генерация README | генератор берёт `pngjs` прямо из `tools/icons/node_modules` | `npm ci --prefix tools/icons` |

Альтернативная команда установки из `tools/icons/README.md` (с отдельным кешем npm):

```powershell
npm.cmd install --prefix tools/icons --cache tools/icons/node_modules/.npm-cache --no-audit --no-fund
```

## 2. Подготовка к сборке

### 2.1. Раскладка папок

`RPGMod.csproj` импортирует файл сборки tModLoader:

```xml
<!-- RPGMod.csproj:5 -->
<Import Project="..\tModLoader.targets" />
```

`..\tModLoader.targets` — это файл, который tModLoader создаёт в папке `ModSources`. Поэтому папка мода **обязана** быть прямым потомком `ModSources`:

```text
<tModLoader>/ModSources/RPGMod/        ← репозиторий здесь
<tModLoader>/ModSources/tModLoader.targets
```

Типовые пути к `ModSources`:

```text
C:\Program Files (x86)\Steam\steamapps\common\tModLoader\ModSources\RPGMod
%USERPROFILE%\Documents\My Games\Terraria\tModLoader\ModSources\RPGMod
```

```powershell
git clone https://github.com/Atreu1s/terraria_rpg_mod.git `
  "$env:USERPROFILE\Documents\My Games\Terraria\tModLoader\ModSources\RPGMod"
```

### 2.2. Сборка в игре (основной путь)

tModLoader → **Workshop → Develop Mods → RPGMod → Build + Reload**. Это единственный путь, который проверяет мод на той версии tModLoader, которая реально установлена, и сразу перезагружает его в игре.

### 2.3. Сборка из командной строки

```powershell
cd "<tModLoader>\ModSources\RPGMod"
dotnet build RPGMod.csproj -c Release
```

Ограничения этого варианта:

* Нужен .NET 8 SDK.
* Нужен `tModLoader.targets` **рядом с папкой мода** (то есть папка мода должна оставаться прямым потомком `ModSources`) и установленный tModLoader — из него берутся сборки Terraria.
* `tModLoader.targets` и сборки Terraria **не редистрибьютируются**, поэтому в публичном CI эта сборка невозможна. В `.github/workflows/ci.yml` задача `build` opt-in (`workflow_dispatch` с входом `build`) и работает только на self-hosted раннере с Windows и установленным tModLoader; репозиторий должен быть выкачан в `<tModLoader>/ModSources/RPGMod`.

### 2.4. Симлинк, junction и копия

* **Junction/symlink** в `ModSources` на рабочую копию допустим: путь импорта `..\tModLoader.targets` вычисляется от того пути, по которому открыт проект, то есть от `ModSources\RPGMod`. Но `dotnet build`, запущенный по *реальному* пути, будет искать `tModLoader.targets` рядом с реальной папкой и не найдёт его.
* **Копия** репозитория в `ModSources` работает, но требует перезаливать изменения вручную — источник двух правок.

## 3. Структура проекта

| Путь | Содержимое |
| --- | --- |
| `RPGMod.cs` | Главный класс мода, только приём сетевых пакетов |
| `Common/Data/` | Реестры без логики: `SkillTree.cs` (75 узлов, 15 на класс), `ClassGrowth.cs` (`enum Stat`, `ClassIds`, прирост за уровень), `BossLevels.cs` (уровни боссов) |
| `Common/StatMath.cs`, `Common/StatBonuses.cs` | Формулы опыта, уровня монстра, бонусов статов |
| `Common/Config/` | `RPGConfig.cs` (`ConfigScope.ServerSide`, 90 полей), `RPGClientConfig.cs` (`ConfigScope.ClientSide`, 2 поля) |
| `Common/Players/` | `RPGPlayer.cs` (состояние, сохранение, синхронизация), `AwakeningPlayer.cs`, `Nodes/*NodePlayer.cs` (эффекты узлов тиров 2–3) |
| `Common/NPCs/`, `Common/Systems/` | Хуки: начисление опыта, дроп эссенций, DoT «первой крови», совместимость с Calamity, теневые кинжалы, цена сброса |
| `Common/Networking.cs` | `enum MessageType` (5 значений) и разбор входящих `ModPacket` |
| `Common/Commands/RPGCommand.cs` | Отладочная команда `/rpg` |
| `Content/Items/`, `Content/Projectiles/` | Предметы и снаряды (рядом лежат PNG) |
| `UI/` | HUD, панель статов, панель древа, окно персонажа, тосты, тема, кэш иконок |
| `Localization/` | `en-US_Mods.RPGMod.hjson`, `ru-RU_Mods.RPGMod.hjson` |
| `Assets/SkillIcons/`, `Assets/StatIcons/` | PNG 32×32; манифест — `docs/icons.json` (91 запись) |
| `docs/` | `DESIGN.md`, `v2/DESIGN_V2.md`, `UI_SPEC.md`, `ARCHITECTURE.md`, `BALANCE.md`, `SAVE_FORMAT.md`, `TESTING.md`, `DEVELOPMENT.md`, `LOCALIZATION.md`, `RELEASE.md`, `ROADMAP_V3.md`, `ICONS.md`, `readme/` (генератор README), `dev-notes/`, `mockups/` |
| `tools/icons/` | Обработка и проверка иконок |
| `tools/ci/` | CI-валидаторы: локализация и набор иконок v2 |
| `tools/task-a-validation/` | PowerShell-валидатор локализации (нужен установленный tModLoader) |
| `tools/readme/` | Устаревшие скрипты README (описание из `docs/DESIGN.md`, 4 класса). CI их не использует, канонический генератор — `docs/readme/build.js` |

Подробное описание слоёв, потоков данных и сетевых сообщений — в [ARCHITECTURE.md](ARCHITECTURE.md).

## 4. Отладочные команды

Команда доступна только при включённом флаге `RPGConfig.DebugCommands` (Settings → Mod Configuration → RPG Settings → Debug → «Debug commands»). Конфиг `RPGConfig` — `ConfigScope.ServerSide`: в мультиплеере значения задаёт сервер, клиентские изменения не учитываются. Без флага команда отвечает отказом (`Mods.RPGMod.Commands.Disabled`).

Строка usage из `Common/Commands/RPGCommand.cs`:

```text
/rpg [level N | xp N | points | mode | downed wof|mech|moonlord|all|none | reset]
```

| Команда | Что делает |
| --- | --- |
| `/rpg` | Печатает состояние персонажа: уровень, опыт, класс, число выбранных узлов, хардмод, механики, Лунный лорд |
| `/rpg level N` | Ставит уровень `N` (минимум 1) и обнуляет накопленный опыт |
| `/rpg xp N` | Начисляет `N` опыта с возможным повышением уровня |
| `/rpg points` | Та же сводка состояния, что и `/rpg`: подкоманда в коде просто проваливается в общий вывод |
| `/rpg mode` | Показывает, загружен ли Calamity и доступен ли класс Разбойник |
| `/rpg downed wof\|mech\|moonlord\|all\|none` | Выставляет флаги боссов мира |
| `/rpg reset` | Сбрасывает весь RPG-прогресс персонажа (уровень, класс, узлы, очки) |

Значения `downed`:

| Значение | Что выставляется |
| --- | --- |
| `wof` | `Main.hardMode = true` (Страна плоти пройдена) |
| `mech` | `wof` + все три механика |
| `moonlord` | `wof` + механики + Лунный лорд |
| `all` | то же, что `moonlord` |
| `none` | снимает все флаги |

Мультиплеер: `/rpg downed` с клиента не применяется локально — команда отправляет на сервер пакет `MessageType.DebugDowned` (`Common/Commands/RPGCommand.cs:59`), сервер применяет флаги и разосылает `WorldData`. Остальные подкоманды (`level`, `xp`, `reset`) меняют состояние локального игрока; `points` и `mode` только печатают.

Неизвестная подкоманда → `UsageException` с usage-строкой выше.

## 5. Работа с иконками

Манифест иконок — `docs/icons.json` (91 запись: `id`, `name_ru`, `group`, `output`, `prompt`). Итоговые PNG лежат в `Assets/SkillIcons/` и `Assets/StatIcons/`, предметы — в `Content/Items/`.

```powershell
npm ci --prefix tools/icons
```

| Скрипт | Команда | Что делает |
| --- | --- | --- |
| `tools/icons/process.js` | `node tools/icons/process.js --id <id>` | Пересобирает **одну** иконку из `tools/icons/_raw/<id>.png`: чистит матту, режет по непрозрачным границам, ужимает символ в 28×28 внутри холста 32×32 (nearest neighbor), квантует до 16 цветов, пишет PNG по пути `output` |
| `tools/icons/check.js` | `node tools/icons/check.js` | Проверяет все 91 иконку: 32×32, 8-bit RGBA, прозрачные угловые пиксели, бинарная альфа, ≤16 непрозрачных цветов, непустой символ |
| `tools/icons/check-v2.js` | `node tools/icons/check-v2.js` | 17 v2-ID, исходники 512×512 в `tools/icons/_raw/`, SHA-256 всех 74 PNG v1 не изменились (контрольные суммы в `tools/icons/baseline-v1.json`) |
| `tools/icons/preview.js` | `node tools/icons/preview.js` / `node tools/icons/preview.js --v2` | Лист-превью `tools/icons/_preview.png` (10 в ряд) и `_preview_v2.png` (4 корня + 17 v2, 7 в ряд) |

Предупреждения:

* **Не запускать `node tools/icons/process.js` без `--id` для набора v2.** Без `--id` скрипт пересобирает и перезаписывает все 91 PNG, а 74 иконки v1 должны остаться байт-в-байт прежними — это проверяет `check-v2.js`. Полная пересборка без `--id` допустима только когда пересобирается весь набор с нуля.
* `tools/icons/_raw/` в `.gitignore`, поэтому в свежем клоне её нет, и `check-v2.js` на таком клоне не пройдёт. В CI используется `node tools/ci/check-icons-v2.js` — та же проверка манифеста и контрольных сумм, но без исходников.
* PNG в `Assets/` и `Content/Items/` вручную не правятся — это зона отдельного автора иконок (см. `CLAUDE.md`). Правка идёт через `process.js --id`, чтобы не сломать контрольные суммы и требования к формату.
* Новый узел или стат требует трёх вещей: PNG, запись в `docs/icons.json`, ключ локализации с тем же ID.

## 6. Генерация README

```powershell
npm ci --prefix tools/icons
node docs/readme/build.js
```

Команда запускается из корня репозитория. Скрипт:

* берёт список классов и узлы из `docs/readme/data.js`, который парсит реестр `Common/Data/SkillTree.cs` (по 15 узлов на класс, всего 75);
* читает `Localization/en-US_Mods.RPGMod.hjson` и `Localization/ru-RU_Mods.RPGMod.hjson` (секции `Nodes`, `Awakening`, `Classes`);
* подставляет `{{NODES}}` и `{{AWAKENINGS}}` в `docs/readme/README.template.md` → `README.md` и в `docs/readme/README.template.ru.md` → `README.ru.md`;
* `docs/readme/render.js` рисует иллюстрации в `docs/readme/`: `banner.png`, `classes.png`, `stats.png`, `items.png`, `awakening.png`, `tree_<класс>.png`, `tree_rogue_trickster.png`.

Скрипт падает с `Error: Missing localization for <id>`, если для узла нет английской строки — это дешёвая проверка согласованности локализации и README.

После регенерации `git diff` должен быть пустым: CI-задача `readme` именно это и проверяет (`git diff --exit-code -- ':(glob)README*.md' docs/readme/` плюс проверка, что все сгенерированные файлы отслеживаются git).

## 7. Локализация

Файлы: `Localization/en-US_Mods.RPGMod.hjson` и `Localization/ru-RU_Mods.RPGMod.hjson`. Формат — HJSON, отступы табами, кодировка UTF-8 без BOM (то же задаёт `.editorconfig` для `*.hjson`).

Правило: **любой новый текст добавляется сразу в EN и RU одним и тем же ключом**; наборы ключей должны совпадать. Пока ключ не добавлен в оба файла, мод покажет игроку ключ вместо текста, а CI-задача `localization` упадёт.

Проверки:

```powershell
# Node-вариант, без tModLoader — то, что крутится в CI
npm ci --prefix tools/ci --no-audit --no-fund
node tools/ci/check-localization.js

# PowerShell-валидатор: требует установленный tModLoader (Hjson.dll)
powershell -ExecutionPolicy Bypass -File tools/task-a-validation/validate-localization.ps1 `
  -TmlDirectory 'C:\Program Files (x86)\Steam\steamapps\common\tModLoader'
```

Оба валидатора проверяют одно и то же: валидность HJSON, ровно 75 узлов в `Nodes`, ровно 7 статов в `Stats`, наличие `Name`/`Effect`/`Bonus` в `Awakening.rogue` и совпадение наборов непустых листовых ключей EN и RU. Значение `-TmlDirectory` по умолчанию — `F:/SteamLibrary/steamapps/common/tModLoader`; скрипт подключает `<tModLoader>/Libraries/hjson/3.0.0/lib/netstandard1.3/Hjson.dll`.

Подробности — в [LOCALIZATION.md](LOCALIZATION.md).

## 8. Тесты

**Автоматических тестов в проекте нет** — это текущее состояние (обоснование в [TESTING.md](TESTING.md), §1). Формулы читают `RPGConfig.Instance`, который существует только внутри рантайма tModLoader, поэтому вынести их в отдельный тестовый проект без рефакторинга нельзя.

Что проверяется без игры:

| Проверка | Команда | CI |
| --- | --- | --- |
| Паритет локализации EN/RU | `node tools/ci/check-localization.js` | задача `localization` |
| Формат иконок | `node tools/icons/check.js` | задача `icons` |
| Набор иконок v2 и неизменность v1 | `node tools/ci/check-icons-v2.js` (локально с исходниками — `node tools/icons/check-v2.js`) | задача `icons` |
| Актуальность README | `node docs/readme/build.js` + пустой `git diff` | задача `readme` |
| Сборка C# | `dotnet build RPGMod.csproj -c Release` | задача `build`, opt-in, self-hosted Windows |

Всё, что требует запущенной игры (кривая опыта, эффекты узлов, раскладка UI, синхронизация в сети), проверяется по ручному чек-листу [TESTING.md](TESTING.md).

## 9. Частые проблемы

| Симптом | Причина | Что делать |
| --- | --- | --- |
| Текст в игре не изменился, хотя файл `.hjson` правили | Не пересобрана сборка мода | Workshop → Develop Mods → Build + Reload; в мультиплеере пересобрать и на сервере, и у клиентов |
| В игре вместо текста видно `Mods.RPGMod.…` | Ключ есть только в одном файле или с опечаткой | Сверить наборы ключей: `node tools/ci/check-localization.js`; добавить ключ в EN и RU |
| `Error: Missing localization for <id>` при генерации README | Для узла нет английской строки `Name`/`Effect` | Дописать ключ в `Localization/en-US_Mods.RPGMod.hjson` (и сразу в RU) |
| `Cannot find module 'pngjs'` | Не установлены зависимости `tools/icons` | `npm ci --prefix tools/icons` |
| `Cannot find module 'hjson'` | Не установлены зависимости `tools/ci` | `npm ci --prefix tools/ci` |
| Ошибки npm после правки `package-lock.json` или смены версии Node | Устаревший кеш или `node_modules` | Удалить `tools/icons/node_modules` и `tools/icons/node_modules/.npm-cache`, затем `npm ci --prefix tools/icons` |
| `check-v2.js` падает на «Raw not 512x512» или ENOENT | Нет папки `tools/icons/_raw/` (она в `.gitignore`) | Локально положить исходники 512×512 в `tools/icons/_raw/`; в CI использовать `node tools/ci/check-icons-v2.js` |
| `check-v2.js` ругается на «Existing PNG changed» | Иконка v1 изменена вручную или пересобрана без `--id` | Вернуть PNG из git и пересобирать только через `process.js --id <id>` |
| Сборка падает с ошибкой импорта `..\tModLoader.targets` | Папка мода не лежит в `ModSources` | Перенести/связать папку так, чтобы она была прямым потомком `ModSources` |
| Сборка падает с «Target framework not found» или не находит сборки Terraria | Нет .NET 8 SDK или tModLoader не установлен | Поставить .NET 8 SDK и tModLoader 1.4.4; сборка в игре остаётся основным путём |
| Иконка в UI — пустой слот или буква | Файл отсутствует, но `ModContent.HasAsset` не проверяется | Проверять `ModContent.HasAsset` и показывать заглушку (`Theme.IconOrLetter`), а не падать |
| В логе `Calamity boss '...' not found` | Имена NPC Calamity не совпадают с таблицей `Common/Data/BossLevels.cs` | Сверить имена с исходниками Calamity (`github.com/CalamityTeam`), не угадывать |
