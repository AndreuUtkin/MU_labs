using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Кнопка «показать/скрыть сообщение». По нажатию (select) показывает объект-сообщение
// (например, панель с текстом). В режиме toggle — переключает видимость, иначе —
// показывает на заданное время и затем автоматически скрывает.
[RequireComponent(typeof(XRSimpleInteractable))]
public class InfoMessageButton : MonoBehaviour
{
    public GameObject messageObject;   // Объект-сообщение, который показываем/скрываем.
    public bool toggle = true;         // true — переключение по клику; false — показ с автоскрытием.
    public float autoHideDelay = 2f;   // Через сколько секунд скрыть сообщение (если toggle выключен).

    float m_HideAt = -1f; // Время (Time.time), когда надо скрыть сообщение; -1 — скрытие не запланировано.

    void Awake()
    {
        var interactable = GetComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(OnPressed);

        // При старте сообщение скрыто.
        if (messageObject != null)
            messageObject.SetActive(false);
    }

    // Обработчик нажатия: решает, показать/скрыть сообщение или показать с автоскрытием.
    void OnPressed(SelectEnterEventArgs args)
    {
        if (messageObject == null)
            return;

        if (toggle)
        {
            // Переключаем видимость; таймер автоскрытия не нужен.
            messageObject.SetActive(!messageObject.activeSelf);
            m_HideAt = -1f;
        }
        else
        {
            // Показываем сообщение и, если задана задержка, планируем его скрыть.
            messageObject.SetActive(true);
            m_HideAt = autoHideDelay > 0f ? Time.time + autoHideDelay : -1f;
        }
    }

    void Update()
    {
        // Если запланировано скрытие и время пришло — прячем сообщение.
        if (m_HideAt > 0f && Time.time >= m_HideAt)
        {
            messageObject.SetActive(false);
            m_HideAt = -1f;
        }
    }
}
