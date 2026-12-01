using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// ЛР1.1 — настройка освещения в сцене ЛР1 (рабочее место).
// Работает с уже сохранённой сценой (не пересобирает её), поэтому ручная
// расстановка мебели сохраняется. Настройка идемпотентна: повторный запуск
// обновляет те же объекты света, а не плодит новые.
public static class Lab11Setup
{
    const string ScenePath = "Assets/Labs/Scenes/Lab1_Setup.unity";

    [MenuItem("Tools/Настроить освещение ЛР1.1")]
    public static void Configure()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ApplyLighting(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Lab11Setup] Освещение ЛР1.1 применено и сохранено.");
    }

    static void ApplyLighting(Scene scene)
    {
        // Общая ambient-подсветка: трёхцветная (небо/горизонт/земля), мягкая и
        // нейтрально-холодная, чтобы тени не были «чёрными».
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.46f, 0.52f);
        RenderSettings.ambientEquatorColor = new Color(0.34f, 0.36f, 0.40f);
        RenderSettings.ambientGroundColor = new Color(0.22f, 0.21f, 0.19f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.fog = false;

        // Основной (key) направленный свет — мягкие тени.
        var dir = Find(scene, "Directional Light");
        if (dir == null)
            dir = new GameObject("Directional Light");
        var dl = dir.GetComponent<Light>() ?? dir.AddComponent<Light>();
        dl.type = LightType.Directional;
        dl.color = new Color(1f, 0.97f, 0.92f);
        dl.intensity = 1.0f;
        dl.shadows = LightShadows.Soft;
        dl.shadowStrength = 0.7f;
        dir.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Потолочный общий (point) свет — тёплый.
        var ceiling = Find(scene, "Light");
        if (ceiling != null)
        {
            var cl = ceiling.GetComponent<Light>();
            if (cl != null)
            {
                cl.color = new Color(1f, 0.93f, 0.82f);
                cl.intensity = 1.3f;
                cl.range = 12f;
                cl.shadows = LightShadows.Soft;
            }
        }

        // Рабочий (акцентный) прожектор над основным столом — фокус на рабочем месте.
        var task = EnsureLight(scene, "L11_Task_Spot", LightType.Spot, new Vector3(-1.4f, 2.35f, -1.4f));
        task.color = new Color(1f, 0.95f, 0.85f);
        task.intensity = 3.0f;
        task.range = 8f;
        task.spotAngle = 60f;
        task.innerSpotAngle = 35f;
        task.shadows = LightShadows.Soft;
        task.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // светит вниз

        // Заполняющий (fill) холодный свет с противоположной стороны — смягчает тени.
        var fill = EnsureLight(scene, "L11_Fill_Light", LightType.Point, new Vector3(1.6f, 2.25f, 1.4f));
        fill.color = new Color(0.75f, 0.85f, 1f);
        fill.intensity = 1.0f;
        fill.range = 9f;
        fill.shadows = LightShadows.None;

        // Тёплый акцент у входной/стеновой зоны — визуальное разнообразие.
        var accent = EnsureLight(scene, "L11_Accent_Light", LightType.Point, new Vector3(0f, 1.9f, 2.2f));
        accent.color = new Color(1f, 0.84f, 0.6f);
        accent.intensity = 0.8f;
        accent.range = 5f;
        accent.shadows = LightShadows.None;
    }

    static Light EnsureLight(Scene scene, string name, LightType type, Vector3 position)
    {
        var go = Find(scene, name);
        if (go == null)
            go = new GameObject(name);
        var light = go.GetComponent<Light>();
        if (light == null)
            light = go.AddComponent<Light>();
        light.type = type;
        go.transform.position = position;
        return light;
    }

    static GameObject Find(Scene scene, string name)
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
