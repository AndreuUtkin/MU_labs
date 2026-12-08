using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// Меню переключения лабораторных работ прямо внутри VR. Строит World Space Canvas
// (канвас, существующий в 3D-мире) и вешает его на свободную правую часть северной
// (+Z) стены комнаты. Стену ищет через объект "Room" и рейкаст к её поверхности.
// Если стену найти не удалось — ставит меню перед игроком «в воздухе».
public class LabSceneMenu : MonoBehaviour
{
    // Один пункт меню: подпись на кнопке и имя сцены для загрузки.
    struct Item
    {
        public string label;
        public string scene;
    }

    // Список лабораторных: подпись и имя сцены (должны совпадать с Build Settings).
    static readonly Item[] Items =
    {
        new Item { label = "ЛР1 — Настройка XR",    scene = "Lab1_Setup" },
        new Item { label = "ЛР2 — Локомоция",       scene = "Lab2_Locomotion" },
        new Item { label = "ЛР3 — Интерактивность", scene = "Lab3_Interaction" },
        new Item { label = "ЛР4 — VR-интерфейс",    scene = "Lab4_UI" },
        new Item { label = "ЛР4 — Главное меню",    scene = "Lab4_Menu" },
        new Item { label = "ЛР5 — Скрипты",         scene = "Lab5_Scripting" },
        new Item { label = "ЛР6 — Тренажёр",        scene = "Lab6_Trainer" },
    };

    Font m_Font; // Шрифт для текста меню.

    void Start()
    {
        Build(); // Собираем меню при старте сцены.
    }

    void Build()
    {
        // Загружаем шрифт (кастомный, иначе встроенный запасной вариант).
        m_Font = Resources.Load<Font>("LiberationSans");
        if (m_Font == null)
            m_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Определяем место и ориентацию меню: сначала пробуем стену, иначе — перед камерой.
        if (!TryGetWallSpot(out var position, out var rotation))
        {
            if (!TryGetViewSpot(out position, out rotation))
                return; // Не нашли куда поставить — выходим.
        }

        // Создаём корневой объект меню с World Space Canvas.
        var root = new GameObject("LabSceneMenu_Canvas");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;   // Канвас существует в 3D-мире.
        canvas.worldCamera = Camera.main;
        root.AddComponent<CanvasScaler>();
        root.AddComponent<TrackedDeviceGraphicRaycaster>(); // Позволяет «нажимать» на UI XR-лучом.

        // Настраиваем прямоугольник канваса и размещаем его в мире (масштаб ~1.6 мм на пиксель).
        var rt = root.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600f, 860f);
        root.transform.localScale = Vector3.one * 0.0016f;
        root.transform.SetPositionAndRotation(position, rotation);

        // Тёмный полупрозрачный фон меню.
        var bg = NewRect("Background", rt, Vector2.zero, new Vector2(600f, 860f));
        bg.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.10f, 0.96f);

        // Заголовок.
        var title = NewRect("Title", rt, new Vector2(0f, 380f), new Vector2(560f, 56f));
        var titleText = title.gameObject.AddComponent<Text>();
        titleText.text = "Переключение лабораторных";
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.font = m_Font;
        titleText.fontSize = 32;
        titleText.color = Color.white;
        titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
        titleText.verticalOverflow = VerticalWrapMode.Overflow;

        // Раскладываем кнопки лабораторных сверху вниз с фиксированным шагом.
        const float startY = 300f;
        const float step = 96f;
        for (var i = 0; i < Items.Length; i++)
        {
            var item = Items[i];
            var buttonGo = MakeButton(rt, item.label, new Vector2(0f, startY - i * step), new Vector2(540f, 80f));
            var sceneName = item.scene; // Локальная копия для замыкания (иначе все кнопки грузили бы последнюю сцену).
            buttonGo.GetComponent<Button>().onClick.AddListener(() => SceneManager.LoadScene(sceneName));
        }
    }

    // Ищем место на правой стороне северной (+Z) стены комнаты.
    static bool TryGetWallSpot(out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (!TryGetRoomBounds(out var bounds))
            return false;

        // X — центр + смещение вправо, но не ближе 0.8 м к боковым стенам.
        var x = Mathf.Clamp(bounds.center.x + 2.0f, bounds.min.x + 0.8f, bounds.max.x - 0.8f);
        var z = bounds.max.z - 0.06f; // Чуть отступить от внутренней поверхности северной стены.
        position = new Vector3(x, 1.55f, z); // Высота ~1.55 м (уровень глаз).
        rotation = Quaternion.identity; // «Лицо» канваса (-Z) смотрит внутрь комнаты.
        return true;
    }

    // Внутренние размеры комнаты берём по кубу Floor (он точно совпадает с комнатой),
    // иначе — по всей иерархии объекта "Room".
    static bool TryGetRoomBounds(out Bounds bounds)
    {
        var floor = GameObject.Find("Floor");
        if (floor != null)
        {
            var floorRenderer = floor.GetComponent<Renderer>();
            if (floorRenderer != null)
            {
                bounds = floorRenderer.bounds;
                return true;
            }
        }

        var room = GameObject.Find("Room");
        if (room != null)
        {
            var renderers = room.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                // Объединяем границы всех рендереров комнаты в один общий Bounds.
                bounds = renderers[0].bounds;
                for (var i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                return true;
            }
        }

        bounds = default;
        return false;
    }

    // Запасной вариант: ставим меню перед камерой игрока на расстоянии ~1.45 м.
    static bool TryGetViewSpot(out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        var cam = Camera.main;
        if (cam == null)
            return false;

        // Направление «вперёд» камеры, спроецированное на горизонталь (без наклона вверх/вниз).
        var flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f)
            flat = Vector3.forward; // Камера смотрит строго вниз/вверх — берём условное направление.
        flat.Normalize();

        position = cam.transform.position + flat * 1.45f - Vector3.up * 0.15f; // Чуть ниже уровня глаз.
        rotation = Quaternion.LookRotation(flat, Vector3.up); // Развернуть канвас к игроку.
        return true;
    }

    // Вспомогательный метод: создаёт RectTransform с заданным именем, родителем, позицией и размером.
    RectTransform NewRect(string name, RectTransform parent, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); // Привязка по центру родителя.
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        return rect;
    }

    // Создаёт кнопку с фоном и текстом, возвращает её GameObject.
    GameObject MakeButton(RectTransform parent, string label, Vector2 position, Vector2 size)
    {
        var rect = NewRect("Btn_" + label, parent, position, size);
        var image = rect.gameObject.AddComponent<Image>(); // Фон кнопки.
        image.color = new Color(0.16f, 0.20f, 0.28f, 1f);

        // Настраиваем Button и цвета его состояний (обычное/наведение/нажатие/выбор).
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.7f, 0.85f, 1f);
        colors.pressedColor = new Color(0.5f, 0.7f, 0.95f);
        colors.selectedColor = new Color(0.7f, 0.85f, 1f);
        button.colors = colors;

        // Текст на кнопке.
        var textRect = NewRect("Text", rect, Vector2.zero, size);
        var text = textRect.gameObject.AddComponent<Text>();
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
        text.font = m_Font;
        text.fontSize = 28;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return rect.gameObject;
    }
}
