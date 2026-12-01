# Отчёты по лабораторным работам
## «Иммерсивные технологии» — итоговое состояние проекта

Полные оформленные отчёты (титульный лист, цель/задание/ход работы/результат/вывод,
скриншоты) лежат в папке `Reports/` в виде документов Word:
`ЛР1_Отчёт.docx` … `ЛР6_Отчёт.docx`.

Ниже — краткая сводка по каждой работе.

---

## ЛР1. Настройка XR-проекта и импорт моделей
- XR Plug-in Management + OpenXR, XR Interaction Toolkit 3.7.0, Input System; конфигурация воспроизводимо через `XRConfigurator.Configure()`.
- Импорт модели из Blender (`BlenderTable.fbx`).
- Комната 6×6 м из моделей Kenney (окно, дверной проём, пол, потолок, свет).
- Игрок: XR Origin (XR Rig), XR Interaction Manager, XR Device Simulator; `PlayerCollision` (не проходит сквозь стены).
- Дверь на Hinge Joint + ручка на Fixed Joint, трофей-голова медведя на восточной стене, картина `detsad.png` на северной.
- Сцена: `Assets/Labs/Scenes/Lab1_Setup.unity`.

## ЛР1.1. Освещение рабочего места (атомная отрасль)
- Окружение рабочего места на базе сцены `Lab1_Setup` (отдельная сцена не создаётся).
- Освещение: ambient Trilight + направленный ключевой свет (мягкие тени), потолочный свет, рабочий прожектор над столом, заполняющий холодный и тёплый акцентный источники.
- Настройка воспроизводима: `Lab11Setup.Configure` (меню **Tools → Настроить освещение ЛР1.1**), работает с сохранённой сценой и не затрагивает ручную расстановку.
- Отчёт: `Reports/ЛР1.1_Отчёт.docx`.

## ЛР2. Локомоция
- Locomotion Mediator: Dynamic Move Provider, Snap/Dynamic Turn, Teleportation Provider.
- 4 Teleport Anchor + Teleportation Area на полу.
- Изменённый цвет луча интерактора (прилипание к цели).
- Настенная кнопка на северной стене (плоский BoxCollider + `XR Simple Interactable` + `InfoMessageButton`), сообщение над кнопкой.
- Дверь в южном проёме (Hinge Joint + Fixed Joint), захват ручки открывает/закрывает.
- Сцена: `Assets/Labs/Scenes/Lab2_Locomotion.unity`.

## ЛР3. Взаимодействие (Grab, дверь, joint'ы)
- Три захватываемых куба (`XR Grab Interactable`, Velocity Tracking).
- Кнопка-спавнер куба (`SpawnOnSelect`, ограничение `maxObjects`).
- Дверь на Hinge Joint + ручка на Fixed Joint (захват — переключение).
- Сцена: `Assets/Labs/Scenes/Lab3_Interaction.unity`.

## ЛР4. VR-интерфейс и звук
- `Lab4_UI`: World Space Canvas + Tracked Device Graphic Raycaster + XRUIInputModule; кнопки меняют цвет, слайдер оттенка, переключатель света, звук нажатий (`UIButtonEvent`, `UIColorSlider`, `UILightToggle`, `UIButtonSound`).
- `Lab4_Menu`: главное меню — «ЗАПУСТИТЬ» (тренажёр `Lab6_Trainer`), «НАСТРОЙКИ» (панель опций: переключатель звука + слайдер громкости), «ВЫХОД»; звук интерфейса.
- Сцены: `Lab4_UI.unity`, `Lab4_Menu.unity`.

## ЛР5. Скриптовое управление (C#)
- `GrabColorChange` — цвет при захвате/отпускании (плавно).
- `InteractionSound` — звук при захвате/отпускании/наведении (случайный питч).
- `PhysicsForceOnGrab` — `GetComponent<Rigidbody>`, изменение массы и силы; живая подпись массы.
- `HoverScale` — масштаб при наведении (AnimationCurve).
- Сцена: `Assets/Labs/Scenes/Lab5_Scripting.unity`.

## ЛР6. Тренажёр «Уборка игрушек» (супер-лаба)
- 4 игрушки (3 куба + мяч) нужно перенести в коробку; зона `Toy_Box_Zone` определяет «в коробке».
- Подсчёт при нажатии «ПРОВЕРИТЬ»: 25 баллов за игрушку → до 100 баллов; оценка; «ЗАНОВО» возвращает игрушки; «В МЕНЮ» грузит `Lab4_Menu`.
- Живой счётчик «В коробке сейчас: N/4».
- `ToyFeedback`: музыка при захвате и подсветка (emission) игрушки в коробке.
- Дополнительно: дверь на Hinge Joint + Fixed Joint, 6 Teleport Anchor, `PlayerCollision`, звук интерфейса, трофей-мишка и картина на стенах.
- Сцена: `Assets/Labs/Scenes/Lab6_Trainer.unity`.

---

## Инструменты качества
- Сцены собираются скриптом `LabBuilder.cs` (**Tools → Rebuild Lab Scenes**), сцены вручную не правятся.
- `SceneValidator.ValidateAll` — проверка механик и отсутствия потерянных скриптов/материалов (exit code 1 при провале).
- `PlayerCollisionQA`, `ScreenshotQA`, `NavigationQA`, `ToyTrainerQA`, `SceneDump`, `SceneScreenshot` — поведенческие и пиксельные проверки, выгрузка и скриншоты.
- Скриншоты для отчётов: `Assets/Screenshots/` (генерируются `SceneScreenshot.CaptureAll`).
