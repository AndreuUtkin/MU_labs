using UnityEngine;
using UnityEngine.UI;

// Связывает UI-переключатель (Toggle) со светом: включает/выключает заданный Light
// и красит индикатор (зелёный при включении, красный при выключении).
[RequireComponent(typeof(Toggle))]
public class UILightToggle : MonoBehaviour
{
    public Light targetLight;   // Источник света, которым управляем.
    public Renderer indicator;  // Индикатор состояния (необязательно).

    Toggle m_Toggle; // Кэш переключателя.

    void Awake()
    {
        m_Toggle = GetComponent<Toggle>();
        m_Toggle.onValueChanged.AddListener(OnChanged);
        OnChanged(m_Toggle.isOn); // Применяем начальное состояние.
    }

    void OnDestroy()
    {
        if (m_Toggle != null)
            m_Toggle.onValueChanged.RemoveListener(OnChanged);
    }

    // Включение/выключение света и подкраска индикатора.
    void OnChanged(bool on)
    {
        if (targetLight != null)
            targetLight.enabled = on;

        if (indicator != null)
            indicator.material.color = on ? new Color(0.2f, 0.9f, 0.3f) : new Color(0.3f, 0.1f, 0.1f);
    }
}
