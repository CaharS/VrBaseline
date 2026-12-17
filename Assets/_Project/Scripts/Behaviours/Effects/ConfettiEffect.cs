using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    // Replays the particle system's burst. Use world simulation space so a running burst stays put when it moves.
    public class ConfettiEffect : Effect
    {
        [SerializeField] ParticleSystem _particles;
        [Tooltip("On: the burst appears where the trigger happened. Off: it stays at this object's position.")]
        [SerializeField] bool _moveToTrigger;

        Transform _transform;

        void Awake()
        {
            _transform = transform;
            if (_particles == null)
                _particles = GetComponent<ParticleSystem>();
        }

        public override void Play(Vector3 position)
        {
            if (_moveToTrigger)
                _transform.position = position;
            _particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            _particles.Play(true);
        }
    }
}
