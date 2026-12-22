using System;
using UnityEngine;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // The running experience's settings: authored in the scene or replaced by a loaded experience. Edits apply live.
    public class ExperienceSettingsSource : MonoBehaviour
    {
        [SerializeField] PlayerRig _rig;
        [SerializeField] ExperienceSettings _settings = new ExperienceSettings();

        bool _applyPending;

        public event Action SettingsApplied;

        public ExperienceSettings Settings => _settings;

        void Start()
        {
            if (_rig == null || !_rig.gameObject.scene.IsValid())
                _rig = FindAnyObjectByType<PlayerRig>();
            Apply();
        }

        // Applied on the next frame: activating objects (physical head) is not allowed inside OnValidate.
        void OnValidate()
        {
            if (Application.isPlaying && _rig != null && _rig.gameObject.scene.IsValid())
                _applyPending = true;
        }

        void Update()
        {
            if (_applyPending)
            {
                _applyPending = false;
                Apply();
            }
        }

        public void Replace(ExperienceSettings settings)
        {
            _settings = settings;
            Apply();
        }

        // Call after changing Settings in place.
        public void Apply()
        {
            if (_rig != null)
                _rig.Apply(_settings.player);

            ObjectRules.Set(_settings.objectPhysics, _settings.objectGravity, _settings.objectWeight,
                _settings.oneHandLiftKg, _settings.objectEco);

            SettingsApplied?.Invoke();
        }
    }
}
