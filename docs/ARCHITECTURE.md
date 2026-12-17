## Назначение

RPG-мод для Terraria (tModLoader 1.4.4) добавляет RPG-прогрессию поверх ванильного геймплея: уровни и опыт, семь характеристик (шесть базовых плюс «Хитрость», доступная только вместе с Calamity), пять классов, древо пассивных узлов (15 узлов на класс) и пробуждение класса. Прогресс привязан к персонажу Terraria, хранится в файле персонажа и синхронизируется между игроками в мультиплеере. Calamity — мягкая зависимость: без неё отключаются класс Разбойник, характеристика «Хитрость» и пробуждение, остальная часть мода работает.

## Слои проекта

| Слой | Файлы | Роль |
| --- | --- | --- |
| Данные | `Common/Data/SkillTree.cs`, `Common/Data/ClassGrowth.cs`, `Common/Data/BossLevels.cs` | Реестры без логики: узлы древа, enum `Stat`/`ClassIds`, таблица классового прироста, таблица уровней боссов |
| Чистые формулы | `Common/StatMath.cs`, `Common/StatBonuses.cs` | Расчёт опыта, уровня монстра, множителей и бонусов статов; `StatBonuses` — структура результата |
| Конфиг | `Common/Config/RPGConfig.cs` (`ConfigScope.ServerSide`), `Common/Config/RPGClientConfig.cs` (`ConfigScope.ClientSide`) | Все балансные числа и положение кнопки «Статус» |
| Состояние игрока | `Common/Players/RPGPlayer.cs`, `Common/Players/AwakeningPlayer.cs`, `Common/Players/Nodes/WarriorNodePlayer.cs`, `Common/Players/Nodes/RangerNodePlayer.cs`, `Common/Players/Nodes/MageNodePlayer.cs`, `Common/Players/Nodes/SummonerNodePlayer.cs`, `Common/Players/Nodes/RogueNodePlayer.cs` | Уровень, XP, вложенные очки, класс, выбранные узлы, пробуждение; условные эффекты тиров 2–3 по одному классу в отдельном `ModPlayer` |
| Эффекты в игре (хуки) | `Common/NPCs/XPGlobalNPC.cs`, `Common/NPCs/AwakeningDropNPC.cs`, `Common/NPCs/RogueBleedNPC.cs`, `Common/Systems/CalamityCompat.cs`, `Common/Systems/ShadowDagger.cs` | Начисление опыта, дроп эссенций, DoT «первая кровь», обнаружение Calamity, снаряд тени |
| Сеть | `Common/Networking.cs`, `RPGMod.cs` | `enum MessageType`, разбор входящих `ModPacket`, единственная точка входа — `RPGMod.HandlePacket` |
| UI | `UI/CharacterUISystem.cs`, `UI/StatPanel.cs`, `UI/TreePanel.cs`, `UI/RPGHudSystem.cs`, `UI/AwakeningHud.cs`, `UI/UIDraw.cs`, `UI/Theme.cs`, `UI/Icons.cs` | Окно персонажа (`UIState`), панель статов, панель древа, HUD, тосты, примитивы отрисовки, цвета, кэш иконок |
| Контент | `Content/Items/AwakeningEssence.cs`, `AwakeningStone.cs`, `StatResetItem.cs`, `TreeResetItem.cs`, `Content/Projectiles/AwakeningBolt.cs` | Предметы и снаряд пробуждения |
| Отладка | `Common/Commands/RPGCommand.cs` | Команда `/rpg`, работает только при `RPGConfig.DebugCommands = true` |
| Локализация | `Localization/ru-RU_Mods.RPGMod.hjson`, `Localization/en-US_Mods.RPGMod.hjson` | Все строки для игрока, подписи конфига |
| Иконки | `Assets/SkillIcons/<id>.png`, `Assets/StatIcons/stat_<key>.png` | PNG 32×32, загружаются через `ModContent.HasAsset`/`Request` |

Направление зависимостей: `UI` → `Common/Players` → `Common/Data` + `Common/StatMath` → `Common/Config`. Слой «чистых формул» формально не хранит состояние, но читает глобальные флаги `CalamityCompat` (`StatMath.Bonuses` обнуляет бонусы Разбойника без Calamity) — это единственное исключение из чистоты.

## Поток данных опыта

