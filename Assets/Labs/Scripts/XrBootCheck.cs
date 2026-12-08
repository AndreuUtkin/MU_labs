using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

// Диагностика при запуске VR-сборки: через небольшую задержку проверяет, активен ли
// настоящий HMD (шлем), и пишет в лог, что всё в порядке. Если XR не запустился —
// громко предупреждает в консоли вместо «тихого чёрного экрана».
public class XrBootCheck : MonoBehaviour
{
    IEnumerator Start()
    {
        // Ждём 1.5 секунды, чтобы XR-подсистема успела инициализироваться.
        yield return new WaitForSeconds(1.5f);

        // Ищем подключённые устройства с характеристикой «надет на голову» (HMD).
        var devices = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);

        if (devices.Count == 0 && Application.isEditor && !XRSettings.isDeviceActive)
        {
            // В редакторе при выключенном OpenXR на ПК — это нормальный режим симулятора.
            Debug.Log("[XrBootCheck] Editor simulator mode: OpenXR is off on PC, no real HMD expected (Tools/XR to switch).");
        }
        else if (devices.Count == 0)
        {
            // Шлем не обнаружен — вероятно, XR настроен неверно; подсказываем, что проверить.
            Debug.LogWarning("[XrBootCheck] XR head-mounted device NOT detected. " +
                "Объекты не видны? Проверьте: Project Settings -> XR Plug-in Management -> OpenXR включён " +
                "для текущей платформы и установлен OpenXR-рантайм (SteamVR / Meta Quest / Monado).");
        }
        else
        {
            // Всё хорошо — сообщаем имя активного шлема.
            Debug.Log("[XrBootCheck] XR HMD active: " + devices[0].name);
        }
    }
}
