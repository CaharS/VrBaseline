using UnityEngine;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // In an experience whose body is a vehicle, the player is that vehicle from the start: the first one that is
    // placed there, or else a new one where they stand.
    public class BodyVehicle : MonoBehaviour
    {
        const string Drone = "drone";

        [SerializeField] ExperienceSession _session;
        [SerializeField] ExperienceLoader _loader;
        [SerializeField] PlayerRig _rig;
        [SerializeField] PlayerSeating _seating;
        [SerializeField] Respawner _respawner;
        [SerializeField] Transform _head;

        IVehicleBody _vehicle;
        // Only when none was placed.
        GameObject _made;
        bool _fromStart;
        bool _missing;
        int _builtAt;

        void OnEnable()
        {
            _session.Changing += OnChanging;
            _session.Changed += OnChanged;
            _respawner.Respawned += OnRespawned;
        }

        void OnDisable()
        {
            _session.Changing -= OnChanging;
            _session.Changed -= OnChanged;
            _respawner.Respawned -= OnRespawned;
        }

        void Update()
        {
            if (!_session.Editing && _rig.Settings.body == BodyKind.Drone)
            {
                // What has just been built wakes up first.
                if (_seating.Vehicle == null && !_missing && Time.frameCount > _builtAt)
                    Become();
                return;
            }
            _fromStart = false;
            if (_vehicle != null)
                StepOut();
        }

        void Become()
        {
            VehicleBody placed = FindPlaced();
            if (placed == null && _made == null)
            {
                _made = _loader.Spawn(Drone, _head.position, Quaternion.identity);
                _missing = _made == null;
                _builtAt = Time.frameCount;
                return;
            }
            _vehicle = placed != null ? placed : _made.GetComponent<VehicleBody>();
            // Goes on from where the player is after editing, or when it is chosen in the middle of a game.
            if (placed == null || !_fromStart)
                _vehicle.PlaceEyes(_head.position);
            _seating.Become(_vehicle);
            _fromStart = false;
        }

        VehicleBody FindPlaced()
        {
            foreach (ExperienceObject placed in _loader.Objects.Values)
            {
                if (placed != null && placed.TryGetComponent(out VehicleBody vehicle))
                    return vehicle;
            }
            return null;
        }

        void StepOut()
        {
            if (_seating.Vehicle == _vehicle)
                _seating.Stand();
            _vehicle = null;
            if (_made != null)
                Destroy(_made);
        }

        // While the old world is still there to stand on.
        void OnChanging()
        {
            if (_seating.Vehicle != null)
                _seating.Stand();
            StepOut();
        }

        void OnChanged()
        {
            _missing = false;
            _builtAt = Time.frameCount;
        }

        void OnRespawned() => _fromStart = true;
    }
}
