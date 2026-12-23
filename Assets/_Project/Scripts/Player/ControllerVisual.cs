using UnityEngine;
using UnityEngine.InputSystem;

namespace VrBaseline.Player
{
    // Shows ghost/solid hand state and highlights the controller parts the player presses.
    public class ControllerVisual : MonoBehaviour
    {
        const int Trigger = 0;
        const int Grip = 1;
        const int Stick = 2;
        const int Primary = 3;
        const int Secondary = 4;
        const int Menu = 5;
        const int PartCount = 6;
        const float PressThreshold = 0.5f;
        const float ButtonTravel = 0.0015f;

        [SerializeField] Material _solidMaterial;
        [SerializeField] Material _ghostMaterial;
        [SerializeField] Material _pressedMaterial;

        [Header("Parts")]
        [SerializeField] Transform _trigger;
        [SerializeField] Transform _grip;
        [SerializeField] Transform _stick;
        [SerializeField] Transform _primary;
        [SerializeField] Transform _secondary;
        [SerializeField] Transform _menu;

        [Header("Input")]
        [SerializeField] InputActionReference _triggerValue;
        [SerializeField] InputActionReference _gripValue;
        [SerializeField] InputActionReference _stickValue;
        [SerializeField] InputActionReference _stickClick;
        [SerializeField] InputActionReference _primaryButton;
        [SerializeField] InputActionReference _secondaryButton;
        [SerializeField] InputActionReference _menuButton;

        [Header("Motion")]
        [SerializeField] float _triggerAngle = 15f;
        [SerializeField] float _stickAngle = 20f;
        [SerializeField] float _gripTravel = 0.003f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color TiredColor = new Color(0.9f, 0.1f, 0.05f);

        Renderer[] _renderers;
        MaterialPropertyBlock _tint;
        float _fatigue;
        bool[] _rendererIsPart;
        readonly Transform[] _parts = new Transform[PartCount];
        readonly Renderer[] _partRenderers = new Renderer[PartCount];
        readonly Vector3[] _restPositions = new Vector3[PartCount];
        readonly Quaternion[] _restRotations = new Quaternion[PartCount];
        readonly bool[] _pressed = new bool[PartCount];
        bool _solid = true;

        // How far they are pressed, 0 to 1.
        public float TriggerValue { get; private set; }
        public float GripValue { get; private set; }

        void Awake()
        {
            _parts[Trigger] = _trigger;
            _parts[Grip] = _grip;
            _parts[Stick] = _stick;
            _parts[Primary] = _primary;
            _parts[Secondary] = _secondary;
            _parts[Menu] = _menu;

            _renderers = GetComponentsInChildren<Renderer>(true);
            _rendererIsPart = new bool[_renderers.Length];
            for (int i = 0; i < PartCount; i++)
            {
                Transform part = _parts[i];
                if (part == null)
                    continue;
                _restPositions[i] = part.localPosition;
                _restRotations[i] = part.localRotation;
                _partRenderers[i] = part.GetComponent<Renderer>();
                for (int r = 0; r < _renderers.Length; r++)
                {
                    if (_renderers[r] == _partRenderers[i])
                        _rendererIsPart[r] = true;
                }
            }

            ApplyBaseMaterial();
        }

        public void SetSolid(bool solid)
        {
            if (_solid == solid)
                return;
            _solid = solid;
            ApplyBaseMaterial();
            for (int i = 0; i < PartCount; i++)
                ApplyPartMaterial(i);
            if (_fatigue > 0f)
                ApplyTint();
        }

        // Reddens the controller as the hand tires. No property block at 0, which keeps batching intact.
        public void SetFatigue(float fatigue)
        {
            if (Mathf.Abs(fatigue - _fatigue) < 0.01f && (fatigue > 0f || _fatigue == 0f))
                return;
            _fatigue = fatigue;
            ApplyTint();
        }

        void ApplyTint()
        {
            if (_renderers == null)
                return;
            if (_fatigue > 0f)
            {
                _tint ??= new MaterialPropertyBlock();
                Color color = (_solid ? _solidMaterial : _ghostMaterial).GetColor(BaseColorId);
                Color tinted = Color.Lerp(color, TiredColor, _fatigue);
                tinted.a = color.a;
                _tint.SetColor(BaseColorId, tinted);
            }
            for (int r = 0; r < _renderers.Length; r++)
            {
                if (!_rendererIsPart[r])
                    _renderers[r].SetPropertyBlock(_fatigue > 0f ? _tint : null);
            }
        }

        void Update()
        {
            float trigger = TriggerValue = Read(_triggerValue);
            Rotate(Trigger, Quaternion.Euler(-_triggerAngle * trigger, 0f, 0f));
            SetPressed(Trigger, trigger > PressThreshold);

            float grip = GripValue = Read(_gripValue);
            Move(Grip, new Vector3(_gripTravel * grip, 0f, 0f));
            SetPressed(Grip, grip > PressThreshold);

            Vector2 stick = _stickValue != null ? _stickValue.action.ReadValue<Vector2>() : Vector2.zero;
            Rotate(Stick, Quaternion.Euler(-stick.y * _stickAngle, 0f, -stick.x * _stickAngle));
            SetPressed(Stick, IsPressed(_stickClick) || stick.sqrMagnitude > PressThreshold * PressThreshold);

            PressButton(Primary, IsPressed(_primaryButton));
            PressButton(Secondary, IsPressed(_secondaryButton));
            PressButton(Menu, IsPressed(_menuButton));
        }

        static float Read(InputActionReference reference) =>
            reference != null ? reference.action.ReadValue<float>() : 0f;

        static bool IsPressed(InputActionReference reference) =>
            reference != null && reference.action.IsPressed();

        void PressButton(int index, bool pressed)
        {
            Move(index, pressed ? new Vector3(0f, -ButtonTravel, 0f) : Vector3.zero);
            SetPressed(index, pressed);
        }

        void Rotate(int index, Quaternion offset)
        {
            if (_parts[index] != null)
                _parts[index].localRotation = _restRotations[index] * offset;
        }

        void Move(int index, Vector3 offset)
        {
            if (_parts[index] != null)
                _parts[index].localPosition = _restPositions[index] + offset;
        }

        void SetPressed(int index, bool pressed)
        {
            if (_pressed[index] == pressed)
                return;
            _pressed[index] = pressed;
            ApplyPartMaterial(index);
        }

        void ApplyBaseMaterial()
        {
            Material material = _solid ? _solidMaterial : _ghostMaterial;
            for (int r = 0; r < _renderers.Length; r++)
            {
                if (!_rendererIsPart[r])
                    _renderers[r].sharedMaterial = material;
            }
        }

        void ApplyPartMaterial(int index)
        {
            Renderer renderer = _partRenderers[index];
            if (renderer == null)
                return;
            renderer.sharedMaterial = _pressed[index] ? _pressedMaterial : _solid ? _solidMaterial : _ghostMaterial;
        }
    }
}
