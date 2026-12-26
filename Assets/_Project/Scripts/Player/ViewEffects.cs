using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // What the experience, its rules and things held to the eyes do to the view: something creeping in from the edges, and
    // one filter over everything. All of it comes and goes softly.
    [DefaultExecutionOrder(100)]
    public class ViewEffects : MonoBehaviour
    {
        const float EdgeTime = 0.5f;
        const float FilterTime = 0.25f;
        const float EdgeDistance = 0.29f;
        // As tangents of the angle from the middle of the view.
        const float EdgeInner = 0.2f;
        const float EdgeOuter = 6f;
        // A panel has to stay readable, but shows what a setting does.
        const float StrongestAtPanel = 0.5f;
        const float MostBentAtPanel = 0.25f;
        // How much farther the bent view reaches at its edges.
        const float FullBend = 0.7f;
        static readonly int EdgeCount = Enum.GetValues(typeof(ViewEdges)).Length;
        static readonly int StrengthsId = Shader.PropertyToID("_Strengths");
        static readonly int FilterId = Shader.PropertyToID("_Filter");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int AmountId = Shader.PropertyToID("_Amount");
        static readonly int EyesId = Shader.PropertyToID("_Eyes");
        static readonly int ScalesId = Shader.PropertyToID("_Scales");

        [SerializeField] PlayerRig _rig;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] ViewZoom _zoom;
        [SerializeField] Camera _camera;
        [SerializeField] MeshRenderer _edges;
        [SerializeField] Material _filterMaterial;
        [SerializeField] Material _xrayMaterial;

        readonly XRayView _xray = new XRayView();
        readonly Vector4[] _eyes = new Vector4[2];
        readonly Vector4[] _scales = new Vector4[2];
        // By kind. Those of the rules last until a time.
        readonly float[] _strengths = new float[EdgeCount];
        readonly float[] _byRule = new float[EdgeCount];
        readonly float[] _byRuleUntil = new float[EdgeCount];
        Mesh _ring;
        MaterialPropertyBlock _block;
        Material _filterLook;
        Material _xrayLook;
        ViewFilterPass _pass;
        UniversalAdditionalCameraData _cameraData;
        ViewFilter _ruleFilter;
        float _ruleFilterStrength;
        float _ruleFilterUntil;
        ViewFilter? _heldFilter;
        float _heldStrength;

        // What is seen right now.
        public ViewFilter Filter { get; private set; }
        public float FilterStrength { get; private set; }
        public float StrengthOf(ViewEdges edges) => _strengths[(int)edges];

        void Awake()
        {
            _ring = MotionVignette.CreateRing("View Edges", EdgeInner, EdgeOuter);
            _edges.GetComponent<MeshFilter>().sharedMesh = _ring;
            _edges.enabled = false;
            _block = new MaterialPropertyBlock();
            _filterLook = new Material(_filterMaterial);
            _xrayLook = new Material(_xrayMaterial);
            _pass = new ViewFilterPass(_filterLook);
            _cameraData = _camera.GetUniversalAdditionalCameraData();
        }

        void OnDestroy()
        {
            Destroy(_ring);
            Destroy(_filterLook);
            Destroy(_xrayLook);
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += AddFilter;

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= AddFilter;
            Forget();
            Array.Clear(_strengths, 0, _strengths.Length);
            FilterStrength = 0f;
            _edges.enabled = false;
            _zoom.Bend = 1f;
        }

        // None takes all of them away. Without seconds it stays.
        public void SetEdges(ViewEdges edges, float strength, float seconds)
        {
            if (edges == ViewEdges.None)
            {
                Array.Clear(_byRule, 0, _byRule.Length);
                return;
            }
            _byRule[(int)edges] = Mathf.Clamp01(strength);
            _byRuleUntil[(int)edges] = Until(seconds);
        }

        // None sees as the experience is set. Without seconds it stays.
        public void SetFilter(ViewFilter filter, float strength, float seconds)
        {
            _ruleFilter = filter;
            _ruleFilterStrength = Mathf.Clamp01(strength);
            _ruleFilterUntil = Until(seconds);
        }

        // Through something held to the eyes, which comes before everything else.
        public void LookThrough(ViewFilter filter, float strength, float zoom)
        {
            // Binoculars leave the filter alone.
            _heldFilter = filter != ViewFilter.None ? filter : (ViewFilter?)null;
            _heldStrength = strength;
            _zoom.Through = zoom;
        }

        public void LookPast()
        {
            _heldFilter = null;
            _zoom.Through = 1f;
        }

        // Nothing that happened in the game goes on.
        public void Forget()
        {
            Array.Clear(_byRule, 0, _byRule.Length);
            _ruleFilter = ViewFilter.None;
        }

        static float Until(float seconds) => seconds > 0f ? Time.time + seconds : float.PositiveInfinity;

        void LateUpdate()
        {
            ViewSettings settings = _rig.Settings.view;
            bool plays = !_rig.IsEditing;
            // While building, the settings are only seen by whoever changes them.
            bool shows = plays || _pointer.PanelAtWrist;
            bool atPanel = _pointer.PanelAtWrist || _pointer.HasQuestion;
            ChangeEdges(settings, shows, plays, atPanel);
            ChangeFilter(settings, shows, plays, atPanel);
        }

        void ChangeEdges(ViewSettings settings, bool shows, bool plays, bool atPanel)
        {
            bool any = false;
            bool changed = false;
            float step = Time.unscaledDeltaTime / EdgeTime;
            for (int i = 1; i < _strengths.Length; i++)
            {
                if (_byRule[i] > 0f && Time.time >= _byRuleUntil[i])
                    _byRule[i] = 0f;
                float wanted = shows && (int)settings.edges == i ? settings.edgeStrength : 0f;
                if (plays)
                    wanted = Mathf.Max(wanted, _byRule[i]);
                if (atPanel)
                    wanted = Mathf.Min(wanted, StrongestAtPanel);
                float strength = Mathf.MoveTowards(_strengths[i], wanted, step);
                changed |= strength != _strengths[i];
                any |= strength > 0f;
                _strengths[i] = strength;
            }
            _edges.enabled = any;
            if (!any)
                return;
            if (changed)
            {
                _block.SetVector(StrengthsId, new Vector4(StrengthOf(ViewEdges.Blood), StrengthOf(ViewEdges.Dark), StrengthOf(ViewEdges.Toxic), StrengthOf(ViewEdges.Radiation)));
                _edges.SetPropertyBlock(_block);
            }
            // As wide to the eyes as ever, however much of the world they see.
            float scale = EdgeDistance / _zoom.Drawn;
            _edges.transform.localPosition = new Vector3(0f, 0f, EdgeDistance);
            _edges.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void ChangeFilter(ViewSettings settings, bool shows, bool plays, bool atPanel)
        {
            if (_ruleFilter != ViewFilter.None && Time.time >= _ruleFilterUntil)
                _ruleFilter = ViewFilter.None;
            ViewFilter wanted = shows ? settings.filter : ViewFilter.None;
            float strength = settings.filterStrength;
            if (plays && _ruleFilter != ViewFilter.None)
            {
                wanted = _ruleFilter;
                strength = _ruleFilterStrength;
            }
            if (plays && _heldFilter.HasValue)
            {
                wanted = _heldFilter.Value;
                strength = _heldStrength;
            }
            if (atPanel)
                strength = Mathf.Min(strength, Bends(wanted) ? MostBentAtPanel : StrongestAtPanel);
            // One goes before the next one comes.
            if (wanted != Filter)
                strength = 0f;
            FilterStrength = Mathf.MoveTowards(FilterStrength, strength, Time.unscaledDeltaTime / FilterTime);
            if (FilterStrength == 0f && wanted != Filter)
            {
                Filter = wanted;
                _xray.Clear();
            }

            float bend = Filter == ViewFilter.Fisheye ? FullBend * FilterStrength : 0f;
            _zoom.Bend = 1f / (1f + bend);
            if (FilterStrength == 0f || Filter == ViewFilter.None)
                return;
            if (Filter == ViewFilter.XRay)
            {
                _xrayLook.SetFloat(StrengthId, FilterStrength);
                _xray.Draw(settings.xrayTags, _xrayLook, _camera);
                return;
            }
            _filterLook.SetInteger(FilterId, (int)Filter);
            _filterLook.SetFloat(StrengthId, FilterStrength);
            _filterLook.SetFloat(AmountId, AmountOf(settings, bend));
        }

        // Shapes are harder to read through these than through a colour.
        static bool Bends(ViewFilter filter) => filter == ViewFilter.Pixels || filter == ViewFilter.Fisheye;

        float AmountOf(ViewSettings settings, float bend)
        {
            switch (Filter)
            {
                case ViewFilter.Pixels:
                    return Mathf.Tan(settings.pixelSize * Mathf.Deg2Rad) * FilterStrength;
                case ViewFilter.HueShift:
                    return settings.hueDegrees * Mathf.Deg2Rad * FilterStrength;
                case ViewFilter.HueCycle:
                    return Mathf.Repeat(Time.time * settings.hueDegreesPerSecond, 360f) * Mathf.Deg2Rad;
                case ViewFilter.Fisheye:
                    return bend;
                default:
                    return 0f;
            }
        }

        void AddFilter(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _camera || FilterStrength == 0f || Filter == ViewFilter.None || Filter == ViewFilter.XRay)
                return;
            bool inHeadset = XRSettings.isDeviceActive && _camera.stereoEnabled;
            for (int i = 0; i < _eyes.Length; i++)
            {
                Matrix4x4 projection = inHeadset ? _camera.GetStereoProjectionMatrix((Camera.StereoscopicEye)i) : _camera.projectionMatrix;
                // The lens is only changed on the way to the headset.
                float zoom = inHeadset ? _zoom.Drawn : 1f;
                // Straight ahead, which is not in the middle of what an eye sees.
                _eyes[i] = new Vector4(0.5f - 0.5f * projection.m02, 0.5f - 0.5f * projection.m12, 0f, 0f);
                // From the tangent of an angle to half the picture.
                _scales[i] = new Vector4(projection.m00 * zoom, projection.m11 * zoom, 0f, 0f);
            }
            _filterLook.SetVectorArray(EyesId, _eyes);
            _filterLook.SetVectorArray(ScalesId, _scales);
            _cameraData.scriptableRenderer.EnqueuePass(_pass);
        }
    }
}
