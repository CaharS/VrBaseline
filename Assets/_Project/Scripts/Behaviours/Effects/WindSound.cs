using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    [CatalogBehaviour("wind", typeof(WindSettings), Description = "Sounds like wind that comes and goes.")]
    [RequireComponent(typeof(AudioSource))]
    public class WindSound : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider
    {
        [SerializeField, Range(0f, 1f)] float _volume = 0.4f;
        [Tooltip("Average seconds between gust changes.")]
        [SerializeField] float _gustInterval = 3f;

        AudioSource _source;
        int _sampleRate;
        uint _rng = 2463534242;
        float _low1;
        float _low2;
        float _gust = 0.5f;
        float _gustTarget = 0.5f;
        float _gustSmoothing;
        int _samplesToNextGust;

        public void Configure(object settings)
        {
            var wind = (WindSettings)settings;
            _gustInterval = wind.gustInterval;
            SetVolume(wind.volume);
        }

        public void CollectPorts(PortMap ports) => ports.Input("volume", SetVolume, "how loud it is, 0 to 1");

        void SetVolume(float volume)
        {
            _volume = Mathf.Clamp01(volume);
            if (_source != null)
                _source.volume = _volume;
        }

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _sampleRate = AudioSettings.outputSampleRate;
            _gustSmoothing = 1f / (_sampleRate * 1.5f);
            _source.clip = AudioClip.Create("Wind", _sampleRate * 10, 1, _sampleRate, true, OnRead);
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.volume = _volume;
        }

        void OnEnable() => _source.Play();

        void OnDisable() => _source.Stop();

        void OnDestroy() => Destroy(_source.clip);

        void OnValidate()
        {
            if (_source != null)
                _source.volume = _volume;
        }

        // Audio thread: no UnityEngine API calls in here.
        void OnRead(float[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                if (--_samplesToNextGust <= 0)
                {
                    _gustTarget = 0.15f + 0.85f * Random01();
                    _samplesToNextGust = (int)(_sampleRate * _gustInterval * (0.5f + Random01()));
                }
                _gust += (_gustTarget - _gust) * _gustSmoothing;

                float noise = Random01() * 2f - 1f;
                float brightness = 0.008f + 0.05f * _gust;
                _low1 += (noise - _low1) * brightness;
                _low2 += (_low1 - _low2) * brightness;
                data[i] = _low2 * (0.25f + 0.75f * _gust) * 8f;
            }
        }

        float Random01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / 16777216f;
        }
    }
}
