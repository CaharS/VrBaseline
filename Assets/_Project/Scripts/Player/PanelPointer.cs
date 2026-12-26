using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using Object = UnityEngine.Object;

namespace VrBaseline.Player
{
    // One hand carries the panels, the other one's ray points at them. Which is which is the player's own choice,
    // the same in every experience. The ray is on while at least one panel is in use.
    public class PanelPointer : MonoBehaviour, IPanelPointer
    {
        const string SavedKey = "PanelsOnRightHand";

        [Tooltip("Children of the controllers.")]
        [SerializeField] GameObject _leftRay;
        [SerializeField, FormerlySerializedAs("_ray")] GameObject _rightRay;

        readonly HashSet<Object> _users = new HashSet<Object>();
        XRRayInteractor _ray;
        XRInteractorLineVisual _beam;
        float _reach;
        float _beamLength;
        float _scale = 1f;

        public event Action HandChanged;

        public bool IsInUse => _users.Count > 0;

        public bool PanelsOnRight { get; private set; }

        // The controller that carries the panels.
        public Transform PanelHand => (PanelsOnRight ? _rightRay : _leftRay).transform.parent;

        // While a question waits for its answer, the other panels and the pointing hand's tools stay out of the way.
        public bool HasQuestion { get; set; }

        // The panel at the wrist is open, right where the player's own forearm would cover it.
        public bool PanelAtWrist { get; set; }

        // The controller whose ray points at them.
        public Transform PointingHand => _ray.transform.parent;

        // Holds a value on a panel and changes it, wherever the ray goes meanwhile.
        public bool IsTurning { get; set; }

        public bool PointsAtPanel => IsTurning || _ray.isActiveAndEnabled && _ray.TryGetCurrentUIRaycastResult(out _);

        // As opposed to the empty rest of a panel.
        public bool PointsAtButton => _ray.isActiveAndEnabled && _ray.TryGetCurrentUIRaycastResult(out RaycastResult hit)
            && hit.gameObject.GetComponentInParent<Selectable>() != null;

        void Awake()
        {
            PanelsOnRight = PlayerPrefs.GetInt(SavedKey, 0) != 0;
            Refresh();
        }

        // Rays are measured in metres of the world, and the panels of a player who is ten times as tall are ten
        // times as far away.
        void Update()
        {
            if (_ray == null)
                return;
            float scale = transform.lossyScale.x;
            if (scale == _scale)
                return;
            _scale = scale;
            FitReach();
        }

        void FitReach()
        {
            // As set up in the prefab. A panel can ask for the ray before this object wakes up.
            if (_reach == 0f)
            {
                _reach = _ray.maxRaycastDistance;
                _beamLength = _beam.lineLength;
            }
            _ray.maxRaycastDistance = _reach * _scale;
            _beam.lineLength = _beamLength * _scale;
        }

        public void SetPanelsOnRight(bool right)
        {
            if (right == PanelsOnRight)
                return;
            // The beam may be hidden right now, and the next to use this ray expects to see it.
            ShowBeam(true);
            PanelsOnRight = right;
            PlayerPrefs.SetInt(SavedKey, right ? 1 : 0);
            PlayerPrefs.Save();
            Refresh();
            HandChanged?.Invoke();
        }

        public void SetInUse(Object panel, bool inUse)
        {
            if (inUse)
                _users.Add(panel);
            else
                _users.Remove(panel);
            Refresh();
        }

        public void Buzz(float strength) => _ray.SendHapticImpulse(strength, 0.02f);

        public void ShowBeam(bool visible)
        {
            if (_beam != null)
                _beam.enabled = visible;
        }

        void Refresh()
        {
            // The scene is going away.
            if (_leftRay == null || _rightRay == null)
                return;
            GameObject ray = PanelsOnRight ? _leftRay : _rightRay;
            (PanelsOnRight ? _rightRay : _leftRay).SetActive(false);
            ray.SetActive(_users.Count > 0);
            if (_ray != null && _ray.gameObject == ray)
                return;
            _ray = ray.GetComponent<XRRayInteractor>();
            _beam = ray.GetComponent<XRInteractorLineVisual>();
            FitReach();
        }
    }
}
