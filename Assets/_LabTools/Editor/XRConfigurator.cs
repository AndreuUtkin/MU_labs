using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

// Configures XR Plug-in Management + OpenXR for BOTH desktop (Standalone) and
// headset-standalone (Android/Quest), assigns the OpenXR loader and enables the
// common controller interaction profiles. Without the Android pass a Quest APK
// starts with no XR at all (nothing visible in the headset).
public static class XRConfigurator
{
    // Interaction profiles + Meta Quest support, enabled for both targets.
    static readonly string[] s_FeatureIds =
    {
        "com.unity.openxr.feature.input.oculustouch",
        "com.unity.openxr.feature.input.metaquestplus",
        "com.unity.openxr.feature.input.valveindex",
        "com.unity.openxr.feature.input.htcvive",
        "com.unity.openxr.feature.input.microsoftmotioncontroller",
        "com.unity.openxr.feature.input.khrsimpleprofile",
        "com.unity.openxr.feature.input.hpreverb",
        "com.unity.openxr.feature.metaquest",
    };

    public static void Configure()
    {
        TryConfigureGroup(BuildTargetGroup.Standalone);
        TryConfigureGroup(BuildTargetGroup.Android);
        AssetDatabase.SaveAssets();
        Debug.Log("[XRConfigurator] OpenXR configured for Standalone + Android; interaction profiles enabled.");
    }

    static void TryConfigureGroup(BuildTargetGroup group)
    {
        try
        {
            ConfigureGroup(group);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[XRConfigurator] could not configure " + group + ": " + e.Message);
        }
    }

    static void ConfigureGroup(BuildTargetGroup group)
    {
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
        {
            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            Directory.CreateDirectory("Assets/XR");
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);
        }

        if (!perTarget.HasSettingsForBuildTarget(group))
        {
            perTarget.CreateDefaultSettingsForBuildTarget(group);
            AssetDatabase.SaveAssets();
        }

        if (!perTarget.HasManagerSettingsForBuildTarget(group))
        {
            perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            AssetDatabase.SaveAssets();
        }

        var manager = perTarget.ManagerSettingsForBuildTarget(group);
        if (manager != null)
        {
            XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group);
            manager.automaticLoading = true;
            manager.automaticRunning = true;
            EditorUtility.SetDirty(manager);
        }

        var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
        if (settings != null)
        {
            settings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;

            foreach (var feature in settings.GetFeatures<OpenXRFeature>())
            {
                foreach (var id in s_FeatureIds)
                {
                    if (feature.featureId == id)
                    {
                        feature.enabled = true;
                        EditorUtility.SetDirty(feature);
                        break;
                    }
                }
            }

            EditorUtility.SetDirty(settings);
            FeatureHelpers.RefreshFeatures(group);
        }

        Debug.Log($"[XRConfigurator] configured group: {group}");
    }
}
