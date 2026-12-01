using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

// Removes the "XR Device Simulator" from the scene tree only when building a
// player. It stays in the scenes so you can still test without a headset in the
// Editor (Play mode: report == null -> nothing is stripped), but it never ships
// in the build where it could hijack the HMD pose/input.
public class StripEditorSimulatorOnBuild : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null)
            return; // Editor play mode / non-build processing: keep the simulator

        foreach (var root in scene.GetRootGameObjects())
            Strip(root.transform);
    }

    static void Strip(Transform t)
    {
        if (t.name == "XR Device Simulator")
        {
            Object.DestroyImmediate(t.gameObject);
            return;
        }

        for (var i = t.childCount - 1; i >= 0; i--)
            Strip(t.GetChild(i));
    }
}
