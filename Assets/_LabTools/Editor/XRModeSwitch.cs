using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;

// Switches OpenXR on/off for desktop (Standalone) so the XR Device Simulator can be
// used without SteamVR grabbing the display. Android (Quest) is never touched.
public static class XRModeSwitch
{
    const string Key = "MU_StandaloneOpenXR";
    const string LoaderId = "UnityEngine.XR.OpenXR.OpenXRLoader";

    // Default: ON on PC, so Play uses the real headset (SteamVR/OpenXR).
    public static bool StandaloneOpenXREnabled => EditorPrefs.GetBool(Key, true);

    [MenuItem("Tools/XR/Simulator mode (OpenXR off on PC)")]
    public static void SimulatorMode() => Apply(false);

    [MenuItem("Tools/XR/Headset mode (OpenXR on on PC)")]
    public static void HeadsetMode() => Apply(true);

    public static void Apply(bool openXrOn)
    {
        EditorPrefs.SetBool(Key, openXrOn);

        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
        {
            Debug.LogWarning("[XRModeSwitch] XR settings not found; run Tools -> Rebuild Lab Scenes once.");
            return;
        }

        var manager = perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.Standalone);
        if (manager == null)
        {
            Debug.LogWarning("[XRModeSwitch] No Standalone XR manager settings.");
            return;
        }

        if (openXrOn)
        {
            XRPackageMetadataStore.AssignLoader(manager, LoaderId, BuildTargetGroup.Standalone);
            manager.automaticLoading = true;
            manager.automaticRunning = true;
        }
        else
        {
            XRPackageMetadataStore.RemoveLoader(manager, LoaderId, BuildTargetGroup.Standalone);
        }

        EditorUtility.SetDirty(manager);
        AssetDatabase.SaveAssets();
        Debug.Log("[XRModeSwitch] PC OpenXR is now " + (openXrOn ? "ON (headset mode)" : "OFF (simulator mode)"));
    }
}
