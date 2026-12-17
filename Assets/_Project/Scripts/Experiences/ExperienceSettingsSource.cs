using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // Scene-authored settings until experiences load from data (Phase 2). Edits apply live in Play mode.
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

        // Call after changing Settings in place.
        public void Apply()
        {
            if (_rig != null)
                _rig.Apply(_settings.player);

            IReadOnlyList<Grabbable> grabbables = Grabbable.All;
            for (int i = 0; i < grabbables.Count; i++)
            {
                grabbables[i].SetPhysics(_settings.objectPhysics, _settings.objectGravity);
                grabbables[i].SetWeight(_settings.objectWeight, _settings.oneHandLiftKg);
            }

            SettingsApplied?.Invoke();
        }
    }
}
