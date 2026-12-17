# Баланс RPGMod

## 1. Как читать документ

Все балансные числа живут в одном месте — `Common/Config/RPGConfig.cs` (`RPGConfig : ModConfig`).

```csharp
public override ConfigScope Mode => ConfigScope.ServerSide;      // RPGConfig.cs:14
public static RPGConfig Instance => ModContent.GetInstance<RPGConfig>(); // RPGConfig.cs:17
```

`ConfigScope.ServerSide` означает: в мультиплеере значения задаёт сервер, они уходят клиентам и не правятся локально. Опыт, кривая уровней, статы, пороги тиров и все числа Разбойника берутся из `RPGConfig.Instance` — других источников нет. **Исключение:** проценты узлов древа и условных эффектов зашиты в код (`simpleEffects` в `Common/Data/SkillTree.cs` и константы в `Common/Players/Nodes/*.cs`) — это отступление от правила проекта «все балансные числа в ModConfig». Подписи полей конфига лежат в `Localization/*.hjson` (`Configs.RPGConfig.*`).

| Раздел конфига | Что регулирует |
| --- | --- |
| `Experience` | Общий множитель опыта, «сила» монстра (`PowerLife`/`PowerDamage`/`PowerDefense`), делитель уровня (`PowerPerLevel`), формула опыта за моба (`XPPowerFactor`/`XPPowerExponent`), множитель событий (`EventMultiplier`) |
| `LevelDifference` | Порог без штрафа (`LevelDiffGrace`), штраф за слабого моба (`LevelDiffPenaltyPerLevel`, `LevelDiffMinMultiplier`), бонус за сильного моба (`LevelDiffBonusPerLevel`, `LevelDiffMaxBonus`) |
| `Bosses` | Доля `xpToNext` босса (`BossXPFraction`), множитель для боссов неизвестных модов (`UnknownBossMultiplier`) |
| `LevelCurve` | База и показатель кривой опыта (`XPCurveBase`, `XPCurveExponent`) |
| `Tree` | Пороги уровней: `ClassLevel`, `Tier1Level`, `Tier2Level`, `Tier3Level` |
| `Stats` | `StatPointsPerLevel`, `SoftCapK` и потолки всех статов |
| `Rogue` | Всё, что касается Разбойника: урон/скорость, классовый прирост, параметры узлов и пробуждения |
| `Debug` | Флаг `DebugCommands` — включает чат-команду `/rpg` |

Диапазоны и шаги заданы атрибутами `[Range]`, `[Increment]`, `[DefaultValue]` — их видно в `RPGConfig.cs` рядом с каждым полем.

## 2. Формула опыта

### 2.1 Сила и уровень монстра

```csharp
// StatMath.cs:21
power = PowerLife * sqrt(lifeMax) + PowerDamage * damage + PowerDefense * defense
// дефолты: 0.6 / 0.8 / 0.5
```

За основу берутся **базовые** статы из `ContentSamples.NpcsByNetId` (`XPGlobalNPC.GetPower`, XPGlobalNPC.cs:79), чтобы сложность мира не меняла уровень моба. Если NPC нет в `ContentSamples`, используются его текущие статы.

```csharp
// StatMath.cs:29
level = max(1, round(power / PowerPerLevel))   // PowerPerLevel = 3
```

### 2.2 Опыт за моба

```csharp
// StatMath.cs:33
baseXP = XPPowerFactor * power ^ XPPowerExponent = 2 * power^1.5

// XPGlobalNPC.cs:49
amount = round(baseXP
             * LevelDiffMultiplier(playerLevel, monsterLevel)
             * EventMultiplier()
             * XPMultiplier)                    // XPMultiplier = 1 по умолчанию
```

### 2.3 Опыт до следующего уровня

```csharp
// StatMath.cs:12
xpToNext(level) = max(1, round(XPCurveBase * level ^ XPCurveExponent))
                = max(1, round(300 * level^2.5))
```

`Math.Round` — стандартное округление .NET (к ближайшему, при ровно .5 — к чётному). Результат хранится в `long` (`RPGPlayer.XP`).

