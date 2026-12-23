using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace VrBaseline.Core
{
    // Works for as long as it is pressed: at once, and after a moment again and again.
    public class RepeatButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float Delay = 0.45f;
        const float Interval = 0.1f;

        public event Action Pressed;

        void OnDisable() => StopAllCoroutines();

        public void OnPointerDown(PointerEventData eventData)
        {
            StopAllCoroutines();
            StartCoroutine(Repeat());
        }

        public void OnPointerUp(PointerEventData eventData) => StopAllCoroutines();

        public void OnPointerExit(PointerEventData eventData) => StopAllCoroutines();

        IEnumerator Repeat()
        {
            Pressed?.Invoke();
            yield return new WaitForSecondsRealtime(Delay);
            var pause = new WaitForSecondsRealtime(Interval);
            while (true)
            {
                Pressed?.Invoke();
                yield return pause;
            }
        }
    }
}
