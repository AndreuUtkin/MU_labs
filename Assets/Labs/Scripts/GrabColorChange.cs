using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Красит объект при захвате (grab) рукой/контроллером и плавно возвращает исходный
// цвет после отпускания. Все материалы дочерних рендереров сохраняются, чтобы вернуть
// их «родной» цвет.
[RequireComponent(typeof(XRGrabInteractable))] // Без XRGrabInteractable скрипт не имеет смысла.
public class GrabColorChange : MonoBehaviour
{
    public Color highlightColor = Color.green; // Цвет, в который объект красится при захвате.
    public Color returnColor = Color.white;    // Цвет, в который объект красится после отпускания.
    public float transitionSpeed = 10f;        // Скорость плавного перехода цвета (чем больше — тем резче).
    public bool useLerpReturn = true;          // true — плавно (Lerp), false — мгновенно менять цвет.

    XRGrabInteractable m_Grab;   // Компонент захвата, чьи события слушаем.
    Material[] m_Materials;      // Материалы всех рендереров (меняем их цвет).
    Color[] m_Original;          // Исходные (родные) цвета материалов — на случай возврата.
    Color[] m_TargetColors;      // Цвет, к которому сейчас плавно стремимся, для каждого материала.

    void Awake()
    {
        m_Grab = GetComponent<XRGrabInteractable>();

        // Собираем все рендереры объекта и его детей, запоминаем материал и исходный цвет каждого.
        var renderers = GetComponentsInChildren<Renderer>();
        m_Materials = new Material[renderers.Length];
        m_Original = new Color[renderers.Length];
        m_TargetColors = new Color[renderers.Length];
        for (var i = 0; i < renderers.Length; i++)
        {
            m_Materials[i] = renderers[i].material;       // .material создаёт уникальный экземпляр материала.
            m_Original[i] = m_Materials[i].color;
            m_TargetColors[i] = m_Original[i];            // Пока ни к чему не стремимся — оставляем родной цвет.
        }

        // Подписываемся на события захвата и отпускания.
        m_Grab.selectEntered.AddListener(OnGrabbed);
        m_Grab.selectExited.AddListener(OnReleased);
    }

    void OnDestroy()
    {
        // Отписываемся от событий, чтобы не оставлять «висячих» ссылок.
        if (m_Grab == null)
            return;
        m_Grab.selectEntered.RemoveListener(OnGrabbed);
        m_Grab.selectExited.RemoveListener(OnReleased);
    }

    void OnGrabbed(SelectEnterEventArgs args) => SetHighlight(); // Захватили — целимся в цвет подсветки.
    void OnReleased(SelectExitEventArgs args) => SetReturn();    // Отпустили — целимся в цвет возврата.

    // Задаём целевой цвет для всех материалов — цвет подсветки.
    void SetHighlight()
    {
        for (var i = 0; i < m_Materials.Length; i++)
            m_TargetColors[i] = highlightColor;
    }

    // Задаём целевой цвет для всех материалов — цвет возврата.
    void SetReturn()
    {
        for (var i = 0; i < m_Materials.Length; i++)
            m_TargetColors[i] = returnColor;
    }

    void Update()
    {
        // Каждый кадр двигаем текущий цвет к целевому.
        if (useLerpReturn)
        {
            // Плавное приближение: скорость перехода умножаем на deltaTime (независимость от FPS).
            for (var i = 0; i < m_Materials.Length; i++)
            {
                m_Materials[i].color = Color.Lerp(m_Materials[i].color, m_TargetColors[i], Time.deltaTime * transitionSpeed);
            }
        }
        else
        {
            // Мгновенная установка цвета без промежуточных значений.
            for (var i = 0; i < m_Materials.Length; i++)
            {
                m_Materials[i].color = m_TargetColors[i];
            }
        }
    }
}
