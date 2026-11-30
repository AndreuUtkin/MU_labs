using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Single entry point for "ПРОВЕРИТЬ" in the toy trainer. One instance sits on the
// physical button (XRSimpleInteractable); the UI button on the wall panel is wired to
// the same trainer through UIButtonEvent.
public class TrainerCheckButton : MonoBehaviour
{
    public ToyCleanupTrainer trainer;

    void Awake()
    {
        var simple = GetComponent<XRSimpleInteractable>();
        if (simple != null)
            simple.selectEntered.AddListener(OnSelected);
    }

    void OnDestroy()
    {
        var simple = GetComponent<XRSimpleInteractable>();
        if (simple != null)
            simple.selectEntered.RemoveListener(OnSelected);
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        if (trainer != null)
            trainer.PressCheck();
    }
}
