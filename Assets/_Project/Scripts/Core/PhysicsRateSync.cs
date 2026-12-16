using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace VrBaseline.Core
{
    // Physics step must match the headset refresh rate, otherwise held objects jitter.
    public class PhysicsRateSync : MonoBehaviour
    {
        [SerializeField] float _checkInterval = 2f;

        readonly List<XRDisplaySubsystem> _displays = new List<XRDisplaySubsystem>();
        WaitForSecondsRealtime _wait;
        Coroutine _routine;

        void OnEnable()
        {
            _wait = new WaitForSecondsRealtime(_checkInterval);
            _routine = StartCoroutine(SyncLoop());
        }

        void OnDisable()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }

        IEnumerator SyncLoop()
        {
            while (true)
            {
                Sync();
                yield return _wait;
            }
        }

        void Sync()
        {
            SubsystemManager.GetSubsystems(_displays);
            for (int i = 0; i < _displays.Count; i++)
            {
                XRDisplaySubsystem display = _displays[i];
                if (!display.running || !display.TryGetDisplayRefreshRate(out float rate) || rate < 30f)
                    continue;

                float step = 1f / rate;
                if (!Mathf.Approximately(Time.fixedDeltaTime, step))
                    Time.fixedDeltaTime = step;
                return;
            }
        }
    }
}