| Уровень | 1 | 5 | 10 | 25 | 50 | 75 | 100 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `xpToNext` | 300 | 16 771 | 94 868 | 937 500 | 5 303 301 | 14 614 179 | 30 000 000 |

### 2.4 Множитель разницы уровней

`diff = playerLevel − monsterLevel` (`StatMath.LevelDiffMultiplier`, StatMath.cs:44):

* `diff < 0` (моб сильнее) → `1 + min(LevelDiffMaxBonus, −diff × LevelDiffBonusPerLevel)`, максимум **+50%**;
* `0 ≤ diff ≤ LevelDiffGrace` (5) → **100%** без штрафа;
* `diff > 5` → `max(LevelDiffMinMultiplier, 1 − (diff − 5) × LevelDiffPenaltyPerLevel)`, минимум **10%**.

| diff | 0 | 5 | 6 | 10 | 15 | −1 | −5 | −10 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Множитель | 1.00 | 1.00 | 0.90 | 0.50 | 0.10 | 1.05 | 1.25 | 1.50 |

То есть игрок на 1/5/10 уровней ниже моба получает +5% / +25% / +50% опыта; на 10 уровней выше — половину, на 15 и выше — не менее 10%.

### 2.5 Множитель событий

`EventMultiplier` = **0.5**, если идёт хотя бы одно событие (`XPGlobalNPC.EventMultiplier`, XPGlobalNPC.cs:91):

`Main.pumpkinMoon` (Тыквенная луна) · `Main.snowMoon` (Ледяная луна) · `Main.eclipse` (затмение) · `Main.invasionType > 0` (вторжение) · `DD2Event.Ongoing` (событие DD2).

### 2.6 Опыт за босса

```csharp
// StatMath.cs:92
bossXP = round(xpToNext(bossLevel) * BossXPFraction * Share * XPMultiplier)
        = round(xpToNext(bossLevel) * 0.5 * Share * XPMultiplier)
```

**Важно:** в коде `BossXP` **не умножается** на множитель разницы уровней и на множитель событий. Уровень игрока на опыт за босса не влияет вообще. Единственные множители сверх `xpToNext` — доля босса `0.5`, доля `Share` для составных боссов и серверный `XPMultiplier`.

Пример: Лунный лорд (уровень 75, `Share` = 1) → `round(14 614 179 × 0.5) = 7 307 090`.

### 2.7 Боссы неизвестных модов

Если NPC — босс (`npc.boss`), у него есть `ModNPC` и он **не** из Calamity, опыт по общей формуле умножается на `UnknownBossMultiplier` = **5** (XPGlobalNPC.cs:55). Мини-боссы событий (без `ModNPC`) под это правило не попадают.

### 2.8 Кто не получает опыта

`XPGlobalNPC.GivesXP` (XPGlobalNPC.cs:66) исключает:

* статуи (`SpawnedFromStatue`), городских NPC (`townNPC`), дружественных (`friendly`), critter (`CountsAsACritter`);
* `lifeMax ≤ 5` и `immortal`;
* у червей — все сегменты, кроме главного (`realLife == whoAmI`).

**Пожиратель миров** (`EaterOfWorldsTypes`): опыт начисляется один раз — когда умирает последний сегмент (`OtherEaterSegmentsAlive`, XPGlobalNPC.cs:98).

### 2.9 Кому начисляется

Опыт получают только игроки, которые участвовали в бою: `npc.playerInteraction[i] == true` (XPGlobalNPC.cs:38). Мёртвый игрок получает опыт с босса. В мультиплеере считает сервер: на клиенте `OnKill` сразу выходит (`Main.netMode == MultiplayerClient`, XPGlobalNPC.cs:20), клиенту уходит пакет `MessageType.GainXP`.

## 3. Таблица уровней боссов

Источник — `Common/Data/BossLevels.cs`, заполняется в `PostSetupContent`.

### 3.1 Ваниль

`Share` = 1 у всех, кроме отмеченных.

