using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VrBaseline.Admin
{
    // Lets the mouse press a panel that stands in the world, as seen by the camera of the monitor.
    public sealed class MonitorRaycaster : GraphicRaycaster
    {
        Camera _view;

        public override Camera eventCamera => _view;

        // Off, a mouse on the desk must not press anything in the headset.
        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
        {
            if (_view != null && _view.isActiveAndEnabled)
                base.Raycast(eventData, resultAppendList);
        }

        public static void Add(Canvas canvas, Camera view)
        {
            if (!canvas.TryGetComponent(out MonitorRaycaster raycaster))
                raycaster = canvas.gameObject.AddComponent<MonitorRaycaster>();
            raycaster._view = view;
        }
    }
}
