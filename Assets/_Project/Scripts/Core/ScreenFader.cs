using System.Collections;
using UnityEngine;

namespace VrBaseline.Core
{
    public class ScreenFader : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] Renderer _renderer;
        [SerializeField] Color _color = Color.black;

        MaterialPropertyBlock _block;
        Coroutine _routine;
        float _alpha;

        public float Alpha => _alpha;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            SetAlpha(0f);
        }

        void OnDisable()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
        }

        public void FadeTo(float alpha, float duration)
        {
            if (_routine != null)
                StopCoroutine(_routine);
            _routine = duration > 0f && isActiveAndEnabled ? StartCoroutine(FadeRoutine(alpha, duration)) : null;
            if (_routine == null)
                SetAlpha(alpha);
        }

        public void SetAlpha(float alpha)
        {
            _alpha = Mathf.Clamp01(alpha);
            Color color = _color;
            color.a = _alpha;
            _block.SetColor(ColorId, color);
            _renderer.SetPropertyBlock(_block);
            _renderer.enabled = _alpha > 0f;
        }

        IEnumerator FadeRoutine(float target, float duration)
        {
            float start = _alpha;
            float time = 0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(start, target, time / duration));
                yield return null;
            }
            SetAlpha(target);
            _routine = null;
        }
    }
}