| Уровень | Босс (NPCID) | Share |
| --- | --- | --- |
| 5 | King Slime (`KingSlime`) | 1 |
| 7 | Глаз Ктулху (`EyeofCthulhu`) | 1 |
| 12 | Пожиратель миров — голова/тело/хвост (`EaterofWorldsHead`, `EaterofWorldsBody`, `EaterofWorldsTail`) | 1 (награда одна) |
| 12 | Мозг Ктулху (`BrainofCthulhu`) | 1 |
| 15 | Королева пчёл (`QueenBee`) | 1 |
| 17 | Скелетрон (`SkeletronHead`) | 1 |
| 17 | Deerclops (`Deerclops`) | 1 |
| 25 | Стена плоти (`WallofFlesh`) | 1 |
| 28 | Королева слизней (`QueenSlimeBoss`) | 1 |
| 42 | Уничтожитель (`TheDestroyer`) | 1 |
| 44 | Ретиназер (`Retinazer`) | 0.5 |
| 44 | Спазматизм (`Spazmatism`) | 0.5 |
| 46 | Скелетрон Прайм (`SkeletronPrime`) | 1 |
| 55 | Плантера (`Plantera`) | 1 |
| 60 | Голем (`Golem`) | 1 |
| 63 | Герцог Рыброн (`DukeFishron`) | 1 |
| 64 | Императрица света (`HallowBoss`) | 1 |
| 68 | Культист (`CultistBoss`) | 1 |
| 75 | Лунный лорд (`MoonLordCore`) | 1 |

### 3.2 Calamity

Имена — **строковые внутренние имена `ModNPC`**, ищутся через `calamity.TryFind(name, out ModNPC)`.

| Уровень | Имя (строка) | Share |
| --- | --- | --- |
| 6 | `DesertScourgeHead` | 1 |
| 9 | `Crabulon` | 1 |
| 13 | `HiveMind` | 1 |
| 13 | `PerforatorHive` | 1 |
| 20 | `SlimeGodCore` | 1 |
| 30 | `Cryogen` | 1 |
| 32 | `AquaticScourgeHead` | 1 |
| 36 | `BrimstoneElemental` | 1 |
| 52 | `CalamitasClone` | 1 |
| 57 | `Leviathan` | 0.5 |
| 57 | `Anahita` | 0.5 |
| 58 | `AstrumAureus` | 1 |
| 62 | `PlaguebringerGoliath` | 1 |
| 65 | `RavagerBody` | 1 |
| 70 | `AstrumDeusHead` | 1 |
| 78 | `ProfanedGuardianCommander` | 1/3 |
| 78 | `ProfanedGuardianDefender` | 1/3 |
| 78 | `ProfanedGuardianHealer` | 1/3 |
| 79 | `Dragonfolly` | 1 |
| 82 | `Providence` | 1 |
| 85 | `StormWeaverHead` | 1 |
| 85 | `CeaselessVoid` | 1 |
| 85 | `Signus` | 1 |
| 88 | `Polterghast` | 1 |
| 90 | `OldDuke` | 1 |
| 95 | `DevourerofGodsHead` | 1 |
| 100 | `Yharon` | 1 |
| 108 | `AresBody` | 1/3 |
| 108 | `ThanatosHead` | 1/3 |
| 108 | `Artemis` | 1/6 |
| 108 | `Apollo` | 1/6 |
| 110 | `SupremeCalamitas` | 1 |

Если NPC с таким именем не найден — запись **пропускается**, в лог пишется warning, и для этого босса применяется общая формула (§2.2) с множителем `UnknownBossMultiplier` = 5. Соответствие имён актуальной версии Calamity: `TODO: уточнить у автора` (DESIGN §8 держит этот вопрос открытым).

## 4. Кривая уровней и пороги тиров

| Что | Уровень | Условие босса | Код |
| --- | --- | --- | --- |
| Выбор класса | `ClassLevel` = 10 | — | `RPGPlayer.CanPickClass` |
| Тир I | `Tier1Level` = 25 | `Main.hardMode` (Стена плоти) | `RPGPlayer.TierBossDone(1)` |
| Тир II | `Tier2Level` = 50 | `NPC.downedMechBoss1 && downedMechBoss2 && downedMechBoss3` | `TierBossDone(2)` |
| Тир III | `Tier3Level` = 75 | `NPC.downedMoonlord` | `TierBossDone(3)` |

