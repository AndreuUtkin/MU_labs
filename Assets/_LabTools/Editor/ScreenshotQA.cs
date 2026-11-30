using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Renders the Lab2 info message in-scene and measures the pixels inside the panel.
// If the text were the same colour as the background, there would be almost no
// near-white pixels there; legible text gives a clear white share.
public static class ScreenshotQA
{
    [MenuItem("Tools/Analyse Screenshots")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Labs/Scenes/Lab2_Locomotion.unity", OpenSceneMode.Single);

        var info = FindByName("Info_Message");
        if (info == null)
        {
            Debug.LogError("[QA] Info_Message not found in Lab2");
            return;
        }
        info.SetActive(true);

        // The canvas (identity rotation) faces -Z, i.e. towards the room origin, so the
        // observer must stand between the origin and the panel and look towards +Z.
        var camPos = new Vector3(0f, 1.6f, 1.45f);
        var lookAt = new Vector3(0f, 1.6f, 2.4f);

        var go = new GameObject("~QACam");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = camPos;
        cam.transform.rotation = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.Skybox;

        const int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;

        long white = 0, total = 0;
        double r = 0, g = 0, b = 0;
        for (var y = h * 35 / 100; y < h * 65 / 100; y++)
        {
            for (var x = w * 30 / 100; x < w * 70 / 100; x++)
            {
                var c = tex.GetPixel(x, y);
                if (float.IsNaN(c.r))
                    continue;
                r += c.r; g += c.g; b += c.b;
                total++;
                if (c.r > 0.7f && c.g > 0.7f && c.b > 0.7f)
                    white++;
            }
        }

        var ratio = total > 0 ? (double)white / total : 0;
        var msg = $"[QA] Lab2 info message: mean=({r / total:F3},{g / total:F3},{b / total:F3}) textPixels={ratio:P2}";
        if (ratio < 0.005)
            Debug.LogError(msg + " -> TEXT NOT VISIBLE");
        else
            Debug.Log(msg);

        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
    }

    // The message canvas is disabled in the saved scene, and GameObject.Find skips
    // inactive objects.
    static GameObject FindByName(string name)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.gameObject.name == name)
                return t.gameObject;
        }
        return null;
    }
}
