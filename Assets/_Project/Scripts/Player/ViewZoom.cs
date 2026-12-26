using UnityEngine;
using UnityEngine.XR;
using VrBaseline.Core;
using VrBaseline.Core.Lens;

namespace VrBaseline.Player
{
    // Looks at the world through another lens: wider than the eyes, or like through a telescope. The headset does not
    // know, so turning the head sweeps the picture by more or less than it turned.
    public class ViewZoom : MonoBehaviour
    {
        // A panel has to stay readable and within reach, but shows what the setting does.
        const float WidestAtPanel = 0.7f;
        const float ClosestAtPanel = 1.5f;
        const float ChangeTime = 0.2f;
        const float Widest = 0.3f;
        const float Closest = 8f;

        [SerializeField] PlayerRig _rig;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Camera _camera;
        [SerializeField] MotionVignette _vignette;

        float _fieldOfView;
        float _from = 1f;
        float _to = 1f;
        float _progress = 1f;
        float _bend = 1f;

        public float Zoom { get; private set; } = 1f;

        // What the player holds to their eyes, on top of the setting.
        public float Through { get; set; } = 1f;

        // How much of that is really drawn: less for a filter that needs more of the world to squeeze into the edges.
        public float Drawn => Zoom * _bend;

        public float Bend
        {
            set
            {
                if (value == _bend)
                    return;
                _bend = value;
                Show(Zoom);
            }
        }

        void Awake() => _fieldOfView = _camera.fieldOfView;

        void OnDisable()
        {
            _progress = _from = _to = 1f;
            Show(1f);
        }

        void LateUpdate()
        {
            float wanted = Wanted(Mathf.Clamp(_rig.Settings.zoom * Through, Widest, Closest), _pointer.PanelAtWrist, _rig.IsEditing);
            if (wanted != _to)
            {
                _from = Zoom;
                _to = wanted;
                _progress = 0f;
            }
            if (_progress >= 1f)
                return;
            _progress = Mathf.Min(1f, _progress + Time.unscaledDeltaTime / ChangeTime);
            Show(Mathf.Lerp(_from, _to, _progress));
        }

        // Building needs true sizes, whatever the experience is going to look like.
        internal static float Wanted(float setting, bool panelOpen, bool editing) =>
            panelOpen ? Mathf.Clamp(setting, WidestAtPanel, ClosestAtPanel) : editing ? 1f : setting;

        void Show(float zoom)
        {
            Zoom = zoom;
            zoom = Drawn;
            if (_vignette != null)
                _vignette.Zoom = zoom;
            HeadsetLens.SetZoom(zoom);
            // A headset has its own lenses.
            if (_camera != null && !XRSettings.isDeviceActive)
                _camera.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(_fieldOfView * 0.5f * Mathf.Deg2Rad) / zoom);
        }
    }
}
