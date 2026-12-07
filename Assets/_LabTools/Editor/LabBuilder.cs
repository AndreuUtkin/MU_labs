using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Unity.XR.CoreUtils;

public static class LabBuilder
{
    const string SampleRoot = "Assets/Samples/XR Interaction Toolkit/3.7.0";
    const string XrOriginPrefab = SampleRoot + "/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string SimulatorPrefab = SampleRoot + "/XR Device Simulator/XR Device Simulator.prefab";
    const string TeleportAnchorPrefab = SampleRoot + "/Starter Assets/DemoAssets/Prefabs/Teleport/Teleport Anchor.prefab";

    const string LabsRoot = "Assets/Labs";
    const string ScenesDir = LabsRoot + "/Scenes";
    const string MaterialsDir = LabsRoot + "/Materials";
    const string ModelsDir = LabsRoot + "/Models";

    static readonly Dictionary<string, Material> s_Materials = new Dictionary<string, Material>();

    [MenuItem("Tools/Rebuild Lab Scenes")]
    public static void BuildAll()
    {
        EnsureFolders();
        XRConfigurator.Configure();

        var scenes = new List<string>
        {
            BuildLab1(),
            BuildLab2(),
            BuildLab3(),
            BuildLab4(),
            BuildLab4Menu(),
            BuildLab5(),
            BuildLab6(),
        };

        EditorBuildSettings.scenes = new EditorBuildSettingsScene[0];
        var list = new List<EditorBuildSettingsScene>();
        foreach (var s in scenes)
            list.Add(new EditorBuildSettingsScene(s, true));
        EditorBuildSettings.scenes = list.ToArray();

        Debug.Log("[LabBuilder] Done. Scenes: " + string.Join(", ", scenes));
    }

    [MenuItem("Tools/Rebuild Lab4 UI Scenes")]
    public static void BuildLab4Only()
    {
        EnsureFolders();
        XRConfigurator.Configure();

        var l4 = BuildLab4();
        var l4Menu = BuildLab4Menu();

        AddSceneToBuildSettings(l4);
        AddSceneToBuildSettings(l4Menu);

        Debug.Log("[LabBuilder] Lab4 scenes built: " + l4 + ", " + l4Menu);
    }

    static void AddSceneToBuildSettings(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in list)
        {
            if (s.path == path)
                return;
        }
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    static void EnsureFolders()
    {
        Directory.CreateDirectory(ScenesDir);
        Directory.CreateDirectory(MaterialsDir);
        Directory.CreateDirectory(ModelsDir);
        AssetDatabase.Refresh();
    }

    // ---------------------------------------------------------------------
    // Shared scene scaffolding
    // ---------------------------------------------------------------------

    static Scene CreateBaseScene(string sceneName, bool addFloor = false, bool addSimulator = true)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = sceneName;

        CreateDirectionalLight();
        // Guarantee the scene is lit even without baked lighting / a skybox, so a
        // freshly built headset scene is never pitch black.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.46f, 0.5f);

        if (addFloor)
            CreateFloor();
        CreateXrOrigin();
        CreateInteractionManager();
        CreateEventSystem();
        new GameObject("LabSceneMenu").AddComponent<LabSceneMenu>();
        if (addSimulator && AssetDatabase.LoadAssetAtPath<GameObject>(SimulatorPrefab) != null)
        {
            var sim = InstantiatePrefab(SimulatorPrefab);
            if (sim != null)
                sim.AddComponent<EditorOnlySimulator>();
        }

        var diag = new GameObject("XR_Diagnostics");
        diag.AddComponent<XrBootCheck>();