Тир открыт, только если выполнены **оба** условия (`TierOpen`). Максимума уровня нет: после 75 идут только очки статов.

**Очки древа** (`RPGPlayer.TreePoints`, RPGPlayer.cs:139):

```
treePoints = max(0, TiersUnlocked − (Picked.Count − 1))
```

`Picked` включает корневой узел класса, поэтому `(Picked.Count − 1)` — это число выбранных узлов тиров. Максимум — **3 очка** (тиры I, II, III). Тратятся строго по цепочке: класс → тир I → тир II → тир III, на каждом тире выбирается один из двух узлов, соседняя ветка закрывается (`GetState` → `BranchClosed`).

## 5. Статы

Статов **7** (`Common/Data/ClassGrowth.cs`, `enum Stat`; `RPGPlayer.StatCount = 7`):

| enum | Стат | Индекс сохранения |
| --- | --- | --- |
| `Str` | Сила | 0 |
| `Dex` | Ловкость | 1 |
| `Int` | Интеллект | 2 |
| `Spirit` | Дух | 3 |
| `Vit` | Выносливость | 4 |
| `Luck` | Удача | 5 |
| `Cunning` | Хитрость (только с Calamity) | 6 |

Свободные очки: `TotalStatPoints = Level × StatPointsPerLevel` (`StatPointsPerLevel` = 1). Итоговый стат = вложенное + классовый прирост (`GetStat`).

### 5.1 Убывающая отдача

```csharp
// StatMath.cs:56
Soft(n, max) = max * n / (n + SoftCapK)   // SoftCapK = 100
```

| n | 10 | 25 | 50 | 100 | 200 | 500 |
| --- | --- | --- | --- | --- | --- | --- |
| `Soft(n, 0.6)` | 0.054545 (5.45%) | 0.12 (12%) | 0.20 (20%) | 0.30 (30%) | 0.40 (40%) | 0.50 (50%) |

`Soft(n, 0)` = 0, жёсткого потолка нет: `max` — асимптота.

### 5.2 Линейные исключения

| Величина | Формула | Значения по умолчанию |
| --- | --- | --- |
| Макс. мана | `min(IntManaCap, Int × IntManaPerPoint)` | `IntManaCap` = 200, `IntManaPerPoint` = 1 |
| Слоты миньона | `+1` за порог Духа | `SpiritSlot1` = 30, `SpiritSlot2` = 80, `SpiritSlot3` = 150 |
| Регенерация | `Vit / VitRegenPerPoints` | `VitRegenPerPoints` = 25 |

## 6. Стат → максимум → что даёт

| Стат | Параметр | Максимум | Что даёт | Куда применяется |
| --- | --- | --- | --- | --- |
| Сила | `StrMeleeDamage` | 0.6 | +60% урона ближнего боя | `Player.GetDamage(Melee)` |
| Сила | `StrMeleeSpeed` | 0.2 | +20% скорости атаки | `GetAttackSpeed(Melee)` |
| Ловкость | `DexRangedDamage` | 0.6 | +60% урона дальнего боя | `GetDamage(Ranged)` |
| Ловкость | `DexMoveSpeed` | 0.25 | +25% скорости передвижения | `Player.moveSpeed` |
| Ловкость | `DexAmmoSave` | 0.25 | до 25% шанса не потратить патрон | `CanConsumeAmmo` |
| Интеллект | `IntMagicDamage` | 0.6 | +60% урона магии | `GetDamage(Magic)` |
| Интеллект | `IntManaCost` | 0.25 | до −25% расхода маны | `Player.manaCost` |
| Дух | `SpiritMinionDamage` | 0.6 | +60% урона миньонов | `GetDamage(Summon)` |
| Дух | `SpiritWhip` | 0.3 | +30% скорости и дальности хлыстов | `GetAttackSpeed(SummonMeleeSpeed)`, `whipRangeMultiplier` |
| Выносливость | `VitMaxLife` | 200 | до +200 макс. HP | `Player.statLifeMax2` |
| Выносливость | `VitDamageReduction` | 0.15 | до 15% снижения урона | `Player.endurance` |
| Удача | `LuckCrit` | 15 | до +15% шанса крита | `GetCritChance(Generic)` |
| Удача | `LuckLuck` | 0.3 | до +0.3 `Player.luck` | `ModifyLuck` |
| Хитрость | `CunningDamage` | 0.6 | +60% урона разбойника | `GetDamage(RogueDamageClass)` |
| Хитрость | `CunningSpeed` | 0.2 | +20% скорости атаки разбойника | `GetAttackSpeed(RogueDamageClass)` |

