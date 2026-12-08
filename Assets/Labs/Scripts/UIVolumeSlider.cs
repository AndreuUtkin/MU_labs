using UnityEngine;
using UnityEngine.UI;

// Связывает UI-слайдер с общей громкостью: значение слайдера (0..1) задаёт
// громкость всех звуков через AudioListener.volume.
[RequireComponent(typeof(Slider))]
public class UIVolumeSlider : MonoBehaviour
{
    Slider m_Slider; // Кэш слайдера.

    void Awake()
    {
        m_Slider = GetComponent<Slider>();
        m_Slider.onValueChanged.AddListener(OnChanged);
        OnChanged(m_Slider.value); // Применяем начальное значение.
    }

    void OnDestroy()
    {
        if (m_Slider != null)
            m_Slider.onValueChanged.RemoveListener(OnChanged);
    }

    // При изменении слайдера задаём общую громкость (с ограничением в диапазон 0..1).
    void OnChanged(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
    }
}