        return scene;
    }

    static string SaveScene(Scene scene, string fileName)
    {
        var path = ScenesDir + "/" + fileName;
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    static void CreateDirectionalLight()
    {
        var go = new GameObject("Directional Light");
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
        go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    static GameObject CreateFloor()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(12f, 0.1f, 12f);
        floor.transform.position = new Vector3(0f, -0.05f, 0f);
        floor.GetComponent<Renderer>().sharedMaterial = GetMaterial("Floor", new Color(0.55f, 0.56f, 0.6f));
        floor.AddComponent<TeleportationArea>();
        return floor;
    }

    static GameObject CreateXrOrigin()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefab);
        if (prefab == null)
        {
            Debug.LogError("[LabBuilder] XR Origin prefab not found: " + XrOriginPrefab);
            return null;
        }

        var go = InstantiatePrefab(XrOriginPrefab);
        go.name = "XR Origin (XR Rig)";
        // Keep the rig from passing through walls even when the simulator moves
        // the head directly (bypassing the CharacterController locomotion).
        go.AddComponent<PlayerCollision>();
        return go;
    }

    static void CreateInteractionManager()
    {
        var go = new GameObject("XR Interaction Manager");
        go.AddComponent<XRInteractionManager>();
    }

    static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<XRUIInputModule>();
    }

    static GameObject InstantiatePrefab(string path, Transform parent = null)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogError("[LabBuilder] Missing prefab: " + path);
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (parent != null)
            go.transform.SetParent(parent, false);
        return go;
    }

    // ---------------------------------------------------------------------
    // Lab 1 - setup, room, imported model
    // ---------------------------------------------------------------------

    static string BuildLab1()
    {
        var scene = CreateBaseScene("Lab1", addFloor: false);

        BuildInterior(1);

        // A working door in the room doorway (hinged, swings when the handle is grabbed).
        CreateHingeDoor(new Vector3(-2.4f, 1.0f, -3.0f));

        // Modeled in Blender and exported to FBX, then imported here.
        var modelPath = ModelsDir + "/BlenderTable.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model != null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = "Blender_Model_Table";
            instance.transform.position = new Vector3(1.5f, 0f, 1.2f);
        }
        else
        {
            Debug.LogWarning("[LabBuilder] Blender model not found, using primitive stand-in.");
            CreateBox("Imported_Model_StandIn", null, new Vector3(1.5f, 0.4f, 1.2f), new Vector3(1.2f, 0.8f, 0.8f), new Color(0.6f, 0.4f, 0.25f));
        }

        TeleportAnchorAt(new Vector3(-1.8f, 0f, 0f));
        TeleportAnchorAt(new Vector3(1.8f, 0f, -1.8f));

        var origin = GameObject.Find("XR Origin (XR Rig)");
        if (origin != null)
            origin.transform.position = new Vector3(0f, 0f, 0f);

        return SaveScene(scene, "Lab1_Setup.unity");
    }

    // ---------------------------------------------------------------------
    // Lab 2 - locomotion, teleport anchors, ray color, info message
    // ---------------------------------------------------------------------

    static string BuildLab2()
    {
        var scene = CreateBaseScene("Lab2");

        // Teleport anchors are placed in open floor, away from the lockers that
        // run along the left wall (the old positions sat inside the cabinets).
        TeleportAnchorAt(new Vector3(-1.6f, 0f, -2.8f));
        TeleportAnchorAt(new Vector3(1.6f, 0f, -2.8f));
        TeleportAnchorAt(new Vector3(1.6f, 0f, 2.8f));
        TeleportAnchorAt(new Vector3(-1.6f, 0f, 2.8f));

        ColorRayInteractor(new Color(0.1f, 0.9f, 1f));

        // A swing door in the wall doorway (it was missing from this scene).
        CreateHingeDoor(new Vector3(-2.4f, 1.0f, -4.0f));

        // Information message shown when the user presses a button. The button is mounted
        // on the far (north) wall, ~7 cm proud of it so its collider is never buried in the
        // wall mesh; the dark panel with bright text sits just above the button and faces
        // the player (who looks toward +Z).
        var message = CreateWorldCanvas("Info_Message", new Vector3(0f, 1.75f, 3.8f), "Нажата кнопка!\nИнформационное сообщение", 1.2f, new Color(0.05f, 0.06f, 0.1f, 0.95f));
        message.SetActive(false);
        CreatePushButton("Info_Button", new Vector3(0f, 1.1f, 3.88f), new Color(0.9f, 0.5f, 0.1f), message, null);

        BuildInterior(2);

        return SaveScene(scene, "Lab2_Locomotion.unity");
    }

    // ---------------------------------------------------------------------
    // Lab 3 - grab interactables, spawn on press, hinge-joint door
    // ---------------------------------------------------------------------

    static string BuildLab3()
    {
        var scene = CreateBaseScene("Lab3");

        CreateBox("Table", null, new Vector3(0f, 0.4f, 1.5f), new Vector3(1.6f, 0.1f, 1.0f), new Color(0.45f, 0.3f, 0.18f));

        CreateGrabCube("Grab_Cube", new Vector3(-0.4f, 0.75f, 1.4f), new Color(0.8f, 0.2f, 0.2f));
        CreateGrabCube("Grab_Cube_2", new Vector3(0.2f, 0.75f, 1.7f), new Color(0.2f, 0.5f, 0.9f));
        CreateGrabCube("Grab_Cube_3", new Vector3(0.5f, 0.75f, 1.3f), new Color(0.3f, 0.8f, 0.3f));

        // A button that spawns a cube when selected.
        var spawner = CreatePushButton("Spawn_Button", new Vector3(-1.4f, 1.0f, 1.5f), new Color(0.85f, 0.85f, 0.2f), null, null);
        var spawn = spawner.AddComponent<SpawnOnSelect>();
        spawn.spawnPoint = spawner.transform;
        spawn.maxObjects = 8;

        CreateHingeDoor(new Vector3(-2.4f, 1.0f, -3.0f));

        BuildInterior(3);

        return SaveScene(scene, "Lab3_Interaction.unity");
    }

    // ---------------------------------------------------------------------
    // Lab 4 - VR user interface (World Space Canvas, buttons, slider, toggle)
    // ---------------------------------------------------------------------

    static string BuildLab4()
    {
        var scene = CreateBaseScene("Lab4");

        // Object whose colour is changed from the UI.
        var target = CreateBox("Color_Target", null, new Vector3(-1.3f, 0.904f, 1.6f), Vector3.one * 0.4f, new Color(0.6f, 0.6f, 0.6f));

        // A point light toggled from the UI.
        var lightGo = new GameObject("UI_Light");
        lightGo.transform.position = new Vector3(-1.3f, 2.4f, 1.6f);
        var roomLight = lightGo.AddComponent<Light>();
        roomLight.type = LightType.Point;
        roomLight.range = 6f;
        roomLight.intensity = 2f;
        roomLight.color = new Color(1f, 0.95f, 0.85f);

        // Shared audio source for UI click sounds.
        var audioGo = new GameObject("UI_Audio");
        var audioSource = audioGo.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.5f;
        var clickClip = CreateToneClip("UI_Click", 880f, 0.08f);

        var canvas = CreateUICanvas("Lab4_UI_Canvas", new Vector3(0f, 1.5f, 2.2f));
        CreateUIPanel(canvas.transform, new Vector2(760f, 600f), new Color(0.08f, 0.09f, 0.12f, 0.94f));

        CreateUIText(canvas.transform, "Панель управления", new Vector2(0f, 240f), new Vector2(700f, 56f), 40, TextAnchor.MiddleCenter);

        var targetRenderer = target.GetComponent<Renderer>();

        var red = CreateUIButton(canvas.transform, "Красный", new Vector2(-240f, 130f), new Vector2(150f, 64f));
        WireColorButton(red, targetRenderer, new Color(0.85f, 0.2f, 0.2f));
        var green = CreateUIButton(canvas.transform, "Зелёный", new Vector2(-80f, 130f), new Vector2(150f, 64f));
        WireColorButton(green, targetRenderer, new Color(0.2f, 0.8f, 0.3f));
        var blue = CreateUIButton(canvas.transform, "Синий", new Vector2(80f, 130f), new Vector2(150f, 64f));
        WireColorButton(blue, targetRenderer, new Color(0.25f, 0.45f, 0.95f));
        var random = CreateUIButton(canvas.transform, "Случайный", new Vector2(240f, 130f), new Vector2(150f, 64f));
        var randomEvent = random.AddComponent<UIButtonEvent>();
        randomEvent.action = UIButtonEvent.ButtonAction.RandomColor;
        randomEvent.colorTarget = targetRenderer;

        CreateUIText(canvas.transform, "Оттенок (Slider)", new Vector2(-190f, 40f), new Vector2(260f, 32f), 24, TextAnchor.MiddleCenter);
        var slider = CreateUISlider(canvas.transform, new Vector2(-190f, -10f), new Vector2(300f, 32f));
        var sliderComp = slider.AddComponent<UIColorSlider>();
        sliderComp.target = targetRenderer;

        var toggle = CreateUIToggle(canvas.transform, "Свет (Toggle)", new Vector2(210f, -10f), new Vector2(320f, 40f));
        var toggleComp = toggle.AddComponent<UILightToggle>();
        toggleComp.targetLight = roomLight;

        CreateUIText(canvas.transform, "Наводите луч контроллера на кнопки и нажимайте (Trigger)",
            new Vector2(0f, -160f), new Vector2(700f, 60f), 22, TextAnchor.MiddleCenter);

        foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
        {
            var snd = btn.gameObject.AddComponent<UIButtonSound>();
            snd.clip = clickClip;
            snd.source = audioSource;
        }

        BuildInterior(4);

        CreateHingeDoor(new Vector3(-2.4f, 1.0f, -3.0f));

        return SaveScene(scene, "Lab4_UI.unity");
    }

    static string BuildLab4Menu()
    {
        var scene = CreateBaseScene("Lab4Menu");

        var audioGo = new GameObject("UI_Audio");
        var audioSource = audioGo.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.5f;
        var clickClip = CreateToneClip("Menu_Click", 660f, 0.08f);

        var canvas = CreateUICanvas("Main_Menu_Canvas", new Vector3(0f, 1.6f, 2.4f));
        CreateUIPanel(canvas.transform, new Vector2(780f, 640f), new Color(0.06f, 0.07f, 0.1f, 0.96f));

        CreateUIText(canvas.transform, "ИММЕРСИВНЫЕ ТЕХНОЛОГИИ", new Vector2(0f, 250f), new Vector2(720f, 56f), 40, TextAnchor.MiddleCenter);
        CreateUIText(canvas.transform, "Главное меню", new Vector2(0f, 200f), new Vector2(720f, 40f), 26, TextAnchor.MiddleCenter);

        var start = CreateUIButton(canvas.transform, "ЗАПУСТИТЬ", new Vector2(0f, 90f), new Vector2(440f, 76f));
        var startEvent = start.AddComponent<UIButtonEvent>();
        startEvent.action = UIButtonEvent.ButtonAction.LoadScene;
        startEvent.sceneName = "Lab6_Trainer";

        var options = CreateUIButton(canvas.transform, "НАСТРОЙКИ", new Vector2(0f, -10f), new Vector2(440f, 76f));
        // "НАСТРОЙКИ" opens the options panel (sound toggle + volume slider) built below.
        var optionsEvent = options.AddComponent<UIButtonEvent>();
        optionsEvent.action = UIButtonEvent.ButtonAction.TogglePanel;

        var quit = CreateUIButton(canvas.transform, "ВЫХОД", new Vector2(0f, -110f), new Vector2(440f, 76f));
        var quitEvent = quit.AddComponent<UIButtonEvent>();
        quitEvent.action = UIButtonEvent.ButtonAction.Quit;

        // Options panel (hidden by default).
        var optionsPanel = CreateUIPanel(canvas.transform, new Vector2(680f, 460f), new Color(0.1f, 0.12f, 0.16f, 0.99f));
        optionsPanel.name = "Options_Panel";
        CreateUIText(optionsPanel.transform, "ОПЦИИ", new Vector2(0f, 170f), new Vector2(620f, 50f), 34, TextAnchor.MiddleCenter);

        var soundToggle = CreateUIToggle(optionsPanel.transform, "Звук интерфейса", new Vector2(-140f, 70f), new Vector2(420f, 40f));
        var soundComp = soundToggle.AddComponent<UIAudioToggle>();
        soundComp.target = audioSource;

        CreateUIText(optionsPanel.transform, "Громкость", new Vector2(0f, 5f), new Vector2(520f, 30f), 22, TextAnchor.MiddleCenter);
        var volumeSlider = CreateUISlider(optionsPanel.transform, new Vector2(0f, -35f), new Vector2(500f, 32f));
        volumeSlider.AddComponent<UIVolumeSlider>();

        var back = CreateUIButton(optionsPanel.transform, "НАЗАД", new Vector2(0f, -150f), new Vector2(240f, 60f));
        var backEvent = back.AddComponent<UIButtonEvent>();
        backEvent.action = UIButtonEvent.ButtonAction.TogglePanel;
        backEvent.panel = optionsPanel;

        optionsPanel.SetActive(false);
        optionsEvent.panel = optionsPanel;

        foreach (var btn in canvas.GetComponentsInChildren<Button>(true))
        {
            var snd = btn.gameObject.AddComponent<UIButtonSound>();
            snd.clip = clickClip;
            snd.source = audioSource;
        }

        BuildInterior(4);

        CreateHingeDoor(new Vector3(-2.4f, 1.0f, -3.0f));

        return SaveScene(scene, "Lab4_Menu.unity");
    }

    // ---------------------------------------------------------------------
    // Lab 5 - C# scripting behaviours
    // ---------------------------------------------------------------------

    static string BuildLab5()
    {
        var scene = CreateBaseScene("Lab5");

        var colorCube = CreateGrabCube("Script_ColorOnGrab", new Vector3(-1.0f, 1.0f, 1.5f), new Color(0.6f, 0.6f, 0.6f));
        colorCube.AddComponent<GrabColorChange>();

        var soundCube = CreateGrabCube("Script_SoundOnGrab", new Vector3(-0.2f, 1.0f, 1.5f), new Color(0.2f, 0.7f, 0.7f));
        var sound = soundCube.AddComponent<InteractionSound>();
        sound.grabClip = CreateToneClip("Grab_Tone", 660f, 0.12f);
        sound.releaseClip = CreateToneClip("Release_Tone", 440f, 0.12f);

        var physCube = CreateGrabCube("Script_PhysicsOnGrab", new Vector3(0.6f, 1.0f, 1.5f), new Color(0.8f, 0.5f, 0.2f));
        var phys = physCube.AddComponent<PhysicsForceOnGrab>();
        // Mass label right next to the cube: it shows the Rigidbody mass live, so the
        // GetComponent demo (mass change on grab) is visible in VR.
        var massCanvas = CreateWorldCanvas("Mass_Label", new Vector3(0.6f, 1.32f, 1.62f),
            "Масса: 1.0 кг", 0.55f, new Color(0.04f, 0.05f, 0.08f, 0.92f));
        var massText = massCanvas.transform.Find("Text");
        phys.massLabel = massText != null ? massText.GetComponent<Text>() : null;

        var hoverCube = CreateSimpleInteractableObject("Script_HoverScale", new Vector3(1.4f, 1.0f, 1.5f), new Color(0.7f, 0.3f, 0.8f));
        hoverCube.AddComponent<HoverScale>();

        BuildInterior(5);

        CreateHingeDoor(new Vector3(-2.4f, 1.0f, -3.0f));

        return SaveScene(scene, "Lab5_Scripting.unity");
    }

    // ---------------------------------------------------------------------
    // Lab 6 - VR trainer: "tidy up the toys" (collect toys into the box, then check)
    // ---------------------------------------------------------------------

    static string BuildLab6()
    {
        var scene = CreateBaseScene("Lab6");

        // Instruction panel on the far wall: task + how the score is awarded.
        var infoCanvas = CreateUICanvas("Training_Canvas", new Vector3(0f, 1.7f, 5.35f));
        CreateUIPanel(infoCanvas.transform, new Vector2(820f, 600f), new Color(0.06f, 0.08f, 0.12f, 0.96f));
        CreateUIText(infoCanvas.transform, "ТРЕНАЖЁР: УБОРКА ИГРУШЕК", new Vector2(0f, 250f), new Vector2(760f, 50f), 34, TextAnchor.MiddleCenter);
        CreateUIText(infoCanvas.transform,
            "1. Возьмите игрушку (Grip)\n2. Положите её в коробку\n3. Нажмите «ПРОВЕРИТЬ»",
            new Vector2(0f, 130f), new Vector2(760f, 170f), 26, TextAnchor.MiddleCenter);
        CreateUIText(infoCanvas.transform,
            "Баллы начисляются за игрушки,\nлежащие в коробке в момент нажатия\n(25 баллов за игрушку)",
            new Vector2(0f, -40f), new Vector2(760f, 130f), 22, TextAnchor.MiddleCenter);

        var statusText = CreateUIText(infoCanvas.transform, "", new Vector2(0f, -195f), new Vector2(760f, 120f), 22, TextAnchor.MiddleCenter);
        statusText.GetComponent<Text>().color = new Color(0.75f, 0.95f, 1f);

        // Toy box: an open crate plus a trigger volume that defines "inside".
        var boxCenter = new Vector3(-3.4f, 0f, 2.4f);
        var boxSize = new Vector3(1.0f, 0.55f, 0.8f);
        var boxRoot = new GameObject("Toy_Box");
        boxRoot.transform.position = boxCenter;
        CreateBox("Toy_Box/Floor", boxRoot.transform, boxCenter + new Vector3(0f, 0.03f, 0f), new Vector3(boxSize.x, 0.06f, boxSize.z), new Color(0.45f, 0.3f, 0.18f));
        CreateBox("Toy_Box/Wall_N", boxRoot.transform, boxCenter + new Vector3(0f, 0.3f, boxSize.z * 0.5f), new Vector3(boxSize.x, boxSize.y, 0.05f), new Color(0.5f, 0.34f, 0.2f));
        CreateBox("Toy_Box/Wall_S", boxRoot.transform, boxCenter + new Vector3(0f, 0.3f, -boxSize.z * 0.5f), new Vector3(boxSize.x, boxSize.y, 0.05f), new Color(0.5f, 0.34f, 0.2f));
        CreateBox("Toy_Box/Wall_E", boxRoot.transform, boxCenter + new Vector3(boxSize.x * 0.5f, 0.3f, 0f), new Vector3(0.05f, boxSize.y, boxSize.z), new Color(0.5f, 0.34f, 0.2f));
        CreateBox("Toy_Box/Wall_W", boxRoot.transform, boxCenter + new Vector3(-boxSize.x * 0.5f, 0.3f, 0f), new Vector3(0.05f, boxSize.y, boxSize.z), new Color(0.5f, 0.34f, 0.2f));

        var boxZoneGo = new GameObject("Toy_Box_Zone");
        boxZoneGo.transform.SetParent(boxRoot.transform, false);
        boxZoneGo.transform.position = boxCenter + new Vector3(0f, 0.32f, 0f);
        var boxZone = boxZoneGo.AddComponent<BoxCollider>();
        boxZone.isTrigger = true;
        boxZone.size = new Vector3(boxSize.x - 0.1f, boxSize.y, boxSize.z - 0.1f);

        // The four toys the player has to collect, placed on the floor right next to
        // the box so the task is short and unambiguous.
        var toys = new[]
        {
            MakeToy(CreateGrabCube("Toy_1", new Vector3(-3.8f, 0.15f, 1.2f), new Color(0.85f, 0.25f, 0.25f))),
            MakeToy(CreateGrabCube("Toy_2", new Vector3(-3.0f, 0.15f, 1.2f), new Color(0.25f, 0.45f, 0.9f))),
            MakeToy(CreateGrabBall("Toy_3", new Vector3(-3.8f, 0.15f, 1.7f), new Color(0.95f, 0.75f, 0.2f))),
            MakeToy(CreateGrabCube("Toy_4", new Vector3(-3.0f, 0.15f, 1.7f), new Color(0.3f, 0.75f, 0.35f))),
        };

        // Shared music + per-toy feedback: music on grab, glow while inside the box.
        var toyAudioGo = new GameObject("Toy_Audio");
        var toyAudio = toyAudioGo.AddComponent<AudioSource>();
        toyAudio.playOnAwake = false;
        toyAudio.spatialBlend = 0f;
        var toyMusic = CreateMelodyClip("Toy_Grab_Music", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.14f);
        foreach (var toy in toys)
        {
            var feedback = toy.gameObject.AddComponent<ToyFeedback>();
            feedback.grab = toy.GetComponent<XRGrabInteractable>();
            feedback.boxZone = boxZone;
            feedback.audioSource = toyAudio;
            feedback.grabMusic = toyMusic;
        }

        // Control console on the same wall: ПРОВЕРИТЬ / ЗАНОВО / В МЕНЮ.
        var controlCanvas = CreateUICanvas("Trainer_Controls", new Vector3(3.3f, 1.5f, 5.35f));
        CreateUIPanel(controlCanvas.transform, new Vector2(560f, 470f), new Color(0.07f, 0.08f, 0.11f, 0.96f));
        CreateUIText(controlCanvas.transform, "УПРАВЛЕНИЕ", new Vector2(0f, 180f), new Vector2(500f, 40f), 28, TextAnchor.MiddleCenter);
        var checkUi = CreateUIButton(controlCanvas.transform, "ПРОВЕРИТЬ", new Vector2(0f, 85f), new Vector2(400f, 68f));
        var resetUi = CreateUIButton(controlCanvas.transform, "ЗАНОВО", new Vector2(0f, 0f), new Vector2(400f, 68f));
        var menuUi = CreateUIButton(controlCanvas.transform, "В МЕНЮ", new Vector2(0f, -85f), new Vector2(400f, 68f));

        var audioGo = new GameObject("UI_Audio");
        var audioSource = audioGo.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.5f;
        var clickClip = CreateToneClip("UI_Click", 880f, 0.08f);

        var trainerGo = new GameObject("Trainer");
        var trainer = trainerGo.AddComponent<ToyCleanupTrainer>();
        trainer.toys = toys;
        trainer.boxZone = boxZone;
        trainer.statusText = statusText.GetComponent<Text>();
        trainer.resetButton = resetUi.GetComponent<Button>();
        trainer.menuButton = menuUi.GetComponent<Button>();
        trainer.menuScene = "Lab4_Menu";
        trainer.pointsPerToy = 25;

        var checkEvent = checkUi.AddComponent<UIButtonEvent>();
        checkEvent.action = UIButtonEvent.ButtonAction.CheckTrainer;
        checkEvent.trainer = trainer;

        // A physical "ПРОВЕРИТЬ" button on a pedestal next to the box: same code path.
        var pedestal = CreateBox("Check_Pedestal", null, boxCenter + new Vector3(1.3f, 0.5f, 0.6f), new Vector3(0.3f, 1.0f, 0.3f), new Color(0.3f, 0.32f, 0.36f));
        var checkButtonGo = CreatePushButton("Check_Button", boxCenter + new Vector3(1.3f, 1.05f, 0.6f), new Color(0.25f, 0.8f, 0.35f), null, null);
        var checkBind = checkButtonGo.AddComponent<TrainerCheckButton>();
        checkBind.trainer = trainer;

        foreach (var btn in controlCanvas.GetComponentsInChildren<Button>(true))
        {
            var snd = btn.gameObject.AddComponent<UIButtonSound>();
            snd.clip = clickClip;
            snd.source = audioSource;
        }

        // Keep the hall focused on the trainer: only the four task toys remain as
        // grabbables (extra cubes and toy cars only confused the objectives).
        DecorateWithToys();
        CreateHingeDoor(new Vector3(-5.4f, 1.0f, -6.0f));

        BuildInterior(6);

        // Locomotion: teleport anchors around the hall.
        TeleportAnchorAt(new Vector3(2.9f, 0f, 2.9f));
        TeleportAnchorAt(boxCenter + new Vector3(0f, 0f, -1.6f));
        TeleportAnchorAt(new Vector3(-4.5f, 0f, -4.5f));
        TeleportAnchorAt(new Vector3(4.5f, 0f, -4.5f));
        TeleportAnchorAt(new Vector3(4.5f, 0f, 4.5f));
        TeleportAnchorAt(new Vector3(-4.5f, 0f, 4.5f));
        ColorRayInteractor(new Color(0.3f, 1f, 0.6f));

        var origin = GameObject.Find("XR Origin (XR Rig)");
        if (origin != null)
            origin.transform.position = new Vector3(0f, 0f, 0.5f);

        return SaveScene(scene, "Lab6_Trainer.unity");
    }

    // Marks a grab-able object as a toy that has to end up in the box.
    static ToyItem MakeToy(GameObject go)
    {
        var toy = go.AddComponent<ToyItem>();
        toy.CaptureStart();
        return toy;
    }

    // Extra (non-interactive) decoration. No loose props remain that could be
    // mistaken for the four toys the trainer asks for.
    static void DecorateWithToys()
    {
        PlaceModel("Furniture/rugRound", new Vector3(2.9f, 0.02f, 2.9f), 0f, S_Furn);
    }

    static GameObject CreateGrabBall(string name, Vector3 position, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.2f;
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial("Mat_" + ColorKey(color), color);
        var body = go.AddComponent<Rigidbody>();
        body.mass = 0.5f;
        var grab = go.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        return go;
    }

    // Turns an already-placed model into a grab-able physics prop.
    static void MakeGrabbable(GameObject go, float mass)
    {
        if (go == null)
            return;
        if (go.GetComponent<Collider>() == null)
            go.AddComponent<BoxCollider>();
        var body = go.AddComponent<Rigidbody>();
        body.mass = mass;
        var grab = go.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
    }


    // ---------------------------------------------------------------------
    // Object helpers
    // ---------------------------------------------------------------------

    static GameObject CreateBox(string name, Transform parent, Vector3 position, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (parent != null)
            go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial("Mat_" + ColorKey(color), color);
        return go;
    }

    static GameObject CreateGrabCube(string name, Vector3 position, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.2f;
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial("Mat_" + ColorKey(color), color);

        var body = go.AddComponent<Rigidbody>();
        body.mass = 1f;
        var grab = go.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        return go;
    }

    static GameObject CreateSimpleInteractableObject(string name, Vector3 position, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.2f;
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial("Mat_" + ColorKey(color), color);
        go.AddComponent<XRSimpleInteractable>();
        return go;
    }

    static GameObject CreatePushButton(string name, Vector3 position, Color color, GameObject messageObject, System.Action onPressed)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        // The primitive's capsule collider is clamped with non-uniform scale and can
        // poke into a wall collider, so when the button is mounted flush to a wall the
        // ray hits the wall first and the button stops responding. A flat box collider
        // matches the thin disc exactly and never protrudes into the wall.
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        var buttonCollider = go.AddComponent<BoxCollider>();
        buttonCollider.size = new Vector3(1f, 2f, 1f);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.12f, 0.03f, 0.12f);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial("Mat_" + ColorKey(color), color);
        go.AddComponent<XRSimpleInteractable>();

        if (messageObject != null)
        {
            var info = go.AddComponent<InfoMessageButton>();
            info.messageObject = messageObject;
        }

        return go;
    }

    static GameObject CreateIndicator(string name, Vector3 position)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.09f;
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial("Indicator", new Color(0.25f, 0.05f, 0.05f));
        go.AddComponent<IndicatorLight>();
        return go;
    }

    // ---------------------------------------------------------------------
    // Nuclear power plant flavoured props (added to every scene, kept modest)
    // ---------------------------------------------------------------------

    static GameObject CreateCylinder(string name, Transform parent, Vector3 position, Vector3 scale, Color color, Vector3 euler)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        if (parent != null)
            go.transform.SetParent(parent, true);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.transform.rotation = Quaternion.Euler(euler);
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial("Mat_" + ColorKey(color), color);
        return go;
    }

    // =====================================================================
    // Kindergarten interior: Kenney models + modular rooms
    // =====================================================================

    const string KenneyRoot = "Assets/Labs/Models/Kenney";
    const float S_Furn = 0.20f;   // Furniture Kit -> metres (wall tile = 2 m)
    const float S_Nature = 1.0f;  // Nature Kit is already ~metres
    const float S_Toy = 1.0f;     // Toy / Food kits are already ~metres

    static Material s_Atlas;

    static Material AtlasMaterial()
    {
        if (s_Atlas != null)
            return s_Atlas;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(KenneyRoot + "/Toys/Textures/colormap.png");
        var path = MaterialsDir + "/KenneyColormap.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            mat = new Material(shader);
            if (tex != null)
                mat.mainTexture = tex;
            AssetDatabase.CreateAsset(mat, path);
        }
        s_Atlas = mat;
        return mat;
    }

    // Instantiates a Kenney model, scales it and puts its base + footprint
    // centre at "pos".
    static GameObject PlaceModel(string relPath, Vector3 pos, float rotY = 0f, float scale = 1f, Transform parent = null, bool atlas = false)
    {
        var path = KenneyRoot + "/" + relPath + ".fbx";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning("[LabBuilder] Missing model: " + path);
            return null;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = Path.GetFileNameWithoutExtension(relPath);
        if (parent != null)
            go.transform.SetParent(parent, true);
        go.transform.localScale = Vector3.one * scale;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.position = Vector3.zero;

        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++)
                b.Encapsulate(rs[i].bounds);
            go.transform.position = new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        }
        else
        {
            go.transform.position = pos;
        }

        if (atlas)
        {
            var m = AtlasMaterial();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = m;
        }

        // Give the static environment collision so the player's Character
        // Controller is blocked by walls and furniture instead of walking through.
        AddStaticColliders(go);

        return go;
    }

    // Gives a placed model collision so the player cannot walk through it.
    // Wall tiles keep their exact MeshCollider (the doorway must stay open); every
    // other prop gets a tight oriented BoxCollider built from its mesh bounds
    // (cheap, and reliable for sweeps from any side).
    static void AddStaticColliders(GameObject go)
    {
        var isWall = go.name.StartsWith("wall");
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null)
                continue;
            if (mf.GetComponent<Collider>() != null)
                continue;

            if (isWall)
            {
                mf.gameObject.AddComponent<MeshCollider>();
            }
            else
            {
                var box = mf.gameObject.AddComponent<BoxCollider>();
                box.center = mf.sharedMesh.bounds.center;
                box.size = mf.sharedMesh.bounds.size;
            }
        }
    }

    static void AddPointLight(Transform parent, Vector3 pos, Color color, float range, float intensity)
    {
        var go = new GameObject("Light");
        go.transform.SetParent(parent, true);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
    }

    const string PicturePath = "Assets/Labs/Textures/detsad.png";

    static Texture2D s_Picture;
    static Material s_PictureMaterial;

    // A framed picture mounted on a wall. `wallInner` is a point on the inner wall
    // surface and `inward` is the unit direction from the wall into the room. The
    // image faces the room and keeps its own aspect ratio.
    static void AddWallPicture(Transform room, Vector3 wallInner, Vector3 inward)
    {
        if (s_Picture == null)
        {
            AssetDatabase.ImportAsset(PicturePath, ImportAssetOptions.ForceSynchronousImport);
            s_Picture = AssetDatabase.LoadAssetAtPath<Texture2D>(PicturePath);
        }
        if (s_Picture == null)
        {
            Debug.LogWarning("[LabBuilder] Wall picture missing: " + PicturePath);
            return;
        }

        var aspect = (float)s_Picture.width / Mathf.Max(1, s_Picture.height);
        var h = 0.85f;
        var w = h * aspect;
        if (w > 1.5f)
        {
            w = 1.5f;
            h = w / aspect;
        }

        if (s_PictureMaterial == null)
        {
            var matPath = MaterialsDir + "/WallPicture.mat";
            s_PictureMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (s_PictureMaterial == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null)
                    shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    shader = Shader.Find("Sprites/Default");
                s_PictureMaterial = new Material(shader) { color = Color.white };
                s_PictureMaterial.mainTexture = s_Picture;
                AssetDatabase.CreateAsset(s_PictureMaterial, matPath);
            }
        }

        // Dark frame, a thin box flush against the wall.
        var frame = CreateBox("Wall_Picture_Frame", room, wallInner + inward * 0.02f,
            new Vector3(w + 0.12f, h + 0.12f, 0.05f), new Color(0.28f, 0.19f, 0.12f));
        frame.transform.rotation = Quaternion.LookRotation(inward, Vector3.up);
        UnityEngine.Object.DestroyImmediate(frame.GetComponent<Collider>());

        // The image itself. Two back-to-back quads are placed just in front of the frame:
        // from the room only the one whose face points inwards is drawn (the other is
        // back-face culled), so the picture is visible and upright no matter which side
        // of the built-in quad counts as the "front".
        GameObject MakeQuad(Quaternion rot, float depth)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Wall_Picture";
            q.transform.SetParent(room, false);
            q.transform.position = wallInner + inward * depth;
            q.transform.localScale = new Vector3(w, h, 1f);
            q.transform.rotation = rot;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.GetComponent<Renderer>().sharedMaterial = s_PictureMaterial;
            return q;
        }

        var probe = MakeQuad(Quaternion.identity, 0.065f);
        var normal = probe.GetComponent<MeshFilter>().sharedMesh.normals[0];
        var faceDir = normal.z >= 0f ? inward : -inward;
        var frontRot = Quaternion.LookRotation(faceDir, Vector3.up);
        probe.transform.rotation = frontRot;
        MakeQuad(frontRot * Quaternion.Euler(0f, 180f, 0f), 0.062f);
    }

    // Mounts the "bear" head trophy on a wall. `wallInner` is a point on the inner
    // wall surface and `inward` is the unit direction from the wall into the room.
    // The flat plaque side is detected from the mesh itself, so the trophy is pressed
    // against the wall with its face into the room regardless of how the FBX was
    // converted on import.
    static void AddBearTrophy(Transform room, Vector3 wallInner, Vector3 inward, float baseY)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyRoot + "/Furniture/bear.fbx");
        if (prefab == null)
        {
            Debug.LogWarning("[LabBuilder] Missing model: Furniture/bear.fbx");
            return;
        }

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = "bear";
        inst.transform.SetParent(room, true);
        inst.transform.localScale = Vector3.one * S_Furn;
        inst.transform.rotation = Quaternion.identity;
        inst.transform.position = Vector3.zero;

        // Find the flat back side along the local Z axis: the plaque has many coplanar
        // vertices at one end, the snout only a few at the other.
        var verts = new List<Vector3>();
        var minZ = float.MaxValue;
        var maxZ = float.MinValue;
        foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null)
                continue;
            foreach (var v in mf.sharedMesh.vertices)
            {
                var local = inst.transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                verts.Add(local);
                if (local.z < minZ) minZ = local.z;
                if (local.z > maxZ) maxZ = local.z;
            }
        }

        if (verts.Count == 0)
        {
            UnityEngine.Object.DestroyImmediate(inst);
            return;
        }

        var threshold = Mathf.Max(0.0001f, (maxZ - minZ) * 0.08f);
        var nearMin = 0;
        var nearMax = 0;
        foreach (var v in verts)
        {
            if (v.z <= minZ + threshold) nearMin++;
            if (v.z >= maxZ - threshold) nearMax++;
        }
        var plaqueSign = nearMax >= nearMin ? 1f : -1f;

        // Rotate so the plaque (plaqueSign * local +Z) points at the wall (-inward).
        var forward = -inward * plaqueSign;
        var rotY = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        inst.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        var renderers = inst.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            UnityEngine.Object.DestroyImmediate(inst);
            return;
        }
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        var halfInward = Mathf.Abs(Vector3.Dot(bounds.extents, inward));
        var center = new Vector3(wallInner.x + inward.x * halfInward, 0f, wallInner.z + inward.z * halfInward);
        inst.transform.position = new Vector3(center.x - bounds.center.x, baseY - bounds.min.y, center.z - bounds.center.z);

        AddStaticColliders(inst);
    }

    // A room shell: Kenney wall tiles (with an optional window/doorway), a wood
    // floor with a teleportation area, and a flat ceiling.
    static GameObject BuildRoom(float w, float d, float h, Color wallColor, Color floorColor, Color ceilColor, bool window, bool doorway)
    {
        var root = new GameObject("Room");

        var floor = CreateBox("Floor", root.transform, new Vector3(0f, -0.05f, 0f), new Vector3(w, 0.1f, d), floorColor);
        floor.AddComponent<TeleportationArea>();
        CreateBox("Ceiling", root.transform, new Vector3(0f, h + 0.05f, 0f), new Vector3(w, 0.1f, d), ceilColor);

        var tw = 10f * S_Furn; // wall tile width ≈ 2 m
        int nx = Mathf.Max(1, Mathf.RoundToInt(w / tw));
        int nz = Mathf.Max(1, Mathf.RoundToInt(d / tw));
        var sx = w / nx;
        var sz = d / nz;

        for (var i = 0; i < nx; i++)
        {
            var x = -w / 2f + sx * (i + 0.5f);
            var north = (window && i == nx - 1) ? "Furniture/wallWindow" : "Furniture/wall";
            var south = (doorway && i == 0) ? "Furniture/wallDoorway" : "Furniture/wall";
            PlaceModel(north, new Vector3(x, 0f, d / 2f), 0f, S_Furn, root.transform);
            PlaceModel(south, new Vector3(x, 0f, -d / 2f), 0f, S_Furn, root.transform);
        }
        for (var j = 0; j < nz; j++)
        {
            var z = -d / 2f + sz * (j + 0.5f);
            PlaceModel("Furniture/wall", new Vector3(w / 2f, 0f, z), 90f, S_Furn, root.transform);
            PlaceModel("Furniture/wall", new Vector3(-w / 2f, 0f, z), 90f, S_Furn, root.transform);
        }

        // ceiling lamp + warm light
        PlaceModel("Furniture/lampSquareCeiling", new Vector3(0f, h, 0f), 0f, S_Furn, root.transform);
        AddPointLight(root.transform, new Vector3(0f, h - 0.3f, 0f), new Color(1f, 0.95f, 0.85f), 12f, 1.6f);

        return root;
    }

    static void ChairRing(Transform parent, Vector3 center, float radius, int count)
    {
        for (var i = 0; i < count; i++)
        {
            var a = 360f / count * i + 20f;
            var rad = a * Mathf.Deg2Rad;
            var p = center + new Vector3(Mathf.Sin(rad) * radius, 0f, Mathf.Cos(rad) * radius);
            PlaceModel("Furniture/chair", p, a + 180f, S_Furn, parent);
        }
    }

    static void BuildInterior(int lab)
    {
        var wall1 = new Color(0.80f, 0.90f, 0.85f);
        var wall2 = new Color(0.96f, 0.87f, 0.78f);
        var wall3 = new Color(0.82f, 0.89f, 0.95f);
        var floor = new Color(0.72f, 0.55f, 0.36f);
        var ceil = new Color(0.95f, 0.95f, 0.97f);

        switch (lab)
        {
            case 1:
            {
                var room = BuildRoom(6f, 6f, 2.58f, wall1, floor, ceil, window: true, doorway: true);
                PlaceModel("Furniture/rugRound", new Vector3(0f, 0.02f, 0f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/table", new Vector3(-1.4f, 0f, -1.4f), 0f, S_Furn, room.transform);
                ChairRing(room.transform, new Vector3(-1.4f, 0f, -1.4f), 1.15f, 4);
                PlaceModel("Furniture/bookcaseOpen", new Vector3(2.55f, 0f, -2.2f), -90f, S_Furn, room.transform);
                PlaceModel("Furniture/pottedPlant", new Vector3(-2.5f, 0f, 2.3f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/plantSmall1", new Vector3(2.5f, 0f, 2.3f), 0f, S_Furn, room.transform);
                // Bear trophy mounted on the east wall.
                AddBearTrophy(room.transform, new Vector3(2.95f, 0f, 1.2f), Vector3.left, 1.2f);
                PlaceModel("Furniture/books", new Vector3(2.4f, 0.9f, -2.2f), 0f, S_Furn, room.transform);
                AddWallPicture(room.transform, new Vector3(-1.2f, 1.6f, 3f - 0.05f), Vector3.back);
                break;
            }
            case 2:
            {
                var room = BuildRoom(6f, 8f, 2.58f, wall3, floor, ceil, window: true, doorway: true);
                for (var i = 0; i < 4; i++)
                    PlaceModel("Furniture/bookcaseClosedDoors", new Vector3(-2.5f, 0f, -2.4f + i * 1.6f), 90f, S_Furn, room.transform);
                PlaceModel("Furniture/coatRackStanding", new Vector3(2.4f, 0f, -3.0f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/bench", new Vector3(2.5f, 0f, 1.0f), -90f, S_Furn, room.transform);
                PlaceModel("Furniture/pottedPlant", new Vector3(2.4f, 0f, 3.4f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/rugDoormat", new Vector3(0f, 0.02f, -3.2f), 0f, S_Furn, room.transform);
                AddWallPicture(room.transform, new Vector3(-1.3f, 1.6f, 4f - 0.05f), Vector3.back);
                break;
            }
            case 3:
            {
                var room = BuildRoom(6f, 6f, 2.58f, wall2, floor, ceil, window: true, doorway: true);
                PlaceModel("Furniture/rugRounded", new Vector3(0f, 0.02f, 0.6f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/bookcaseOpenLow", new Vector3(2.5f, 0f, 2.0f), -90f, S_Furn, room.transform);
                // Bear trophy mounted on the west wall.
                AddBearTrophy(room.transform, new Vector3(-2.95f, 0f, -1.6f), Vector3.right, 1.2f);
                PlaceModel("Furniture/cardboardBoxOpen", new Vector3(-2.4f, 0f, 2.2f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/books", new Vector3(2.35f, 0.9f, 2.0f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/plantSmall2", new Vector3(2.5f, 0f, -2.3f), 0f, S_Furn, room.transform);
                AddWallPicture(room.transform, new Vector3(-1.2f, 1.6f, 3f - 0.05f), Vector3.back);
                break;
            }
            case 4:
            {
                var room = BuildRoom(6f, 6f, 2.58f, wall1, floor, ceil, window: true, doorway: true);
                PlaceModel("Furniture/desk", new Vector3(2.4f, 0f, -2.2f), -90f, S_Furn, room.transform);
                PlaceModel("Furniture/chair", new Vector3(1.2f, 0f, -2.2f), 90f, S_Furn, room.transform);
                PlaceModel("Furniture/tableCloth", new Vector3(-1.6f, 0f, 1.6f), 0f, S_Furn, room.transform);
                ChairRing(room.transform, new Vector3(-1.6f, 0f, 1.6f), 1.15f, 4);
                PlaceModel("Furniture/bookcaseClosed", new Vector3(-2.5f, 0f, -2.2f), 90f, S_Furn, room.transform);
                PlaceModel("Furniture/pottedPlant", new Vector3(2.5f, 0f, 2.3f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/computerScreen", new Vector3(2.4f, 0.5f, -2.2f), -90f, S_Furn, room.transform);
                AddWallPicture(room.transform, new Vector3(-1.2f, 1.6f, 3f - 0.05f), Vector3.back);
                break;
            }
            case 5:
            {
                var room = BuildRoom(6f, 6f, 2.58f, wall3, floor, ceil, window: true, doorway: true);
                PlaceModel("Furniture/rugRectangle", new Vector3(0f, 0.02f, 0.4f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/desk", new Vector3(-2.4f, 0f, -2.2f), 90f, S_Furn, room.transform);
                PlaceModel("Furniture/chairDesk", new Vector3(-1.0f, 0f, -2.2f), 90f, S_Furn, room.transform);
                PlaceModel("Furniture/bookcaseOpen", new Vector3(2.5f, 0f, 2.1f), -90f, S_Furn, room.transform);
                PlaceModel("Furniture/plantSmall3", new Vector3(-2.5f, 0f, 2.3f), 0f, S_Furn, room.transform);
                // Bear trophy mounted on the east wall.
                AddBearTrophy(room.transform, new Vector3(2.95f, 0f, -1.4f), Vector3.left, 1.2f);
                AddWallPicture(room.transform, new Vector3(-1.2f, 1.6f, 3f - 0.05f), Vector3.back);
                break;
            }
            case 6:
            {
                // Wall tiles are 12.90 * S_Furn = 2.58 m tall, so the ceiling must sit
                // at 2.58 m or it floats above the walls (it used to be 2.9 m).
                var room = BuildRoom(12f, 12f, 2.58f, wall1, floor, ceil, window: true, doorway: true);
                PlaceModel("Furniture/rugRectangle", new Vector3(0f, 0.02f, 0f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/loungeSofa", new Vector3(0f, 0f, -4.4f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/loungeChair", new Vector3(-3.4f, 0f, -3.2f), 45f, S_Furn, room.transform);
                PlaceModel("Furniture/tableCoffee", new Vector3(0f, 0f, -2.8f), 0f, S_Furn, room.transform);
                // (The table + chairs that used to stand on top of the toy box were
                // removed; the box now sits on clear floor.)
                PlaceModel("Furniture/tableRound", new Vector3(4.0f, 0f, 2.6f), 0f, S_Furn, room.transform);
                ChairRing(room.transform, new Vector3(4.0f, 0f, 2.6f), 1.15f, 3);
                PlaceModel("Furniture/bookcaseOpen", new Vector3(5.5f, 0f, -1.0f), -90f, S_Furn, room.transform);
                PlaceModel("Furniture/bookcaseClosedWide", new Vector3(-5.6f, 0f, -1.0f), 90f, S_Furn, room.transform);
                PlaceModel("Furniture/pottedPlant", new Vector3(5.4f, 0f, 5.0f), 0f, S_Furn, room.transform);
                PlaceModel("Furniture/pottedPlant", new Vector3(-5.4f, 0f, 5.0f), 0f, S_Furn, room.transform);
                // Bear trophy mounted on the east wall of the big hall.
                AddBearTrophy(room.transform, new Vector3(5.95f, 0f, 0.4f), Vector3.left, 1.3f);
                PlaceModel("Furniture/cabinetBed", new Vector3(-5.6f, 0f, 4.4f), 90f, S_Furn, room.transform);
                AddPointLight(room.transform, new Vector3(-4f, 2.4f, 0f), new Color(1f, 0.9f, 0.8f), 10f, 1.2f);
                AddPointLight(room.transform, new Vector3(4f, 2.4f, 0f), new Color(0.9f, 0.95f, 1f), 10f, 1.2f);
                // North wall is covered by the trainer UI, so the picture goes on the west wall.
                AddWallPicture(room.transform, new Vector3(-5.95f, 1.7f, 1.7f), Vector3.right);
                break;
            }
        }
    }

    // Door: panel + handle. The panel is kinematic and swung by HingeDoor; the handle
    // carries the grab interactable and is pinned to the panel by a FixedJoint, so
    // grabbing the handle drags the panel with it (the joint does the work, the script
    // only drives the swing animation).
    static void CreateHingeDoor(Vector3 position, float widthMetres = 0.8f)
    {
        var doorRoot = new GameObject("Door");
        doorRoot.transform.position = position;

        var bodyGo = new GameObject("Door_Body");
        bodyGo.transform.SetParent(doorRoot.transform, false);
        var doorBody = bodyGo.AddComponent<Rigidbody>();
        doorBody.mass = 8f;
        doorBody.useGravity = false;
        doorBody.isKinematic = true;

        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = "Door_Panel";
        panel.transform.SetParent(bodyGo.transform, false);
        panel.transform.localPosition = new Vector3(widthMetres * 0.5f, 0f, 0f);
        panel.transform.localScale = new Vector3(widthMetres, 2.0f, 0.06f);
        panel.GetComponent<Renderer>().sharedMaterial = GetMaterial("Door", new Color(0.5f, 0.32f, 0.18f));

        // Kinematic body + hinge on Y: the swing script drives it, the joint documents
        // the hinge the lab asks for.
        var hinge = bodyGo.AddComponent<HingeJoint>();
        hinge.axis = new Vector3(0f, 1f, 0f);
        hinge.anchor = new Vector3(0f, 0f, 0f);
        hinge.useLimits = true;
        hinge.limits = new JointLimits { min = openAngleLimit, max = 0f };

        // The handle hangs on the free edge of the panel, slightly proud of it.
        var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        handle.name = "Door_Handle";
        // Parent the handle to the swinging body (not the static root) so it stays
        // attached to the panel while the door opens; previously it hung in the air.
        handle.transform.SetParent(bodyGo.transform, false);
        handle.transform.localPosition = new Vector3(widthMetres - 0.12f, 0f, 0.07f);
        handle.transform.localScale = new Vector3(0.06f, 0.22f, 0.06f);
        handle.GetComponent<Renderer>().sharedMaterial = GetMaterial("Handle", new Color(0.85f, 0.75f, 0.2f));

        var handleBody = handle.AddComponent<Rigidbody>();
        handleBody.mass = 0.5f;
        handleBody.useGravity = false;
        handleBody.isKinematic = true;

        var fixedJoint = handle.AddComponent<FixedJoint>();
        fixedJoint.connectedBody = doorBody;

        var doorScript = bodyGo.AddComponent<HingeDoor>();
        doorScript.openAngle = openAngleLimit;
        doorScript.closeOnRelease = false;

        // Instantaneous movement: the handle is kinematic, so it is driven by transform
        // rather than by the solver. Velocity tracking on a kinematic body does nothing.
        var handleGrab = handle.AddComponent<XRGrabInteractable>();
        handleGrab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        handleGrab.throwOnDetach = false;
        // Grabbing the handle must only drive the door (HingeDoor); with transform
        // tracking off the interactor cannot drag the handle out of the panel.
        handleGrab.trackPosition = false;
        handleGrab.trackRotation = false;
        handleGrab.trackScale = false;
        // The listener itself is registered by HingeDoor.Awake at runtime: listeners added
        // here would live only in the editor session and never make it into the scene file.
        doorScript.handle = handleGrab;
    }

    const float openAngleLimit = -80f;

    static void TeleportAnchorAt(Vector3 position)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Teleport Anchor";
        go.transform.position = new Vector3(position.x, 0.03f, position.z);
        go.transform.localScale = new Vector3(0.6f, 0.03f, 0.6f);
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial("TeleportAnchor", new Color(0.1f, 0.5f, 0.9f));
        var anchor = go.AddComponent<TeleportationAnchor>();
        var destination = new GameObject("Anchor");
        destination.transform.SetParent(go.transform, false);
        anchor.teleportAnchorTransform = destination.transform;
    }

    static void ColorRayInteractor(Color color)
    {
        var origin = GameObject.Find("XR Origin (XR Rig)");
        if (origin == null)
            return;

        var lineVisuals = origin.GetComponentsInChildren<XRInteractorLineVisual>(true);
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

        foreach (var lv in lineVisuals)
        {
            lv.setLineColorGradient = true;
            lv.validColorGradient = gradient;
            // Make the ray line snap/magnetise to the interactable it points at.
            lv.stopLineAtSelection = true;
            lv.snapEndpointIfAvailable = true;
            EditorUtility.SetDirty(lv);
        }

        Debug.Log($"[LabBuilder] Recolored {lineVisuals.Length} interactor line visual(s).");
    }

    static GameObject CreateWorldCanvas(string name, Vector3 position, string text, float width, Color background)
    {
        var canvasGo = new GameObject(name);
        canvasGo.transform.position = position;
        // Face the player (who stands near the origin and looks toward +Z):
        // identity orientation makes the canvas front point back at the viewer.
        canvasGo.transform.rotation = Quaternion.identity;
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        var rect = canvasGo.GetComponent<RectTransform>();
        // The panel is sized in metres but the Text inside is sized in pixels, so the
        // canvas is given a fixed pixel budget per metre. Earlier the canvas was 1.2 x
        // 0.42 "pixels" scaled by 0.5: the 36 px text was wider than the whole panel
        // and got truncated, which read as unreadable text on the background colour.
        const float pixelsPerMetre = 400f;
        rect.sizeDelta = new Vector2(width * pixelsPerMetre, width * 0.35f * pixelsPerMetre);
        canvasGo.transform.localScale = Vector3.one / pixelsPerMetre;
        canvasGo.AddComponent<CanvasScaler>();
        var raycaster = canvasGo.AddComponent<GraphicRaycaster>();
        raycaster.ignoreReversedGraphics = false;

        var bg = new GameObject("Background");
        bg.transform.SetParent(canvasGo.transform, false);
        var bgImage = bg.AddComponent<Image>();
        bgImage.color = background;
        var bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(canvasGo.transform, false);
        var uiText = textGo.AddComponent<Text>();
        uiText.text = text;
        uiText.alignment = TextAnchor.MiddleCenter;
        uiText.color = Color.white;
        uiText.fontSize = 40;
        uiText.fontStyle = FontStyle.Bold;
        uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
        uiText.verticalOverflow = VerticalWrapMode.Overflow;
        uiText.font = GetBuiltinFont();
        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 12f);
        textRect.offsetMax = new Vector2(-16f, -12f);

        return canvasGo;
    }

    // ---------------------------------------------------------------------
    // XR UI helpers (World Space canvas with Tracked Device Graphic Raycaster)
    // ---------------------------------------------------------------------

    static RectTransform NewUIElement(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static GameObject CreateUICanvas(string name, Vector3 position)
    {
        var canvasGo = new GameObject(name, typeof(RectTransform));
        canvasGo.transform.position = position;
        canvasGo.transform.rotation = Quaternion.identity;

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;

        var rect = canvasGo.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(820f, 680f);
        canvasGo.transform.localScale = Vector3.one * 0.0018f;

        canvasGo.AddComponent<CanvasScaler>();
        var ray = canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();
        ray.ignoreReversedGraphics = false;
        return canvasGo;
    }

    static GameObject CreateUIPanel(Transform parent, Vector2 size, Color color)
    {
        var rect = NewUIElement("Panel", parent);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return rect.gameObject;
    }

    static GameObject CreateUIText(Transform parent, string text, Vector2 position, Vector2 size, int fontSize, TextAnchor anchor)
    {
        var rect = NewUIElement("Text", parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var t = rect.gameObject.AddComponent<Text>();
        t.text = text;
        t.alignment = anchor;
        t.color = Color.white;
        t.fontSize = fontSize;
        t.font = GetBuiltinFont();
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return rect.gameObject;
    }

    static GameObject CreateUIButton(Transform parent, string label, Vector2 position, Vector2 size)
    {
        var rect = NewUIElement(label, parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.16f, 0.2f, 0.28f, 1f);

        var button = rect.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.7f, 0.85f, 1f);
        colors.pressedColor = new Color(0.5f, 0.7f, 0.95f);
        colors.selectedColor = new Color(0.7f, 0.85f, 1f);
        button.colors = colors;
        button.targetGraphic = image;

        var textRect = NewUIElement("Text", rect);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var t = textRect.gameObject.AddComponent<Text>();
        t.text = label;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.fontSize = 28;
        t.font = GetBuiltinFont();
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        return rect.gameObject;
    }

    static void WireColorButton(GameObject button, Renderer target, Color color)
    {
        var e = button.AddComponent<UIButtonEvent>();
        e.action = UIButtonEvent.ButtonAction.ChangeColor;
        e.color = color;
        e.colorTarget = target;
    }

    static GameObject CreateUISlider(Transform parent, Vector2 position, Vector2 size)
    {
        var rect = NewUIElement("Slider", parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var slider = rect.gameObject.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.5f;

        var bg = NewUIElement("Background", rect);
        bg.anchorMin = new Vector2(0f, 0.25f);
        bg.anchorMax = new Vector2(1f, 0.75f);
        bg.offsetMin = Vector2.zero;
        bg.offsetMax = Vector2.zero;
        bg.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.12f, 0.9f);

        var fillArea = NewUIElement("Fill Area", rect);
        fillArea.anchorMin = new Vector2(0f, 0.25f);
        fillArea.anchorMax = new Vector2(1f, 0.75f);
        fillArea.offsetMin = new Vector2(5f, 0f);
        fillArea.offsetMax = new Vector2(-5f, 0f);
        var fill = NewUIElement("Fill", fillArea);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(1f, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.color = new Color(0.25f, 0.55f, 0.95f);

        var handleArea = NewUIElement("Handle Slide Area", rect);
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(10f, 0f);
        handleArea.offsetMax = new Vector2(-10f, 0f);
        var handle = NewUIElement("Handle", handleArea);
        handle.sizeDelta = new Vector2(20f, 0f);
        var handleImg = handle.gameObject.AddComponent<Image>();
        handleImg.color = new Color(0.9f, 0.95f, 1f);

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImg;

        return rect.gameObject;
    }

    static GameObject CreateUIToggle(Transform parent, string label, Vector2 position, Vector2 size)
    {
        var rect = NewUIElement("Toggle", parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var toggle = rect.gameObject.AddComponent<Toggle>();
        toggle.isOn = true;

        var bg = NewUIElement("Background", rect);
        bg.anchorMin = new Vector2(0f, 0.5f);
        bg.anchorMax = new Vector2(0f, 0.5f);
        bg.sizeDelta = new Vector2(36f, 36f);
        bg.anchoredPosition = new Vector2(18f, 0f);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0.1f, 0.1f, 0.12f, 0.9f);

        var check = NewUIElement("Checkmark", bg);
        check.anchorMin = Vector2.zero;
        check.anchorMax = Vector2.one;
        check.offsetMin = new Vector2(6f, 6f);
        check.offsetMax = new Vector2(-6f, -6f);
        var checkImg = check.gameObject.AddComponent<Image>();
        checkImg.color = new Color(0.3f, 0.9f, 0.4f);

        var textRect = NewUIElement("Label", rect);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(56f, 0f);
        textRect.offsetMax = Vector2.zero;
        var t = textRect.gameObject.AddComponent<Text>();
        t.text = label;
        t.alignment = TextAnchor.MiddleLeft;
        t.color = Color.white;
        t.fontSize = 24;
        t.font = GetBuiltinFont();
        t.horizontalOverflow = HorizontalWrapMode.Overflow;

        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;

        return rect.gameObject;
    }

    static Font s_Font;

    static Font GetBuiltinFont()
    {
        if (s_Font != null)
            return s_Font;
        // Prefer a real Font asset in the project so it serialises into the scene
        // (the built-in font can come back null in batch mode, leaving UI text blank).
        s_Font = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
        if (s_Font == null)
            s_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (s_Font == null)
            s_Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return s_Font;
    }

    // Generates a short tone and writes it to a real 16-bit PCM WAV file so the
    // clip survives serialisation (a runtime AudioClip.Create asset does not).
    static AudioClip CreateToneClip(string name, float frequency, float duration)
    {
        const int sampleRate = 44100;
        var samples = Mathf.CeilToInt(sampleRate * duration);

        Directory.CreateDirectory(LabsRoot + "/Audio");
        var path = LabsRoot + "/Audio/" + name + ".wav";

        using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var w = new BinaryWriter(stream))
        {
            var dataSize = samples * 2; // 16-bit mono
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataSize);
            w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1);            // PCM
            w.Write((short)1);            // channels
            w.Write(sampleRate);
            w.Write(sampleRate * 2);      // byte rate
            w.Write((short)2);            // block align
            w.Write((short)16);           // bits per sample
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(dataSize);

            for (var i = 0; i < samples; i++)
            {
                var t = (float)i / sampleRate;
                var envelope = Mathf.Clamp01(1f - t / duration);
                var v = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.4f * envelope;
                w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
            }
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    // Writes a short note sequence (a little melody) to a real PCM WAV file.
    static AudioClip CreateMelodyClip(string name, float[] notes, float noteDuration)
    {
        const int sampleRate = 44100;
        var perNote = Mathf.CeilToInt(sampleRate * noteDuration);
        var samples = perNote * notes.Length;

        Directory.CreateDirectory(LabsRoot + "/Audio");
        var path = LabsRoot + "/Audio/" + name + ".wav";

        using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var w = new BinaryWriter(stream))
        {
            var dataSize = samples * 2; // 16-bit mono
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataSize);
            w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1);            // PCM
            w.Write((short)1);            // channels
            w.Write(sampleRate);
            w.Write(sampleRate * 2);      // byte rate
            w.Write((short)2);            // block align
            w.Write((short)16);           // bits per sample
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(dataSize);

            for (var n = 0; n < notes.Length; n++)
            {
                for (var i = 0; i < perNote; i++)
                {
                    var t = (float)i / sampleRate;
                    var envelope = Mathf.Clamp01(1f - (float)i / perNote);
                    var tone = Mathf.Sin(2f * Mathf.PI * notes[n] * t);
                    var harmonic = 0.35f * Mathf.Sin(4f * Mathf.PI * notes[n] * t);
                    var v = (tone + harmonic) * 0.3f * envelope;
                    w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
                }
            }
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    // ---------------------------------------------------------------------
    // Materials
    // ---------------------------------------------------------------------

    static Material GetMaterial(string name, Color color)
    {
        if (s_Materials.TryGetValue(name, out var cached))
            return cached;

        var path = MaterialsDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            mat = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(mat, path);
        }

        s_Materials[name] = mat;
        return mat;
    }

    static string ColorKey(Color c)
    {
        return Mathf.RoundToInt(c.r * 255) + "_" + Mathf.RoundToInt(c.g * 255) + "_" + Mathf.RoundToInt(c.b * 255);
    }
}
