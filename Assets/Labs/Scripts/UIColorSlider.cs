using UnityEngine;
using UnityEngine.UI;

// Связывает UI-слайдер с цветом объекта: положение слайдера переводится в оттенок
// (hue) в заданном диапазоне, а насыщенность и яркость задаются полями.
[RequireComponent(typeof(Slider))]
public class UIColorSlider : MonoBehaviour
{
    public Renderer target;       // Объект, чей цвет меняем.
    public float minHue;          // Минимальный оттенок (0..1).
    public float maxHue = 1f;     // Максимальный оттенок (0..1).
    public float saturation = 0.85f; // Насыщенность цвета (0..1).
    public float brightness = 0.9f;  // Яркость цвета (0..1).

    Slider m_Slider; // Кэш слайдера.

    void Awake()
    {
        m_Slider = GetComponent<Slider>();
        m_Slider.onValueChanged.AddListener(OnChanged);
    }

    void OnDestroy()
    {
        if (m_Slider != null)
            m_Slider.onValueChanged.RemoveListener(OnChanged);
    }

    // При изменении слайдера пересчитываем и применяем цвет.
    void OnChanged(float value)
    {
        if (target == null)
            return;

        // Переводим значение слайдера в диапазон 0..1 и линейно интерполируем оттенок.
        var t = Mathf.InverseLerp(m_Slider.minValue, m_Slider.maxValue, value);
        target.material.color = Color.HSVToRGB(Mathf.Lerp(minHue, maxHue, t), saturation, brightness);
    }
}
