using UnityEngine;

// The XR Device Simulator must never hijack a real headset.
// - In a player build it is always disabled (StripEditorSimulatorOnBuild also removes it).
// - In the Unity Editor it only stays enabled in "Simulator mode" (PC OpenXR off).
//   In "Headset mode" (PC OpenXR on, see Tools/XR/XRModeSwitch) it disables itself so
//   the real HMD/controllers drive the rig instead of the simulated virtual devices.
[DefaultExecutionOrder(-10000)]
public class EditorOnlySimulator : MonoBehaviour
{
    void Awake()
    {
#if UNITY_EDITOR
        if (UnityEditor.EditorPrefs.GetBool("MU_StandaloneOpenXR", true))
            gameObject.SetActive(false);
#else
        gameObject.SetActive(false);
#endif
    }
}
