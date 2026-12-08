using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// ЛР6: обратная связь для игрушек задания.
// Проигрывает музыку при захвате игрушки и заставляет её светиться, пока она лежит
// внутри коробки (в том же объёме, по которому тренажёр начисляет баллы), чтобы игрок
// сразу видел, что игрушка положена правильно.
public class ToyFeedback : MonoBehaviour
{
    [Tooltip("Компонент захвата игрушки.")]
    public XRGrabInteractable grab;
    [Tooltip("Триггер-объём, задающий внутреннюю область коробки.")]
    public BoxCollider boxZone;
    [Tooltip("Общий AudioSource для музыки захвата.")]
    public AudioSource audioSource;
    [Tooltip("Музыка, которая играет при захвате игрушки.")]
    public AudioClip grabMusic;
    [Tooltip("Рендерер, получающий свечение (эмиссию).")]
    public Renderer targetRenderer;
    public Color glowColor = new Color(1f, 0.85f, 0.3f); // Цвет свечения.
    public float glowIntensity = 1.5f;                   // Интенсивность свечения.

    Material m_Material; // Материал, которому назначаем эмиссию.
    bool m_Glowing;      // Светится ли игрушка сейчас (чтобы не обновлять материал зря).

    void Awake()
    {
        // Автопоиск компонентов, если не заданы в инспекторе.
        if (grab == null)
            grab = GetComponent<XRGrabInteractable>();
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        // Подписываемся на захват/отпускание.
        if (grab != null)
        {
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        // Готовим материал: включаем эмиссию и гасим её в ноль (по умолчанию не светится).
        if (targetRenderer != null)
        {
            m_Material = targetRenderer.material;
            m_Material.EnableKeyword("_EMISSION");
            m_Material.SetColor("_EmissionColor", Color.black);
        }
    }

    void OnDestroy()
    {
        // Отписываемся от событий.
        if (grab == null)
            return;
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
    }

    // При захвате проигрываем музыку (если заданы источник и клип).
    void OnGrabbed(SelectEnterEventArgs args)
    {
        if (audioSource != null && grabMusic != null)
            audioSource.PlayOneShot(grabMusic);
    }

    void OnReleased(SelectExitEventArgs args)
    {
        // Отдельной реакции на отпускание нет: свечение включится/выключится в Update().
    }

    void Update()
    {
        if (m_Material == null)
            return;

        // Проверяем, лежит ли игрушка в коробке; если состояние не изменилось — ничего не делаем.
        var glowing = IsInBox();
        if (glowing == m_Glowing)
            return;

        // Состояние изменилось — включаем или гасим свечение.
        m_Glowing = glowing;
        m_Material.EnableKeyword("_EMISSION");
        m_Material.SetColor("_EmissionColor", glowing ? glowColor * glowIntensity : Color.black);
    }

    // Игрушка светится только пока она внутри объёма коробки и не находится в руке.
    bool IsInBox()
    {
        if (boxZone == null || grab == null || grab.isSelected)
            return false;

        // Берём визуальный центр игрушки (по границам рендерера) либо её позицию.
        var center = targetRenderer != null ? targetRenderer.bounds.center : transform.position;
        // Переводим в локальные координаты бокса и проверяем попадание в границы.
        var local = boxZone.transform.InverseTransformPoint(center) - boxZone.center;
        var half = boxZone.size * 0.5f;
        return Mathf.Abs(local.x) <= half.x &&
               Mathf.Abs(local.y) <= half.y &&
               Mathf.Abs(local.z) <= half.z;
    }
}
