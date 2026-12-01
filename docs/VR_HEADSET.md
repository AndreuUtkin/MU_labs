# Ветка `vr-headset` — что переделано под VR-шлем

Ветка создана от `main` (твой коммит). Цель — чтобы при надетом шлеме **всё было видно
и работало**, на ПК-VR и на автономном Quest.

## Диагноз (почему в шлеме «ничего не видно»)

1. **XR настроен только под Standalone (ПК).** В `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`
   есть лишь `Standalone`; для **Android нет настроек вообще** → собранный APK для Quest
   стартует без XR (пусто/плоский экран).
2. **Все профили контроллеров выключены** (`m_enabled: 0` в `OpenXR Package Settings.asset`):
   даже на ПК руки не отслеживаются.
3. **XR Device Simulator** лежит в сцене и попадает в сборку — в шлеме он может
   перехватывать позу/ввод.

## Что изменено в ветке

- `XRConfigurator.cs` — теперь настраивает OpenXR **и для Standalone, и для Android**:
  назначает загрузчик OpenXR, включает `automaticLoading/Running`, включает профили
  `OculusTouch`, `MetaQuestTouchPlus`, `ValveIndex`, `HTCVive`, `MicrosoftMotion`,
  `KHRSimple`, `HPReverbG2` и **Meta Quest Support**, ставит `Single Pass Instanced`.
  Вызывается автоматически из `LabBuilder.BuildAll()`.
- `StripEditorSimulatorOnBuild.cs` — при **сборке игрока** удаляет объект `XR Device Simulator`
  из сцены (в Play-режиме редактора он остаётся для проверки без шлема). Плюс
  `EditorOnlySimulator` как подстраховка на рантайме.
- `XrBootCheck.cs` — пишет в лог, найден ли реальный HMD; если нет — подсказывает, что
  чинить (раньше это была «тихая» чёрный экран).
- `LabBuilder.CreateBaseScene` — ставит плоский ambient и добавляет объект `XR_Diagnostics`.

## Как применить

Настройки XR записываются, когда отрабатывает `XRConfigurator.Configure()`, а он
вызывается из сборки сцен. Поэтому:

```bat
%UNITY% -batchmode -nographics -quit -projectPath %PROJ% -executeMethod LabBuilder.BuildAll -logFile build.log
```

(или в редакторе: **Tools → Rebuild Lab Scenes**). После этого `Assets/XR/...` будет
содержать настройки для Standalone и Android, а в логах будет
`[XRConfigurator] OpenXR configured for Standalone + Android`.

## Как собрать и проверить на шлеме

### A. ПК-VR (Windows, Standalone) — SteamVR / Windows Mixed Reality / Quest Link
1. Установи **OpenXR-рантайм** и сделай его активным: SteamVR (Settings → OpenXR → Set as OpenXR Runtime)
   или *Windows Mixed Reality OpenXR*.
2. В Unity: `Edit → Project Settings → XR Plug-in Management` — на вкладке **Windows** галочка **OpenXR**.
3. `File → Build Settings` → **Windows** → Build & Run (или Play — с подключённым шлемом).
4. Надень шлем: должна быть комната детсада; контроллеры (руки) отслеживаются, телепорт/захват работают.

### B. Автономный Quest (Android/APK)
1. Unity: `File → Build Settings` → **Android** → Switch Platform.
2. `Project Settings → Player → Android`:
   - Minimum API Level ≥ 29, Scripting Backend **IL2CPP**, Target Architectures **ARM64**;
   - Graphics APIs: **Vulkan** (или GLES3).
3. `XR Plug-in Management → Android` — галочка **OpenXR** (после применения ветки она уже включена скриптом).
4. Подключи Quest по USB (Developer Mode), `Build And Run` (или собери APK и поставь через SideQuest/adb).
5. Надень шлем: сцена видна, контроллеры работают.

## Диагностика

- После запуска смотри `adb logcat -s Unity` (Quest) или Editor Console: строка
  `[XrBootCheck] XR HMD active: ...`. Если там предупреждение — HMD не стартовал
  (проверь галочку OpenXR под нужной платформой и OpenXR-рантайм).
- Если на ПК Play в редакторе пусто — это не шлем; смотри `docs/WITHOUT_HEADSET.md`.

## Версия Unity

Проект сейчас `6000.6.10f1` (`ProjectSettings/ProjectVersion.txt`). Для сдачи нужна
**6000.3.x** — при переходе на 6000.3 сначала подтяни совместимые версии пакетов и
пометь редактор в `ProjectVersion.txt`. Это отдельный шаг (см. задачу про 6000.3).
