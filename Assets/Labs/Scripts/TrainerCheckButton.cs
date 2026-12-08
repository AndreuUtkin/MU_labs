using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Единая точка входа для кнопки «ПРОВЕРИТЬ» в тренажёре игрушек. Один экземпляр
// висит на физической кнопке (XRSimpleInteractable); кнопка на настенной панели UI
// привязана к тому же тренажёру через UIButtonEvent.
public class TrainerCheckButton : MonoBehaviour
{
    public ToyCleanupTrainer trainer; // Тренажёр, у которого вызываем проверку.

    void Awake()
    {
        // Подписываемся на нажатие физической кнопки (если на объекте есть XRSimpleInteractable).
        var simple = GetComponent<XRSimpleInteractable>();
        if (simple != null)
            simple.selectEntered.AddListener(OnSelected);
    }

    void OnDestroy()
    {
        // Отписываемся от события.
        var simple = GetComponent<XRSimpleInteractable>();
        if (simple != null)
            simple.selectEntered.RemoveListener(OnSelected);
    }

    // При нажатии сообщаем тренажёру, что нужно выполнить проверку.
    void OnSelected(SelectEnterEventArgs args)
    {
        if (trainer != null)
            trainer.PressCheck();
    }
}
