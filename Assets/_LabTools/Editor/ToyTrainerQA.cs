using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Headless behaviour test for the ЛР6 toy trainer: only toys that are inside the box
// AND not held may count, and the score has to follow that count.
// Run with: -executeMethod ToyTrainerQA.Run (exit code 1 on failure).
public static class ToyTrainerQA
{
    [MenuItem("Tools/Test Toy Trainer")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Labs/Scenes/Lab6_Trainer.unity", OpenSceneMode.Single);

        var trainer = Object.FindFirstObjectByType<ToyCleanupTrainer>();
        if (trainer == null)
        {
            Debug.LogError("[ToyQA] ToyCleanupTrainer not found");
            EditorApplication.Exit(1);
            return;
        }

        var failures = 0;
        var box = trainer.boxZone;

        // 1) Starting state: toys lie on the mat, the box is empty.
        trainer.ResetTrainer();
        Expect(ref failures, "empty box -> 0", trainer.CountToysInBox(), 0);
        Expect(ref failures, "max score = 4 toys * 25", trainer.MaxScore, 100);

        // 2) All toys into the box -> all four count.
        PutAllToysInBox(trainer, box);
        Expect(ref failures, "all 4 toys in the box -> 4", trainer.CountToysInBox(), 4);

        // 3) A toy still held in the hand must not count.
        SetHeld(trainer.toys[0], true);
        Expect(ref failures, "one toy held -> 3", trainer.CountToysInBox(), 3);
        SetHeld(trainer.toys[0], false);

        // 4) Reset puts every toy back on the mat -> the box is empty again.
        trainer.ResetTrainer();
        Expect(ref failures, "after reset -> 0", trainer.CountToysInBox(), 0);
        foreach (var toy in trainer.toys)
        {
            var insideBox = box.bounds.Contains(toy.Center());
            if (insideBox)
                Expect(ref failures, "reset returned " + toy.name + " to the mat", 1, 0);
        }

        // 5) Pressing the button locks in the score of the current state.
        PutAllToysInBox(trainer, box);
        trainer.PressCheck();
        Expect(ref failures, "check with 4 toys -> score 100", trainer.LastScore, 100);
        ExpectStr(ref failures, "grade for 4/4", trainer.toys.Length == 4 ? ToyCleanupTrainer.GradeFor(trainer.LastCount, 4) : "?", "Отлично");
        if (!trainer.Finished)
        {
            failures++;
            Debug.LogError("[ToyQA] FAIL: trainer not marked finished after check");
        }

        // 6) Pressing again must not silently change the recorded result.
        foreach (var toy in trainer.toys)
            toy.transform.position = toy.startPosition + Vector3.up * 3f;
        trainer.PressCheck();
        Expect(ref failures, "second press ignored, score stays 100", trainer.LastScore, 100);
        Expect(ref failures, "second press ignored, attempts stays 1", trainer.Attempts, 1);

        // 7) Grade thresholds.
        ExpectStr(ref failures, "grade 3/4", ToyCleanupTrainer.GradeFor(3, 4), "Хорошо");
        ExpectStr(ref failures, "grade 2/4", ToyCleanupTrainer.GradeFor(2, 4), "Удовлетворительно");
        ExpectStr(ref failures, "grade 1/4", ToyCleanupTrainer.GradeFor(1, 4), "Требуется повторение");
        ExpectStr(ref failures, "grade 0/4", ToyCleanupTrainer.GradeFor(0, 4), "Требуется повторение");

        if (failures > 0)
        {
            Debug.LogError($"[ToyQA] {failures} check(s) failed");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[ToyQA] Toy trainer OK");
    }

    static void PutAllToysInBox(ToyCleanupTrainer trainer, BoxCollider box)
    {
        var i = 0;
        foreach (var toy in trainer.toys)
        {
            toy.transform.position = box.transform.TransformPoint(box.center + new Vector3((i - 1.5f) * 0.2f, 0f, 0f));
            i++;
        }
    }

    // isSelected is an auto-property with a private setter, so the test writes its
    // backing field directly to simulate a toy that is being held.
    static void SetHeld(ToyItem toy, bool held)
    {
        var grab = toy.GetComponent<XRGrabInteractable>();
        if (grab == null)
            return;

        var field = typeof(XRBaseInteractable).GetField("<isSelected>k__BackingField",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
        {
            Debug.LogError("[ToyQA] cannot simulate a held toy: isSelected backing field not found");
            return;
        }
        field.SetValue(grab, held);
    }

    static void Expect(ref int failures, string what, int actual, int expected)
    {
        if (actual == expected)
        {
            Debug.Log($"[ToyQA] OK   {what} = {actual}");
            return;
        }
        failures++;
        Debug.LogError($"[ToyQA] FAIL {what}: got {actual}, expected {expected}");
    }

    static void ExpectStr(ref int failures, string what, string actual, string expected)
    {
        if (actual == expected)
        {
            Debug.Log($"[ToyQA] OK   {what} = {actual}");
            return;
        }
        failures++;
        Debug.LogError($"[ToyQA] FAIL {what}: got {actual}, expected {expected}");
    }
}
