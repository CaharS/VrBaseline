using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // Pushes and looks and sounds like an explosion; nothing breaks, and the player stays where they are. Others set off
    // by it are a matter of rules: whoever has a "hit" sensor notices that it was caught.
    [CatalogBehaviour("explosion", typeof(ExplosionSettings), Description = "Blows up when it is told to and pushes everything around it away.")]
    public class Explosion : Effect, ICatalogBehaviour, INeedsMaterial
    {
        // A rule that sets it off again and again must not make it flicker.
        const float Pause = 0.5f;

        readonly EventPort _exploded = new EventPort();
        ExplosionSettings _settings = new ExplosionSettings();
        Material _material;
        bool _isQueued;
        float _readyTime;

        internal ExplosionSettings Settings => _settings;

        protected override string PlayLabel => "explodes";

        public void Configure(object settings) => _settings = (ExplosionSettings)settings;

        public void SetMaterial(Material material) => _material = material;

        void Awake() => Blasts.Prepare(_material);

        public override void CollectPorts(PortMap ports)
        {
            base.CollectPorts(ports);
            ports.Output("exploded", _exploded, "explodes");
        }

        // One explosion a frame. The others wait for their turn, and nothing goes off twice.
        public override void Play(EventSignal signal)
        {
            if (_isQueued || !isActiveAndEnabled || Time.time < _readyTime)
                return;
            _isQueued = true;
            Blasts.Add(this);
        }

        // False when it was hidden while it waited.
        internal bool TakeTurn()
        {
            _isQueued = false;
            return isActiveAndEnabled;
        }

        internal void Finish()
        {
            _readyTime = Time.time + Pause;
            _exploded.Raise(new EventSignal(gameObject, transform.position));
            if (!_settings.vanish)
                return;
            if (TryGetComponent(out VisibilityEffect visibility))
                visibility.Show(false);
            else
                gameObject.SetActive(false);
        }
    }
}