Бонусы Хитрости работают только при `CalamityCompat.RogueAvailable` (иначе 0).

## 7. Классовый прирост

```csharp
// ClassGrowth.cs:103
Points(classId, stat, level) = (int)(level × Get(classId, stat))
```

Хранится не в сохранении, а вычисляется от текущего уровня — поэтому поздний выбор класса не наказывает.

| Класс | Сила | Ловкость | Интеллект | Дух | Выносливость | Сумма |
| --- | --- | --- | --- | --- | --- | --- |
| Воин | 0.5 | — | — | — | 0.35 | 0.85 |
| Стрелок | — | 0.6 | — | — | 0.25 | 0.85 |
| Маг | — | — | 0.6 | 0.1 | 0.15 | 0.85 |
| Призыватель | — | — | 0.1 | 0.55 | 0.2 | 0.85 |
| Разбойник (из конфига) | — | 0.1 | — | — | 0.2 | 0.85 |

Разбойник: `RogueCunningGrowth` = 0.55 (Хитрость), `RogueDexGrowth` = 0.1, `RogueVitGrowth` = 0.2. Остальные коэффициенты у него 0. Сумма коэффициентов у всех пяти классов — **0.85**.

## 8. Пробуждения

Константы — `Common/Players/AwakeningPlayer.cs`. Пробуждение доступно только с Calamity (`CalamityCompat.AwakeningAvailable`), одно на класс и требует выбранного узла тира III (`AwakeningStone.CanUseItem`).

| Класс | Пробуждение | Что даёт | Надбавка от узла тира I | Константы |
| --- | --- | --- | --- | --- |
| Воин | Аватар войны | Пыл копится по 5 за удар, максимум 100; на полной шкале 8 с: +30% урона и +20% скорости атаки | Берсерк: вампиризм 2% урона · Страж: +15% снижения урона | `FervorMax` 100, `FervorPerHit` 5, `FervorDuration` 8×60, `FervorDamage` .30, `FervorSpeed` .20, `FervorSteal` .02, `GuardianReduction` .15 |
| Стрелок | Око бури | Каждый 10-й выстрел — самонаводящийся снаряд на 300% урона | Снайпер: каждый 6-й · Пулемётчик: 3 снаряда по 100% | `RangerInterval` 10, `SniperInterval` 6, `GunnerBolts` 3, `RangerDamage` 3.0 |
| Маг | Архимаг | Когда мана кончилась — 5 с бесконечной маны, перезарядка 45 с | Арканист: +25% урона в это время · Мистик: лечит 20% HP | `InfiniteDuration` 5×60, `InfiniteCooldown` 45×60, `ArcanistDamage` .25, `MysticHeal` .20 |
| Призыватель | Владыка духов | +1 слот миньонов; крит миньона по шансу крита игрока | Повелитель роя: ещё +1 слот · Дрессировщик: крит ×2.5 | `BeastmasterCrit` 1.25 (множитель `CritDamage`) |

Разбойник: `RogueAwakeningHits` = 8, `TricksterAwakeningHits` = 5, `RogueAwakeningDaggers` = 3, `RogueAwakeningDamage` = 0.6, `AssassinAwakeningDamage` = 1.0 — выстрелы тенями по 100% / 60% урона.

## 9. Узлы древа