1. **Считает сервер (или одиночная игра).** `XPGlobalNPC.OnKill` (`Common/NPCs/XPGlobalNPC.cs:18`) выходит сразу, если `Main.netMode == NetmodeID.MultiplayerClient`, поэтому в мультиплеере опыт считает только сервер. Перед расчётом `GivesXP` отсекает статуи, NPC-жителей, дружественных, криттеров, NPC с `lifeMax <= 5`, бессмертных и неглавные сегменты червей.
2. **Сила и уровень монстра.** `XPGlobalNPC.GetPower` берёт базовые `lifeMax/damage/defense` из `ContentSamples.NpcsByNetId`, чтобы баланс мира не менял уровень моба; `StatMath.MonsterPower` и `StatMath.MonsterLevel` дают `power` и `monsterLevel`.
3. **Сумма опыта.** Для босса из таблицы `BossLevels.TryGet` — `StatMath.BossXP(boss.Level, boss.Share)`. Для обычного моба — `StatMath.BaseMonsterXP(power) * StatMath.LevelDiffMultiplier(playerLevel, monsterLevel) * EventMultiplier() * cfg.XPMultiplier`; босс неизвестного мода (не ванильный, не Calamity) дополнительно умножается на `cfg.UnknownBossMultiplier`. Награда начисляется активным игрокам с `npc.playerInteraction[i] == true`; мёртвые игроки исключаются, кроме случая босса. Для Пожирателя миров награда выдаётся один раз — при смерти последнего сегмента (`BossLevels.EaterOfWorldsTypes`).
4. **Начисляет клиент-владелец.** `Networking.GiveXP` (`Common/Networking.cs:78`): на сервере отправляет `ModPacket` с `MessageType.GainXP` и `int64 amount` конкретному игроку, в одиночной игре вызывает `RPGPlayer.GainXP` напрямую. В `Networking.HandlePacket` случай `GainXP` обрабатывается только при `Main.netMode == NetmodeID.MultiplayerClient` и вызывает `Main.LocalPlayer.GetModPlayer<RPGPlayer>().GainXP(amount)`.
5. **Повышение уровня.** `RPGPlayer.GainXP` (`Common/Players/RPGPlayer.cs:231`) требует `Player.whoAmI == Main.myPlayer`, показывает боевой текст, добавляет XP и в цикле `while (XP >= XPToNext)` отнимает `XPToNext` и увеличивает `Level`. `XPToNext` = `StatMath.XPToNext(Level)` = `round(XPCurveBase * Level ^ XPCurveExponent)`, минимум 1. После цикла вызывается `OnLevelUp` — тост и сообщение в чат.
6. **Сохраняет.** `RPGPlayer.SaveData` пишет состояние в `TagCompound`, который tModLoader кладёт в файл персонажа Terraria. Отдельно `AwakeningPlayer.SaveData` сохраняет список источников эссенций.

### Что авторитетно на сервере, а что на клиенте

| Аспект | Где решается | Основание в коде |
| --- | --- | --- |
| Сколько опыта за монстра | Сервер (и одиночная игра) | `XPGlobalNPC.OnKill` → `Networking.GiveXP` |
| Уровень и XP конкретного игрока | Клиент-владелец | `RPGPlayer.GainXP` работает только при `Player.whoAmI == Main.myPlayer`; сервер присылает только число |
| Выбор класса, выбор узлов, вложение очков статов | Клиент | `TreePanel` вызывает `RPGPlayer.PickClass`/`TryPick`, `StatPanel` — `RPGPlayer.Invest`, всё это на `Main.LocalPlayer` |
| Валидация присланного состояния | Не делается | В `Networking.HandlePacket` для `SyncPlayer` сервер подставляет индекс отправителя (`playerIndex = (byte)whoAmI`), читает состояние через `ReceiveSync` и пересылает его остальным — без проверок уровня, очков и списка узлов |
| Мировые флаги боссов | Сервер | `MessageType.DebugDowned` обрабатывается только сервером, затем `NetMessage.SendData(MessageID.WorldData)` |

Итог: опыт «считает сервер, начисляет клиент», а прогресс персонажа (класс, узлы, очки) вносит клиент и рассылается через `SyncPlayer` без серверной валидации.

### Расхождения с docs/DESIGN.md §6

