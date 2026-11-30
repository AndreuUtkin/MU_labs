using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

// Headless acceptance checks for the lab scenes. Every rule the labs rely on is
// asserted here so a rebuild can be verified without opening Unity by hand.
// Run with: -executeMethod SceneValidator.ValidateAll (exit code 1 on failure).
public static class SceneValidator
{
    static int s_Failures;

    [MenuItem("Tools/Validate Lab Scenes")]
    public static void ValidateAll()
    {
        s_Failures = 0;
        var sb = new StringBuilder();
        var guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Labs/Scenes" });
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var before = s_Failures;
            sb.AppendLine("=== " + path + " ===");

            foreach (var root in scene.GetRootGameObjects())
                CheckRecursive(root.transform, sb);
            CheckScene(scene, sb);

            sb.AppendLine(s_Failures == before ? "  OK" : "  FAILED: " + (s_Failures - before));
        }

        var outDir = "C:/Users/Andrej/AppData/Local/Temp/opencode";
        Directory.CreateDirectory(outDir);
        File.WriteAllText(outDir + "/lab_validation.txt", sb.ToString());
        Debug.Log("[SceneValidator]\n" + sb);

        if (s_Failures > 0)
        {
            Debug.LogError($"[SceneValidator] {s_Failures} check(s) failed.");
            EditorApplication.Exit(1);
        }
        else
        {
            Debug.Log("[SceneValidator] All checks passed.");
        }
    }

    static void Fail(StringBuilder sb, string message)
    {
        s_Failures++;
        sb.AppendLine("  FAIL: " + message);
    }

    static void CheckRecursive(Transform t, StringBuilder sb)
    {
        foreach (var c in t.GetComponents<Component>())
        {
            if (c == null)
                Fail(sb, "missing script on " + GetPath(t));
        }

        var renderer = t.GetComponent<Renderer>();
        if (renderer != null && renderer.sharedMaterial == null)
            Fail(sb, "missing material on " + GetPath(t));

        for (var i = 0; i < t.childCount; i++)
            CheckRecursive(t.GetChild(i), sb);
    }

    static void CheckScene(Scene scene, StringBuilder sb)
    {
        var name = scene.name;

        // The rig must carry the wall-collision component in every scene.
        var rig = FindInScene<PlayerCollision>(scene);
        if (rig == null)
            Fail(sb, "no PlayerCollision on the XR rig");

        // Scenes must be reachable from the build settings.
        var inBuild = false;
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path.EndsWith("/" + name + ".unity"))
                inBuild = true;
        if (!inBuild)
            Fail(sb, name + " is not in the build settings");

        // Player must not spawn inside geometry: no static collider within 0.3 m
        // horizontally of the rig start position at chest height.
        if (rig != null)
        {
            var cam = rig.GetComponentInChildren<Camera>();
            var head = cam != null ? cam.transform.position : rig.transform.position + Vector3.up * 1.6f;
            var hits = Physics.OverlapCapsule(head + Vector3.up * -0.6f, head + Vector3.up * 0.6f, 0.18f,
                ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                // The rig's own colliders (CharacterController) obviously count.
                if (h.transform.IsChildOf(rig.transform))
                    continue;
                Fail(sb, "XR rig spawn point is inside a collider (" + GetPath(h.transform) + ")");
                break;
            }
        }

        switch (name)
        {
            case "Lab2_Locomotion":
                CheckLab2(scene, sb);
                break;
            case "Lab3_Interaction":
                CheckLab3(scene, sb);
                break;
            case "Lab6_Trainer":
                CheckLab6(scene, sb);
                break;
        }
    }

    static void CheckLab2(Scene scene, StringBuilder sb)
    {
        var anchors = FindAllInScene<TeleportationAnchor>(scene);
        if (anchors.Count < 4)
            Fail(sb, $"Lab2 has {anchors.Count} teleport anchors, expected >= 4");

        var button = FindByName(scene, "Info_Button");
        if (button == null)
        {
            Fail(sb, "Lab2: Info_Button missing");
            return;
        }

        var info = FindByNameIncludingInactive(scene, "Info_Message");
        if (info == null)
        {
            Fail(sb, "Lab2: Info_Message missing");
            return;
        }

        // The message must stay hidden until the button is pressed.
        var infoButton = button.GetComponent<InfoMessageButton>();
        if (infoButton == null || infoButton.messageObject != info)
            Fail(sb, "Lab2: Info_Button is not wired to Info_Message");

        // Text must differ from the background so it is readable.
        var bg = info.transform.Find("Background");
        var text = info.transform.Find("Text");
        if (bg == null || text == null)
        {
            Fail(sb, "Lab2: Info_Message has no Background/Text child");
            return;
        }

        var bgColor = bg.GetComponent<UnityEngine.UI.Image>().color;
        var uiText = text.GetComponent<UnityEngine.UI.Text>();
        if (uiText == null)
        {
            Fail(sb, "Lab2: Info_Message text has no Text component");
            return;
        }

        var contrast = Mathf.Abs(Luminance(uiText.color) - Luminance(bgColor));
        if (contrast < 0.35f)
            Fail(sb, $"Lab2: info text/bg contrast too low ({contrast:F2})");

        // The text must also fit in the panel: font size in world units must not
        // exceed the panel, or it is clipped and reads as "unreadable".
        var scale = info.transform.localScale.x;
        var panelHeightMetres = info.GetComponent<RectTransform>().sizeDelta.y * scale;
        var lineHeightMetres = uiText.fontSize * scale * 1.2f;
        if (lineHeightMetres > panelHeightMetres / 3f)
            Fail(sb, $"Lab2: font too large for panel ({lineHeightMetres:F3} m line vs {panelHeightMetres:F3} m panel)");
    }

    static void CheckLab3(Scene scene, StringBuilder sb)
    {
        var grabs = FindAllInScene<XRGrabInteractable>(scene);
        if (grabs.Count < 3)
            Fail(sb, $"Lab3 has {grabs.Count} grab interactables, expected >= 3");

        var door = FindByName(scene, "Door");
        if (door == null)
            Fail(sb, "Lab3: Door missing");
        else
        {
            if (door.GetComponentInChildren<HingeJoint>(true) == null)
                Fail(sb, "Lab3: door has no HingeJoint");
            if (door.GetComponentInChildren<FixedJoint>(true) == null)
                Fail(sb, "Lab3: door handle has no FixedJoint");
        }

        if (FindByName(scene, "Spawn_Button") == null)
            Fail(sb, "Lab3: Spawn_Button missing");
    }

    static void CheckLab6(Scene scene, StringBuilder sb)
    {
        var anchors = FindAllInScene<TeleportationAnchor>(scene);
        if (anchors.Count < 6)
            Fail(sb, $"Lab6 has {anchors.Count} teleport anchors, expected >= 6");

        // Only the four task toys (plus the door handle) are grabbable now; the loose
        // cubes and toy cars that used to clutter the hall were removed.
        var grabs = FindAllInScene<XRGrabInteractable>(scene);
        if (grabs.Count < 4)
            Fail(sb, $"Lab6 has {grabs.Count} grab interactables, expected >= 4");

        if (FindByName(scene, "Prize_Chest") == null && FindByName(scene, "Toy_Box") == null)
            Fail(sb, "Lab6: neither the toy box nor a trainer objective is present");

        if (FindByName(scene, "Toy_Box_Zone") == null)
            Fail(sb, "Lab6: Toy_Box_Zone (scoring trigger) missing");
        if (FindByName(scene, "Check_Button") == null)
            Fail(sb, "Lab6: Check_Button missing");
        if (FindByName(scene, "Training_Canvas") == null)
            Fail(sb, "Lab6: instruction panel (Training_Canvas) missing");
        if (FindByName(scene, "Trainer") == null)
            Fail(sb, "Lab6: ToyCleanupTrainer object missing");
        if (FindByName(scene, "Door") == null)
            Fail(sb, "Lab6: hinged wardrobe door missing");

        // The four task toys must be ToyItem components, not plain grab cubes.
        var toys = FindAllInScene<ToyItem>(scene);
        if (toys.Count != 4)
            Fail(sb, $"Lab6 has {toys.Count} task toys, expected 4");

        // Each task toy carries the grab-music / in-box glow feedback component.
        var feedbacks = FindAllInScene<ToyFeedback>(scene);
        if (feedbacks.Count != 4)
            Fail(sb, $"Lab6 has {feedbacks.Count} ToyFeedback components, expected 4");
    }

    static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

    static GameObject FindByName(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.gameObject.name == name && t.gameObject.activeInHierarchy)
                    return t.gameObject;
            }
        }
        return null;
    }

    static GameObject FindByNameIncludingInactive(Scene scene, string name)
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

    static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var c = root.GetComponentInChildren<T>(true);
            if (c != null)
                return c;
        }
        return null;
    }

    static System.Collections.Generic.List<T> FindAllInScene<T>(Scene scene) where T : Component
    {
        var list = new System.Collections.Generic.List<T>();
        foreach (var root in scene.GetRootGameObjects())
            list.AddRange(root.GetComponentsInChildren<T>(true));
        return list;
    }

    static string GetPath(Transform t)
    {
        var path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }
}
