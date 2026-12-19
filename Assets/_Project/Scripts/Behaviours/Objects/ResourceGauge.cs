using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VrBaseline.Behaviours.Objects
{
    // Shows the amount above the object while it, or the device it sits in, is held.
    [RequireComponent(typeof(Resource))]
    public class ResourceGauge : MonoBehaviour
    {
        const float Height = 0.12f;
        const float FontSize = 0.35f;

        Resource _resource;
        XRGrabInteractable _grab;
        TextMeshPro _text;
        Transform _textTransform;
        Transform _head;
        int _shown = int.MinValue;

        void Awake()
        {
            _resource = GetComponent<Resource>();
            _grab = GetComponentInParent<XRGrabInteractable>();

            var label = new GameObject("Gauge");
            label.transform.SetParent(transform, false);
            _text = label.AddComponent<TextMeshPro>();
            // Read after adding the text, which swaps the Transform for a RectTransform.
            _textTransform = label.transform;
            _text.fontSize = FontSize;
            _text.alignment = TextAlignmentOptions.Center;
            _text.rectTransform.sizeDelta = new Vector2(0.3f, 0.06f);
            label.SetActive(false);
        }

        void LateUpdate()
        {
            bool visible = IsHeld();
            if (visible != _text.gameObject.activeSelf)
                _text.gameObject.SetActive(visible);
            if (!visible)
                return;

            bool percent = _resource.Display == ResourceDisplay.Percent;
            // Rounded up, so it reads zero only when nothing is left.
            int value = Mathf.CeilToInt((percent ? _resource.Fraction * 100f : _resource.Amount) - 0.001f);
            if (value != _shown)
            {
                _shown = value;
                _text.SetText(percent ? "{0}%" : "{0}", value);
            }

            if (_head == null)
            {
                Camera head = Camera.main;
                if (head == null)
                    return;
                _head = head.transform;
            }
            Vector3 position = transform.position + Vector3.up * Height;
            _textTransform.SetPositionAndRotation(position, Quaternion.LookRotation(position - _head.position));
        }

        bool IsHeld() => _grab != null && IsHeld(_grab, 0);

        static bool IsHeld(XRGrabInteractable grab, int depth)
        {
            var selecting = grab.interactorsSelecting;
            for (int i = 0; i < selecting.Count; i++)
            {
                if (!(selecting[i] is Socket socket))
                    return true;
                if (depth < 2 && socket.Device != null && socket.Device.TryGetComponent(out XRGrabInteractable device)
                    && IsHeld(device, depth + 1))
                    return true;
            }
            return false;
        }
    }
}