Реестр — `Common/Data/SkillTree.cs`. Всего 75 узлов (5 классов × 15): корень класса + 2 узла тира I + 4 тира II + 8 тира III. Тир определяется индексом в двоичной куче (`TierOf`): 0 → класс, 1–2 → I, 3–6 → II, 7–14 → III. Родитель узла с индексом `i` — узел `(i−1)/2`.

`simpleEffects` содержит безусловные эффекты **только для корня класса и узлов тира I** (15 записей). У всех узлов тиров II–III `Apply == null` — их условные эффекты (стаки, кулдауны, условия) реализованы в отдельных `ModPlayer` в `Common/Players/Nodes/*.cs` и проверяются через `RPGPlayer.Has(id)`.

**Воин** — `warrior` (0): +5% урона ближнего боя, +20 HP

* I: `berserker` (род. `warrior`) +12% урона, +8% скорости атаки, −10% снижения урона · `guardian` (род. `warrior`) +10% HP, +8% снижения урона, −8% урона
* II: `blood_rage`, `frenzy` (род. `berserker`) · `iron_flesh`, `retribution` (род. `guardian`) — условные, `Apply == null`
* III: `possessed`, `unbreakable` (`blood_rage`) · `whirlwind`, `iron_rhythm` (`frenzy`) · `colossus`, `will_shield` (`iron_flesh`) · `eye_for_eye`, `counterstrike` (`retribution`) — условные, `Apply == null`

**Стрелок** — `ranger` (0): +5% урона дальнего боя, +5% скорости передвижения

* I: `sniper` (род. `ranger`) +10% урона, +8% крита, −12% скорости атаки · `gunner` (род. `ranger`) +15% скорости атаки, −6% крита, −5% урона
* II: `cold_blood`, `long_range` (род. `sniper`) · `spin_up`, `quartermaster` (род. `gunner`) — условные, `Apply == null`
* III: `deadshot`, `hunters_mark` (`cold_blood`) · `explosive_rounds`, `armor_breaker` (`long_range`) · `lead_rain`, `overheat` (`spin_up`) · `run_and_gun`, `bottomless_mag` (`quartermaster`) — условные, `Apply == null`

**Маг** — `mage` (0): +5% урона магии, +20 маны

* I: `arcanist` (род. `mage`) +14% урона магии, −15% макс. маны · `mystic` (род. `mage`) −20% расхода маны, +60 маны, +25 регенерации маны, −8% урона
* II: `overload`, `elemental` (род. `arcanist`) · `flow`, `meditation` (род. `mystic`) — условные, `Apply == null`
* III: `blood_magic`, `resonance` (`overload`) · `catalyst`, `chain_reaction` (`elemental`) · `mana_shield`, `overflow` (`flow`) · `enlightenment`, `mana_blood` (`meditation`) — условные, `Apply == null`

**Призыватель** — `summoner` (0): +5% урона миньонов, +5% скорости хлыстов

* I: `swarm_lord` (род. `summoner`) +1 слот миньонов, −8% урона миньонов · `beastmaster` (род. `summoner`) +14% урона и отбрасывания миньонов, −10% HP
* II: `pack`, `thousand_bites` (род. `swarm_lord`) · `whip_master`, `bond` (род. `beastmaster`) — условные, `Apply == null`
* III: `legion`, `unity` (`pack`) · `hive`, `devourer` (`thousand_bites`) · `sic_em`, `pack_heal` (`whip_master`) · `alpha`, `sacrifice` (`bond`) — условные, `Apply == null`

**Разбойник** — `rogue` (0): +5% урона разбойника, +5% крита (`RogueRootDamage`, `RogueRootCrit`)

* I: `assassin` (род. `rogue`) +12% урона, +6% крита, −10% макс. HP · `trickster` (род. `rogue`) +15% скорости атаки, +10% скорости передвижения, −6% урона
* II: `ambush`, `shadow` (род. `assassin`) · `juggler`, `evasion` (род. `trickster`) — условные, `Apply == null`
* III: `executioner`, `first_blood` (`ambush`) · `vanish`, `dusk_blade` (`shadow`) · `ricochet`, `bravado` (`juggler`) · `smoke_bomb`, `lucky_break` (`evasion`) — условные, `Apply == null`

