# Локализация RPGMod

Где лежат игровые тексты, как устроены ключи, как добавить строку и как проверить, что EN и RU не разошлись.

## 1. Файлы

| Файл | Назначение |
| --- | --- |
| `Localization/en-US_Mods.RPGMod.hjson` | Английский текст (источник истины для генерации README) |
| `Localization/ru-RU_Mods.RPGMod.hjson` | Русский текст |

Формат — **HJSON** (формат, который tModLoader нормализует при сборке): неквотированные ключи, значения в кавычках только когда это нужно, отступы **табами** (уровень 1 — таб, уровень 2 — два таба). Кодировка — UTF-8 без BOM; то же задаёт `.editorconfig` для `*.hjson`.

Имена файлов жёстко заданы tModLoader: `<код языка>_Mods.<Имя мода>.hjson`. Файл с другим именем tModLoader просто не подхватит.

## 2. Схема ключей

Любой ключ начинается с `Mods.RPGMod.`:

```text
Mods.RPGMod.<Секция>.<Ключ>[.<Подключ>]
```

| Часть | Что это |
| --- | --- |
| `Mods.` | Обязательный префикс пространства имён tModLoader |
| `RPGMod` | Внутреннее имя мода. tModLoader берёт его из сборки: `AssemblyName` в `RPGMod.csproj` (и имя папки мода в `ModSources`), а не из `displayName` в `build.txt` (там «RPG Mod», с пробелом) |
| Секция | Верхнеуровневый блок файла: `HUD`, `UI`, `Commands`, `Configs`, `Classes`, `Stats`, `Nodes`, `Awakening`, `Awakening2`, `Items`, `Projectiles`, `Keybinds` |

Префикс менять нельзя: если в коде `Language.GetTextValue("Mods.RPGMod.UI.StatusButton")` заменить префикс на, например, `Mods.RPGMod2`, строка перестанет находиться, и игрок увидит сам ключ. Имя мода меняется только вместе с `AssemblyName` в `RPGMod.csproj` — это отдельная задача с обновлением всех ключей в обоих файлах.

В коде ключи собираются динамически там, где важен ID:

```csharp
Language.GetTextValue($"Mods.RPGMod.Nodes.{node.Id}.Name")   // ID узла из Common/Data/SkillTree.cs
Language.GetTextValue($"Mods.RPGMod.Classes.{ClassIds.Key(rpg.ClassId)}.Name")
Language.GetTextValue($"Mods.RPGMod.Stats.{key}.Letter")
```

Значит, ключ узла обязан совпадать с ID узла в реестре (`Common/Data/SkillTree.cs`), а ключ стата — с ключом из `StatIds.Visible()` (`Common/Data/ClassGrowth.cs`).

## 3. Секции

| Секция | Назначение | Ключи | Объём |
| --- | --- | --- | --- |
| `HUD` | Полоса уровня и опыта, тосты о повышении уровня и об открытии тира | `LevelShort`, `XPProgress`, `Points`, `XPGain`, `InShadow`, `LevelUpTitle`, `LevelUpSubtitle`, `LevelUpChat`, `TierOpenTitle`, `TierOpenSubtitle`, `XPTooltip`, `NoClass` | 12 |
| `Commands` | Ответы чат-команды `/rpg` | `Description`, `Disabled`, `State`, `Mode` | 4 |
| `Configs` | Подписи полей конфигов | `RPGConfig.*` (метки, подсказки, `Headers`), `RPGClientConfig.*` | 88 + 3 |
| `UI` | Строки интерфейса: панель древа, панель статов, окно персонажа | `StatusButton`, `StatsTitle`, `TreeTitle`, `PickClass`, `PickNode`, `StateAvailable`, `StatePicked`, `StateLocked`, `StateBranchClosed`, `StateNeedParent`, `TierLabel`, `TierReq1..3`, `AwakenSlot`, `AwakenDone`, `AwakenUnknown`, `AwakenHint`, `RogueInactive`, `StatHint`, `StatBreakdown`, `ClassLevel`, `FreePoints` и другие | 35 |
| `Classes` | Имя класса и прирост за уровень | `<class>.Name`, `<class>.Growth`; отдельно `none.Name` | 6 |
| `Stats` | Имя стата, буква, две строки эффекта | `<key>.Name`, `<key>.Letter`, `<key>.Line1`, `<key>.Line2` | 7 |
| `Nodes` | Название и эффект узла древа | `<node_id>.Name`, `<node_id>.Effect` | 75 (5 классов × 15) |
| `Awakening` | Пробуждение класса | `<class>.Name`, `<class>.Effect`, `<class>.Bonus` | 5 |
| `Awakening2` | Сообщения пробуждения, сброса, рецепта камня | `Fervor`, `Awakened`, `ThreeSources`, `RecipeHint`, `StatsReset`, `TreeReset`, `TreeResetRefund` | 7 |
| `Items` | Название и подсказка предметов | `<ItemClass>.DisplayName`, `<ItemClass>.Tooltip` | 4 |
| `Projectiles` | Название снарядов | `ShadowDagger.DisplayName`, `AwakeningBolt.DisplayName` | 2 |
| `Keybinds` | Подпись бинда | `Keybinds.ToggleCharacter.DisplayName` | 1 |

