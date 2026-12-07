using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Non-destructive: adds the in-VR scene switch menu (LabSceneMenu) to every lab scene.
public static class AddLabSceneMenu
{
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

    [MenuItem("Tools/XR/Add Scene Menu to Scenes")]
    public static void Add()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var added = 0;
        foreach (var path in Scenes)
        {
            if (!File.Exists(path))
                continue;

            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (FindMenu(scene) != null)
                continue;

            var go = new GameObject("LabSceneMenu");
            go.AddComponent<LabSceneMenu>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            added++;
        }

        Debug.Log("[AddLabSceneMenu] Added scene switch menu to " + added + " scene(s).");
    }

    static GameObject FindMenu(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "LabSceneMenu")
                return root;
        }
        return null;
    }
}