| Пункт DESIGN.md §6 | Что в коде |
| --- | --- |
| `OnKill` выполняется на сервере — совпадает | `XPGlobalNPC.OnKill` возвращается на клиенте (`Common/NPCs/XPGlobalNPC.cs:20`) |
| `UI/ // XPBar, StatPanel, SkillTreePanel` | Файлов `XPBar` и `SkillTreePanel` нет. Полоса XP рисуется в `UI/RPGHudSystem.cs`, панель древа — `UI/TreePanel.cs`, окно — `UI/CharacterUISystem.cs` |
| `Common/NPCs/XPGlobalNPC.cs // начисление XP (только на сервере), дроп эссенций` | Дроп эссенций вынесен в отдельный `GlobalNPC` — `Common/NPCs/AwakeningDropNPC.cs`; `XPGlobalNPC` занимается только опытом |
| `public record SkillNode(string Id, string ParentId, int Tier, Action<Player> Apply);` | Фактическая сигнатура: `record SkillNode(string Id, string ParentId, int Tier, int ClassId, int Index, Action<Player> Apply)` — добавлены `ClassId` и `Index` |
| `public int[] Invested = new int[6];` | `public int[] Invested = new int[StatCount];` при `StatCount = 7` — добавлен `Stat.Cunning` |
| `TiersUnlocked()` с жёсткими 25/50/75 | Уровни тиров берутся из конфига: `RPGConfig.Tier1Level/Tier2Level/Tier3Level` (по умолчанию 25/50/75), `TierLevel(tier)` |
| `TreePoints() => TiersUnlocked() - (Picked.Count - 1)` | `Math.Max(0, TiersUnlocked() - (Picked.Count - 1))` — добавлен нижний предел 0 |
| «Условные эффекты живут в полях `RPGPlayer` и хуках…» | Условные эффекты вынесены в отдельные `ModPlayer` в `Common/Players/Nodes/` (`WarriorNodePlayer`, `RangerNodePlayer`, `MageNodePlayer`, `SummonerNodePlayer`, `RogueNodePlayer`) |
| «Реестр 60 узлов» | В реестре 75 узлов: по 15 на класс, включая класс Разбойник, добавленный в `docs/v2/DESIGN_V2.md` |
| В дереве файлов нет `Common/StatBonuses.cs`, `Common/Networking.cs`, `Common/Systems/`, `Common/Commands/`, `Common/Players/AwakeningPlayer.cs` | Эти файлы есть и активно используются |

## Синхронизация

Три переопределения `ModPlayer` в `RPGPlayer`:

- `SyncPlayer(int toWho, int fromWho, bool newPlayer)` — формирует пакет: `(byte)MessageType.SyncPlayer`, `(byte)Player.whoAmI`, затем блок `WriteSync`, и отправляет `packet.Send(toWho, fromWho)`.
- `CopyClientState(ModPlayer targetCopy)` — снимает «слепок» текущего состояния в переданную копию (`Level`, `XP`, `ClassId`, копия массива `Invested`, копия `Picked`, `Awakened`, `PendingStoneRefund`). Используется как `prevProps` при сравнении.
- `SendClientChanges(ModPlayer clientPlayer)` — сравнивает слепок с текущим состоянием (`Level`, `XP`, `ClassId`, `Invested` через `SequenceEqual`, `Picked` через `SetEquals`, `Awakened`, `PendingStoneRefund`); при расхождении вызывает `SyncPlayer(toWho: -1, fromWho: Main.myPlayer, newPlayer: false)`.

`WriteSync`/`ReceiveSync` (`Common/Players/RPGPlayer.cs:361` и `:375`) пишут и читают поля строго в одном порядке: `Level` (int32), `XP` (int64), `ClassId` (int32), 7 значений `Invested` (int32), `Picked.Count` (int16) и сами строки, `Awakened` (bool), `PendingStoneRefund` (bool). Формат описан в `docs/SAVE_FORMAT.md`.

### `MessageType` — 5 значений

