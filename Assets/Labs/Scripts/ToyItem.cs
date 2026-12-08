using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Игрушка, которую игрок должен положить в коробку (ЛР6). Запоминает стартовое
// положение, чтобы тренажёр мог вернуть её на место для новой попытки, и сообщает,
// находится ли она сейчас в руке.
[RequireComponent(typeof(XRGrabInteractable))]
public class ToyItem : MonoBehaviour
{
    public Vector3 startPosition;                          // Стартовая позиция игрушки.
    public Quaternion startRotation = Quaternion.identity; // Стартовый поворот игрушки.

    XRGrabInteractable m_Grab; // Кэш компонента захвата.
    Rigidbody m_Body;          // Кэш физического тела.

    // Ленивое получение компонента захвата (ищется один раз при первом обращении).
    XRGrabInteractable Grab
    {
        get
        {
            if (m_Grab == null)
                m_Grab = GetComponent<XRGrabInteractable>();
            return m_Grab;
        }
    }

    // Находится ли игрушка в руке (выбрана интерактором).
    public bool IsHeld => Grab != null && Grab.isSelected;

    // Запоминает текущее положение как стартовое.
    public void CaptureStart()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    // Визуальный центр игрушки (по границам рендереров), независимо от положения пивота.
    public Vector3 Center()
    {
        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return transform.position;

        // Объединяем границы всех рендереров и возвращаем центр объединённых границ.
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds.center;
    }

    // Возвращает игрушку на стартовое положение (для новой попытки).
    public void ResetToStart()
    {
        // Если игрушку держат — принудительно отменяем захват.
        if (Grab != null && Grab.isSelected && Grab.interactionManager != null)
            Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)Grab);

        // Ставим на стартовую позицию/поворот.
        transform.SetPositionAndRotation(startPosition, startRotation);

        // Обнуляем скорости, чтобы игрушка не «улетела» из-за накопленной физики.
        if (m_Body == null)
            m_Body = GetComponent<Rigidbody>();
        if (m_Body != null && !m_Body.isKinematic)
        {
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
        }
    }
}
