# The Cursed Trial — Полная техническая документация проекта

> Документ сгенерирован по результатам анализа всего проекта (папки `Assets` и `ProjectSettings`).
> Никакие скрипты, сцены и префабы при написании документации не изменялись.
> Дата документирования: 05.12.2026.

---

## Содержание

1. [Обзор проекта](#1-обзор-проекта)
2. [Структура папок проекта](#2-структура-папок-проекта)
3. [Сцены и игровой поток (Game Flow)](#3-сцены-и-игровой-поток-game-flow)
4. [Архитектура кода и описание всех C#-скриптов](#4-архитектура-кода-и-описание-всех-c-скриптов)
5. [Ключевые игровые механики и префабы](#5-ключевые-игровые-механики-и-префабы)
6. [Гайд по настройке и расширению для разработчика](#6-гайд-по-настройке-и-расширению-для-разработчика)
7. [Происхождение ассетов (модели, звуки, рисунки)](#7-происхождение-ассетов-модели-звуки-рисунки)

---

## 1. Обзор проекта

### 1.1. Технические параметры

| Параметр | Значение | Источник |
|---|---|---|
| Версия Unity | **2022.3.62f1** (4af31df58517) | `ProjectSettings/ProjectVersion.txt` |
| Рендер-пайплайн | **Built-in Render Pipeline** (URP/HDRP отсутствуют: в `QualitySettings.asset` и `GraphicsSettings.asset` поле `customRenderPipeline: {fileID: 0}`, URP-ассетов в проекте нет) | `ProjectSettings/QualitySettings.asset`, `ProjectSettings/GraphicsSettings.asset` |
| Система ввода | **Legacy Input Manager** (старый `UnityEngine.Input`). Пакет `com.unity.inputsystem` в манифесте отсутствует. В скриптах паззла FourSeals есть обёртка `SealInput` с директивой `#if ENABLE_INPUT_SYSTEM`, но фактически используется Legacy | `Packages/manifest.json` |
| UI | uGUI (`com.unity.ugui`) + TextMeshPro (подключён, но в UI массово используется legacy `Text` и шрифты TTF) | `Packages/manifest.json` |
| Ключевые пакеты | `textmeshpro 3.0.7`, `timeline 1.7.7`, `visualscripting 1.9.4`, `formats.fbx 4.2.1`, `collab-proxy 2.12.4`, `unity-mcp (CoplayDev)` | `Packages/manifest.json` |
| Сцены в Build | MainMenu → Level_1 → Level_2 → Level_3 | `ProjectSettings/EditorBuildSettings.asset` |
| Язык кода | C#, 61 файл | `Assets/**/*.cs` |

### 1.2. Жанр и концепция

**The Cursed Trial** — 3D-приключение / хоррор-платформер от третьего лица в стиле **Dark Fantasy** (визуальные референсы: Dark Souls, Blasphemous, The Witcher). Игрок исследует процедурно сгенерированные пещеры, наполненные ловушками (маятники, шипы, прессы, ядовитый газ, рунические взрывы), встречает Хранителя подземелья, решает головоломку «Четыре печати» и добывает проклятый артефакт.

### 1.3. Общий игровой цикл

```
MainMenu (интро-видео → меню)
   │  «ИГРАТЬ» / «ВЫБОР УРОВНЯ»
   ▼
Level_1 «Склеп Забвения»
   │  пещера с ловушками, чекпоинты, Хранитель → диалог → артефакт
   ▼  (ArtifactTransition / VideoZoneTrigger)
Level_2 «Залы Пепла»
   │  CrushingWallTrap, мини-игра «Четыре печати» (Door 1)
   ▼  (Door1Interaction: видео + LoadScene)
Level_3 «Корни Бездны»
   │  CutsceneTrigger → катсцена рева монстра → мини-игра
   │  «Перегрузка артефакта» → финальные видео
   ▼
Возврат в MainMenu (финал)
```

Прогресс уровней сохраняется через `PlayerPrefs` (ключ `Progress.UnlockedLevel`, см. `MainMenuSettings`), поэтому «ВЫБОР УРОВНЯ» открывает карточки только пройденных уровней.

---

## 2. Структура папок проекта

```
TheLastCreation/
├── Assets/
│   ├── Audio/                  # 10 аудиофайлов (.mp3/.ogg): звуки монстров, пещеры, прыжка, бега, взрыв
│   ├── Editor/                 # Editor-скрипты генерации UI-текстур и аниматора игрока
│   ├── Fonts/                  # TTF-шрифты: Cinzel Decorative, Cormorant Garamond (+ лицензии OFL)
│   ├── FourSeals/              # Ассеты мини-игры «Четыре печати»:
│   │   ├── Config/             #   ScriptableObject-ы: RuneLibrary.asset, PuzzleConfig.asset
│   │   ├── Generated/          #   Сгенерированные PNG рун, меши колец, материалы
│   │   └── Scenes/             #   (папка сцены-прототипа паззла)
│   ├── Level1/                 # Сгенерированные ассеты Уровня 1 (меши, материалы) + префабы факелов
│   ├── Levels/
│   │   ├── 3d/                 # floorTorch.fbx, MainCastle1.fbx (декорации уровней)
│   │   ├── lvl_1_Meshes/       # 44 сгенерированных .asset-меша Уровня 1 (туннели, алтарь, колья, шипы…)
│   │   ├── Materials/          # 17 материалов уровней (CaveStone, RuneGlow, GuardianEyes, Cloak…)
│   │   └── FourSeals/FourSeals/# Полный пакет мини-игры «Четыре печати»:
│   │       ├── Scripts/         #   14 игровых скриптов (namespace FourSeals)
│   │       ├── Editor/          #   FourSealsBuilder.cs, FourSealsIntegrator.cs (меню-генераторы)
│   │       ├── Config/          #   конфиги паззла
│   │       ├── Generated/       #   меши/материалы/спрайты рун
│   │       └── Scenes/          #   сцена-прототип
│   ├── MainMenu/               # Сгенерированные ассеты сцены меню (материалы, текстуры)
│   ├── ModelsAndAnimations/     # Модели и FBX-анимации:
│   │   ├── PlayerModel/         #   модель персонажа (tripo_convert_*.fbx) + 9 анимационных клипов + .fbm-текстуры
│   │   ├── MonsterModel/        #   Orc Idle.fbx, Roar.fbx (большой монстр)
│   │   └── MiniMonsterModel/    #   IdleMiniMonster, Dwarf Walk, Zombie Run, Zombie Attack
│   ├── Resources/
│   │   └── Video/              # FirstCatScene.mp4 (интро-видео, загружается через Resources)
│   ├── Scenes/                 # MainMenu.unity, Level_1.unity, Level_2.unity, Level_3.unity,
│   │                           # New Scene.unity (пустая, не в билде) + префабы ловушек
│   ├── Scripts/                # Весь остальной код (см. раздел 4)
│   ├── UI/
│   │   └── DarkFantasy/        # 4 PNG: ButtonFrame, ButtonHoverGlow, DividerOrnament, GameIcon
│   └── Video/                  # 7 mp4-катсцен: FirstCatScene, CompleteLevel1-3, ArtifactCatScane,
│                               # FinalScane, LastCatScane
├── Packages/manifest.json
└── ProjectSettings/
```

**Пояснение по организации кода:** код разложен на пять независимых «модулей»:
`Assets/Scripts` (ядро геймплея + меню + ловушки Level 1), `Assets/Levels/FourSeals/FourSeals` (автономная мини-игра), `Assets/Scripts/MainMenu`, `Assets/Scripts/Level1` и **Editor-скрипты** (`Assets/Editor`, `*/Editor/…Builder.cs`) — генераторы, которые собирают сцены и ассеты через пункты меню Unity (см. раздел 6.1).

---

## 3. Сцены и игровой поток (Game Flow)

### 3.1. Сцены в Build Settings (по порядку)

| # | Сцена | GUID | Название в меню |
|---|---|---|---|
| 0 | `Assets/Scenes/MainMenu.unity` | 65562741ac646744abbfb409169a5fea | — (главное меню) |
| 1 | `Assets/Scenes/Level_1.unity` | 7d7648f71a657e3408e7e6741d53b721 | «Склеп Забвения» |
| 2 | `Assets/Scenes/Level_2.unity` | 441db5c2ff3a66240a13758cced58b36 | «Залы Пепла» |
| 3 | `Assets/Scenes/Level_3.unity` | 672303d90959ddf4e85db89bffe7cab8 | «Сердце Хранителя» (карточка Level 4 — «Корни Бездны» в меню) |

Плюс `Assets/Scenes/New Scene.unity` — пустая сцена (только Main Camera + Directional Light), **не добавлена** в билд.

### 3.2. MainMenu.unity — Главное меню

**Ключевые объекты:**

| Объект | Назначение |
|---|---|
| `Main Camera` | Камера 3D-фона меню (FOV 46, слушает `MainMenuAtmosphere` — орбита + параллакс мыши) |
| `Moon Light`, `Point Light (1)`, `Directional Light` | Атмосферное освещение сцены меню |
| `--Atmosphere` | `MainMenuAtmosphere` — кинематографичное покачивание камеры |
| `--Audio` | `ProceduralAudio` — процедурная эмбиент-музыка меню + `MenuMusicPlayer` (музыка после интро) |
| `MainMenuCanvas` / `MenuPanel` | UI-канвас (скрипт `MainMenuUIController`) |
| `MenuButton_ИГРАТЬ / ВЫБОР УРОВНЯ / НАСТРОЙКИ / ВЫХОД` | Кнопки главного меню (компонент `MenuButton`) |
| `LevelSelectModal`, `LevelCard1–4`, `LockIcon`, `LevelCloseButton` | Модалка выбора уровня, 4 карточки, замки закрытых уровней |
| `SettingsModal`, `Quality_HIGH/MEDIUM/LOW`, `VolumeSlider`, `SensitivitySlider` | Модалка настроек |
| `Notification`, `Subtitle`, `Title`, `HoverGlow`, `Divider` | Служебные UI-элементы |
| `Dust`, `Cube.076/080` и др. | Декорации 3D-фона |

**Поток:** при запуске `IntroCutscenePlayer` проигрывает `Resources/Video/FirstCatScene.mp4` на полноэкранном оверлей-канвасе (sortingOrder 1000, пропуск любой клавишей/кликом). Статический флаг `IntroCutscenePlayer.IntroActive` задерживает запуск `MenuMusicPlayer`. После фейда появляется меню (плавный fade + каскадное появление кнопок). Выбор уровня проверяет `MainMenuSettings.UnlockedLevel`; запуск — `SceneManager.LoadScene("Level_N")` с задержкой `loadDelay = 1.6 c` и проверкой `Application.CanStreamedLevelBeLoaded`. Курсор всегда разблокирован (`Cursor.lockState = None` в `OnEnable`/`Start`).

### 3.3. Level_1.unity — «Склеп Забвения»

**Ключевые объекты (по инвентаризации сцены):**

| Группа | Объекты | Роль |
|---|---|---|
| Игрок | `Player`, `Body`, `Main Camera` | CharacterController + PlayerController + PlayerHealth + ThirdPersonCamera, факел, пыль |
| Чекпоинты | `Checkpoint1, 4, 6, 8, 10, 12` | Точки возрождения по маршруту (в т.ч. до/после пропасти и низкого прохода) |
| Ловушки | `Pendulum`, `PendulumBlade`, `PendulumPivot`, `RuneTrap` (×8), `FallingStakes`, `Stake`, `RuneGlow` | 5 случайных ловушек из 6 типов + мост из обрушивающихся досок `BridgePlank0–5` |
| Дверь/паззл | `Door 1`, `GateFrame_*`, `GateStone_*`, `FourSealsMechanism`, `FourSealsMinigame` | Мини-игра «Четыре печати» (см. 5.4) |
| Артефакт | `ArtifactCore`, `ArtifactLight`, `ArtifactPivot`, `ArtifactShards`, `BurstRing`, `Ring0–4_Inner`, `RingPivot0/1` | Вращающийся артефакт финального зала |
| Паззл-система | `PuzzleSystem`, `PuzzleCamera`, `PuzzleDirectionalLight`, `PuzzleTorchLight`, `PuzzleWall`, `RuneCircle`, `Rune_0–7` | Камера/свет/стена скрытой сцены мини-игры |
| Монстр/NPC | `Guardian` | Хранитель с `GuardianDialogue` (диалог из 11 узлов) |
| UI | `Canvas`, `ClueUI`, `Clue1_SymbolTable`, `Hint`, `EscHint`, `Hub`, `CheckButton`, `CloseButton`… | HUD и UI мини-игры |
| Окружение | `tunnel`, `CaveCrystals`, `CaveDust`, `CavernPillars`, `Formations_`, `Mushrooms_`, `Rocks_`, `Ruins_`, `TorchBowls_*`, `ColdLight`, `Dim Light` | Процедурная пещера: 3 туннеля-сплайна, декор, факелы с мерцанием |
| Аудио | `Audio` | `CaveAudioManager` — эмбиент + музыка пещеры |

**Маршрут:** коридор → развилка (петля слева; правый рукав — большой грот) → низкий проход (высота 1.5, заставляет приседать) → подъём → мост через **пропасть** (участок u 8–9, пол отсутствует) → финальный зал: алтарь + артефакт + Хранитель.

**Условие перехода:** игрок подходит к артефакту → `GuardianDialogue` поднимает Хранителя, открывает ветвящийся диалог (`DialogueUI`), после которого `ArtifactTransition.SendToNextLevel()` разблокирует и загружает **Level_2**.

### 3.4. Level_2.unity — «Залы Пепла»

| Группа | Объекты | Роль |
|---|---|---|
| Игрок | `Player`, `Body`, `Main Camera` | как в Level_1 |
| Ловушки | `CrushingWallTrap (1)`, `Wall_Left`, `Wall_Right` | Стены-прессы (см. 5.3) |
| Паззл | `FourSealsMechanism`, `FourSealsMinigame`, `PuzzleSystem`, `Ring1_Outer–Ring4_Inner`, `Rune_0–7`, `SelectionMarker/Strip`, `CheckButton` | Полная мини-игра «Четыре печати» |
| UI | `Canvas`, `ClueUI`, `Clue1_SymbolTable`, `Hint`, `EscHint`… | HUD + подсказки паззла |
| Окружение | `rock3` (множество), `Cube.001/007`, `Cylinder_025`, `tripo_node_7b22d8f1 (1)`, `CaveDust`, `Dim Light` | Геометрия уровня, статичное освещение |

Чекпоинтов и монстров на уровне **нет**. **Условие перехода:** дверь `Door 1` с компонентом `Door1Interaction` — по **E** открывается мини-игра колец; после верной комбинации (Sun, Mountain, Star, Moon — или `correctRunes` конкретной двери) дверь открывается, проигрывается катсцена (если назначен `cutsceneVideoClip`) и загружается **Level_3**; уровень 3 разблокируется в меню (`PlayerPrefs`).

### 3.5. Level_3.unity — «Корни Бездны» (финал)

| Группа | Объекты | Роль |
|---|---|---|
| Игрок | `Player`, `Body`, `Main Camera` | как выше |
| Катсцена | `CutsceneCam`, `CutsceneTrigger` | Триггер запуска `IncubatorRoarCutscene` (интро-видео → рев монстра → тряска → падение камней) |
| Финал | `ArtifactCore` (×6: основной + 5 копий-декораций) | Мини-игра `ArtifactOverloadMinigame` — «перегрузка» кликами |
| Паззл | Полный набор FourSeals (как в Level_2) | Дверь с мини-игрой |
| Окружение | `Cone.003/004`, `Cylinder.002/005`, `CaveDust`, `Dim Light` | Декорации |

**Условие завершения игры:** `CutsceneTrigger` → катсцена → `ArtifactOverloadMinigame.BeginSequence()`: игрок кликает ЛКМ, заполняя шкалу (спад `drainPerSecond`), при 100 % — взрыв (тряска, вспышка), финальные видео (`endingVideoClip`, `secondEndingVideoClip`, пропуск Space) → **`SceneManager.LoadScene("MainMenu")`**.

---

## 4. Арххитектура кода и описание всех C#-скриптов

Всего 61 скрипт. Группировка по системам:

| Система | Папки | Кол-во |
|---|---|---|
| Игрок и камера | `Scripts/Gameplay` (частично) | 3 |
| Здоровье / чекпоинты / переходы | `Scripts/Gameplay` (частично) | 5 |
| Враги и ИИ | `Scripts/Enemies`, `Scripts/NPC` | 2 |
| Ловушки и препятствия | `Scripts/Level1/Traps`, `FallingFloor.cs` | 11 |
| Интерактив, диалоги и мини-игры | `Scripts/Level1/Dialogue`, `Scripts/Gameplay` (частично), `Levels/FourSeals/FourSeals/Scripts` | 17 |
| UI, HUD и меню | `Scripts/MainMenu`, `PlayerHUD.cs`, FourSeals-UI | 12 |
| Аудио и катсцены | `MenuMusicPlayer`, `CaveAudioManager`, `ProceduralAudio`, `SealAudio`, видео-скрипты | (пересекаются) |
| Editor-генераторы | `Assets/Editor`, `Scripts/MainMenu/Editor`, `Scripts/Level1/Editor`, `Levels/FourSeals/FourSeals/Editor` | 11 |

---

### 4.1. Игрок и камера

#### 4.1.1. `Assets/Scripts/Gameplay/PlayerController.cs` (569 строк)

**Назначение.** Основное управление игроком от третьего лица на `CharacterController` (`[RequireComponent]`): ходьба/бег/присед, прыжок, лазание по стенам (лианам), подсказка у стен, интеграция с аниматором и звуками.

**Статика:** `public static bool InputLocked` — глобальный флаг блокировки ввода (используется диалогами, мини-играми, HUD). Переживает выгрузку сцены, поэтому принудительно сбрасывается в `Awake`.

**Настраиваемые поля (Инспектор):**

| Поле | Значение по умолчанию | Что настраивает |
|---|---|---|
| `walkSpeed` / `runSpeed` / `crouchSpeed` | 3.2 / 6.4 / 1.7 | Скорости ходьбы/бега/приседа |
| `standHeight` / `crouchHeight` | 1.8 / 1.0 | Высота капсулы стоя/сидя |
| `crouchHoldKey` / `crouchToggleKey` | LeftControl / C | Присед на удержание / переключателем |
| `gravity` / `jumpSpeed` / `turnSpeed` | 22 / 7.6 / 12 | Гравитация, сила прыжка, скорость доворота |
| `visual` | — | Визуальная модель (скрипт двигает только капсулу) |
| `grabKey` / `wallCheckDistance` | E / 0.7 | Захват стены |
| `climbUpSpeed` / `climbSideSpeed` / `climbCooldown` | 2.2 / 1.8 / 0.4 | Скорости лазания |
| `climbableLayer` | слой `Climbable` | Маска лазаемых объектов |
| `climbHintMessage` / `hintCheckDistance` | «Нажмите [E], чтобы лезть по лианам» / 2.2 | Подсказка у стены |
| `customHintText` (Text) | — | Опциональная готовая метка UI (иначе создаётся процедурно) |
| `animator` (SerializeField) | — | Аниматор персонажа |
| `jumpClip` / `runClip` | — | Звуки прыжка и шагов бега |

**Свойства:** `IsCrouching`, `IsRunning`, `IsClimbing`, `Speed01` (0..1 для аниматора/камеры).

**Ключевые методы:**

- `Awake` — сброс `InputLocked`; **страховки новой сцены**: `Time.timeScale == 0 → 1`; `Cursor.lockState = Locked; Cursor.visible = false`; создание двух `AudioSource` (разовые прыжки + loop шагов, pitch 0.85 ходьба / 1.15 бег).
- `Update` → `UpdateLocomotion` / `UpdateClimbing` + `UpdateClimbHint` + `UpdateAnimator` (параметры `Speed`, `IsGrounded`, `IsCrouching`, `IsClimbing`, `IsMovingOnWall`, триггер `Jump`).
- `UpdateLocomotion` — присед с плавным изменением высоты капсулы (`Mathf.MoveTowards` + правка `center`); авто-вставание только при `CanStandUp()`; движение относительно `Camera.main`; прыжок с земли (Space); из приседа — сперва попытка встать.
- `GrabWall` — **телепорт к стене с временным отключением CharacterController**: `controller.enabled = false → transform.position = target → controller.enabled = true`, разворот лицом к стене.
- `UpdateClimbing` — W/S вверх/вниз, A/D вбок, прижатие к стене, Space — оттолкнуться, достижение верха — mantle-рывок.
- `CanStandUp()` — `Physics.OverlapCapsuleNonAlloc` от макушки (игнор триггеров и своих коллайдеров) — проверка низкого потолка.
- `NoticeBlockedStand()` — уведомление `PlayerHealth.Current.Notice("Здесь не встать…")` не чаще 1.5 c.
- `EnsureHintUi()` — процедурный Overlay Canvas с fade-подсказкой.
- `ResetMotion()` — публичный сброс состояний; вызывается из `PlayerHealth.Die` при возврате на чекпоинт.

#### 4.1.2. `Assets/Scripts/Gameplay/ThirdPersonCamera.cs` (205 строк)

**Назначение.** Камера из-за правого плеча: следование, вращение мышью, SphereCast-коллизии, Sprint-FOV, Head Bob, наклон при стрейфе.

| Поле | Дефолт | Описание |
|---|---|---|
| `target` | по тегу Player | Цель следования |
| `baseSensitivity` | 1.6 | Чувствительность мыши (умножается на `MainMenuSettings.MouseSensitivity`) |
| `minPitch` / `maxPitch` | −35 / 55 | Ограничение наклона |
| `distance` | 3.6 | Дистанция за спиной |
| `shoulderOffset` | (0.55, 1.6, 0) | Смещение точки взгляда (правое плечо) |
| `crouchHeightOffset` | 1.05 | Высота пивота в приседе |
| `collisionRadius` | 0.25 | Радиус SphereCast |
| `baseFov` / `sprintFovAdd` | 62 / 11 | FOV и его расширение при беге |
| Head Bob | freq 1.8, amp 0.045, sprint-множители ×1.7 / ×2.2 | Покачивание при ходьбе |
| `tiltAngle` / `tiltLerpSpeed` | 2 / 7 | Наклон камеры при стрейфе |

**Логика.** `Start`: `Cursor.lockState = Locked; Cursor.visible = false`. `LateUpdate`: при `PlayerController.InputLocked` — **`Cursor.lockState = None; Cursor.visible = true`** и отключение вращения; иначе поворот мышью. Позиция — `SphereCastAll` от пивота (игнор коллайдеров игрока): быстрое прижатие к стене (rate 14), медленный возврат (rate 3). `UpdateFeel` — Sprint FOV, Tilt по `Input.GetAxisRaw("Horizontal")`, Head Bob (только на земле, не в приседе/на стене).

#### 4.1.3. `Assets/Editor/SetupPlayerAnimator.cs` (Editor, 11.9 КБ)

**Назначение.** Генерирует `Assets/PlayerModel/PlayerAnimator.controller` из 9 FBX. **MenuItem:** `Tools/Setup Player Animator`.

- Включает Loop Time для циклических клипов (Idle, Walk, Run, CrouchIdle, CrouchWalk, HangingIdle, Climbing); Jump и Idle To Braced Hang — однократные.
- Параметры: `Speed` (float), `IsGrounded`, `IsCrouching`, `IsClimbing`, `IsMovingOnWall` (bool), `Jump` (trigger).
- 9 состояний и переходы: переход на лазание — первым приоритетом; Walk/Run/Idle по порогам `Speed` (>0.7 / >0.05 / <0.05); Jump → Idle по `IsGrounded` со страховкой exitTime 0.85; BracedHang → HangingIdle с HasExitTime=1.

---

### 4.2. Здоровье, чекпоинты, переходы между уровнями

#### 4.2.1. `Assets/Scripts/Gameplay/PlayerHealth.cs` (100 строк)

**Назначение.** Здоровье, смерть/возврат на чекпоинт, IMGUI-уведомления. `[RequireComponent(typeof(CharacterController))]`. Синглтон `PlayerHealth.Current` — через него все ловушки и ИИ наносят урон.

| Поле | Дефолт | Описание |
|---|---|---|
| `maxHealth` | 100 | Максимум HP |
| `hitCooldown` | 0.6 | Неуязвимость после удара |
| `fallLimitY` | −12 | Порог падения в пропасть → `Die("Вы сорвались в пропасть")` |
| `static HudHidden` | — | Скрывает старую OnGUI-полоску (её заменяет PlayerHUD) |

**Методы.** `SetCheckpoint(position, yaw)` — из `Checkpoint`. `TakeDamage(amount, reason)` — с проверкой `hitCooldown`; `Health ≤ 0 → Die`. `Die(reason)` — **телепорт к чекпоинту с отключением CharacterController** (`controller.enabled = false → SetPositionAndRotation → enabled = true`), затем `PlayerController.ResetMotion()`, восстановление HP, красная вспышка, Notice с причиной. `OnGUI` — «Здоровье: X / Y» (если не `HudHidden`), вспышка урона, центрированное уведомление `Notice` (2 c).

#### 4.2.2. `Assets/Scripts/Gameplay/Checkpoint.cs` (20 строк)

**Назначение.** Одноразовый чекпоинт: `zoneSize = (4, 3, 4)`; в `Update` через `LevelZones.InBox` проверяет попадание игрока; при первом входе `activated = true` и `PlayerHealth.Current.SetCheckpoint(...)`.

#### 4.2.3. `Assets/Scripts/Gameplay/LevelZones.cs` (14 строк)

**Назначение.** Статический хелпер `LevelZones.InBox(frame, point, size)` — попадание точки в прямоугольную зону рамки (Transform). Используется Checkpoint, SpikeFloor, GasVent, CollapsingPlank, FallingStakes.

#### 4.2.4. `Assets/Scripts/Gameplay/LevelDoor.cs` (193 строки)

**Назначение.** Дверь перехода на следующий уровень: триггер → золотая плашка-подсказка → **E** → загрузка сцены.

| SerializeField | Дефолт | Описание |
|---|---|---|
| `nextSceneName` | "Level_2" | Имя следующей сцены |
| `nextSceneIndex` | −1 | Индекс (−1 = использовать имя) |
| `hintText` | «Нажмите [E], чтобы войти» | Текст подсказки |
| `unlockLevelInMenu` | true | Обновить `Progress.UnlockedLevel` |
| `unlockedLevelNumber` | 2 | Номер разблокируемого уровня |

**Логика.** `OnTriggerEnter/Exit` — детект игрока по `PlayerHealth`; процедурная плашка UI (класс `DoorHintUI` + корутина fade на unscaled time, `DoorHintRunner` с `HideFlags.HideAndDontSave`). `Update`: `playerInside && !InputLocked && KeyDown(E)` → `LoadNextLevel()`: проверка сцены в билде (`CanStreamedLevelBeLoaded`), при отсутствии — Notice «Дверь заперта…»; запись прогресса в PlayerPrefs; `SceneManager.LoadScene`.

#### 4.2.5. `Assets/Scripts/Gameplay/VideoZoneTrigger.cs` (211 строк)

**Назначение.** Триггер-зона: при входе игрока **полностью отключает** его компоненты, проигрывает до двух видео и загружает следующую сцену. `[RequireComponent(typeof(BoxCollider))]` (коллайдер автоматически `isTrigger`).

| Поле | Описание |
|---|---|
| `firstVideoClip` / `secondVideoClip` | Видео (null = пропуск) |
| `nextSceneName` = "Level_2" | Следующая сцена |
| `allowSkipWithSpace` = true | Пропуск видео Space |

**Критичная логика `OnTriggerEnter` (однократно):** `cc.enabled = false` (CharacterController!), затем **отключение как компонентов** `PlayerController`, `ThirdPersonCamera`, `PlayerHealth` (`mb.enabled = false` — не через InputLocked!). Корутина: `AudioListener.pause = true` (глушит мир); Overlay Canvas (sortingOrder 1000) + `RawImage`; `VideoPlayer` (RenderTexture, `audioOutputMode = AudioSource`, отдельный `AudioSource` с `ignoreListenerPause = true` — звук видео играет); ожидание `loopPointReached` или Space; освобождение RenderTexture; `SceneManager.LoadScene`.

---

### 4.3. Враги и ИИ

#### 4.3.1. `Assets/Scripts/Enemies/MiniMonsterAI.cs` (282 строки)

**Назначение.** ИИ мини-монстра: **Idle → Chase → Attack → Return**. Движение через `NavMeshAgent` (если NavMesh есть) или вручную через `CharacterController`/трансформ с гравитацией (`MovementMode { Auto, NavMesh, ManualTransform }`; в Auto — `NavMesh.SamplePosition` в Start).

**Состояния:**

| Состояние | Условие перехода | Поведение |
|---|---|---|
| **Idle** | `distToPlayer ≤ aggroRadius` **и** игрок не дальше `chaseMaxDistance` от спавна | Стоит; анимация `Speed = idleAnimSpeed` |
| **Chase** | игрок/монстр дальше `chaseMaxDistance` от спавна → Return; `dist ≤ attackRange` → Attack | Бег к игроку (`runSpeed`) |
| **Attack** | `Time.time ≥ nextAttackTime` → `TriggerAttack`; игрок ушёл → Chase/Return | Стоит, доворачивается к игроку |
| **Return** | игрок снова в радиусе → Chase; достиг спавна (0.5 м) → Idle | Шаг к `spawnPoint` (`walkSpeed`) |

**Настраиваемые поля:**

| Поле | Дефолт | Описание |
|---|---|---|
| `aggroRadius` | **10** | Радиус обнаружения (жёлтая сфера в Gizmos) |
| `chaseMaxDistance` | **18** | Макс. удаление погони от точки спавна |
| `attackRange` | **1.8** | Дальность атаки (красная сфера в Gizmos) |
| `attackDamage` | 15 | Урон |
| `attackCooldown` | 1.5 | Пауза между атаками |
| `damageDelay` | 0.45 | Отложенный урон (замах — игрок успевает отойти) |
| `walkSpeed` / `runSpeed` / `turnSpeed` / `gravity` | 2 / 5 / 8 / 20 | Движение |
| `idleAnimSpeed` / `walkAnimSpeed` / `runAnimSpeed` | 0 / 1.5 / 3.5 | Параметр Animator `Speed` |
| `idleGurgleClip` / `aggroRoarClip` | — | Озвучка (см. ниже) |

**Атака.** `TriggerAttack` — `nextAttackTime`, `pendingDamage = damageDelay`, `animator.SetTrigger("Attack")`. Урон отложенный: когда `pendingDamage ≤ 0` и игрок всё ещё в `attackRange` → `PlayerHealth.Current.TakeDamage(attackDamage, "Мини-монстр")`.

**Озвучка.** Один зацикленный **3D** `AudioSource` (`spatialBlend = 1`, `maxDistance = 18`, loop); клип переключается по состоянию агрессии в `UpdateMonsterAudio(bool aggro)`: `idleGurgleClip` (бульканье в покое) ↔ `aggroRoarClip` (рёв в погоне/атаке).

#### 4.3.2. `Assets/Scripts/NPC/CutsceneNPC.cs` (75 строк)

**Назначение.** Кат-сценный NPC: автоматический Idle; `PlayRoar()` / `PlayRoar(delay)` — триггер аниматора `Roar` (сразу или корутиной), `CancelRoar()`; опции `roarOnStart` + `roarDelay` — рёв при старте сцены. Работает только с `Animator`.

---

### 4.4. Ловушки и препятствия

Все ловушки наносят урон через `PlayerHealth.Current.TakeDamage(урон, причина)`.

#### 4.4.1. `Assets/Scripts/Level1/Traps/CrushingWallTrap.cs` (193 строки) — стены-прессы

**Назначение.** Две каменные плиты медленно расходятся и резко захлопываются. В Level_2 — объекты `Wall_Left` / `Wall_Right` (префаб `CrushingWallTrap.prefab`).

| Поле | Дефолт | Описание |
|---|---|---|
| `leftWall` / `rightWall` | — | Плиты |
| `openX` / `closedX` | 2.2 / 0.35 | Позиции X открытой/закрытой плиты |
| `wallThickness/Depth/Height` | 0.6 / 3 / 3 | Геометрия плит |
| `startDelay` | 0 | Разный у соседей → «волны» прессов |
| `openDuration` / `openDelay` | 2.5 / 1 | Медленное открытие + пауза |
| `closeDuration` / `closedDelay` | **0.25** / 0.8 | Резкое захлопывание |
| `crushDamage` | **100** | Мгновенная смерть при сжатии |
| `onPlayerCrushed` (UnityEvent) | — | Один раз за цикл сжатия |

**Логика.** Фазы StartDelay → Opening → OpenPause → Closing → ClosedPause → цикл. `EffectiveClosedX = Max(closedX, wallThickness/2 + 0.02)` — плиты не пересекаются. `CheckCrush` — **`Physics.ComputePenetration`** коллайдера плиты и игрока (урон только при реальном пересечении, `crushedThisCycle` — раз за цикл). Каждой плите — kinematic Rigidbody + BoxCollider.

#### 4.4.2. `Assets/Scripts/Level1/Traps/PendulumTrap.cs` (128 строк) и `Pendulum.cs` (38 строк)

**PendulumTrap** — автономный маятник: сам находит точку подвеса (верхняя грань коллайдера + `pivotLift`), качается `RotateAround` вокруг оси `swingAxisLocal = forward` на `amplitude = 45°` со `speed = 1.4` и `phaseOffset` (рассинхрон соседей). Урон 45 через `Physics.ComputePenetration` с `hitCooldown = 0.8`; `onPlayerHit` UnityEvent на каждое задевание. Сброс позы каждый кадр — маятник нельзя «увести» столкновениями.

**Pendulum** — упрощённая версия с раздельными `pivot`/`blade` (`amplitude 40°`, `bladeRadius 0.7`, урон 45): нижняя точка лезвия на уровне головы — **можно увернуться приседом**.

#### 4.4.3. Остальные ловушки (сводная таблица)

| Скрипт | Механика | Урон | Ключевые параметры (дефолты) |
|---|---|---|---|
| `SpikeFloor.cs` | Шипы из пола циклами, дрожание перед подъёмом, случайный offset старта (рассинхрон) | 25 | `period 2.6`, `upTime 1.1`, `riseHeight 0.75`, `zoneSize (4,2,4)` |
| `SlidingWalls.cs` | Плиты сходятся/расходятся синусоидой в коридоре | 40 | `period 3.2`, `openCenter 1.7`, `closedCenter 0.9`, `corridorHalfWidth 2` |
| `RuneTrap.cs` | Светящаяся руна на полу: зарядка-предупреждение → взрыв-кольцо; свечение через `MaterialPropertyBlock _EmissionColor` | 30 | `activateRadius 3`, `burstRadius 2.2`, `chargeTime 1.4`, `cooldown 3` |
| `FallingStakes.cs` | Колья из потолка: предупреждение 0.9 c → падение → подъём | 35 | `zoneSize (4,3,4)`, `fallDistance 4`, `stakeRadius 0.5` |
| `CeilingSpikes.cs` | Шипы падают физикой при подходе, поражение у падения, затухание масштабом | 10 | `triggerRadius 3`, `hitRadius 1.2` |
| `GasVent.cs` | Ядовитый газ циклами (пар-предупреждение → активная фаза), урон тиками | 7/тик | `period 7`, `activeFrom 3`, `warnFrom 2`, `tickInterval 0.6`, `zoneSize (8,4,5)` |
| `CollapsingPlank.cs` | Доска моста: тряска 0.8 c → падение (solid off) → восстановление | — (падение) | `fallDistance 9`, `restoreDelay 6`, `restoreTime 1.6` |
| `Assets/Scripts/FallingFloor.cs` | Падающий пол: дрожание → физическое падение плиты → респавн (или Destroy); двойная проверка (OnTrigger + OverlapBox); `respawn` — возврат, но **не пока игрок стоит над местом появления** | — (падение) | `fallDelay 0.3`, `respawnDelay 5`, `gravityMultiplier 1` |

---

### 4.5. Интерактивные объекты, диалоги и мини-игры

#### 4.5.1. Диалоговая система Level 1 (`Assets/Scripts/Level1/Dialogue/`)

**`GuardianDialogue.cs` (149 строк).** Хранитель подземелья: поднимается из камня при подходе к артефакту и запускает ветвящийся диалог. Поля: `guardianRoot`, `artifact` (центр триггера), `eyeRenderer` (свечение глаз через `_EmissionColor`), `triggerRadius = 6`, `riseDepth = 4`, `riseTime = 2.5`, `onDialogueFinished` (UnityEvent). Состояния `Waiting → Rising → Talking → Done`. Дерево `BuildScript()` — 11 узлов: 3 выбора в корне («Что значит — достойному?» / «Я пришёл забрать его.» / «Кто ты, чтобы судить меня?»), у каждого 2 варианта продолжения, все ветви сходятся в финальный узел. После диалога — `ArtifactTransition.SendToNextLevel()`.

**`DialogueUI.cs` (314 строк).** Универсальное тёмное диалоговое окно (синглтон `Ensure()`), UI строится в рантайме: панель 1200×400 с золотым Outline, печать текста «по буквам» (`TypeSpeed = 42` симв/с на **unscaled** времени), выбор реплик клавишами 1–3 или кликом, `clickGuard` от двойного срабатывания. **`Open()` ставит `PlayerController.InputLocked = true`; `Close()` — `false`.**

**`ArtifactTransition.cs` (34 строки).** Статический переход: разблокирует Level_2 (`PlayerPrefs`), `CanStreamedLevelBeLoaded` → Notice + `SceneManager.LoadScene("Level_2")`, иначе Notice с предупреждением.

**`Assets/Scripts/Level1/ArtifactSpin.cs` (12 строк).** Вращение рунного кольца артефакта: `speed = 30 °/с` вокруг локальной Y.

#### 4.5.2. Мини-игра «Четыре печати» (`Assets/Levels/FourSeals/FourSeals/Scripts/`, namespace `FourSeals`, 14 скриптов)

| Скрипт | Назначение |
|---|---|
| `RuneId.cs` | Enum 8 рун (Sun, Moon, Star, Mountain, River, Eye, Tree, Gate; числа зафиксированы — сериализуются) + русские названия `RuneNames.Ru()` |
| `RuneLibrary.cs` | ScriptableObject «FourSeals/Rune Library»: `Sprite[] sprites` (индекс = `(int)RuneId`) |
| `PuzzleConfig.cs` | ScriptableObject «FourSeals/Puzzle Config»: `solution {Sun, Mountain, Star, Moon}` (внешнее→внутреннее) + раскладки 4 колец (`RingLayout { runes[8], startStep }`); `Validate(out error)` |
| `RingMeshBuilder.cs` | Процедурный Mesh кольца-«бублика» (96 сегментов, лицевая/задняя стороны + стенки) |
| `RuneRing.cs` | Одно кольцо: вращение вокруг Z, слот *i* на угле `90 + 45·i°`, под маркером слот `(−step) mod 8`; snap-корутина 0.18 c к ближайшим 45°, событие `Snapped`, подсветка, золотая активация руны-победителя (×1.25 масштаб) |
| `RingDragController.cs` | Перетаскивание мышью: луч из камеры → `Plane(mechanismRoot.forward, position)` → локальная точка; кольцо по радиусу (`radiusTolerance 0.025`, `minDragRadius 0.15`); ЛКМ захват, вращение через `Mathf.DeltaAngle`, отпускание → snap. Блокируется при `ClueUI.IsAnyOpen` |
| `PuzzleManager.cs` | Состояние паззла: идемпотентный `EnsureInitialized()` (вызывается и из Door1Interaction — страховка от невыполнившегося Awake); `OnCheckPressed()` — сравнение `SelectedRune` колец с решением; `SuccessRoutine` (звук, золотая подсветка, «утапливание» на `sinkDistance 0.12`, событие `Solved`) / `FailRoutine` (звук, текст «Печати молчат…», тряска 0.5 c) |
| `PuzzleUI.cs` | Кнопка «ПРОВЕРИТЬ» + подпись; после победы — «Печати пробудились. Путь открыт.» |
| `ClueUI.cs` | Полноэкранная панель подсказки (синглтон): текст + иконки рун, ESC/кнопка закрытия; статика `IsAnyOpen`, `LastEscapeHandledFrame` (защита от «съедания» одного ESC двумя UI) |
| `ClueInteractable.cs` | Предмет-подсказка: hover-подсветка материала, клик → `ClueUI.Show(title, body, illustrations, library)` |
| `SealInput.cs` | Статическая обёртка ввода (мышь/ESC/pointer-over-UI), совместима и с Legacy Input, и с New Input System (`#if ENABLE_INPUT_SYSTEM`) |
| `SealAudio.cs` | Процедурные звуки: Success — аккорд 220/277/330 Гц (1.4 c); Fail — меандр 90 Гц (0.4 c). Генерация 44100 Гц моно |
| `DoorController.cs` | Упрощённая дверь сцены-прототипа: подписка на `PuzzleManager.Solved`, уезжает вверх на `openOffset (0, 4.8, 0)` за `duration 2.5` + `onOpened` UnityEvent |
| `Door1Interaction.cs` | **Полная интерактивная дверь для уровней** — подробно в 5.4 |

#### 4.5.3. `Assets/Scripts/Gameplay/IncubatorRoarCutscene.cs` (342 строки)

**Назначение.** Финальная катсцена: интро-видео → отключение игрока → смена камеры → анимация рева монстра → тряска + VFX + падение камней → запуск финальной мини-игры.

| Поле | Дефолт | Описание |
|---|---|---|
| `monsterAnimator` | — | Аниматор монстра (триггер `roarTriggerName = "Roar"`) |
| `cutsceneCamera` / `cameraTarget` / `playerCamera` | — | Камеры катсцены/игрока |
| `playerController` (MonoBehaviour) | — | Компонент, отключаемый на время |
| `roarClip` | — | Звук рева |
| `incubatorVfx` (ParticleSystem[]) | — | Эффекты инкубатора |
| `fallingRocks` (Rigidbody[]) / `rockPushForce` | — / 2 | Обрушение камней (`isKinematic=false` + Impulse вниз) |
| `startDelay` / `roarShakeDelay` / `shakeDuration` / `shakeIntensity` | 0.5 / 0.6 / 2.5 / 0.25 | Тайминги |
| `totalCutsceneDuration` / `cameraDollyAmount` / `cameraSmoothSpeed` | 5 / 1.2 / 4 | Общая длительность, наезд камеры |
| `introVideoClip` / `allowSkipWithKey` / `skipKey` | — / true / Space | Интро-видео |
| `finalMinigame` (ArtifactOverloadMinigame) | — | Что запускается после |
| `playOnTriggerEnter` | true | Автозапуск по триггеру (тег Player) |

**Ключевые манипуляции:** `playerController.enabled = false`; `playerCamera.SetActive(false)` / `cutsceneCamera.SetActive(true)`; **`Time.timeScale = 1f` принудительно** (страховка от утёкшей паузы); `AudioListener.pause = true` + видео с `audioOutputMode = Direct`. По завершении управление игроку **не возвращается** — вызывается `finalMinigame.BeginSequence()`.

#### 4.5.4. `Assets/Scripts/Gameplay/ArtifactOverloadMinigame.cs` (684 строки)

**Назначение.** Финальная 2D мини-игра «Перегрузка артефакта»: клики ЛКМ заполняют шкалу (со спадом), при 100 % — взрыв, финальные видео, выход в меню. Весь UI (вьюха, кристалл со процедурным спрайтом 256×256, шкала, подсказки) строится в рантайме.

| Поле | Дефолт | Описание |
|---|---|---|
| `preMinigameClip` / `clickClip` / `explosionClip` | — | Аудио |
| `delayAfterCutscene` | 2.0 | Пауза после катсцены |
| `fillPerClick` / `drainPerSecond` | 0.085 / 0.22 | Баланс: прирост за клик / спад |
| `postExplosionDelay` | 2.5 | Пауза после взрыва |
| `endingVideoClip` / `secondEndingVideoClip` | — | Финальные видео (null = пропуск) |
| `allowSkipEndingWithSpace` / `delayAfterVideo` | true / 0.5 | Пропуск / пауза |
| `mainMenuSceneName` | "MainMenu" | Куда возвращаемся |

**Логика.** `BeginSequence()` → `RunSequence`: ожидание → прелоуд-аудио → `BuildUI()` + `UnlockCursor()` (**`Cursor.lockState = None; visible = true`**) → цикл кликов/спада → при 100 %: `ShakeScreen(0.7)` + `FlashAndFade` (белая вспышка → чёрный экран) + `explosionClip` → `PlayEndingVideos` (RenderTexture 1920×1080, `audioOutputMode = Direct`, letterbox, ожидание `loopPointReached`, пропуск Space) → `SceneManager.LoadScene("MainMenu")`. Управление игрока остаётся заблокированным (InputLocked от катсцены).

---

### 4.6. UI, меню, HUD

#### 4.6.1. `Assets/Scripts/MainMenu/MainMenuUIController.cs` (13.1 КБ)

**Назначение.** Центральный контроллер UI меню + статические `MainMenuSettings` (PlayerPrefs) и `ProceduralUIArt` (процедурные спрайты Rounded/Fade/Lock).

**`MainMenuSettings` (PlayerPrefs):**

| Ключ | Тип | Дефолт | Смысл |
|---|---|---|---|
| `Settings.Volume` | float | 0.7 | Громкость (`AudioListener.volume`) |
| `Settings.MouseSensitivity` | float | 1 | Чувствительность (используется ThirdPersonCamera и MainMenuAtmosphere) |
| `Settings.Quality` | int | 1 | 0=Low / 1=Medium / 2=High (`QualitySettings.SetQualityLevel`) |
| `Progress.UnlockedLevel` | int | 1 | Прогресс уровней |

**Поля:** `menuGroup`, 4 `mainButtons`, `levelModal` + 4 `levelCards` + `levelStatusTexts` + `levelLockIcons`, `settingsModal` + `volumeSlider`/`sensitivitySlider` + 3 `qualityButtons`, `notificationGroup/notificationText`, `levelSceneFormat = "Level_{0}"`, `loadDelay = 1.6`.

**Логика.** Курсор разблокирован в `OnEnable`/`Start`. Кнопки: ИГРАТЬ → `StartLevel(1)`; ВЫБОР УРОВНЯ → модалка с проверкой `UnlockedLevel`; НАСТРОЙКИ → модалка; ВЫХОД → `Application.Quit()`. Загрузка: Notice «Загрузка Уровня N...» → ожидание `loadDelay` → `SceneManager.LoadScene`. Esc закрывает активную модалку; закрытие — `PlayerPrefs.Save()`. Интро-анимации: фейд меню 0.8 c, каскад кнопок `PlayIntro(0.25 + i*0.12)`.

#### 4.6.2. `Assets/Scripts/MainMenu/MenuButton.cs` (3.8 КБ)

Стилизованная кнопка Dark Fantasy: `[RequireComponent(typeof(Button))]`, `IPointerEnter/Exit/ClickHandler`. Поля: `visual`, `background`, `hoverGlow`, `accent`, `label`, палитра (пергамент #EAE2D3 / золото #E5C585 / багровый #6E262B), `glowAlpha 0.85`, `hoverShift 7`, `hoverSpeed 8`, `selected` (для кнопок качества). Ховер → `ProceduralAudio.PlayHover()`, клик → `PlayClick()`. Плавный лерп всех цветов/сдвига в `Update`.

#### 4.6.3. `Assets/Scripts/PlayerHUD.cs` (505 строк)

**Назначение.** Внутриигровой HUD: полоска здоровья + модальный «Справочник управления» (**H** или кнопка в углу) с паузой игры. UI процедурный, стиль меню (Charcoal/Gold/Parchment/Crimson), `SafeArea`-адаптация.

**Критичная логика паузы:**

- `Start`: **`if (Time.timeScale == 0) Time.timeScale = 1`** (страховка); `PlayerHealth.HudHidden = true` (прячет старую OnGUI-полоску).
- `SetHelpOpen(true)`: **`Time.timeScale = 0`**, `PlayerController.InputLocked = true`, `Cursor.lockState = None; visible = true`; запоминает `savedInputLocked` (чужой лок ввода — например, открытый диалог).
- `RestoreGameplay`: `Time.timeScale = 1`, `InputLocked = savedInputLocked`, курсор восстанавливается по `savedInputLocked`.
- `OnDisable/OnDestroy`: **страховочное снятие паузы ДО разрушения сцены** (иначе timeScale=0 и InputLocked «утекли» бы дальше).
- ESC-конфликт: не открывает справочник тем же нажатием ESC, которым закрыли чужой UI (`FourSeals.Door1Interaction.AnyMinigameOpen` / `LastEscapeHandledFrame` / `FourSeals.ClueUI.LastEscapeHandledFrame`).

#### 4.6.4. `Assets/Scripts/MainMenu/IntroCutscenePlayer.cs` (6.3 КБ)

Интро-катсцена меню: Overlay Canvas (sortingOrder **1000**) + чёрный `Image` + `RawImage` (**обязательно белый цвет** — RawImage умножается на кадры) + `AspectRatioFitter`; `VideoPlayer` → RenderTexture → `Prepare()` с таймаутом 5 c; проигрывание; пропуск (`skippable` — любая клавиша/клик); плавный fade `fadeOutTime 0.8`. Поля: `introClip` (иначе `Resources/Video/FirstCatScene`), `playOnce` (PlayerPrefs `Intro.Played`). **Статический `IntroActive` ставится в `Awake`** — `MenuMusicPlayer` по нему ждёт окончания видео.

#### 4.6.5. Остальные UI/атмосферные скрипты меню

| Скрипт | Назначение |
|---|---|
| `MainMenuAtmosphere.cs` | Камера меню: орбита-покачивание вокруг `orbitCenter (0, 2.6, 0)` (`orbitRadius 9.5`, `swayAngle 0.22`, `swaySpeed 0.08`) + параллакс мыши (`parallax 1.2` × `MouseSensitivity`), unscaled time |
| `ProceduralAudio.cs` | Синглтон; **вся музыка/звуки меню генерируются процедурно**: 10-секундный бесшовный ambient-loop (low-pass шум «ветра» + дрон-синусы 55/82.5/110/27.5 Гц + редкие «звоны»), клик и ховер из синусов. SampleRate 32000 |
| `FlickeringLight.cs` | Мерцание факела: `[RequireComponent(typeof(Light))]`, два слоя Perlin-шума, `baseIntensity 2.2`, `amount 0.3`, `speed 5` |
| `LowPolyMeshGenerator.cs` | Конструктор low-poly мешей с flat-шейдингом + пресеты: колонны, арки, алтарь, сталактиты, кристаллы, **AddGuardian** (каменный голем), **AddArtifactCore/AddShardRing** (артефакт) — используется и билдером меню, и билдером Level 1 |

---

### 4.7. Аудио и служебные скрипты

| Скрипт | Назначение |
|---|---|
| `Assets/Scripts/MenuMusicPlayer.cs` | Зацикленная 2D-музыка меню; ждёт `IntroCutscenePlayer.IntroActive == false`, затем `Play()` (+ `delayAfterIntro`) |
| `Assets/Scripts/CaveAudioManager.cs` | Эмбиент + музыка пещеры: два loop-источника 2D (`ambientVolume 0.45`, `musicVolume 0.25`) |
| `Assets/Scripts/MainMenu/ProceduralAudio.cs` | См. 4.6.5 — процедурное аудио меню |
| `FourSeals/SealAudio.cs` | Процедурные звуки победы/провала паззла |

### 4.8. Editor-генераторы (сборка сцен и ассетов из меню Unity)

| Скрипт | MenuItem | Что делает |
|---|---|---|
| `Assets/Scripts/MainMenu/Editor/MainMenuSceneBuilder.cs` (+ `.UI.cs`) | **Tools/Generate Main Menu Scene** | Создаёт `MainMenu.unity` с нуля: туман, камера (FOV 46, AudioListener), луна, `--Atmosphere`, `--Audio`, полный UI-канвас Dark Fantasy (панель, 4 кнопки, модалки уровней/настроек, Notification), вставляет сцену **первой** в Build Settings |
| `Assets/Editor/GenerateDarkFantasyUI.cs` | **Tools/Dark Fantasy/Generate UI Textures**, **Tools/Dark Fantasy/Rebuild Main Menu UI** | Генерирует PNG-текстуры `ButtonFrame` (192×96), `ButtonHoverGlow`, `DividerOrnament` (пиксельный код, 9-slice); пересобирает только `MainMenuCanvas`, не трогая 3D-фон |
| `Assets/Scripts/Level1/Editor/Level1Builder.cs` (+ `.Cave.cs`, `.Traps.cs`, `CaveSpline.cs`, `TubeSamples.cs`) | **Tools/Generate Level 1** | Создаёт `Level_1.unity`: 3 туннеля по Catmull-Rom-сплайнам (`CaveSpline`: точки, полуширины 3.8–12, потолки 1.5–14) с «квадратным» сечением, холмистым полом, **пропастью u 8–9** и стыковкой труб через `TubeSamples.InsideAny`; декор (камни, сталагмиты, грибы, руины, кристаллы), факелы с `FlickeringLight`, холодные света; **5 случайных ловушек** из 6 типов (`RollTrapSlots`/`RollTrapKind`; SlidingWalls запрещены в широких залах) + мост `CollapsingPlank` ×6 + чекпоинты на u {1,4,6,8,10,12}; игрок (CharacterController + PlayerController + факел + пыль), ThirdPersonCamera, финальный зал (алтарь, артефакт с `ArtifactSpin`, Хранитель + `GuardianDialogue`). Меши/материалы сохраняются в `Assets/Level1/Generated` |
| `Assets/Levels/FourSeals/FourSeals/Editor/FourSealsBuilder.cs` | **Four Seals/Build Prototype Scene** | Генерирует все ассеты паззла (8 процедурных PNG-глифов рун, маркер, меши 4 колец радиусов RIn {2.15, 1.55, 0.95, 0.35} / ROut {2.75, 2.10, 1.50, 0.90}, материалы, `RuneLibrary.asset`, `PuzzleConfig.asset`) и собирает сцену-прототип `FourSeals_Prototype.unity` |
| `FourSealsIntegrator.cs` | **Four Seals/Integrate Minigame Into Current Scene** | Встраивает мини-игру в любую открытую сцену: корень `FourSealsMinigame` на позиции **(0, −500, 0)** (вне уровня), своя `PuzzleCamera`/свет/стена, 3 подсказки-камня, PuzzleSystem + UI; на выделенном объекте (модели двери) настраивает `Door1Interaction`; повторный запуск безопасен |
| `Assets/Editor/SetupPlayerAnimator.cs` | **Tools/Setup Player Animator** | См. 4.1.3 |

---

## 5. Ключевые игровые механики и префабы

### 5.1. Игрок

**Движение.** `PlayerController` на `CharacterController` (radius 0.4, height 1.8): ходьба 3.2, бег 6.4 (LeftShift), присед 1.7 (Ctrl — удержание, C — переключатель). Движение относительно `Camera.main`. Гравитация 22, прыжок 7.6 (только с земли; из приседа — сперва попытка встать).

**Присед.** Плавное изменение высоты капсулы (`MoveTowards` ×5/с, правка `height` + `center`); авто-вставание заблокировано при низком потолке (`Physics.OverlapCapsuleNonAlloc`), уведомление «Здесь не встать — слишком низкий потолок». Низкий проход Level 1 (потолок 1.5 м) **заставляет** пользоваться приседом; маятник `Pendulum` можно пройти присевшим.

**Лазание.** В воздухе — авто-захват стены при движении в неё (dot < −0.4), с земли — по **E**. `GrabWall` телепортирует игрока к стене **с временным отключением CharacterController**. W/S — вверх/вниз, A/D — вбок, Space — оттолкнуться, достижение верха — mantle-рывок. Слой `Climbable`.

**Курсор и пауза.** Разделены по принципу: *курсор и ввод — там, где открыт полноэкранный UI*.

| Ситуация | Cursor | Time.timeScale | InputLocked |
|---|---|---|---|
| Обычный геймплей | Locked + invisible | 1 | false |
| Диалог (`DialogueUI`) | — (камера отключает вращение) | — | **true** |
| Справочник H (`PlayerHUD`) | None + visible | **0** | true (с восстановлением `savedInputLocked`) |
| Мини-игра FourSeals (`Door1Interaction`) | None + visible | — | **true** |
| Катсцены/мини-игра финала | visible (в мини-игре — None) | принудительно **1** | true |

**Смерть и чекпоинты.** `PlayerHealth.Die`: телепорт к последнему чекпоинту **с отключением CharacterController**, `ResetMotion()`, полное HP, вспышка, уведомление с причиной. Падение ниже `fallLimitY = −12` — смерть «Вы сорвались в пропасть». Чекпоинты Level 1: u = {1, 4, 6, 8, 10, 12}.

**Аниматор игрока.** `PlayerAnimator.controller`: 9 состояний (Idle, Walk, Run, Jump, Crouch Idle, Crouch Walk, Braced Hang, Hanging Idle, Climbing), параметры `Speed / IsGrounded / IsCrouching / IsClimbing / IsMovingOnWall / Jump(trigger)`. Пересоздаётся пунктом `Tools/Setup Player Animator`.

### 5.2. ИИ врагов

**MiniMonsterAI** — см. 4.3.1. Кратко: состояния Idle/Chase/Attack/Return; обнаружение в радиусе **10 м**, leash **18 м** от точки спавна; атака 15 урона с кулдауном 1.5 с и отложенным уроном через 0.45 с (замах); анимации `Speed` 0/1.5/3.5 + триггер `Attack`; **3D-озвучка**: зацикленный `AudioSource` (`spatialBlend = 1`, `maxDistance = 18`) переключает клипы `idleGurgleClip` (бульканье) ↔ `aggroRoarClip` (рёв). Движение: NavMeshAgent при наличии NavMesh, иначе ручное с гравитацией и рейкастом земли.

**Guardian (кат-сценный NPC).** Не ИИ в полном смысле: поднимается при подходе (`GuardianDialogue`), светит глазами, ведёт ветвящийся диалог, после него запускает переход на Level_2.

**Большой монстр (MonsterModel: Orc Idle / Roar).** Используется в катсцене `IncubatorRoarCutscene` (триггер `Roar`) и в `CutsceneNPC`.

### 5.3. Ловушки и препятствия

Полная таблица — в 4.4. Ключевые шаблоны:

- **Урон через `PlayerHealth.Current.TakeDamage(урон, "причина")`** — единая точка, с `hitCooldown` 0.6 с против «пила-урона».
- **Телеграфирование:** у всех ловушек есть фаза предупреждения — дрожание шипов (SpikeFloor), пар перед газом (GasVent), зарядка свечения руны (RuneTrap), тряска доски (CollapsingPlank), предупреждение 0.9 с (FallingStakes), медленное открытие перед резким хлопком (CrushingWallTrap).
- **Рассинхрон:** случайный offset цикла (SpikeFloor, GasVent) и `phaseOffset` (маятники) — соседние ловушки не работают синхронно.
- **Прессы (CrushingWallTrap):** `closeDuration 0.25` против `openDuration 2.5`, урон 100 (мгновенно), детект честный — `Physics.ComputePenetration`.
- **Пропасть и мост:** на участке u 8–9 пол туннеля не генерируется; мост — 6 досок `CollapsingPlank` (тряска 0.8 с → падение → восстановление). Падение в пропасть — смерть по `fallLimitY`.
- **Падающий пол (`FallingFloor`):** дрожание → физическое падение плиты (Rigidbody, `convex = true`) → респавн, но не под стоящим на месте появления игроком.

### 5.4. Мини-игра «Четыре печати» (Door 1 interaction)

**Механика.** Подход к двери (горизонтальная дистанция ≤ `interactionDistance`, Y игнорируется) → OnGUI-плашка `promptText` → **E** → `OpenMinigame()`:

1. Включается `minigameRoot` (объект на позиции (0, −500, 0) со своей камерой и светом);
2. `puzzleManager.EnsureInitialized()` — идемпотентная инициализация (страховка от невыполнившегося `Awake` скрытого объекта);
3. **`PlayerController.InputLocked = true`**, `PlayerHealth.HudHidden = true`, **курсор разблокирован**;
4. Игрок **зажимает ЛКМ на кольце и вращает** (`RingDragController`: луч в плоскость механизма, кольцо по радиусу, `Mathf.DeltaAngle`, отпускание → snap к 45°);
5. Подсказки — клик по камням-табличкам (`ClueInteractable` → `ClueUI`): «Таблица символов» (все 8 рун), «Надпись на стене» («Дневной свет открывает путь, а лунная тень замыкает его» — Sun/Moon), «Древняя надпись» («После дневного света следует каменная вершина. За вершиной — небесная искра» — Mountain/Star);
6. Кнопка «ПРОВЕРИТЬ»: сравнение рун под маркером с `correctRunes` двери (или `PuzzleConfig.solution` = Sun, Mountain, Star, Moon — от внешнего кольца к внутреннему);
7. **Победа:** баннер «ПЕЧАТИ ПРОБУЖИЛИСЬ — ПУТЬ ОТКРЫТ» (`successPause 1.8`, unscaled), руны-победители золотеют и растут ×1.25, механизм «утапливается», дверь открывается (Slide вверх `openOffset (0, 6.9, 0)` или Rotate на 90°), опционально видеокатсцена (Overlay Canvas + VideoPlayer + RenderTexture, пропуск Space, `AudioListener.pause`), опционально **загрузка следующей сцены** с проверкой Build Settings и `PlayerPrefs.SetInt(UnlockedLevelKey, unlockedLevelNumber)`;
8. **Провал:** процедурный звук, текст «Печати молчат — комбинация неверна.», тряска механизма 0.5 с.

**ESC-протокол.** `ClueUI` и `Door1Interaction` фиксируют кадр обработки ESC (`LastEscapeHandledFrame`) и проверяют чужой флаг — одно нажатие ESC закрывает только один слой UI (подсказка → мини-игра), и HUD не открывает справочник этим же нажатием.

### 5.5. Видео и смена сцен

| Скрипт | Видео | Что после видео |
|---|---|---|
| `IntroCutscenePlayer` | `FirstCatScene.mp4` (или `introClip`) | Фейд → меню; флаг `IntroActive` держит музыку |
| `VideoZoneTrigger` | 1–2 клипа | `SceneManager.LoadScene(nextSceneName)` |
| `Door1Interaction` | `cutsceneVideoClip` (опц.) | `SceneManager.LoadScene(targetSceneName)` |
| `IncubatorRoarCutscene` | `introVideoClip` | Катсцена рева → `finalMinigame` |
| `ArtifactOverloadMinigame` | `endingVideoClip`, `secondEndingVideoClip` | `SceneManager.LoadScene("MainMenu")` |

Общий шаблон: Overlay Canvas (sortingOrder 900–1000) + чёрный фон + `RawImage` (белый тинт!) + `VideoPlayer` → RenderTexture → `Prepare()` → Play → ожидание `loopPointReached` (или Space) → Release → Destroy. `AudioListener.pause = true` глушит мир; звук видео — через `ignoreListenerPause`/`Direct`.

### 5.6. Префабы

| Префаб | Папка | Содержимое |
|---|---|---|
| `CrushingWallTrap.prefab` | `Assets/Scenes` | Стены-прессы (Level_2: `Wall_Left`/`Wall_Right`) |
| `PendulumBlade.prefab` | `Assets/Scenes` | Лезвие маятника |
| `Tunnel.prefab`, `Loop.prefab`, `Branch.prefab` | корень `Assets`, `Assets/Levels`, `Assets/Scenes` (дубликаты) | Секции туннеля |
| `Point Light.prefab`, `Flame.prefab`, `floorTorch.prefab` (+ `floorTorch 1/2`) | `Assets/Levels`, `Assets/Level1`, `Assets/Scenes` | Факелы/свет |
| `Point Light (1).prefab` | `Assets/Level1` | Свет |

---

## 6. Гайд по настройке и расширению для разработчика

### 6.1. Editor-генераторы — главный инструмент сборки

**Важно понимать архитектуру:** значительная часть сцен и ассетов генерируется Editor-скриптами, а не собрана вручную. Генераторы идемпотентны/безопасны для повторного запуска:

| Пункт меню | Результат |
|---|---|
| `Tools/Generate Main Menu Scene` | Пересоздаёт `MainMenu.unity` целиком (вставляет первой в Build Settings) |
| `Tools/Dark Fantasy/Generate UI Textures` | PNG-текстуры UI в `Assets/UI/DarkFantasy` |
| `Tools/Dark Fantasy/Rebuild Main Menu UI` | Пересобирает **только** `MainMenuCanvas` открытой сцены меню |
| `Tools/Generate Level 1` | Пересоздаёт `Level_1.unity` (туннели случайны — `System.Random()` без seed'а; ловушки и их позиции случайны) |
| `Four Seals/Build Prototype Scene` | Ассеты + сцена-прототип паззла |
| `Four Seals/Integrate Minigame Into Current Scene` | Встраивает мини-игру в любую сцену (на выделенном объекте двери) |
| `Tools/Setup Player Animator` | Пересоздаёт `PlayerAnimator.controller` из FBX |

### 6.2. Как добавить новый уровень

1. Создайте сцену `Assets/Scenes/Level_N.unity` (или сгенерируйте билдером по образцу `Level1Builder`).
2. **Добавьте её в Build Settings** (`File → Build Settings`) — порядок важен, все переходы по имени `Level_{0}`.
3. Поместите игрока: `Player` (тег **Player**) c `CharacterController`, `PlayerController`, `PlayerHealth`, визуальной моделью + `PlayerAnimator`; `Main Camera` с `ThirdPersonCamera` (target = Player).
4. Добавьте `PlayerHUD` (полоска HP + справочник), `CaveAudioManager` (эмбиент), чекпоинты (`Checkpoint`), свет.
5. Для перехода дальше выберите один из трёх способов:

| Способ | Скрипт | Когда использовать |
|---|---|---|
| Простая дверь | `LevelDoor` (`nextSceneName`, `unlockedLevelNumber`) | Сразу после триггера, без паззла |
| Дверь с мини-игрой | `Four Seals/Integrate Minigame Into Current Scene` → выделить модель двери → настроить `Door1Interaction.correctRunes`, `targetSceneName`, `unlockedLevelNumber`, `cutsceneVideoClip` | Гейт через головоломку |
| Видео-триггер | `VideoZoneTrigger` (`firstVideoClip`, `nextSceneName`) | Катсцена-переход |

6. Если уровень должен появляться в «ВЫБОРЕ УРОВНЯ» — карточки уже рассчитаны на 4 уровня (`LevelCard1–4`); добавьте карточку в `MainMenuSceneBuilder.UI.cs` и статус-текст в `MainMenuUIController.levelCards`.
7. Разблокировка прогресса происходит автоматически: `LevelDoor`/`Door1Interaction`/`ArtifactTransition` пишут `PlayerPrefs("Progress.UnlockedLevel", N)`.

### 6.3. Как добавить новую ловушку

1. Скрипт положите в `Assets/Scripts/Level1/Traps/` (или рядом с уровнем).
2. **Обязательно используйте единый контракт урона:** `PlayerHealth.Current.TakeDamage(float, string)` — он сам применит `hitCooldown` и обработает смерть. Не трогайте HP напрямую.
3. Если ловушка зональная (по площади) — используйте `LevelZones.InBox(frame, playerPos, size)` как остальные (SpikeFloor, GasVent).
4. Добавьте **телеграфирование** (фаза предупреждения перед уроном) и **кулдаун урона** (~0.6 с) — это паттерн всех существующих ловушек.
5. Для встраивания в генератор Level 1 — добавьте вид в `enum TrapKind` (`Level1Builder.Traps.cs`) + метод `Build...` + строку в `RollTrapKind` (учтите запрет SlidingWalls в широких залах).
6. Пример минимальной ловушки:

```csharp
public class MyTrap : MonoBehaviour
{
    [SerializeField] private float damage = 20f;
    [SerializeField] private Vector3 zoneSize = new Vector3(4, 2, 4);

    private float nextDamageTime;

    private void Update()
    {
        var player = PlayerHealth.Current;
        if (player == null) return;
        if (Time.time < nextDamageTime) return;
        if (LevelZones.InBox(transform, player.transform.position, zoneSize))
        {
            player.TakeDamage(damage, "Моя ловушка");
            nextDamageTime = Time.time + 0.6f;
        }
    }
}
```

### 6.4. Как добавить нового врага

1. Модель + анимации: FBX в `Assets/ModelsAndAnimations/<Имя>Model/`, AnimatorController с параметрами `Speed` (float) и триггерами `Attack` / `Roar` (по образцу `MiniMonsterAnimator`).
2. Скрипт ИИ: проще всего унаследовать/скопировать паттерн `MiniMonsterAI` (состояния Idle → Chase → Attack → Return, leash от спавна, отложенный урон).
3. **Обязательно:** обнаружение по горизонтальной дистанции (`FlatDistance` — Y не учитывается), урон через `PlayerHealth.Current.TakeDamage`, отложенный урон после замаха (`damageDelay`), leash-радиус, чтобы враг не уводился за пол-уровня.
4. Озвучка: один зацикленный 3D `AudioSource` (`spatialBlend = 1`, `maxDistance` = чуть больше `aggroRadius`), переключение клипов по состоянию агрессии.
5. Если враг кат-сценный (без ИИ) — достаточно `CutsceneNPC` (триггер `Roar`) или `IncubatorRoarCutscene` (полная катсцена с камерой и VFX).

### 6.5. Архитектурные особенности и важные правила

#### Курсор (`Cursor.lockState`)

| Правило | Где реализовано |
|---|---|
| Геймплей всегда держит курсор **Locked + invisible** | `PlayerController.Awake`, `ThirdPersonCamera.Start` |
| Любой полноэкранный UI **сам** ставит `None + visible` при открытии и восстанавливает при закрытии | `Door1Interaction`, `PlayerHUD`, `ArtifactOverloadMinigame` |
| Меню принудительно разблокирует курсор (страховка от выхода из уровня через Alt+F4-подобные сценарии) | `MainMenuUIController.OnEnable/Start` |
| `ThirdPersonCamera.LateUpdate` при `InputLocked` тоже освобождает курсор — камера «знает» о UI-состоянии глобально | `ThirdPersonCamera` |

**Правило:** новая система UI обязана (а) ставить `PlayerController.InputLocked = true`, (б) освобождать курсор, (в) восстанавливать оба состояния при закрытии, (г) учитывать `savedInputLocked`, если может открыться поверх другого лок-владельца.

#### `Time.timeScale`

- Пауза используется **только** в `PlayerHUD.SetHelpOpen` (0/1). Катсцены и мини-игры паузу НЕ ставят — они блокируют `InputLocked` и ждут на **unscaled** времени.
- Три «страховки от утечки»: `PlayerController.Awake` и `PlayerHUD.Start` сбрасывают `timeScale = 1`, `IncubatorRoarCutscene` перед катсценой тоже ставит 1; `PlayerHUD.OnDisable` снимает паузу до разрушения сцены.
- **Правило:** не вводите новые паузы через timeScale без крайней необходимости; ожидания в UI делайте на `Time.unscaledDeltaTime` / `WaitForSecondsRealtime`.

#### Отключение `CharacterController` при телепортации

Любая мгновенная смена позиции игрока требует временного `controller.enabled = false → перенос → enabled = true`, иначе CharacterController «съедает» перемещение или конфликтует с геометрией:

| Место | Причина телепорта |
|---|---|
| `PlayerController.GrabWall` | Присоединение к стене |
| `PlayerHealth.Die` | Возврат на чекпоинт |
| `VideoZoneTrigger.OnTriggerEnter` | Полное отключение игрока на время видео |

**Правило:** после телепорта вызывайте `PlayerController.ResetMotion()` (сброс скорости/приседа/лазания).

#### `VideoPlayer` — рабочий шаблон проекта

1. Overlay Canvas с `sortingOrder ≥ 900` + GraphicRaycaster (блокирует клики под видео);
2. Дочерние: чёрный `Image` (фон) + `RawImage` с **белым цветом** (RawImage тинтит кадры — чёрный даст пустой экран) + `AspectRatioFitter`;
3. `RenderTexture` (по разрешению клипа; `GetTemporary` в VideoZoneTrigger, 1920×1080 в мини-играх) → `videoPlayer.renderMode = RenderTexture` → `Prepare()` с таймаутом 5–10 c;
4. Звук: `audioOutputMode = Direct` **или** отдельный `AudioSource` с `ignoreListenerPause = true`; мир глушится `AudioListener.pause = true` — не забудьте вернуть `false`;
5. Ожидание конца — по событию/флагу `loopPointReached`, а не таймеру; пропуск — Space;
6. Обязательно `rt.Release()` и Destroy канваса/плеера по завершении.

#### 3D-звук

- Голоса монстров: `spatialBlend = 1`, `maxDistance` ≈ радиус слышимости (18 у MiniMonsterAI), loop, один источник на существо с переключением клипов (не Stop/Play — без щелчков).
- Эмбиент/музыка: `spatialBlend = 0` (2D) — `CaveAudioManager`, `MenuMusicPlayer`, `ProceduralAudio`.
- Громкость мира регулируется через `AudioListener.volume` (настройки меню), громкость видео — через `AudioListener.pause` + `ignoreListenerPause`.

#### ESC-протокол нескольких UI

При нескольких слоях UI (мини-игра → подсказка → HUD-справочник) одно нажатие ESC должно закрыть **один** слой. Реализация: `ClueUI.LastEscapeHandledFrame` / `Door1Interaction.LastEscapeHandledFrame` / `Door1Interaction.AnyMinigameOpen` — каждый UI фиксирует кадр обработки и проверяет чужие флаги перед реакцией. **Правило:** новый полноэкранный UI должен участвовать в этом протоколе, иначе ESC будет «проваливаться» сквозь слои или закрывать два окна сразу.

#### `InputLocked` и синглтоны

- `PlayerController.InputLocked` — глобальный «замок» ввода; сбрасывается в `PlayerController.Awake` (переживает смену сцены — это осознанная страховка).
- `PlayerHealth.Current`, `DialogueUI.instance`, `ClueUI.Instance`, `ProceduralAudio.Instance` — синглтоны; обращайтесь через них, не через Find в Update.
- `PuzzleManager.EnsureInitialized()` — паттерн для скрытых (SetActive(false)) объектов, чей `Awake` мог не выполниться: внешняя система дёргает идемпотентную инициализацию перед первым использованием.

#### Прочие правила

- Неуязвимость после урона (`hitCooldown = 0.6`) — глобальная, через PlayerHealth: не добавляйте свои кулдауны поверх, кроме случаев «пила-тики» (GasVent).
- Проверка сцены перед загрузкой: всегда `Application.CanStreamedLevelBeLoaded(...)` + человекочитаемый Notice при ошибке.
- Прогресс уровней — только через `MainMenuSettings.UnlockedLevelKey` + `PlayerPrefs.Save()`.
- Editor-генераторы отклоняют запуск в Play Mode (`EditorApplication.isPlaying` guard) — не убирайте эту проверку.
- Имена сцен уровней жёстко связаны форматом `levelSceneFormat = "Level_{0}"` — при переименовании сцен правьте и формат, и константы (`ArtifactTransition.NextLevelScene`).

---

## 7. Происхождение ассетов (модели, звуки, рисунки)

Раздел фиксирует происхождение всех ресурсов проекта — важно для портфолио, публикации и юридической чистоты билда.

### 7.1. Модели и анимации

**Все 3D-модели проекта (игрок, большой монстр, мини-монстр, декорации) были сделаны командой самостоятельно во время геймджема.** Модель персонажа сгенерирована инструментом **Tripo** (файл `tripo_convert_92f2fa9c-…fbx` и текстуры `tripo_node_*_BaseColor/Normal` в папке `.fbm`), доработана и анимирована в рамках джема. Анимационные клипы (Idle, Walk, Run, Crouch, Jump, Hang, Climb, Orc Idle/Roar, Zombie Run/Attack и др.) — стандартные наборы движений, подобранные и настроенные под модели во время джема.

| Папка | Содержимое | Происхождение |
|---|---|---|
| `Assets/ModelsAndAnimations/PlayerModel` | Модель игрока + 9 анимаций | Сделано во время геймджема (модель — генерация в Tripo с последующей авторской доработкой) |
| `Assets/ModelsAndAnimations/MonsterModel` | Orc Idle, Roar | Сделано во время геймджема |
| `Assets/ModelsAndAnimations/MiniMonsterModel` | Idle, Walk, Run, Attack | Сделано во время геймджема |
| `Assets/Levels/lvl_1_Meshes`, `Level1/Generated`, `FourSeals/Generated` | Меши пещер, ловушек, колец паззла | **Процедурная генерация** кодом проекта (Level1Builder, RingMeshBuilder, LowPolyMeshGenerator) |

### 7.2. Рисунки и UI-графика

**Все рисунки и 2D-графика (UI-текстуры, спрайты рун, иконки) нарисованы командой во время геймджема** либо сгенерированы кодом проекта:

- `Assets/UI/DarkFantasy` (ButtonFrame, ButtonHoverGlow, DividerOrnament, GameIcon) — авторские текстуры в стиле Dark Fantasy, нарисованные во время джема (и дублируемые процедурно генератором `GenerateDarkFantasyUI`);
- спрайты 8 рун мини-игры «Четыре печати» — процедурные глифы, рисуются кодом `FourSealsBuilder.GetGlyph` (проектная генерация);
- спрайт замка, Rounded/Fade — процедурная генерация `ProceduralUIArt`;
- шрифты **Cinzel Decorative** и **Cormorant Garamond** — свободные шрифты под лицензией **SIL Open Font License (OFL)**; тексты лицензий лежат рядом в `Assets/Fonts`.

### 7.3. Звуки

Звуковое оформление проекта делалось двумя способами, **оба без нарушения авторских прав**:

1. **Авторская запись/обработка** — часть звуков сделана командой самостоятельно во время геймджема (голоса монстров, шаги, прыжок, эмбиент пещеры).
2. **Бесплатные стоковые сайты** — часть звуков взята с бесплатных ресурсов, распространяющих звуки по лицензиям, допускающим использование в играх (без нарушения авторских прав). Пример стокового файла в проекте: `Assets/Audio/dragon-studio-explosion-with-debris-494320.mp3` (взрыв, бесплатный сток).

Файлы `Assets/Audio`: `CaveSound.mp3`, `CaveSound2.ogg` (эмбиент пещеры), `BigMonsterVoice.mp3`, `gurglingЬMiniMonster.mp3`, `Minimonster-growl_zk3p38e_.mp3` (голоса монстров), `Jump.mp3`, `Run.mp3` (игрок), `MainSceneMusic.ogg`, `202612050158-_1_.mp3` (музыка), `dragon-studio-explosion-…mp3` (взрыв, сток).

3. **Процедурное аудио** — значительная часть звука генерируется кодом вообще без файлов: вся звуковая среда меню (`ProceduralAudio`: ветер-дрон-звоны, клики, ховер) и звуки мини-игры «Четыре печати» (`SealAudio`: аккорд победы, меандр провала) синтезируются в рантайме.

### 7.4. Видео

Катсцены (`FirstCatScene.mp4`, `CompleteLevel1-3.mp4`, `ArtifactCatScane.mp4`, `FinalScane.mp4`, `LastCatScane.mp4`) — смонтированы командой во время геймджема; хранятся в `Assets/Video`, интро продублировано в `Assets/Resources/Video` для загрузки через `Resources.Load`.

---

*Документ охватывает все 61 C#-скрипт, 5 сцен, 18 префабов, 3 AnimatorController и все категории ассетов проекта. Для быстрых правок используйте таблицы раздела 4; для правил расширения — раздел 6.*
