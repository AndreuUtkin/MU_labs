using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// A toy the player has to put into the box (ЛР6). Remembers where it started so the
// trainer can put it back for a new attempt, and tells whether it is currently held.
[RequireComponent(typeof(XRGrabInteractable))]
public class ToyItem : MonoBehaviour
{
    public Vector3 startPosition;
    public Quaternion startRotation = Quaternion.identity;

    XRGrabInteractable m_Grab;
    Rigidbody m_Body;

    XRGrabInteractable Grab
    {
        get
        {
            if (m_Grab == null)
                m_Grab = GetComponent<XRGrabInteractable>();
            return m_Grab;
        }
    }

    public bool IsHeld => Grab != null && Grab.isSelected;

    public void CaptureStart()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    // Visual centre of the toy (renderer bounds), independent of where the pivot is.
    public Vector3 Center()
    {
        var renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return transform.position;
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds.center;
    }

    public void ResetToStart()
    {
        if (Grab != null && Grab.isSelected && Grab.interactionManager != null)
            Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)Grab);

        transform.SetPositionAndRotation(startPosition, startRotation);

        if (m_Body == null)
            m_Body = GetComponent<Rigidbody>();
        if (m_Body != null && !m_Body.isKinematic)
        {
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
        }
    }
}
