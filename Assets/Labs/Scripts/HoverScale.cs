using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Увеличивает объект при наведении (hover) на него контроллером/лучом — простая
// визуальная подсказка «на меня можно нажать/указать». Размер меняется плавно
// по анимационной кривой и возвращается к исходному, когда наведение пропадает.
[RequireComponent(typeof(XRSimpleInteractable))]
public class HoverScale : MonoBehaviour
{
    public float hoverScale = 1.25f;   // Во сколько раз увеличивать объект при наведении.
    public float transitionSpeed = 8f; // Скорость изменения размера.
    public AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); // Кривая сглаживания анимации.

    Vector3 m_OriginalScale; // Исходный масштаб объекта.
    bool m_Hovered;          // Наведён ли сейчас на объект.
    float m_T;               // Текущий прогресс анимации: 0 — обычный размер, 1 — увеличенный.

    void Awake()
    {
        m_OriginalScale = transform.localScale;

        // Подписываемся на вход/выход наведения.
        var interactable = GetComponent<XRSimpleInteractable>();
        interactable.hoverEntered.AddListener(OnHoverEnter);
        interactable.hoverExited.AddListener(OnHoverExit);
    }

    void OnHoverEnter(HoverEnterEventArgs args) => m_Hovered = true;  // Наведение началось.
    void OnHoverExit(HoverExitEventArgs args) => m_Hovered = false;   // Наведение закончилось.

    void Update()
    {
        // Цель прогресса: 1 при наведении, 0 без него. Двигаемся к ней с заданной скоростью.
        float target = m_Hovered ? 1f : 0f;
        m_T = Mathf.MoveTowards(m_T, target, Time.deltaTime * transitionSpeed);

        // Прогоняем прогресс через кривую и плавно интерполируем масштаб между обычным и увеличенным.
        float curve = scaleCurve.Evaluate(m_T);
        transform.localScale = Vector3.Lerp(m_OriginalScale, m_OriginalScale * hoverScale, curve);
    }
}
