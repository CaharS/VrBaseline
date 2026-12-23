using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // Replays the particle system's burst. Use world simulation space so a running burst stays put when it moves.
    [CatalogBehaviour("confetti", typeof(ConfettiSettings), Description = "Throws confetti when it is told to.")]
    public class ConfettiEffect : Effect, ICatalogBehaviour, INeedsMaterial
    {
        [SerializeField] ParticleSystem _particles;
        [Tooltip("On: the burst appears where the trigger happened. Off: it stays at this object's position.")]
        [SerializeField] bool _moveToTrigger;

        ConfettiSettings _settings;
        Material _material;

        public void SetMaterial(Material material) => _material = material;

        public void Configure(object settings)
        {
            _settings = (ConfettiSettings)settings;
            _moveToTrigger = _settings.moveToTrigger;
            if (_particles != null)
                ApplySettings();
        }

        void Awake()
        {
            if (_particles == null)
                _particles = GetComponent<ParticleSystem>();
            if (_particles == null)
                _particles = CreateParticles();
            if (_settings != null)
                ApplySettings();
        }

        public override void Play(EventSignal signal)
        {
            if (_moveToTrigger)
                _particles.transform.position = signal.Position;
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            _particles.Play(true);
        }

        ParticleSystem CreateParticles()
        {
            // On a child of its own: moving the burst must not move the object.
            var holder = new GameObject("Confetti");
            holder.transform.SetParent(transform, false);
            var particles = holder.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new ParticleSystem.MinMaxGradient(CreateColors()) { mode = ParticleSystemGradientMode.RandomColor };
            main.gravityModifier = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            holder.GetComponent<ParticleSystemRenderer>().sharedMaterial = _material;
            return particles;
        }

        static Gradient CreateColors()
        {
            var gradient = new Gradient { mode = GradientMode.Fixed };
            gradient.SetKeys(new[]
            {
                new GradientColorKey(new Color(0.95f, 0.3f, 0.3f), 0.25f),
                new GradientColorKey(new Color(1f, 0.8f, 0.2f), 0.5f),
                new GradientColorKey(new Color(0.3f, 0.75f, 0.4f), 0.75f),
                new GradientColorKey(new Color(0.3f, 0.55f, 0.95f), 1f),
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        void ApplySettings()
        {
            ParticleSystem.MainModule main = _particles.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(_settings.speed * 0.5f, _settings.speed);
            main.maxParticles = _settings.count;
            ParticleSystem.EmissionModule emission = _particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)_settings.count) });
        }
    }
}
