using UnityEngine;

// Индикаторная лампочка: зажигает/гасит материал объекта, умеет мигать и
// автоматически выключаться через заданную задержку. Цвет «включено»/«выключено»
// задаётся в инспекторе, свечение делается через эмиссию материала.
public class IndicatorLight : MonoBehaviour
{
    public Color offColor = new Color(0.25f, 0.05f, 0.05f); // Цвет выключенной лампы.
    public Color onColor = new Color(0.1f, 0.9f, 0.2f);     // Цвет включённой лампы.
    public bool initialState;   // Начальное состояние (включена ли лампа при старте).
    public bool blinking;       // Мигать ли, пока лампа включена.
    public float blinkRate = 2f; // Частота мигания (переключений в секунду).
    public bool autoReset;      // Автоматически ли выключать лампу.
    public float resetDelay = 2f; // Через сколько секунд после включения выключить (при autoReset).

    Material m_Material;   // Материал лампы (меняем его цвет и эмиссию).
    bool m_On;             // Логическое состояние: включена ли лампа (без учёта фазы мигания).
    bool m_BlinkPhase = true; // Текущая фаза мигания: true — яркая, false — тусклая.
    float m_BlinkTimer;    // Накопленное время для следующего переключения мигания.
    float m_ResetTimer;    // Накопленное время для авто-выключения.

    /// <summary>True, пока индикатор зажжён (до применения фазы мигания).</summary>
    public bool IsOn => m_On;

    void Awake()
    {
        // Берём материал рендерера, если он есть (иначе лампа просто не будет светиться).
        var renderer = GetComponent<Renderer>();
        if (renderer != null)
            m_Material = renderer.material;
        m_On = initialState;
        Apply(); // Применяем начальное состояние к материалу.
    }

    // Применяет текущее состояние (m_On) к цвету и эмиссии материала.
    void Apply()
    {
        if (m_Material == null)
            return;
        var color = m_On ? onColor : offColor;
        m_Material.color = color;
        m_Material.EnableKeyword("_EMISSION"); // Включаем свечение в шейдере.
        m_Material.SetColor("_EmissionColor", color * (m_On ? 1.5f : 0.15f)); // Ярче при включении, тускло при выключении.
    }

    // Принудительно включает/выключает лампу, сбрасывая таймеры мигания и авто-выключения.
    public void SetOn(bool on)
    {
        m_On = on;
        m_ResetTimer = 0f;
        m_BlinkTimer = 0f;
        m_BlinkPhase = true;
        Apply();
    }

    public void Toggle() => SetOn(!m_On); // Переключить состояние.

    void Update()
    {
        // Логика мигания: работает, только если мигание включено и лампа сейчас горит.
        if (blinking && m_On && m_Material != null)
        {
            m_BlinkTimer += Time.deltaTime;
            var period = 1f / Mathf.Max(0.01f, blinkRate); // Период одного «тика» мигания (защита от деления на 0).
            if (m_BlinkTimer >= period)
            {
                m_BlinkTimer -= period;          // Оставляем «излишек» времени для точности.
                m_BlinkPhase = !m_BlinkPhase;    // Переключаем фазу яркая/тусклая.
                var color = m_BlinkPhase ? onColor : offColor;
                m_Material.color = color;
                m_Material.EnableKeyword("_EMISSION");
                m_Material.SetColor("_EmissionColor", color * (m_BlinkPhase ? 1.5f : 0.15f));
            }
        }

        // Авто-выключение: если включено и лампа горит — считаем время и гасим по истечении задержки.
        if (autoReset && m_On)
        {
            m_ResetTimer += Time.deltaTime;
            if (m_ResetTimer >= resetDelay)
                SetOn(false);
        }
    }
}
