using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Forces Direct3D11 for Windows Standalone / Editor. SteamVR + OpenXR on Unity 6 can fail to
// get frames shown (session never reaches VISIBLE/FOCUSED) with the default D3D12 API.
public static class GraphicsApiSwitch
{
    [MenuItem("Tools/XR/Use Direct3D11 on PC (then restart editor)")]
    static void UseD3D11()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        AssetDatabase.SaveAssets();
        Debug.Log("[GraphicsApiSwitch] Windows graphics API set to Direct3D11. Restart the Unity editor to apply.");
        EditorUtility.DisplayDialog("Graphics API", "Direct3D11 is set for Windows. Restart the Unity editor to apply it.", "OK");
    }

    [MenuItem("Tools/XR/Restore default graphics API on PC")]
    static void RestoreDefault()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, true);
        AssetDatabase.SaveAssets();
        Debug.Log("[GraphicsApiSwitch] Windows graphics API restored to default. Restart the Unity editor to apply.");
    }
}
