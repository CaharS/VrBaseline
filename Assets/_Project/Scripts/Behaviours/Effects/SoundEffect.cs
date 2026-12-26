using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // A short synthesized tone with a fade-out, until experiences can carry audio files.
    [CatalogBehaviour("sound", typeof(SoundSettings), Description = "Makes a short sound when it is told to.")]
    [RequireComponent(typeof(AudioSource))]
    public class SoundEffect : Effect, ICatalogBehaviour, IWholeBehaviour
    {
        const int SampleRate = 22050;

        SoundSettings _settings = new SoundSettings();
        AudioSource _source;
        AudioClip _clip;

        public void Configure(object settings)
        {
            _settings = (SoundSettings)settings;
            if (_source != null)
                Apply();
        }

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.minDistance = 0.5f;
            Apply();
        }

        void OnDestroy()
        {
            if (_clip != null)
                Destroy(_clip);
        }

        protected override string PlayLabel => "makes its sound";

        public override void Play(EventSignal signal) => _source.PlayOneShot(_clip, _settings.volume);

        void Apply()
        {
            if (_clip != null)
                Destroy(_clip);

            var samples = new float[Mathf.Max(1, (int)(SampleRate * _settings.duration))];
            float phaseStep = 2f * Mathf.PI * _settings.frequency / SampleRate;
            float noise = Mathf.Clamp01(_settings.noise);
            for (int i = 0; i < samples.Length; i++)
            {
                float fade = 1f - (float)i / samples.Length;
                float sample = Mathf.Lerp(Mathf.Sin(i * phaseStep), Random.Range(-1f, 1f), noise);
                samples[i] = sample * fade * fade;
            }
            _clip = AudioClip.Create("Tone", samples.Length, 1, SampleRate, false);
            _clip.SetData(samples, 0);
        }
    }
}
