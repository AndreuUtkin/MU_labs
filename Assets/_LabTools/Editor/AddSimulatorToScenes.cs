using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Non-destructive: adds the XR Device Simulator to the existing lab scenes WITHOUT
// rebuilding them (rebuilding via LabBuilder would wipe manual scene edits such as
// lighting, Kenney furniture and station props). Run once after pulling the project.
public static class AddSimulatorToScenes
{
    const string SimulatorPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/XR Device Simulator/XR Device Simulator.prefab";

    static readonly string[] Scenes =
    {
        "Assets/Labs/Scenes/Lab1_Setup.unity",
        "Assets/Labs/Scenes/Lab2_Locomotion.unity",
        "Assets/Labs/Scenes/Lab3_Interaction.unity",
        "Assets/Labs/Scenes/Lab4_UI.unity",
        "Assets/Labs/Scenes/Lab4_Menu.unity",
        "Assets/Labs/Scenes/Lab5_Scripting.unity",
        "Assets/Labs/Scenes/Lab6_Trainer.unity",
    };

    [MenuItem("Tools/XR/Add Simulator to Scenes")]
    public static void Add()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefab);
        if (prefab == null)
        {
            Debug.LogError("[AddSimulatorToScenes] Simulator prefab not found: " + SimulatorPrefab);
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var added = 0;
        foreach (var path in Scenes)
        {
            if (!File.Exists(path))
                continue;

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (FindSimulator(scene) != null)
                continue;

            var sim = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            sim.name = "XR Device Simulator";
            sim.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (sim.GetComponent<EditorOnlySimulator>() == null)
                sim.AddComponent<EditorOnlySimulator>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            added++;
        }

        Debug.Log("[AddSimulatorToScenes] Added XR Device Simulator to " + added + " scene(s).");
    }

    static GameObject FindSimulator(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "XR Device Simulator")
                return root;
        }
        return null;
    }
}
