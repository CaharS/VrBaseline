using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // Scene-authored settings until experiences load from data (Phase 2). Edits apply live in Play mode.
    public class ExperienceSettingsSource : MonoBehaviour
    {
        [SerializeField] PlayerRig _rig;
        [SerializeField] ExperienceSettings _settings = new ExperienceSettings();

        void Start()
        {
            if (_rig == null || !_rig.gameObject.scene.IsValid())
                _rig = FindAnyObjectByType<PlayerRig>();
            Apply();
        }

        void OnValidate()
        {
            if (Application.isPlaying && _rig != null && _rig.gameObject.scene.IsValid())
                Apply();
        }

        void Apply()
        {
            if (_rig != null)
                _rig.Apply(_settings.player);
        }
    }
}