Подробности по секциям `Configs` и `Nodes`:

* `Configs.RPGConfig.<Field>.Label` и `Configs.RPGConfig.<Field>.Tooltip` — подпись и пояснение поля. Если подписи нет, tModLoader покажет имя свойства как есть. `Configs.RPGConfig.DisplayName` — заголовок окна настроек, `Configs.RPGConfig.Headers.<Header>` — подзаголовок для групп `[Header(...)]` из `RPGConfig.cs` (сегодня: `Experience`, `LevelDifference`, `Bosses`, `LevelCurve`, `Tree`, `Stats`, `Rogue`, `Debug`). `Configs.RPGClientConfig.*` — то же для клиентского конфига (`DisplayName`, `StatusButtonX`, `StatusButtonY`).
* `Nodes` — по одному блоку на ID узла из `Common/Data/SkillTree.cs`. Идентификаторы: `warrior`, `berserker`, …, `rogue`, `assassin`, `trickster`, … — ровно те же строки, что и в реестре. Число блоков (75) проверяется валидатором.

## 4. Как добавить текст

1. Найти место: код, который показывает строку, и ключ, который он запрашивает (все обращения — `Language.GetTextValue("Mods.RPGMod.…")`).
2. Добавить ключ в `Localization/en-US_Mods.RPGMod.hjson` — в свою секцию, с правильным отступом табом.
3. **Сразу** добавить тот же ключ в `Localization/ru-RU_Mods.RPGMod.hjson` с переводом. Ключ должен совпадать символ в символ, включая регистр.
4. Проверить паритет: `node tools/ci/check-localization.js`.
5. Пересобрать мод (Build + Reload) — без пересборки игра продолжит показывать старый текст.

Пример (отступы — табы, показаны как `→`):

```hjson
Nodes: {
	will_shield: {
		Name: Will Shield
		Effect: Grants a shield that blocks damage
	}
}
```

```hjson
Nodes: {
	will_shield: {
		Name: Щит воли
		Effect: Даёт щит, блокирующий урон
	}
}
```

Секции с плоскими ключами пишутся в одну строку:

```hjson
Projectiles: {
	ShadowDagger.DisplayName: Shadow Dagger
}
```

## 5. Плейсхолдеры и числа

В значении используются нумерованные плейсхолдеры `{0}`, `{1}`, …; в коде им соответствуют аргументы `Language.GetTextValue(key, arg0, arg1, …)`:

```csharp
Language.GetTextValue("Mods.RPGMod.HUD.XPProgress", FormatNumber(rpg.XP), FormatNumber(need));
Language.GetTextValue("Mods.RPGMod.HUD.Points", Math.Max(0, rpg.FreeStatPoints), rpg.TreePoints());
Language.GetTextValue("Mods.RPGMod.Commands.State",
    rpg.Level, rpg.XP, rpg.XPToNext, rpg.ClassId, rpg.Picked.Count,
    Main.hardMode, mechsDone, NPC.downedMoonlord);
```

| Строка | Плейсхолдеры | Что подставляется |
| --- | --- | --- |
| `HUD.XPProgress` | `{0}`, `{1}` | Текущий опыт и опыт до следующего уровня |
| `HUD.XPTooltip` | `{0}`, `{1}` | Процент прогресса и целевой уровень |
| `HUD.Points` | `{0}`, `{1}` | Свободные очки статов и очки древа |
| `HUD.XPGain` | `{0}` | Количество полученного опыта |
| `HUD.LevelUpSubtitle` | `{0}` | Число новых очков статов |
| `Stats.*.Line1` / `Line2` | `{0}`, `{1}` | Числа эффекта стата |
| `UI.ClassLevel` | `{0}`, `{1}` | Имя класса и уровень |
| `UI.StatBreakdown` | `{0}`, `{1}` | Прирост от класса и вложенные очки |
| `UI.ColumnTier` | `{0}`, `{1}` | Римский номер тира и уровень, открывающий тир |
| `UI.TierLabel` | `{0}`, `{1}` | Римский номер тира и имя класса |
| `UI.Requirement`, `UI.ClassRequirement` | `{0}` | Текст требования |
| `UI.TierReq1..3` | `{0}` | Уровень, открывающий тир |
| `Commands.State` | `{0}`…`{7}` | Уровень, опыт, класс, узлы, флаги мира |
| `Commands.Mode` | `{0}`, `{1}` | `on`/`off` для Calamity и `yes`/`no` для Разбойника |
| `Awakening2.Awakened` | `{0}` | Название класса |

Форматирование чисел:

