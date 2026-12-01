using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

// Startup diagnostics for headset builds: logs whether a real HMD is active and,
// if XR failed to start, warns loudly instead of leaving a silent black screen.
public class XrBootCheck : MonoBehaviour
{
    IEnumerator Start()
    {
        yield return new WaitForSeconds(1.5f);

        var devices = new List<InputDevice>();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, devices);

        if (devices.Count == 0 && Application.isEditor && !XRSettings.isDeviceActive)
        {
            Debug.Log("[XrBootCheck] Editor simulator mode: OpenXR is off on PC, no real HMD expected (Tools/XR to switch).");
        }
        else if (devices.Count == 0)
        {
            Debug.LogWarning("[XrBootCheck] XR head-mounted device NOT detected. " +
                "Объекты не видны? Проверьте: Project Settings -> XR Plug-in Management -> OpenXR включён " +
                "для текущей платформы и установлен OpenXR-рантайм (SteamVR / Meta Quest / Monado).");
        }
        else
        {
            Debug.Log("[XrBootCheck] XR HMD active: " + devices[0].name);
        }
    }
}
