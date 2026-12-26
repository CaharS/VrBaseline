using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Effects
{
    // Puts this object back where it started, or sends the player to the spawn point.
    [CatalogBehaviour("reset", typeof(ResetSettings), Description = "Puts the object, or the player, back where it started.")]
    public class ResetEffect : Effect, ICatalogBehaviour
    {
        ResetSettings _settings = new ResetSettings();
        Vector3 _startPosition;
        Quaternion _startRotation;

        public void Configure(object settings) => _settings = (ResetSettings)settings;

        void Start()
        {
            _startPosition = transform.localPosition;
            _startRotation = transform.localRotation;
        }

        protected override string PlayLabel => "is put back";

        public override void Play(EventSignal signal)
        {
            if (_settings.target == ResetTarget.Player)
            {
                var respawner = FindAnyObjectByType<Respawner>();
                if (respawner != null)
                    respawner.Respawn();
                return;
            }

            ObjectPlacing.LetGo(gameObject);
            transform.SetLocalPositionAndRotation(_startPosition, _startRotation);
            ObjectPlacing.Stop(gameObject);
        }
    }
}