* Проценты в панели статов считает хелпер `Pct` в `UI/StatPanel.cs` — это доля, умноженная на 100 и округлённая до одного знака (`(v * 100f).ToString("0.#")`). В строках статов процент пишется вручную: `+{0}%`.
* Целые числа (мана, слоты миньона, регенерация, максимум HP) подставляются как целые.
* Для шанса крита используется `ToString("0.#")`, для удачи — `ToString("0.00")`.
* Количество опыта в HUD форматируется отдельным хелпером `FormatNumber` (`UI/RPGHudSystem.cs`).

**Числа в переводах не пишутся руками.** Любое числовое значение приходит из кода через плейсхолдер. В текстах локализации встречаются только константы, которые не зависят от конфига (например, состав рецепта в `Awakening2.RecipeHint`) — их при смене баланса нужно править в обоих файлах вручную.

## 6. Правила

1. **Наборы ключей EN и RU должны совпадать.** Валидатор сравнивает непустые листовые ключи: пустой `Tooltip: ""` считается необязательным и не входит в сравнение. Непустой `Tooltip` в одном файле и отсутствующий в другом — расхождение, CI упадёт.
2. **Пустые необязательные подсказки допускаются** (`Tooltip: ""` или закомментированная строка `// Tooltip: ""`).
3. Перевод не должен менять смысл чисел: числа приходят плейсхолдерами, руками дублировать их нельзя.
4. Ключи не переименовываются без необходимости: старый ключ в локализации без соответствующего `GetTextValue` просто не используется, но рассинхрон между двумя файлами всё равно ломает CI.
5. Значения, содержащие `:`, кавычки или начинающиеся со специального символа, берутся в кавычки: `XPProgress: "{0} / {1} XP"`.
6. Многострочные подсказки — тройные кавычки, содержимое с отступом табом:

   ```hjson
   AwakeningStone: {
   	DisplayName: Awakening Stone
   	Tooltip:
   		'''
   		Awakens your chosen class
   		Requires a selected tier-3 node
   		'''
   }
   ```
7. Индентация — табами, как в существующих файлах (`.editorconfig`, секция `[*.hjson]`).
8. Известная особенность текущих файлов: в блоке `Configs.RPGConfig.DebugCommands` есть лишний ключ `Mode` (копия строки из `Commands.Mode`). Он есть **в обоих** файлах, поэтому паритет не ломается; удалять его в одном файле нельзя.

## 7. Проверки

| Проверка | Команда | Требования |
| --- | --- | --- |
| Паритет EN/RU (вариант для CI) | `npm ci --prefix tools/ci --no-audit --no-fund` → `node tools/ci/check-localization.js` | Node.js, пакет `hjson@3.2.2` |
| Паритет EN/RU (PowerShell) | `powershell -ExecutionPolicy Bypass -File tools/task-a-validation/validate-localization.ps1 -TmlDirectory '<путь к tModLoader>'` | Установленный tModLoader: скрипт подключает `Libraries/hjson/3.0.0/lib/netstandard1.3/Hjson.dll`. Значение `-TmlDirectory` по умолчанию — `F:/SteamLibrary/steamapps/common/tModLoader` |
| Иконка, связанная с ключом | `node tools/icons/check.js` | `npm ci --prefix tools/icons` |

Что проверяют оба валидатора:

1. Файлы — валидный HJSON.
2. В `Nodes` ровно 75 записей.
3. В `Stats` ровно 7 записей.
4. В `Awakening.rogue` есть ключи `Name`, `Effect`, `Bonus`.
5. Наборы непустых листовых ключей EN и RU совпадают.

В CI (`.github/workflows/ci.yml`, задача `localization`) крутится Node-вариант: на публичном раннере нет установленного tModLoader, поэтому `Hjson.dll` недоступен. Node-версия повторяет те же проверки эталонной реализацией HJSON из npm.

Если ключ связан с иконкой (например, `Nodes.<id>.Name` и `Assets/SkillIcons/<id>.png`), дополнительно проверяется иконка: `node tools/icons/check.js` — 32×32, RGBA, прозрачные углы, бинарная альфа, ≤16 цветов. Подробности — в [DEVELOPMENT.md](DEVELOPMENT.md), §5.

## 8. Как добавить язык

1. Создать файл `Localization/<код>_Mods.RPGMod.hjson`, где `<код>` — код языка tModLoader (`en-US`, `ru-RU`, `de-DE`, …).
2. Скопировать в него английский файл как основу.
3. Заполнить переводы, сохраняя структуру, отступы табами и набор ключей один в один.
4. Проверить паритет: в CI-валидаторе язык добавляется в массив `languages` (`tools/ci/check-localization.js`) — для нового языка проверка станет частью CI только после этой правки.
5. Сохранить в UTF-8 без BOM (BOM парсером допускается, но не нужен и ломает сравнение байтов в некоторых редакторах).
6. Пересобрать мод и проверить в игре: переключение языка — в настройках tModLoader (Options → Language).

Файл нового языка добавляется в сборку автоматически: `build.txt` содержит `buildIgnore = docs/*, tools/*, *.md, …`, а `Localization/` в список исключений не входит.
