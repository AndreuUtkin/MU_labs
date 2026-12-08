using UnityEngine;

// Скрипт-«предохранитель» для симулятора XR-устройства (XR Device Simulator).
// Симулятор эмулирует шлем и контроллеры мышью/клавиатурой и нужен только в редакторе.
// Он не должен перехватывать управление у настоящего шлема, поэтому:
//  - в собранной игре (билде) объект всегда выключается (а StripEditorSimulatorOnBuild
//    вдобавок вообще удаляет его при сборке);
//  - в редакторе Unity объект остаётся включённым только в «режиме симулятора»
//    (когда OpenXR на ПК выключен). В «режиме шлема» (OpenXR на ПК включён, см.
//    меню Tools/XR/XRModeSwitch) он сам себя отключает, чтобы ригом управляли
//    реальные HMD и контроллеры, а не виртуальные устройства симулятора.
[DefaultExecutionOrder(-10000)] // Выполняемся раньше большинства скриптов (очень низкий приоритет порядка).
public class EditorOnlySimulator : MonoBehaviour
{
    void Awake()
    {
#if UNITY_EDITOR
        // В редакторе: если включён «режим шлема» (флаг MU_StandaloneOpenXR), гасим симулятор.
        if (UnityEditor.EditorPrefs.GetBool("MU_StandaloneOpenXR", true))
            gameObject.SetActive(false);
#else
        // В билде (не в редакторе) симулятор не нужен никогда — выключаем.
        gameObject.SetActive(false);
#endif
    }
}
