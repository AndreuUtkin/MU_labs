using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Drives a swing around a local axis (Y for doors, X for a chest lid).
//
// The handle subscribes here at runtime, in Awake(). Wiring the XRGrabInteractable
// events from the editor build script does NOT survive saving the scene (listeners
// added at edit time are runtime-only), which is why the door used to stay shut.
public class HingeDoor : MonoBehaviour
{
    [Tooltip("Grab interactable on the handle; opening/closing follows its selection.")]
    public XRGrabInteractable handle;
    [Tooltip("Local axis the object swings around (Y for a door, X for a lid).")]
    public Vector3 axis = Vector3.up;
    [Tooltip("Target rotation (degrees) around the hinge axis when open.")]
    public float openAngle = -75f;
    [Tooltip("Swing speed in degrees per second.")]
    public float speed = 90f;
    [Tooltip("Close again when the handle is released. Off keeps the door where it was left.")]
    public bool closeOnRelease;

    float m_CurrentAngle;
    float m_TargetAngle;

    // The handle has its own kinematic Rigidbody (required by XRGrabInteractable).
    // A Rigidbody nested under another Rigidbody does not inherit the parent's
    // transform, so the handle would stay in the air when the door swings. We cache
    // its rest pose and re-place it on the door every frame in LateUpdate instead.
    Vector3 m_HandleLocalPos;
    Quaternion m_HandleLocalRot;
    bool m_HasHandleRest;

    public bool IsOpen => !Mathf.Approximately(m_TargetAngle, 0f);

    void Awake()
    {
        if (handle != null)
            Bind(handle);
    }

    public void Bind(XRGrabInteractable grab)
    {
        if (grab == null)
            return;
        handle = grab;
        grab.selectEntered.RemoveListener(OnGrabbed);
        grab.selectExited.RemoveListener(OnReleased);
        grab.selectEntered.AddListener(OnGrabbed);
        grab.selectExited.AddListener(OnReleased);

        // Remember where the handle sits on the door while the door is closed.
        var t = grab.transform;
        m_HandleLocalPos = transform.InverseTransformPoint(t.position);
        m_HandleLocalRot = Quaternion.Inverse(transform.rotation) * t.rotation;
        m_HasHandleRest = true;
    }

    // Grab toggles the door: first grab opens it, grabbing it again closes it.
    // (With closeOnRelease on, it instead opens on grab and closes when let go.)
    void OnGrabbed(SelectEnterEventArgs args)
    {
        if (closeOnRelease)
            Open();
        else
            Toggle();
    }

    void OnReleased(SelectExitEventArgs args)
    {
        if (closeOnRelease)
            Close();
    }

    public void Open() => m_TargetAngle = openAngle;
    public void Close() => m_TargetAngle = 0f;
    public void Toggle() => m_TargetAngle = IsOpen ? 0f : openAngle;

    void Update()
    {
        m_CurrentAngle = Mathf.MoveTowards(m_CurrentAngle, m_TargetAngle, speed * Time.deltaTime);
        transform.localRotation = Quaternion.AngleAxis(m_CurrentAngle, axis);
    }

    // Re-place the handle on the (now rotated) door, overriding its Rigidbody which
    // does not follow the parent Rigidbody on its own.
    void LateUpdate()
    {
        if (!m_HasHandleRest || handle == null)
            return;

        handle.transform.SetPositionAndRotation(
            transform.TransformPoint(m_HandleLocalPos),
            transform.rotation * m_HandleLocalRot);
    }
}
