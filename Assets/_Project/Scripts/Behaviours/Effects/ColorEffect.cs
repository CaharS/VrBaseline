using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // Colours the object's own shape by a value: a battery that shows its charge, a warning light.
    [CatalogBehaviour("color", typeof(ColorSettings), Description = "Changes its color with a number, like a battery that shows its charge.")]
    public class ColorEffect : MonoBehaviour, ICatalogBehaviour, IPortProvider
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        ColorSettings _settings = new ColorSettings();
        Renderer _renderer;
        MaterialPropertyBlock _block;
        float _amount = 1f;
        Color32 _shown;

        public void Configure(object settings)
        {
            _settings = (ColorSettings)settings;
            if (_renderer != null)
                Apply(true);
        }

        public void CollectPorts(PortMap ports) => ports.Input("amount", SetAmount, "its color, 0 to 1");

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
                Apply(true);
        }

        void SetAmount(float amount)
        {
            _amount = Mathf.Clamp01(amount);
            if (_renderer != null)
                Apply(false);
        }

        void Apply(bool force)
        {
            Color32 color = Evaluate(_settings, _amount);
            if (!force && color.r == _shown.r && color.g == _shown.g && color.b == _shown.b)
                return;
            _shown = color;
            _block.SetColor(BaseColorId, color);
            _renderer.SetPropertyBlock(_block);
        }

        internal static Color Evaluate(ColorSettings settings, float amount)
        {
            Color color = amount < 0.5f
                ? Color.Lerp(settings.low, settings.middle, amount * 2f)
                : Color.Lerp(settings.middle, settings.high, amount * 2f - 1f);
            color.a = 1f;
            return color;
        }
    }
}