| Значение | Направление | Назначение по коду |
| --- | --- | --- |
| `GainXP` (0) | Сервер → клиент | «Тебе +N опыта»: `int64 amount`, клиент начисляет сам через `RPGPlayer.GainXP` |
| `SyncPlayer` (1) | Клиент → сервер и сервер → остальные клиенты | Полное состояние `RPGPlayer`: префикс `(byte)index`, затем блок `WriteSync`; сервер принимает состояние от отправителя и пересылает его всем |
| `DebugDowned` (2) | Клиент → сервер | Строка с флагами боссов (`wof`/`mech`/`moonlord`/`all`/`none`); сервер применяет `RPGCommand.ApplyDowned` и рассылает `MessageID.WorldData`, только при `RPGConfig.DebugCommands` |
| `SummonerStacks` (3) | Клиент ↔ сервер | Стаки «Тысячи укусов» и метки хлыста на NPC: `owner` (byte), `npc.whoAmI` (short), `npc.netID` (int), стаки (byte), время (short), время хлыста (short). Обработчик — `SummonerNodeNetwork.Receive` (`Common/Players/Nodes/SummonerNodePlayer.cs`); на сервере `owner` подменяется номером отправителя |
| `RogueBleed` (4) | Клиент → сервер | Наложение DoT «первой крови»: `npc.whoAmI` (short), `npc.netID` (int), `hitDamage` (int). Сервер проверяет индексы, `netID`, статус NPC и наличие узла `first_blood` у класса Разбойник (`Common/NPCs/RogueBleedNPC.cs`) |

Неизвестный тип пакета пишет предупреждение в лог мода (`Common/Networking.cs:72`).

### Кто отправляет что

| Отправитель | Что | Куда |
| --- | --- | --- |
| Сервер | `GainXP` с числом опыта | Конкретному клиенту, получившему долю за убийство |
| Клиент-владелец | `SyncPlayer` с полным состоянием | Всем (`toWho: -1`), сервер принимает и пересылает остальным |
| Сервер | `SyncPlayer` (релей) | Остальным клиентам |
| Клиент | `DebugDowned` | Серверу |
| Клиент | `SummonerStacks` | Всем, кроме указанного `ignoreClient` (для хлыста) |
| Клиент | `RogueBleed` | Серверу |

## Ключевые классы

| Класс | Файл | Зачем |
| --- | --- | --- |
| `RPGPlayer` | `Common/Players/RPGPlayer.cs` | Состояние RPG игрока: уровень, XP, класс, вложенные очки, выбранные узлы, пробуждение; сохранение, сетевая синхронизация, применение бонусов и эффектов узлов |
| `AwakeningPlayer` | `Common/Players/AwakeningPlayer.cs` | Пробуждение: источники эссенций, «Пыл» воина, бесконечная мана мага, снаряды стрелка, криты призывателя |
| `StatMath` | `Common/StatMath.cs` | Формулы: опыт до уровня, сила и уровень монстра, базовый опыт, множитель разницы уровней, бонусы статов, опыт за босса |
| `StatBonuses` | `Common/StatBonuses.cs` | Структура результата `StatMath.Bonuses` — потребляется и игрой, и UI |
| `SkillTree`, `SkillNode` | `Common/Data/SkillTree.cs` | Реестр узлов, разбивка по классам, `TierOf`, `Sibling`, `Children` |
| `ClassGrowth`, `Stat`, `ClassIds`, `StatIds` | `Common/Data/ClassGrowth.cs` | Порядок `Stat` (индексы в `Invested`), ID классов, коэффициенты прироста за уровень, порядок статов для UI |
| `BossLevels`, `BossEntry` | `Common/Data/BossLevels.cs` | Таблица уровней боссов (ванилла + Calamity по внутренним именам `ModNPC`), доли награды |
| `XPGlobalNPC` | `Common/NPCs/XPGlobalNPC.cs` | Единственная точка начисления опыта за убийство |
| `AwakeningDropNPC` | `Common/NPCs/AwakeningDropNPC.cs` | Персональный дроп эссенций с пяти боссов Calamity |
| `RogueBleedNPC` | `Common/NPCs/RogueBleedNPC.cs` | DoT «первая крови» на NPC |
| `Networking`, `MessageType` | `Common/Networking.cs` | Типы сообщений и разбор входящих пакетов |
| `RPGConfig` | `Common/Config/RPGConfig.cs` | Все балансные числа, `ConfigScope.ServerSide` |
| `RPGClientConfig` | `Common/Config/RPGClientConfig.cs` | Положение кнопки «Статус», `ConfigScope.ClientSide` |
| `CalamityCompat` | `Common/Systems/CalamityCompat.cs` | Обнаружение Calamity и `DamageClass` разбойника |
| `ShadowDagger` | `Common/Systems/ShadowDagger.cs` | Самонаводящийся снаряд тени (namespace `RPGMod.Content.Projectiles`) |
| `TreePanel` | `UI/TreePanel.cs` | Отрисовка древа, выбор класса и узлов, описание узла, слот пробуждения |
| `StatPanel`, `StatRow` | `UI/StatPanel.cs` | Панель статов, кнопки «+», строки эффектов |
| `CharacterWindow`, `CharacterUISystem`, `CharacterKeybindPlayer` | `UI/CharacterUISystem.cs` | Корневой `UIState`, открытие/закрытие окна, биндинг клавиши |
| `RPGHudSystem` | `UI/RPGHudSystem.cs` | HUD (уровень, XP, очки), тосты «Открыт тир»/«Новый уровень», цвет класса |
| `AwakeningHud` | `UI/AwakeningHud.cs` | Полоса «Пыла» воина у ног персонажа; включается только при загруженном Calamity |
| `UIDraw` | `UI/UIDraw.cs` | Примитивы: скруглённые прямоугольники, круг, текст |
| `Theme` | `UI/Theme.cs` | Палитра и общие примитивы отрисовки панелей и слотов |
| `Icons`, `StatInfo` | `UI/Icons.cs` | Кэш иконок из `Assets/`, ключи `stat_<key>` |
| `RPGCommand` | `Common/Commands/RPGCommand.cs` | Отладочная команда `/rpg` |