Константы условных эффектов лежат в самих `Nodes/*.cs` (например, `FrenzySpeedPerStack` 0.02 / `FrenzyMaxStacks` 10 / `FrenzyDuration` 3×60, `BloodRageMax` 0.25 / `BloodRageThreshold` 0.30, `PackDamage` 0.02, `OverloadMax` 0.25, `CatalystDamage` 0.15). У части узлов Разбойника числа берутся из конфига (`Rogue`), а не из констант.

## 10. Цели по темпу прогрессии

Таблица **из `docs/DESIGN.md` §2** — это оценка, а не измеренное значение в коде. Количество убийств не выводится ни из одной формулы; оно прикинуто автором.

| Отрезок | Нужно опыта | Типичный моб | Убийств (без боссов и событий) |
| --- | --- | --- | --- |
| 1 → 25 | 6,25 млн | ~250 | ~25 000 |
| 25 → 50 | 67 млн | ~1700 | ~39 000 |
| 50 → 75 | 233 млн | ~3700 | ~63 500 |
| 75 → 100 | 535 млн | ~10 400 | ~51 500 |

Суммы опыта по кривой `300 × level^2.5` из кода: 6 235 492 / 66 896 397 / 232 762 592 / 536 310 882 — то есть колонка «нужно опыта» согласуется с кодом, а колонка «убийств» остаётся дизайнерской оценкой.

Кривая была ослаблена ×5: база `XPCurveBase` 60 → 300, коммит `be40a42` «Make leveling 5x slower: XP curve base 60 -> 300» (2026-11-18), после теста 18.11.2026 (9 уровень за 3 минуты).

**Расхождение с docs/DESIGN.md:** DESIGN §2 даёт ориентировочные уровни мобов («зелёный слизень ≈ 2, зомби ≈ 6, бронированный скелет ≈ 26»). По формуле кода (`max(1, round(power / 3))` и базовые статы из `ContentSamples`) зелёный слизень → **3**, зомби → **5**. Калибровка делителя: `TODO: уточнить у автора` (DESIGN §8, вопрос открыт).

## 11. Платный сброс древа и статов

Сброс древа и сброс очков статов — платные услуги (`Common/Systems/ResetService.cs`, `Common/Systems/ResetPricing.cs`). Окно сброса (`UI/ResetWindow.cs`) показывает цену **до** подтверждения.

### 11.1 Формула цены

```csharp
// ResetPricing.cs
basePrice = ResetPriceBase * level^ResetPriceExponent   // 30 * level^2.5
price    = basePrice * ResetPriceMultiplier * scopeMultiplier
```

| Параметр | По умолчанию | Смысл |
| --- | --- | --- |
| `ResetPriceBase` | 30 | Базовая цена в медных монетах |
| `ResetPriceExponent` | 2.5 | Показатель роста цены по уровню |
| `ResetPriceMultiplier` | 1 | Общий множитель сервера; **0 — любой сброс бесплатный** |
| `FreeFirstResetPerTier` | true | Первый сброс после открытия нового тира бесплатный |

Доли области сброса (`ResetPricing.ScopeMultiplier`):

| Область | Доля | Что сбрасывается |
| --- | --- | --- |
| `Full` | 1.0 | Класс, все узлы, пробуждение |
| `TierTwoThree` | 0.7 | Узлы тиров II и III; класс и тир I остаются |
| `TierThree` | 0.4 | Узлы тира III; класс и тиры I–II остаются |
| `Stats` | 0.25 | Только вложенные очки статов |

Цена в медных монетах при множителе 1.0:

| Уровень | Полный | Tier II+III | Только Tier III | Сброс статов |
| ---: | ---: | ---: | ---: | ---: |
| 10 | 9 487 | 6 641 | 3 795 | 2 372 |
| 25 | 93 750 | 65 625 | 37 500 | 23 438 |
| 50 | 530 330 | 371 231 | 212 132 | 132 582 |
| 75 | 1 461 418 | 1 022 993 | 584 567 | 365 354 |

