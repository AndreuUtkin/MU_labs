using UnityEngine;

// The XR Device Simulator is only meant for testing in the Unity Editor. When it
// ends up in a player build it can hijack the HMD pose / input and the scene
// looks empty in a real headset. This disables it outside the Editor.
public class EditorOnlySimulator : MonoBehaviour
{
    void Awake()
    {
#if !UNITY_EDITOR
        gameObject.SetActive(false);
#endif
    }
}
