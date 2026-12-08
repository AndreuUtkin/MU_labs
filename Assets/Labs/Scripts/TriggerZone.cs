using UnityEngine;

// Триггер-зона: реагирует на вход/выход объекта (например, игрока), зажигает
// индикатор и плавно меняет цвет визуального объекта, пока кто-то находится внутри.
public class TriggerZone : MonoBehaviour
{
    public IndicatorLight indicator;                        // Индикатор, зажигаемый при входе.
    public Renderer visual;                                 // Визуальный объект, меняющий цвет.
    public Color enterColor = new Color(0.2f, 0.6f, 1f);    // Цвет объекта, пока кто-то в зоне.
    public float colorLerpSpeed = 6f;                       // Скорость плавной смены цвета.

    Material m_VisualMaterial; // Материал визуального объекта.
    Color m_BaseColor;         // Исходный цвет материала.
    bool m_InZone;             // Находится ли сейчас кто-то в зоне.

    void Awake()
    {
        // Если визуальный объект не задан — берём рендерер этого же объекта.
        if (visual == null)
            visual = GetComponent<Renderer>();
        if (visual != null)
        {
            m_VisualMaterial = visual.material;
            m_BaseColor = m_VisualMaterial.color;
        }
    }

    // Кто-то вошёл в зону.
    void OnTriggerEnter(Collider other)
    {
        m_InZone = true;
        if (indicator != null)
            indicator.SetOn(true);
    }

    // Кто-то вышел из зоны.
    void OnTriggerExit(Collider other)
    {
        m_InZone = false;
        if (indicator != null)
            indicator.SetOn(false);
    }

    void Update()
    {
        if (m_VisualMaterial == null)
            return;

        // Плавно ведём цвет к целевому: цвет входа, если кто-то внутри, иначе — исходный.
        var target = m_InZone ? enterColor : m_BaseColor;
        m_VisualMaterial.color = Color.Lerp(m_VisualMaterial.color, target, Time.deltaTime * colorLerpSpeed);
    }
}
