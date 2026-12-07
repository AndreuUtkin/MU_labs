using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

// In-VR scene switch menu. Mounts a World Space canvas on the free right part of the
// room's north wall (found via the "Room" object + a raycast to the wall surface).
// Falls back to floating in front of the player if no wall can be found.
public class LabSceneMenu : MonoBehaviour
{
    struct Item
    {
        public string label;
        public string scene;
    }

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

    Font m_Font;

    void Start()
    {
        Build();
    }

    void Build()
    {
        m_Font = Resources.Load<Font>("LiberationSans");
        if (m_Font == null)
            m_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (!TryGetWallSpot(out var position, out var rotation))
        {
            if (!TryGetViewSpot(out position, out rotation))
                return;
        }

        var root = new GameObject("LabSceneMenu_Canvas");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        root.AddComponent<CanvasScaler>();
        root.AddComponent<TrackedDeviceGraphicRaycaster>();

        var rt = root.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600f, 860f);
        root.transform.localScale = Vector3.one * 0.0016f;
        root.transform.SetPositionAndRotation(position, rotation);

        var bg = NewRect("Background", rt, Vector2.zero, new Vector2(600f, 860f));
        bg.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.10f, 0.96f);

        var title = NewRect("Title", rt, new Vector2(0f, 380f), new Vector2(560f, 56f));
        var titleText = title.gameObject.AddComponent<Text>();
        titleText.text = "Переключение лабораторных";
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.font = m_Font;
        titleText.fontSize = 32;
        titleText.color = Color.white;
        titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
        titleText.verticalOverflow = VerticalWrapMode.Overflow;

        const float startY = 300f;
        const float step = 96f;
        for (var i = 0; i < Items.Length; i++)
        {
            var item = Items[i];
            var buttonGo = MakeButton(rt, item.label, new Vector2(0f, startY - i * step), new Vector2(540f, 80f));
            var sceneName = item.scene;
            buttonGo.GetComponent<Button>().onClick.AddListener(() => SceneManager.LoadScene(sceneName));
        }
    }

    // Mount on the right side of the room's north (+Z) wall.
    static bool TryGetWallSpot(out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        if (!TryGetRoomBounds(out var bounds))
            return false;

        var x = Mathf.Clamp(bounds.center.x + 2.0f, bounds.min.x + 0.8f, bounds.max.x - 0.8f);
        var z = bounds.max.z - 0.06f; // north wall interior surface
        position = new Vector3(x, 1.55f, z);
        rotation = Quaternion.identity; // canvas front (-Z) faces into the room
        return true;
    }

    // Interior extents of the room come from the Floor cube (spans exactly the room),
    // falling back to the whole "Room" hierarchy.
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
                bounds = renderers[0].bounds;
                for (var i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                return true;
            }
        }

        bounds = default;
        return false;
    }

    static bool TryGetViewSpot(out Vector3 position, out Quaternion rotation)
    {
        position = Vector3.zero;
        rotation = Quaternion.identity;

        var cam = Camera.main;
        if (cam == null)
            return false;

        var flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        if (flat.sqrMagnitude < 0.0001f)
            flat = Vector3.forward;
        flat.Normalize();

        position = cam.transform.position + flat * 1.45f - Vector3.up * 0.15f;
        rotation = Quaternion.LookRotation(flat, Vector3.up);
        return true;
    }

    RectTransform NewRect(string name, RectTransform parent, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        return rect;
    }

    GameObject MakeButton(RectTransform parent, string label, Vector2 position, Vector2 size)
    {
        var rect = NewRect("Btn_" + label, parent, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.16f, 0.20f, 0.28f, 1f);

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.7f, 0.85f, 1f);
        colors.pressedColor = new Color(0.5f, 0.7f, 0.95f);
        colors.selectedColor = new Color(0.7f, 0.85f, 1f);
        button.colors = colors;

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
