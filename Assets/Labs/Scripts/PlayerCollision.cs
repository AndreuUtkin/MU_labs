using UnityEngine;

// The XR Device Simulator (and real room-scale head movement) moves the camera
// directly, which bypasses the CharacterController's locomotion collision.
// Each frame we sweep a capsule around the head from its last valid position to
// the new one. If scenery is in the way, the rig is pushed back so the head stops
// at the surface and slides along it. Works with any collider type (incl.
// non-convex MeshColliders) and cannot be tunnelled through thin walls.
public class PlayerCollision : MonoBehaviour
{
    [Tooltip("Horizontal stand-off from walls (also keeps the camera near-plane out of them).")]
    public float radius = 0.25f;
    [Tooltip("Colliders lower than this above the floor (rugs, thresholds) do not block.")]
    public float minBlockHeight = 0.5f;
    [Tooltip("Moves larger than this in one frame are treated as teleports and not swept.")]
    public float teleportThreshold = 1.5f;

    const float Skin = 0.01f;
    const int MaxSlides = 3;

    Camera m_Camera;
    Vector3 m_LastHead;
    bool m_HasLast;

    void Awake() => m_Camera = GetComponentInChildren<Camera>();

    void LateUpdate()
    {
        if (m_Camera == null)
        {
            m_Camera = GetComponentInChildren<Camera>();
            if (m_Camera == null)
                return;
        }

        var head = HeadOnFloorPlane();
        if (!m_HasLast)
        {
            m_LastHead = head;
            m_HasLast = true;
            PushOutOfGeometry();
            return;
        }

        var delta = head - m_LastHead;
        delta.y = 0f;
        var dist = delta.magnitude;

        if (dist < 1e-5f)
        {
            m_LastHead = head;
            return;
        }

        if (dist > teleportThreshold)
        {
            // Teleport / respawn: accept the new position, then make sure we did not
            // land inside geometry.
            m_LastHead = head;
            PushOutOfGeometry();
            return;
        }

        var allowed = Sweep(m_LastHead, delta);
        var correction = allowed - head;
        correction.y = 0f;
        if (correction.sqrMagnitude > 1e-8f)
        {
            transform.position += correction;
            head = allowed;
        }
        m_LastHead = head;
        PushOutOfGeometry();
    }

    // Safety net for spawning / teleporting inside a wall or a piece of furniture:
    // pushes the rig out along the nearest horizontal surface.
    void PushOutOfGeometry()
    {
        var floorY = transform.position.y;
        var p1 = new Vector3(m_LastHead.x, floorY + minBlockHeight + radius, m_LastHead.z);
        var p2 = new Vector3(m_LastHead.x, Mathf.Max(m_Camera.transform.position.y, p1.y), m_LastHead.z);

        var hits = Physics.OverlapCapsule(p1, p2, radius * 0.5f, ~0, QueryTriggerInteraction.Ignore);
        foreach (var col in hits)
        {
            if (col == null || col.isTrigger || col.transform.IsChildOf(transform))
                continue;
            var rb = col.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
                continue;

            var b = col.bounds;
            if (m_LastHead.y < b.min.y || m_LastHead.y > b.max.y)
                continue;

            // Push out through the nearest horizontal face.
            var dxMin = m_LastHead.x - b.min.x;
            var dxMax = b.max.x - m_LastHead.x;
            var dzMin = m_LastHead.z - b.min.z;
            var dzMax = b.max.z - m_LastHead.z;
            var best = Mathf.Min(Mathf.Min(dxMin, dxMax), Mathf.Min(dzMin, dzMax));

            var push = Vector3.zero;
            if (best == dxMin) push = Vector3.left * (dxMin + radius + Skin);
            else if (best == dxMax) push = Vector3.right * (dxMax + radius + Skin);
            else if (best == dzMin) push = Vector3.back * (dzMin + radius + Skin);
            else push = Vector3.forward * (dzMax + radius + Skin);

            transform.position += push;
            m_LastHead += push;
            Physics.SyncTransforms();
            break;
        }
    }

    // Head position with the rig's floor height (so the capsule is stable even if the
    // camera bobs up and down).
    Vector3 HeadOnFloorPlane()
    {
        var c = m_Camera.transform.position;
        return new Vector3(c.x, transform.position.y, c.z);
    }

    Vector3 Sweep(Vector3 start, Vector3 delta)
    {
        var pos = start;
        var remaining = delta;

        for (var i = 0; i < MaxSlides && remaining.sqrMagnitude > 1e-8f; i++)
        {
            var dir = remaining.normalized;
            var len = remaining.magnitude;

            if (!CastBlocked(pos, dir, len, out var hit))
            {
                pos += remaining;
                break;
            }

            var travel = Mathf.Max(0f, hit.distance - Skin);
            pos += dir * travel;

            // Slide along the surface for what is left of the move.
            var leftover = dir * (len - travel);
            var n = hit.normal;
            n.y = 0f;
            if (n.sqrMagnitude < 1e-6f)
                break;
            n.Normalize();
            remaining = leftover - n * Vector3.Dot(leftover, n);
        }

        return pos;
    }

    bool CastBlocked(Vector3 origin, Vector3 dir, float length, out RaycastHit best)
    {
        var floorY = transform.position.y;
        var camY = Mathf.Max(m_Camera.transform.position.y, floorY + minBlockHeight + radius * 2f);
        var p1 = new Vector3(origin.x, floorY + minBlockHeight + radius, origin.z);
        var p2 = new Vector3(origin.x, camY, origin.z);

        var hits = Physics.CapsuleCastAll(p1, p2, radius, dir, length + Skin, ~0, QueryTriggerInteraction.Ignore);

        best = default;
        var found = false;
        var bestDist = float.MaxValue;

        foreach (var h in hits)
        {
            var col = h.collider;
            if (col == null || col.isTrigger || col.transform.IsChildOf(transform))
                continue;

            // Free-moving props (toys, spawned cubes) do not stop the player;
            // static scenery and kinematic doors do.
            var rb = col.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
                continue;

            // Started inside this collider: nothing sensible to sweep against.
            if (h.distance <= 0f && h.point == Vector3.zero)
                continue;

            // Ignore floor/ceiling-like contacts.
            if (Mathf.Abs(h.normal.y) > 0.7f)
                continue;

            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                best = h;
                found = true;
            }
        }

        return found;
    }
}
