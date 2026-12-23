using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using Object = UnityEngine.Object;

namespace VrBaseline.Player
{
    // One hand carries the panels, the other one's ray points at them. Which is which is the player's own choice,
    // the same in every experience. The ray is on while at least one panel is in use.
    public class PanelPointer : MonoBehaviour
    {
        const string SavedKey = "PanelsOnRightHand";

        [Tooltip("Children of the controllers.")]
        [SerializeField] GameObject _leftRay;
        [SerializeField, FormerlySerializedAs("_ray")] GameObject _rightRay;

        readonly HashSet<Object> _users = new HashSet<Object>();
        XRRayInteractor _ray;
        XRInteractorLineVisual _beam;

        public event Action HandChanged;

        public bool PanelsOnRight { get; private set; }

        // The controller that carries the panels.
        public Transform PanelHand => (PanelsOnRight ? _rightRay : _leftRay).transform.parent;

        public bool PointsAtPanel => _ray.isActiveAndEnabled && _ray.TryGetCurrentUIRaycastResult(out _);

        void Awake()
        {
            PanelsOnRight = PlayerPrefs.GetInt(SavedKey, 0) != 0;
            Refresh();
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
        }
    }
}
