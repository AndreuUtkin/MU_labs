# План работ: VR-детсад «Иммерсивные технологии» (ЛР1–ЛР6)

Обновляется по ходу. Легенда: `[x]` готово · `[~]` в работе · `[ ]` не начато.

---

## 1. Процесс разработки и инфраструктура

- [x] Узкое место: правка Unity YAML руками без Unity → непроверяемо
- [x] Найден редактор Unity **6000.4.5f1** + рабочая лицензия (batchmode, exit=0)
- [x] Сборка сцен: `-executeMethod LabBuilder.BuildAll`
- [x] Инструмент скриншотов `SceneScreenshot.CaptureAll` (рендер без `-nographics`, DISPLAY=:1)
- [x] Правило: **источник правды — `LabBuilder.cs`**, сцены руками не правим
- [x] Пробник габаритов моделей `KenneyProbe.Probe`
- [x] CLI-валидация `LabBuilder.ValidateOnly` (missing scripts/materials)
- [x] Гейт по логу сборки (нет `error CS` / исключений)
- [x] `SceneValidator.ValidateAll` проверяет механики по лабам и выходит с кодом 1 при провале
- [x] `PlayerCollisionQA` — поведенческий тест стен и дверного проёма
- [x] `ScreenshotQA` — пиксельная проверка читаемости текста

## 2. Модели и ассеты (CC0 Kenney)

- [x] Источники (Kenney signed download-link API)
- [x] Скачаны паки: Furniture, Nature, Toy Car, Food (CC0)
- [x] В проект: `Assets/Labs/Models/Kenney/` — 250 FBX + `LICENSE.txt`
- [x] Импорт проверен Unity (`.meta`, без ошибок)
- [x] Габариты измерены (`KenneyProbe`): Furniture ≈0.2 к метрам, Nature/Toys/Food — метры
- [x] Общий материал атласа `colormap.png` (`AtlasMaterial`, Toys/Food)

## 3. Концепция

- [x] `docs/CONCEPT.md` — тема «детсад», стиль, сцен-концепции

## 4. Исправление багов

- [x] Диагностика причин
- [x] **Разворот Canvas**: 180° → identity + `ignoreReversedGraphics=false`
- [x] **Звук**: пустые `.asset` → **WAV** (`Assets/Labs/Audio/*.wav`)
- [x] **Меню перехода**: Lab4_UI/Lab4_Menu добавлены в Build Settings
- [x] Пересборка сцен с фиксами (7 сцен, повороты = identity)
- [x] **Текст на табличке ЛР2**: canvas был 1.2×0.42 px при scale 0.5 → 36 px текст обрезался;
      переведено на 400 px/м при scale 0.0025, фон тёмный, текст белый жирный (`ScreenshotQA` даёт ~20% белых пикселей)
- [x] **Проход сквозь стены**: `PlayerCollision` на XR Origin — CapsuleCastAround head + скольжение + выталкивание
- [x] Визуальная проверка скриншотов (`Assets/Screenshots/`, регенерируются через Tools)
- [ ] Проверка клика по меню и звука в Play (вручную, в шлеме/симуляторе)

## 5. Интерьеры «детсад» по сценам

- [x] Хелперы `BuildRoom`, `PlaceModel`, `AddPointLight`, `ChairRing`
- [x] **ЛР1** — групповая комната (стол+стулья, шкаф, ковёр, растения, окно; Blender-модель)
- [x] **ЛР2** — приёмная/коридор (шкафчики, вешалка, лавка, окно, дверь)
- [x] **ЛР3** — игровая (ковёр, полки, мишка, коробки)
- [x] **ЛР4** — учебная комната + меню (стол, стол-компьютер, шкаф)
- [x] **ЛР5** — уголок (стол, стул, ковёр, мишка)
- [x] Замена АЭС-декора (`AddStationProps`) на детсад-интерьеры
- [x] Окна/двери (Kenney `wallWindow`/`wallDoorway`), потолочный свет, тёплые point-light
- [x] Картина `detsad.png` на стенах всех лаб (`AddWallPicture`)
- [x] Трофеи-головы медведя на стенах (`AddBearTrophy`: плоская пластина прижимается к стене, морда в комнату)

## 6. Супер-ЛР6 (все механики)

- [x] Большой зал 12×12 (диваны, столы со стульями, шкафы, растения, ковёр, свет)
- [x] Тренажёр-цепочка + индикаторы (было) и зона-триггер (было)
- [x] Спавнер кубиков (было) + сообщение завершения
- [x] Добавить в ЛР6 **захват** (игрушки: кубики, машинки, мяч)
- [x] Добавить **дверь/шкаф на Hinge Joint** + ручка Fixed Joint
- [x] Добавить **World-space UI** (кнопки/слайдер/переключатель + звук)
- [x] Добавить **скрипты** (цвет/звук/физика/масштаб)
- [x] Довести число Teleport Anchor (≥6) и зоны
- [x] «Праздник» завершения (сообщение + сундук с тортом + звук)
- [x] Тренажёр переработан в «уборку игрушек» (`ToyCleanupTrainer`, `ToyItem`, `ToyFeedback`): 4 игрушки в коробку, до 100 баллов, живой счётчик, музыка при захвате и подсветка в коробке

## 7. Отчёты и ЛР1.1

- [x] Разобраны примеры однокурсников (`~/gp_labs/primer`)
- [x] Извлечён формат: титульный лист (НГТУ, ИРиИТ, каф. ИСУ) + `Цель/Ход работы/Вывод`
- [x] Переоформлены отчёты ЛР1–ЛР6 (титульник НГТУ/ИРиИТ/ИСУ, Цель/Задание/Ход/Результат/Вывод, скриншоты) — `Reports/*.docx`
- [x] **ЛР1.1** «Рабочее место в атомной отрасли»: освещение сцены `Lab1_Setup` (ambient + направленный + потолочный + рабочий прожектор + заполняющий/акцентный), скрипт `Lab11Setup.Configure`, отчёт `Reports/ЛР1.1_Отчёт.docx`

## 8. Git / доставка

- [x] Репозиторий `git@github.com:AndreuUtkin/MU_labs.git`
- [x] Первый пуш (проект + отчёты) и второй (АЭС-декор)
- [x] Коммит: модели Kenney, концепция, фиксы багов, интерьеры, план
- [x] Финальный коммит: переоформленные отчёты, картина, трофеи-мишки, фиксы ЛР2 (кнопка/дверь) и ЛР6
- [x] `.gitignore`: исключены `Library/`, `Assets/Screenshots/`
- [ ] Пуш финального коммита в `AndreuUtkin/MU_labs`

---

## Как собирать (справка)

```bat
:: Windows (Unity 6000.6.10f1)
set UNITY="C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe"
set PROJ="C:\Users\Andrej\MU_labs"
:: пересборка сцен
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod LabBuilder.BuildAll -logFile build.log
:: валидация
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod SceneValidator.ValidateAll -logFile validate.log
:: скриншоты (без -nographics, нужен GPU)
%UNITY% -batchmode -quit -projectPath %PROJ% -executeMethod SceneScreenshot.CaptureAll -logFile shots.log
```

## Открытые вопросы

- Посмотреть скриншоты (`Assets/Screenshots/`) и подтвердить внешний вид.
- Мелочи интерьера (сколько мебели, цвета) — по вкусу.
- Тянуть ли модели (≈15 МБ, CC0) в git — по умолчанию да.