## Формат дерева навыков в коде

`SkillTree.Register` (`Common/Data/SkillTree.cs:180`) превращает массив ID в `SkillNode[]` с нумерацией как в двоичной куче:

- Родитель узла `i` — `ids[(i - 1) / 2]`, то есть `parent(i) = (i - 1) / 2`.
- Дети узла `i` — индексы `2i + 1` и `2i + 2` (`SkillTree.Children`).
- `SkillNode.Index` хранит этот индекс, `SkillNode.ParentId` — ID родителя (у корня `null`).
- `SkillTree.Sibling(node)` возвращает второго ребёнка того же родителя (`index % 2 == 1 ? index + 1 : index - 1`), у корня — `null`.

`SkillTree.TierOf(index)` (`Common/Data/SkillTree.cs:195`):

| Индекс | Тир | Содержимое |
| --- | --- | --- |
| 0 | 0 | Корень — сам класс |
| 1–2 | I | Два подкласса |
| 3–6 | II | Четыре узла |
| 7–14 | III | Восемь узлов |

Итого 15 узлов на класс, 75 узлов на пять классов.

**Что значит «закрытая ветка»** (`RPGPlayer.GetState`, `Common/Players/RPGPlayer.cs:156`). Состояния узла — `PickState.Picked`, `Available`, `Locked`, `BranchClosed`:

1. Узел уже выбран → `Picked`.
2. Узел чужого класса или класс не выбран → `Locked`.
3. Если выбран соседний узел (второй ребёнок того же родителя) → `BranchClosed`: это альтернативная ветка, её выбирать нельзя.
4. Если родитель сам в состоянии `BranchClosed`, то и потомок получает `BranchClosed` — закрытие распространяется вниз по поддереву.
5. Иначе узел `Available`, если родитель выбран, тир открыт (`TierOpen`), `node.Tier <= TiersUnlocked()` и `TreePoints() > 0`.

`TreePoints()` = `TiersUnlocked() - (Picked.Count - 1)`: минус один — сам класс, который уже выбран.

Эффекты узлов делятся на две части: безусловные лежат в `SkillTree.simpleEffects` (`Action<Player>` в `SkillNode.Apply`) и применяются каждый кадр в `RPGPlayer.PostUpdateEquips`; условные (стаки, перезарядки, тени) реализованы в `Common/Players/Nodes/*NodePlayer.cs` и проверяют `RPGPlayer.Has(id)`.

## Правила расширения

**Новый узел.** По `CLAUDE.md` узлы, уровни боссов и классовый прирост — данные в реестрах `Common/Data/`, а не отдельный класс на узел. Узел добавляется в массив ID нужного класса в `Common/Data/SkillTree.cs` (строго в порядке кучи: родитель всегда должен быть уже в массиве). ID берутся из `docs/DESIGN.md` §4 — от них зависят сохранения и имена файлов иконок. Безусловный эффект добавляется в `SkillTree.simpleEffects` по ключу ID; ID без записи в `simpleEffects` — узел без простого эффекта (только UI). Условный эффект реализуется в `Common/Players/Nodes/<Class>NodePlayer.cs` с проверкой `Has(id)`.

