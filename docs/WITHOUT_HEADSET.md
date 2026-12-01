# Как убедиться, что проект работает БЕЗ шлема

Две независимые проверки: **автотесты (headless)** и **ручной Play в редакторе через XR Device Simulator**.
Шлем для этого не нужен.

---

## 1. Автоматические проверки (без шлема, без GUI)

Проект уже содержит QA-скрипты, которые проверяют механики программно и пишут результат в лог.
Меню в редакторе: **Tools → Validate Lab Scenes / Test Navigation And Door / Test Player Collision / Test Toy Trainer / Analyse Screenshots**.

Те же проверки из командной строки (Windows; подставь свою версию Unity):

```bat
set UNITY="C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
set PROJ="C:\Users\Andrej\MU_labs"

:: 1) пересобрать сцены (чтобы проверялись актуальные)
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod LabBuilder.BuildAll          -logFile build.log

:: 2) ГЛАВНАЯ проверка — требования всех лаб (exit code 1 при провале)
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod SceneValidator.ValidateAll  -logFile validate.log

:: 3) поведенческие тесты механик
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod PlayerCollisionQA.Run        -logFile qa_collision.log
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod NavigationQA.Run             -logFile qa_nav.log
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod ToyTrainerQA.Run             -logFile qa_trainer.log

:: 4) скриншоты и проверка читаемости текста (нужен GPU; без -nographics)
%UNITY% -batchmode -quit -projectPath %PROJ% -executeMethod SceneScreenshot.CaptureAll             -logFile shots.log
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod ScreenshotQA.Run             -logFile qa_shots.log
```

Просто `-executeMethod` с этими скриптами прогоняет проверки. В логах ищи строки `FAIL`, `[SceneValidator]`, `OK`. Готово, если:
- `validate.log`: `[SceneValidator] All checks passed.`
- в `qa_*.log` нет `FAIL`.

Что проверяет `SceneValidator` (пример):
- нет отсутствующих скриптов/материалов и «missing script»;
- каждая сцена есть в Build Settings; игрок не заспавнен внутри коллайдера;
- **ЛР2**: ≥4 Teleport Anchor, кнопка связана с сообщением, контраст текста и влезает в панель;
- **ЛР3**: ≥3 граба, дверь с HingeJoint + FixedJoint, кнопка-спавнер;
- **ЛР6**: ≥6 якорей, ≥4 граба, коробка/зона/кнопка/панель/менеджер/дверь, 4 `ToyItem`, 4 `ToyFeedback`.

---

## 2. Ручная проверка в редакторе (Play) — XR Device Simulator

Шлем и рантайм не нужны: контроллеры и HMD эмулируются мышью/клавиатурой.

1. Открой проект в нужной версии Unity.
2. Открой любую сцену (`Assets/Labs/Scenes/Lab1_Setup.unity` …).
3. Убедись, что в сцене есть объект **XR Device Simulator** (его добавляет `LabBuilder` при сборке).
4. `Edit → Project Settings → XR Plug-in Management`:
   - если Play падает из-за отсутствия VR-рантайма — сними галочку **OpenXR** (симулятор продолжает работать);
   - либо оставь OpenXR, если установлен рантайм (SteamVR / Monado / WMR).
5. Нажми **Play**. Появится окно **XR Device Simulator**.

Управление (по умолчанию):
- `W A S D` — движение, мышь — обзор, `Q`/`E` — поворот вокруг оси;
- `Tab` — переключение левый/правый контроллер;
- `G` — захват (grab/select), `T` — активация; кнопки мыши — select/activate;
- для UI/телепортации: направь луч контроллера и нажми select.

Что проверить руками:
- **ЛР1/ЛР2**: комнаты видны, текст сообщения читается, телепорт-коврики работают;
- **ЛР3**: кубики лежат на столе и берутся; кнопка создаёт куб; дверь в проёме открывается за ручку;
- **ЛР4/ЛР4_Menu**: панель перед лицом, кнопки нажимаются, «ЗАПУСТИТЬ» грузит `Lab4_UI`;
- **ЛР5**: 4 объекта на столе дают цвет/звук/физику/масштаб;
- **ЛР6**: 3 «насоса»/игрушки, панель инструкций, сценарий доходит до результата, возврат в меню.

Что считается «работает»: в глазах видно сцену (не пустой фон), интерфейс читается и нажимается, механики из задания срабатывают, скрипты без ошибок в Console.

---

## 3. Если в Play пусто/черно (без шлема)

- Проверь, что в сцене активен **XR Origin (XR Rig)** и у него включена камера.
- Убедись, что **XR Device Simulator** включён (галочка на объекте) и в окне симулятора есть устройства.
- Если OpenXR не стартует без рантайма — выключи OpenXR (см. шаг 4) и проверь снова.
- Открой `Assets/Screenshots/*.png` (после `SceneScreenshot.CaptureAll`) — там видно, что именно в кадре.

> Примечание: `SceneValidator` пишет вспомогательный файл в жёстко прописанный Windows-путь
> `C:/Users/Andrej/AppData/Local/Temp/opencode/lab_validation.txt` — на другой машине это
> просто создастся локально; на проверку не влияет.
