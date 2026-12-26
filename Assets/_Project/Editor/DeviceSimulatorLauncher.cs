using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR;
using VrBaseline.Admin;

namespace VrBaseline.Editor
{
    // Starts the XRI device simulator in Play mode when no headset runtime is running (Mac, or Windows without SteamVR).
    // Mouse and keyboard are its hands only while the monitor does not need them (F1).
    [InitializeOnLoad]
    static class DeviceSimulatorLauncher
    {
        const string PrefabPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/XR Device Simulator/XR Device Simulator.prefab";
        const string MenuPath = "VrBaseline/Simulator When No Headset";
        const string PrefKey = "VrBaseline.SimulatorWhenNoHeadset";
        const double CheckDelay = 0.5;
        const float SimulatedEyeHeight = 1.6f;

        static double s_CheckAt = -1;
        static GameObject s_Simulator;
        static MonitorDesk s_Monitor;

        static DeviceSimulatorLauncher()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        static bool Enabled => EditorPrefs.GetBool(PrefKey, true);

        [MenuItem(MenuPath)]
        static void Toggle() => EditorPrefs.SetBool(PrefKey, !Enabled);

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && Enabled)
            {
                s_CheckAt = EditorApplication.timeSinceStartup + CheckDelay;
                EditorApplication.update += WaitForXR;
            }
            else if (change == PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.update -= WaitForXR;
                EditorApplication.update -= GiveWay;
            }
        }

        static void GiveWay()
        {
            if (s_Simulator != null && s_Monitor != null && s_Simulator.activeSelf == s_Monitor.IsOn)
                s_Simulator.SetActive(!s_Monitor.IsOn);
        }

        // XR subsystems start shortly after entering Play mode, so the headset check waits a moment.
        static void WaitForXR()
        {
            if (EditorApplication.timeSinceStartup < s_CheckAt)
                return;
            EditorApplication.update -= WaitForXR;

            if (!EditorApplication.isPlaying || XRSettings.isDeviceActive)
                return;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("XR Device Simulator sample not found at " + PrefabPath);
                return;
            }

            // The simulated headset starts at floor level and no XR runtime applies a floor offset.
            var origin = Object.FindAnyObjectByType<XROrigin>();
            if (origin != null && origin.CameraFloorOffsetObject != null)
                origin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0f, SimulatedEyeHeight, 0f);

            GameObject instance = Object.Instantiate(prefab);
            instance.name = prefab.name;
            Object.DontDestroyOnLoad(instance);
            s_Simulator = instance;
            s_Monitor = Object.FindAnyObjectByType<MonitorDesk>();
            EditorApplication.update += GiveWay;
            Debug.Log("No headset runtime: XR Device Simulator started, F1 switches to it. Disable via VrBaseline > Simulator When No Headset.");
        }
    }
}
