using UnityEngine;
using UnityEngine.UI;

// Проигрывает звук клика при нажатии UI-кнопки. Если задан AudioSource —
// играет через него; иначе — через временный источник в позиции камеры.
[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    public AudioClip clip;        // Звук клика.
    public AudioSource source;    // Источник звука (необязательно).
    public float volume = 0.7f;   // Громкость клика.

    Button m_Button; // Кэш кнопки.

    void Awake()
    {
        m_Button = GetComponent<Button>();
        m_Button.onClick.AddListener(Play);
    }

    void OnDestroy()
    {
        if (m_Button != null)
            m_Button.onClick.RemoveListener(Play);
    }

    // Воспроизведение клика.
    void Play()
    {
        if (clip == null)
            return;

        if (source != null)
        {
            // Через переданный источник звука.
            source.PlayOneShot(clip, volume);
        }
        else
        {
            // Иначе — разовый звук в позиции камеры (или самого объекта, если камеры нет).
            AudioSource.PlayClipAtPoint(clip, Camera.main != null ? Camera.main.transform.position : transform.position, volume);
        }
    }
}
