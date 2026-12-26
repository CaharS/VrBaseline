using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // A hum that starts and stops softly. One second of it is made once and played over and over, faster for a higher one.
    [CatalogBehaviour("motor", typeof(MotorSettings), Description = "Hums like a motor while it runs, higher the faster it goes.")]
    public class MotorSound : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider
    {
        const int SampleRate = 22050;
        const int Harmonics = 7;
        // Two motors that are never quite alike.
        const float Detuned = 3f;
        const float FadeTime = 0.4f;
        const float PitchTime = 0.15f;

        MotorSettings _settings = new MotorSettings();
        AudioSource _source;
        AudioClip _clip;
        bool _running;
        float _speed;
        float _loudness;

        public void Configure(object settings)
        {
            _settings = (MotorSettings)settings;
            _running = _settings.runningAtStart;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("running", value => _running = value > 0.5f, "hums", true);
            ports.Input("speed", value => _speed = Mathf.Clamp01(value), wire: "how fast it hums, 0 to 1");
        }

        void Awake()
        {
            _clip = Create(Mathf.Round(_settings.frequency));
            // Its own: another sound on the same object must not be turned down along with it.
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.clip = _clip;
            _source.spatialBlend = 1f;
            _source.minDistance = 0.4f;
            _source.dopplerLevel = 0f;
            _source.volume = 0f;
        }

        void OnDestroy() => Destroy(_clip);

        void OnDisable() => _loudness = 0f;

        void Update()
        {
            float wanted = _running ? 1f : 0f;
            if (_loudness == 0f && wanted == 0f)
                return;
            _loudness = Mathf.MoveTowards(_loudness, wanted, Time.deltaTime / FadeTime);
            _source.volume = _loudness * _settings.volume;
            // It winds up from below while it starts.
            float pitch = (0.6f + 0.4f * _loudness) * (1f + _settings.rise * _speed);
            _source.pitch = Mathf.Lerp(_source.pitch, pitch, 1f - Mathf.Exp(-Time.deltaTime / PitchTime));
            if (_loudness == 0f)
                _source.Stop();
            else if (!_source.isPlaying)
                _source.Play();
        }

        // Whole numbers of waves, so the end runs on into the beginning.
        static AudioClip Create(float frequency)
        {
            var samples = new float[SampleRate];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / SampleRate;
                float sample = 0f;
                for (int harmonic = 1; harmonic <= Harmonics; harmonic++)
                {
                    sample += (Mathf.Sin(2f * Mathf.PI * frequency * harmonic * time)
                        + Mathf.Sin(2f * Mathf.PI * (frequency + Detuned) * harmonic * time)) / harmonic;
                }
                samples[i] = sample * 0.2f;
            }
            var clip = AudioClip.Create("Motor", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
