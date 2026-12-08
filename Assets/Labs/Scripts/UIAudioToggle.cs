using UnityEngine;
using UnityEngine.UI;

// Связывает UI-переключатель (Toggle) со звуком: включает/выключает звук
// (mute) у указанного AudioSource. При старте сразу применяет текущее состояние.
[RequireComponent(typeof(Toggle))]
public class UIAudioToggle : MonoBehaviour
{
    public AudioSource target; // Источник звука, которым управляем.

    Toggle m_Toggle; // Кэш переключателя.

    void Awake()
    {
        m_Toggle = GetComponent<Toggle>();
        m_Toggle.onValueChanged.AddListener(OnChanged);
        OnChanged(m_Toggle.isOn); // Применяем начальное значение.
    }

    void OnDestroy()
    {
        if (m_Toggle != null)
            m_Toggle.onValueChanged.RemoveListener(OnChanged);
    }

    // Переключение: Toggle включён — звук не заглушён, выключен — заглушён.
    void OnChanged(bool on)
    {
        if (target != null)
            target.mute = !on;
    }
}