**Конфиг.** Все балансные числа — только в `Common/Config/RPGConfig.cs` (`ConfigScope.ServerSide`), код ссылается на `RPGConfig.Instance`. Клиентские числа (положение кнопки) — в `RPGClientConfig` (`ConfigScope.ClientSide`).

**Локализация.** Весь текст для игрока — через `Localization/ru-RU_Mods.RPGMod.hjson` и `Localization/en-US_Mods.RPGMod.hjson`. Обязательные ключи: `Mods.RPGMod.Nodes.<id>.Name` и `Mods.RPGMod.Nodes.<id>.Effect` для каждого узла, `Mods.RPGMod.Classes.<classKey>.Name` и `.Growth` для каждого класса, `Mods.RPGMod.Stats.*` для статов, `Mods.RPGMod.UI.*` для интерфейса, `Mods.RPGMod.Items.*` для имён и подсказок предметов, `Mods.RPGMod.Projectiles.*` для имён снарядов, `Mods.RPGMod.Awakening.<classKey>.Name/.Effect/.Bonus` для пробуждений, `Mods.RPGMod.Awakening2.*` для подсказок пробуждения и сброса древа, `Mods.RPGMod.HUD.*`, `Mods.RPGMod.Commands.*`, `Mods.RPGMod.Configs.RPGConfig.*` для подписей конфига. Ключ класса — `ClassIds.Key(classId)`, он же имя корневого узла.

**Иконки.** Иконка узла — `Assets/SkillIcons/<id>.png` (загрузка `Icons.Skill(nodeId)` → `RPGMod/Assets/SkillIcons/<id>`), иконка пробуждения — `Assets/SkillIcons/awaken_<classKey>.png`, иконка стата — `Assets/StatIcons/stat_<key>.png`, где `key` из `StatInfo.Key`: `str`, `agi` (Ловкость), `int`, `spi` (Дух), `cun` (Хитрость), `vit`, `luck`. Все PNG — 32×32. Отсутствие файла не должно ломать мод: `Icons.Get` проверяет `ModContent.HasAsset` и возвращает `null`, а UI рисует заглушку-букву (`Theme.IconOrLetter`, `StatInfo.LetterColor`).

## Ограничения

**Calamity — мягкая зависимость.** В `build.txt` указано `weakReferences = CalamityMod`, ссылки на сборку Calamity в коде нет. Доступ только через:

- `ModLoader.TryGetMod("CalamityMod", out var calamity)` — `Common/Systems/CalamityCompat.cs:17`, `Common/Data/BossLevels.cs:93`, `Content/Items/AwakeningStone.cs:57`;
- `calamity.TryFind<ModNPC>(name, out var modNpc)` — `Common/Data/BossLevels.cs:98`, `Common/NPCs/AwakeningDropNPC.cs:22`;
- `calamity.TryFind<ModItem>(name, out var item)` — `Content/Items/AwakeningStone.cs:58`;
- `calamity.TryFind<DamageClass>("RogueDamageClass", out var rogue)` — `Common/Systems/CalamityCompat.cs:20`;
- `ModLoader.HasMod("CalamityMod")` — `IsLoadingEnabled` у `AwakeningHud`, `AwakeningDropNPC`, `AwakeningEssence`, `AwakeningStone`, `ShadowDagger`.

Особенности кода:

- `CalamityCompat.Enabled` — загружен ли Calamity; `CalamityCompat.RogueAvailable` — найден ли `DamageClass` разбойника. Если Calamity есть, а класс — нет, в лог пишется предупреждение, и Разбойник с «Хитростью» недоступны.
- `ClassIds.Available(id)` возвращает `false` для `Rogue` без Calamity: класс недоступен для выбора, `RPGPlayer.Has(id)` не срабатывает, классовый прирост не начисляется. Сами узлы Разбойника зарегистрированы всегда («Always registered so disabling Calamity preserves the selected nodes»), чтобы при выключенном Calamity выбранные узлы не пропадали из сохранения.
- `AwakeningPlayer.SourceNames` = `Providence`, `CeaselessVoid`, `StormWeaverHead`, `Signus`, `Polterghast` — стабильные имена, а не runtime-`type` NPC, чтобы они не сломались при обновлении Calamity.
- `BossLevels` ищет боссов Calamity по внутренним именам `ModNPC`; если имя не найдено, запись пропускается и босс считается по общей формуле (с предупреждением в лог).
- `AwakeningStone` и `AwakeningEssence` регистрируют рецепт только при наличии всех четырёх ингредиентов Calamity.