Цена растёт как `level^2.5`, поэтому считается в `long` (`ResetPricing.BasePrice`). Округление — `Math.Round` в .NET, то есть к ближайшему чётному на половине: поэтому в двух ячейках с долей 0.25 (50 и 75 уровень) получается на единицу меньше, чем при обычном округлении вверх.

### 11.2 Бесплатный сброс за новый тир

`RPGPlayer.FreeResetTier` хранит, сколько открытых тиров уже «израсходовали» бесплатный сброс. Пока `FreeResetTier < TiersUnlocked()`, сброс бесплатный; после применения счётчик поднимается до числа открытых тиров. Значение переживает сохранение (ключ `freeResetTier`), поэтому переподключение не возвращает бесплатный сброс.

### 11.3 Кто что решает

Сервер отвечает за цену, проверку наличия денег и идемпотентность: повторный запрос с тем же `nonce` отбрасывается (`ResetService.HandleRequest`), поэтому один сброс нельзя оплатить дважды.

Кошелёк списывает клиент (`Player.BuyItem`): в Terraria клиент авторитетен над своим инвентарём, поэтому серверное списание монет не дошло бы обратно до клиента и разошлось бы с его кошельком. Сервер использует свою копию кошелька только для проверки «хватает ли денег» (`CanAfford`). Это тот же уровень доверия, что и у остального мода: состояние RPG персонажа приходит от клиента (см. `docs/ARCHITECTURE.md`).

Протокол: `ResetQuote` (клиент → сервер, запрос цены) → `ResetQuoteReply` (цена) → `ResetRequest` (подтверждение с `nonce`) → `ResetReply` (разрешение или причина отказа). Все четыре сообщения — в `Common/Networking.cs`.

## 12. Как менять баланс

Только через `RPGConfig` — кроме процентов узлов древа, которые зашиты в код (§1). Наиболее чувствительные параметры:

| Параметр | На что влияет |
| --- | --- |
| `XPCurveBase`, `XPCurveExponent` | Общий темп прокачки: растёт быстрее всего у верха кривой (на 100-м уровне одно убийство «стоит» столько же, сколько ~10 000 убийств на 1-м) |
| `PowerPerLevel` | Уровень моба, а значит и весь множитель разницы уровней: одно деление смещает штраф/бонус на ±1 уровень для всех |
| `PowerLife` / `PowerDamage` / `PowerDefense` | Относительный вес HP, урона и защиты в «силе» моба |
| `XPPowerFactor`, `XPPowerExponent` | Абсолютный опыт за моба; при смене показателя сильнее всего меняется опыт слабых мобов |
| `LevelDiffGrace`, `LevelDiffPenaltyPerLevel`, `LevelDiffMinMultiplier` | Насколько резко моб «обесценивается» на низком уровне |
| `LevelDiffBonusPerLevel`, `LevelDiffMaxBonus` | Насколько выгодно убивать мобов выше уровня |
| `EventMultiplier` | Влияет на осознанный фарм во время событий (события дают 50% опыта) |
| `BossXPFraction` | Доля `xpToNext` за босса; напрямую задаёт «вес» боссов в прокачке |
| `UnknownBossMultiplier` | Опыт с боссов модов, которых нет в таблице (по умолчанию ×5) |
| `StatPointsPerLevel` | Общее количество очков статов за уровень |
| `SoftCapK` | Скорость насыщения всех процентных бонусов: больше K — бонусы ближе к линейным |
| `IntManaCap`, `IntManaPerPoint`, `SpiritSlot1..3`, `VitRegenPerPoints` | Линейные бонусы — у них нет потолка, кроме явно заданного |
| `XPMultiplier` | Глобальный множитель опыта, удобен для ускоренного тестирования |
| `ResetPriceBase`, `ResetPriceExponent`, `ResetPriceMultiplier` | Цена сброса (§11): база, показатель роста и общий множитель сервера |
| `FreeFirstResetPerTier` | Бесплатный первый сброс после открытия нового тира |

Значения `Range`/`Increment` в атрибутах ограничивают, что можно выставить в интерфейсе настроек; выход за пределы возможен только правкой кода.
