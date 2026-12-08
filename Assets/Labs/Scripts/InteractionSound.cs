using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Проигрывает звуки при взаимодействии с объектом: при захвате, отпускании и
// наведении. Каждый звук проигрывается со слегка случайной высотой тона, чтобы
// одинаковые клики не звучали монотонно. Звук — пространственный (3D).
[RequireComponent(typeof(XRGrabInteractable))]
public class InteractionSound : MonoBehaviour
{
    public AudioClip grabClip;     // Звук захвата.
    public AudioClip releaseClip;  // Звук отпускания.
    public AudioClip hoverClip;    // Звук наведения.
    public float pitchVariance = 0.1f; // Разброс высоты тона (для «естественности»).
    public float minPitch = 0.9f;      // Минимальная высота тона.
    public float maxPitch = 1.1f;      // Максимальная высота тона.

    AudioSource m_Source;       // Источник звука (создаётся при необходимости).
    XRGrabInteractable m_Grab;  // Компонент захвата, чьи события слушаем.

    void Awake()
    {
        // Получаем AudioSource или добавляем его автоматически.
        m_Source = GetComponent<AudioSource>();
        if (m_Source == null)
            m_Source = gameObject.AddComponent<AudioSource>();
        m_Source.playOnAwake = false;  // Не играть звук при появлении объекта.
        m_Source.spatialBlend = 1f;    // 1 = полностью 3D-звук (зависит от положения в пространстве).

        // Подписываемся на захват и отпускание.
        m_Grab = GetComponent<XRGrabInteractable>();
        m_Grab.selectEntered.AddListener(OnGrabbed);
        m_Grab.selectExited.AddListener(OnReleased);

        // Подписываемся на наведение (если компонент поддерживает события hover).
        var interactable = GetComponent<XRBaseInteractable>();
        if (interactable != null)
        {
            interactable.hoverEntered.AddListener(OnHoverEntered);
        }
    }

    void OnDestroy()
    {
        // Отписываемся от всех событий при уничтожении объекта.
        if (m_Grab == null)
            return;
        m_Grab.selectEntered.RemoveListener(OnGrabbed);
        m_Grab.selectExited.RemoveListener(OnReleased);
        var interactable = GetComponent<XRBaseInteractable>();
        if (interactable != null)
        {
            interactable.hoverEntered.RemoveListener(OnHoverEntered);
        }
    }

    void OnGrabbed(SelectEnterEventArgs args) => PlayRandom(grabClip);    // Захват — звук захвата.
    void OnReleased(SelectExitEventArgs args) => PlayRandom(releaseClip);  // Отпускание — звук отпускания.

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        PlayRandom(hoverClip); // Наведение — звук наведения.
    }

    // Проигрывает клип один раз со случайной высотой тона в заданном диапазоне.
    void PlayRandom(AudioClip clip)
    {
        if (clip == null)
            return;

        m_Source.pitch = Random.Range(minPitch, maxPitch);
        m_Source.PlayOneShot(clip);
    }
}
