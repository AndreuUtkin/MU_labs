using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// GetComponent demo: switching mass on grab + applying a force, with the current
// mass mirrored on a world-space label next to the object (ЛР5).
[RequireComponent(typeof(XRGrabInteractable))]
public class PhysicsForceOnGrab : MonoBehaviour
{
    public float massOnGrab = 5f;
    public float pushForce = 3f;
    public ForceMode pushForceMode = ForceMode.Impulse;
    public Vector3 pushDirection = Vector3.up;
    public bool restoreMass = true;
    public float massRestoreSpeed = 4f;

    [Tooltip("World-space label showing the current mass (optional).")]
    public Text massLabel;
    public string labelFormat = "Масса: {0:0.0} кг";

    XRGrabInteractable m_Grab;
    Rigidbody m_Body;
    float m_OriginalMass;
    bool m_Grabbed;
    float m_RestoreTimer;
    float m_ShownMass = -1f;

    public float CurrentMass => m_Body != null ? m_Body.mass : 0f;

    void Awake()
    {
        m_Grab = GetComponent<XRGrabInteractable>();
        m_Body = GetComponent<Rigidbody>();
        if (m_Body == null)
            m_Body = gameObject.AddComponent<Rigidbody>();
        m_OriginalMass = m_Body.mass;

        m_Grab.selectEntered.AddListener(OnGrabbed);
        m_Grab.selectExited.AddListener(OnReleased);
    }

    void Start()
    {
        RefreshLabel();
    }

    void OnDestroy()
    {
        if (m_Grab == null)
            return;
        m_Grab.selectEntered.RemoveListener(OnGrabbed);
        m_Grab.selectExited.RemoveListener(OnReleased);
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        m_Grabbed = true;
        m_RestoreTimer = 0f;
        m_Body.mass = massOnGrab;
        m_Body.AddForce(pushDirection.normalized * pushForce, pushForceMode);
        RefreshLabel();
    }

    void OnReleased(SelectExitEventArgs args)
    {
        m_Grabbed = false;
        if (!restoreMass)
        {
            m_Body.mass = m_OriginalMass;
            RefreshLabel();
        }
    }

    void Update()
    {
        if (!m_Grabbed && restoreMass && !Mathf.Approximately(m_Body.mass, m_OriginalMass))
        {
            m_RestoreTimer += Time.deltaTime * massRestoreSpeed;
            m_Body.mass = Mathf.Lerp(massOnGrab, m_OriginalMass, Mathf.Clamp01(m_RestoreTimer));
        }

        RefreshLabel();
    }

    void RefreshLabel()
    {
        if (massLabel == null || m_Body == null)
            return;
        // Avoid rebuilding the string every frame when nothing changed.
        if (Mathf.Abs(m_ShownMass - m_Body.mass) < 0.005f)
            return;
        m_ShownMass = m_Body.mass;
        massLabel.text = string.Format(labelFormat, m_Body.mass);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.1f);
        Vector3 dir = pushDirection.normalized * pushForce;
        Gizmos.DrawLine(transform.position, transform.position + dir);
    }
}
