using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace VrBaseline.Core
{
    // Tells when a pointer comes over a button, before it is pressed.
    public class PointerHover : MonoBehaviour, IPointerEnterHandler
    {
        public event Action Entered;

        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();
    }
}
