using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// ЛР6: feedback for the task toys.
// Plays music when the toy is grabbed and makes it glow while it rests inside the
// toy box (the same volume the trainer scores), so the player can see at a glance
// that a toy has been placed correctly.
public class ToyFeedback : MonoBehaviour
{
    [Tooltip("Grab interactable of the toy.")]
    public XRGrabInteractable grab;
    [Tooltip("Trigger volume that defines the inside of the toy box.")]
    public BoxCollider boxZone;
    [Tooltip("Shared audio source used for the grab music.")]
    public AudioSource audioSource;
    [Tooltip("Music played when the toy is grabbed.")]
    public AudioClip grabMusic;
    [Tooltip("Renderer that receives the emissive glow.")]
    public Renderer targetRenderer;
    public Color glowColor = new Color(1f, 0.85f, 0.3f);
    public float glowIntensity = 1.5f;

    Material m_Material;
    bool m_Glowing;

    void Awake()
    {
        if (grab == null)
            grab = GetComponent<XRGrabInteractable>();
        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        if (grab != null)
        {
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        if (targetRenderer != null)
        {
            m_Material = targetRenderer.material;
            m_Material.EnableKeyword("_EMISSION");
            m_Material.SetColor("_EmissionColor", Color.black);
        }
    }

    void OnDestroy()
    {
        if (grab == null)
            return;
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        if (audioSource != null && grabMusic != null)
            audioSource.PlayOneShot(grabMusic);
    }

    void OnReleased(SelectExitEventArgs args)
    {
    }

    void Update()
    {
        if (m_Material == null)
            return;

        var glowing = IsInBox();
        if (glowing == m_Glowing)
            return;

        m_Glowing = glowing;
        m_Material.EnableKeyword("_EMISSION");
        m_Material.SetColor("_EmissionColor", glowing ? glowColor * glowIntensity : Color.black);
    }

    // A toy glows only while it is inside the box volume and not being held.
    bool IsInBox()
    {
        if (boxZone == null || grab == null || grab.isSelected)
            return false;

        var center = targetRenderer != null ? targetRenderer.bounds.center : transform.position;
        var local = boxZone.transform.InverseTransformPoint(center) - boxZone.center;
        var half = boxZone.size * 0.5f;
        return Mathf.Abs(local.x) <= half.x &&
               Mathf.Abs(local.y) <= half.y &&
               Mathf.Abs(local.z) <= half.z;
    }
}
