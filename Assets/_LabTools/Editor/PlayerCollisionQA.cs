using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Behavioural test for PlayerCollision, run headless (no VR device needed):
// 1) walking straight at a wall must stop the player short of it,
// 2) walking through a doorway gap must succeed.
// Exits with code 1 if either expectation fails.
public static class PlayerCollisionQA
{
    const string XrOriginPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

    [MenuItem("Tools/Test Player Collision")]
    public static void Run()
    {
        var wallFailure = WalkInto(out var wallHeadZ, wall: true);
        Debug.Log($"[ColQA] walk into wall: head z = {wallHeadZ:F3} (wall face at 0.900) -> {(wallFailure ? "PASS" : "FAIL")}");

        var doorPass = WalkInto(out var doorHeadZ, wall: false);
        Debug.Log($"[ColQA] walk through doorway: head z = {doorHeadZ:F3} (past wall at 1.100) -> {(doorPass ? "PASS" : "FAIL")}");

        if (!wallFailure || !doorPass)
        {
            Debug.LogError("[ColQA] PlayerCollision FAILED");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[ColQA] PlayerCollision OK");
    }

    // Returns true when the expectation is met; also outputs the final head z.
    static bool WalkInto(out float headZ, bool wall)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Floor.
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = new Vector3(0f, -0.05f, 0f);
        floor.transform.localScale = new Vector3(12f, 0.1f, 12f);

        // A wall at z = 1.0, either solid or with a 1.4 m doorway gap around x = 0.
        if (wall)
        {
            MakeWall(0f, 0.8f);
            MakeWall(-1.6f, 0.8f);
            MakeWall(1.6f, 0.8f);
        }
        else
        {
            MakeWall(-1.6f, 0.8f);
            MakeWall(1.6f, 0.8f);
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefab);
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        rig.transform.position = Vector3.zero;
        var collision = rig.AddComponent<PlayerCollision>();

        var lateUpdate = typeof(PlayerCollision).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
        if (lateUpdate == null)
        {
            headZ = 0f;
            return false;
        }

        // First tick primes the "last head" state.
        lateUpdate.Invoke(collision, null);

        // Walk forward in 2 cm steps, as the simulator would over several frames.
        for (var i = 0; i < 150; i++)
        {
            rig.transform.position += Vector3.forward * 0.02f;
            // In edit mode Physics is not stepped, so collider transforms are stale
            // unless they are synced explicitly.
            Physics.SyncTransforms();
            lateUpdate.Invoke(collision, null);
            Physics.SyncTransforms();
        }

        var cam = rig.GetComponentInChildren<Camera>();
        headZ = cam != null ? cam.transform.position.z : rig.transform.position.z;

        // Wall face towards the player is z = 0.9 (1.0 - 0.1 half thickness).
        var passedWall = headZ > 1.1f;
        Object.DestroyImmediate(rig);
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        return wall ? !passedWall : passedWall;
    }

    static void MakeWall(float x, float width)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = "Wall";
        w.transform.position = new Vector3(x, 1.3f, 1.0f);
        w.transform.localScale = new Vector3(width, 2.6f, 0.2f);
    }
}
