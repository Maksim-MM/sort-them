# Sort Them

3D-песочница от первого лица: игрок разбирает кучу из 3005 игрушечных машинок и расставляет их по стеллажам. Уровней нет, у игры есть финал.

Unity 6000.3, URP, New Input System, Unity Localization (19 языков), Addressables.
Платформы: WebGL (Яндекс Игры, Playgama, CrazyGames), PS4/PS5, Switch, Xbox, ПК. Одна ветка, один код.

Корень git — на уровень выше (`GitHub/sort-them/`), Unity-проект — в этой папке.

## Где что лежит

- `Assets/_Game/` — всё своё: код, данные, сцены, локализация. Новое класть сюда.
- `Assets/_Game/Scripts/Runtime/` — игра (`SortThem.Runtime`): `Core`, `Data`, `Player`, `Physics`, `Save`, `UI`, `Input`. Точка входа — `Core/GameManager.cs`, интерфейс — `UI/UiRoot*.cs`.
- `Assets/_Game/Scripts/Web/` — только веб (`SortThem.Web`, собирается лишь под WebGL), площадки через Playgama Bridge.
- `Assets/_Game/Scripts/Editor/` — меню `SortThem/`: импорт, сборка сцены, запекание, веб-сборки (`BuildTool.cs`).
- `Assets/_Game/Tests/EditMode/` — тесты.
- `Assets/UpscaleSDK/` — SDK студии для консолей и ПК: ввод, сейвы, трофеи.
- `Publishing/` — консольные файлы публикации, `Tools/` — рабочие скрипты, `Builds/` — сборки (не в git).

Сцены в сборке: `UPSBootstrap` → `Title` → `Main`. Игровая — `Assets/_Game/Scenes/Main.unity`.

## Документы

- `Docs/porting/PROGRESS.md` — **живой журнал**: консоли, веб, правки игры, что не проверено. Начинать с него, свежее в конце. Файл большой, читать по разделам.
- `Docs/porting/GOTCHAS.md` — известные ловушки. Смотреть перед работой со сборками, светом, мешами, импортом.
- `Docs/porting/UPSCALE_SDK.md` — API SDK. Не выдумывать, сверять с ним и с кодом в `Assets/UpscaleSDK/`.
- `Docs/porting/TROPHIES.md` — трофеи и ачивки.
- `GDD.md` — механики по замыслу. При расхождении с кодом верить коду и сказать об этом.
- `OPTIMIZATION.md` — замеры и решения по производительности.
- `PROGRESS.md` в корне — архив разработки за сентябрь, не дописывать.

Итоги заметной работы записывать в `Docs/porting/PROGRESS.md`: что сделано, что проверено, что нет.

## Правила

**Платформы**
- Каждый коммит должен собираться под Switch: консольные сборки делаются на сервере из git.
- Веб-код — только в `SortThem.Web` или под `#if UNITY_WEBGL`. Общее поведение ради веба не менять.
- `Publishing/`, номера версий и консольные `ProjectSettings` не трогать без прямой просьбы. Консольные патчи собирает пользователь.
- Формат сейва менять только с обратной совместимостью: игра уже у игроков.

**Сцены**
- `Marketing.unity` не открывать и не править без прямой просьбы. Перед Play убедиться, что активна `Main`.
- Пользователь правит сцену руками. Перед меню `SortThem/4…` и любым `Build*` сравнить сцену с кодом, иначе правки затрутся.
- Не удалять объекты через `GameObject.Find` по имени: имена повторяются. Сначала вывести пути.

**Редактор Unity**
- Если у пользователя идёт Play, скрипты и ассеты не менять: перекомпиляция ломает сессию. Попросить остановить.
- В Play не вызывать редакторские API над сценой (`SaveScene`, `GetStaticEditorFlags`): Unity падает.
- После правки кода входить в Play только после завершённой перекомпиляции.
- После симуляций физики и меню `5`, `5b`, `5d` проверить, что в `ProjectSettings/DynamicsManager.asset` стоит `m_SimulationMode: 0`.
- В конце работы просмотреть `git status`: случайные изменения в `ProjectSettings` не оставлять.

**Локализация**
- Новая строка — сразу на всех 19 языках. После правки текстов пересобрать атласы: `SortThem/Loc/Fonts/`.
- Фолбэки между разными шрифтами не использовать: шрифт целиком меняется по локали.

## Проверка

- С редактором работать через Unity CLI: он в приоритете, пока идёт тест (с декабря 2026, пакет `com.unity.pipeline`). UnityMCP — запасной вариант, если CLI не отвечает или в нём нет нужной команды.
- Открытых редакторов бывает несколько, поэтому в `unity command` всегда указывать `--project-path` этого проекта.
- Unity открыт: `unity command script recompile`, дождаться `completed` или `up_to_date` в `unity command script recompile_status`, затем `unity command console get --level error`. Тесты — `unity command test run --mode editor`. Запасной путь через UnityMCP: `refresh_unity`, `read_console`, `run_tests` (EditMode).
- Unity закрыт: `dotnet build SortThem.Runtime.csproj -nologo -v q -p:OutputPath=<временная папка>/`. Код под `#if UNITY_WEBGL` и `SortThem.Web` так не проверяется.
- Веб-сборка для Яндекса локально: `Tools/yandex_test/README.md`.
- Компиляция не доказывает, что всё работает в игре. Прямо писать, что проверено, а что нет.
