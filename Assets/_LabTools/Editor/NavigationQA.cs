using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Headless checks for scene navigation (menu buttons) and the hinged door wiring,
// both of which used to fail silently because listeners were only added in the editor.
// Run with: -executeMethod NavigationQA.Run (exit code 1 on failure).
public static class NavigationQA
{
    [MenuItem("Tools/Test Navigation And Door")]
    public static void Run()
    {
        var failures = 0;

        // --- Main menu: three buttons with the required targets -------------------
        EditorSceneManager.OpenScene("Assets/Labs/Scenes/Lab4_Menu.unity", OpenSceneMode.Single);
        CheckMenuButton(ref failures, "ЗАПУСТИТЬ", UIButtonEvent.ButtonAction.LoadScene, "Lab6_Trainer");
        CheckMenuButton(ref failures, "НАСТРОЙКИ", UIButtonEvent.ButtonAction.LoadScene, "Lab4_UI");
        CheckMenuButton(ref failures, "ВЫХОД", UIButtonEvent.ButtonAction.Quit, null);

        // --- Every door must be able to open without a controller ----------------
        foreach (var scenePath in new[]
                 {
                     "Assets/Labs/Scenes/Lab1_Setup.unity",
                     "Assets/Labs/Scenes/Lab2_Locomotion.unity",
                     "Assets/Labs/Scenes/Lab3_Interaction.unity",
                     "Assets/Labs/Scenes/Lab4_UI.unity",
                     "Assets/Labs/Scenes/Lab4_Menu.unity",
                     "Assets/Labs/Scenes/Lab5_Scripting.unity",
                     "Assets/Labs/Scenes/Lab6_Trainer.unity",
                 })
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var door = FindInSceneByName(scene, "Door");
            if (door == null)
            {
                failures++;
                Debug.LogError("[NavQA] FAIL: no Door in " + scenePath);
                continue;
            }

            var hinge = door.GetComponentInChildren<HingeDoor>(true);
            if (hinge == null)
            {
                failures++;
                Debug.LogError("[NavQA] FAIL: no HingeDoor in " + scenePath);
                continue;
            }

            // The handle must be wired at build time so Awake can bind the listener.
            var grab = hinge.handle;
            if (grab == null)
            {
                failures++;
                Debug.LogError("[NavQA] FAIL: HingeDoor.handle not wired in " + scenePath);
                continue;
            }

            // Open() must actually rotate the door body.
            var before = hinge.transform.localRotation;
            hinge.Open();
            var method = typeof(HingeDoor).GetMethod("Update",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var angleField = typeof(HingeDoor).GetField("m_CurrentAngle",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (angleField != null)
                angleField.SetValue(hinge, hinge.openAngle);
            if (method != null)
                method.Invoke(hinge, null);

            var delta = Quaternion.Angle(before, hinge.transform.localRotation);
            if (delta < 1f)
            {
                failures++;
                Debug.LogError($"[NavQA] FAIL: door in {scenePath} did not rotate (delta {delta:F2}°)");
            }
            else
            {
                Debug.Log($"[NavQA] OK   door in {scenePath}: rotated {delta:F1}° and handle wired");
            }

            hinge.Close();
        }

        if (failures > 0)
        {
            Debug.LogError($"[NavQA] {failures} check(s) failed");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[NavQA] Navigation and doors OK");
    }

    static void CheckMenuButton(ref int failures, string label, UIButtonEvent.ButtonAction action, string sceneName)
    {
        var button = FindButtonByLabel(label);
        if (button == null)
        {
            failures++;
            Debug.LogError("[NavQA] FAIL: menu button not found: " + label);
            return;
        }

        var ev = button.GetComponent<UIButtonEvent>();
        if (ev == null)
        {
            failures++;
            Debug.LogError("[NavQA] FAIL: " + label + " has no UIButtonEvent");
            return;
        }

        if (ev.action != action)
        {
            failures++;
            Debug.LogError($"[NavQA] FAIL: {label} action is {ev.action}, expected {action}");
            return;
        }

        if (action == UIButtonEvent.ButtonAction.LoadScene)
        {
            if (ev.sceneName != sceneName)
            {
                failures++;
                Debug.LogError($"[NavQA] FAIL: {label} loads '{ev.sceneName}', expected '{sceneName}'");
                return;
            }

            var inBuild = false;
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.enabled && s.path.EndsWith("/" + sceneName + ".unity"))
                    inBuild = true;
            }
            if (!inBuild)
            {
                failures++;
                Debug.LogError($"[NavQA] FAIL: scene '{sceneName}' (target of {label}) is not in build settings");
                return;
            }
        }

        Debug.Log($"[NavQA] OK   {label} -> {action} {(sceneName != null ? sceneName : "")}");
    }

    static Button FindButtonByLabel(string label)
    {
        foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var text = b.GetComponentInChildren<Text>(true);
            if (text != null && text.text == label)
                return b;
        }
        return null;
    }

    static GameObject FindInSceneByName(UnityEngine.SceneManagement.Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.gameObject.name == name)
                    return t.gameObject;
            }
        }
        return null;
    }
}
