using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // A lamp: its own shape glows with the intensity and a shadowless light shines forward.
    // The light itself only shows on quality levels whose URP asset has additional lights enabled.
    [CatalogBehaviour("light", typeof(LightSettings), Description = "Glows and gives light.")]
    public class LightEffect : Effect, ICatalogBehaviour, IEditVisual
    {
        const float OffBrightness = 0.15f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        LightSettings _settings = new LightSettings();
        Light _light;
        Renderer _renderer;
        MaterialPropertyBlock _block;
        float _intensity;

        public float Intensity => _intensity;

        public void Configure(object settings)
        {
            _settings = (LightSettings)settings;
            if (_light != null)
                Apply();
        }

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _renderer = GetComponentInChildren<Renderer>();
            var lamp = new GameObject("Light");
            lamp.transform.SetParent(transform, false);
            _light = lamp.AddComponent<Light>();
            _light.shadows = LightShadows.None;
            Apply();
        }

        // An event switches the lamp on and off.
        protected override string PlayLabel => "goes on or off";

        public override void Play(EventSignal signal) => SetIntensity(_intensity > 0f ? 0f : 1f);

        public void SetIntensity(float intensity)
        {
            _intensity = Mathf.Clamp01(intensity);
            if (_light != null)
                Apply();
        }

        public override void CollectPorts(PortMap ports)
        {
            base.CollectPorts(ports);
            ports.Input("intensity", SetIntensity, "how bright it is, 0 to 1");
        }

        void Apply()
        {
            _light.type = _settings.spotAngle > 0f ? LightType.Spot : LightType.Point;
            _light.spotAngle = Mathf.Max(1f, _settings.spotAngle);
            _light.range = _settings.range;
            _light.color = _settings.color;
            _light.intensity = _settings.brightness * _intensity;
            _light.enabled = _settings.brightness > 0f && _intensity > 0f;
            if (_renderer == null)
                return;
            Color color = _settings.color * Mathf.Lerp(OffBrightness, 1f, _intensity);
            color.a = 1f;
            _block.SetColor(BaseColorId, color);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
