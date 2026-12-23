using UnityEngine;

namespace VrBaseline.Player
{
    // Draws the player's own trunk, belt and arms: one mesh that the shader bends. It only shows; nothing collides
    // with it. Hidden while editing, where it would stand between the player and the things being built.
    // Runs after the hands have been put outside walls.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class BodyView : MonoBehaviour
    {
        const float ElbowTime = 0.05f;
        const float FingerTime = 0.07f;
        const int ArmParts = BodyPart.RightUpperArm - BodyPart.LeftUpperArm;

        static readonly int PartsId = Shader.PropertyToID("_Parts");

        [SerializeField] PlayerRig _rig;
        [SerializeField] PlayerBody _body;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Transform _head;
        [SerializeField] PhysicsHand _leftHand;
        [SerializeField] PhysicsHand _rightHand;

        // All of the body, as others would see it.
        readonly Matrix4x4[] _parts = new Matrix4x4[BodyMesh.PartCount];
        // Without what is hidden from the player's own eyes.
        readonly Matrix4x4[] _ownParts = new Matrix4x4[BodyMesh.PartCount];
        // How far each elbow is beside the middle of its arm; follows with a little delay so it never jumps.
        readonly Vector3[] _elbows = new Vector3[2];
        // How far the index finger (x) and the other fingers (y) of each hand are closed.
        readonly Vector2[] _fingers = new Vector2[2];
        Transform _space;
        MeshRenderer _renderer;
        MaterialPropertyBlock _block;
        Mesh _mesh;
        bool _elbowsKnown;

        public bool IsShown => _renderer.enabled;
        public Mesh Mesh => _mesh;

        void Awake()
        {
            _space = _rig.transform;
            _renderer = GetComponent<MeshRenderer>();
            _block = new MaterialPropertyBlock();
            _mesh = BodyMesh.Create();
            // Wherever the player walks to within the room.
            _mesh.bounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(20f, 6f, 20f));
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void OnDestroy() => Destroy(_mesh);

        void OnEnable()
        {
            _rig.SettingsApplied += Apply;
            Application.onBeforeRender += FollowHands;
            Apply();
        }

        void OnDisable()
        {
            _rig.SettingsApplied -= Apply;
            Application.onBeforeRender -= FollowHands;
        }

        // With the head on, for a mirror.
        public void WriteWholeBody(MaterialPropertyBlock block) => block.SetMatrixArray(PartsId, _parts);

        void Apply()
        {
            _renderer.enabled = !_rig.IsEditing;
            _elbowsKnown = false;
        }

        void LateUpdate()
        {
            if (!_renderer.enabled)
                return;
            BodyEstimate body = _body.Estimate;
            Vector3 scale = Vector3.one * body.Size;
            _parts[(int)BodyPart.Pelvis] = Matrix4x4.TRS(body.Waist, body.WaistTurn, scale);
            _parts[(int)BodyPart.Chest] = Matrix4x4.TRS(body.Waist, body.ChestTurn, scale);
            _parts[(int)BodyPart.Head] = Matrix4x4.TRS(_space.InverseTransformPoint(_head.position), Quaternion.Inverse(_space.rotation) * _head.rotation, scale);
            CloseFingers(_leftHand, ref _fingers[0]);
            CloseFingers(_rightHand, ref _fingers[1]);
            Draw(_elbowsKnown ? 1f - Mathf.Exp(-Time.deltaTime / ElbowTime) : 1f);
            _elbowsKnown = true;
        }

        // The controllers get their latest pose just before the picture is drawn, and the arms must not come loose.
        [BeforeRenderOrder(1000)]
        void FollowHands()
        {
            if (_renderer.enabled && _elbowsKnown)
                Draw(0f);
        }

        static void CloseFingers(PhysicsHand hand, ref Vector2 fingers)
        {
            float step = Time.deltaTime / FingerTime;
            fingers.x = Mathf.MoveTowards(fingers.x, hand.Trigger, step);
            fingers.y = Mathf.MoveTowards(fingers.y, hand.Grip, step);
        }

        void Draw(float elbowBlend)
        {
            Arm(-1f, _leftHand, (int)BodyPart.LeftUpperArm, ref _elbows[0], _fingers[0], elbowBlend);
            Arm(1f, _rightHand, (int)BodyPart.RightUpperArm, ref _elbows[1], _fingers[1], elbowBlend);

            for (int i = 0; i < _parts.Length; i++)
                _ownParts[i] = _parts[i];
            _ownParts[(int)BodyPart.Head] = Matrix4x4.zero;
            if (_pointer.PanelAtWrist)
            {
                int arm = (int)(_pointer.PanelsOnRight ? BodyPart.RightUpperArm : BodyPart.LeftUpperArm);
                for (int i = 0; i < ArmParts; i++)
                    _ownParts[arm + i] = Matrix4x4.zero;
            }
            _block.SetMatrixArray(PartsId, _ownParts);
            _renderer.SetPropertyBlock(_block);
        }

        void Arm(float side, PhysicsHand hand, int part, ref Vector3 elbow, Vector2 fingers, float elbowBlend)
        {
            hand.GetShownPose(out Vector3 position, out Quaternion turn);
            position = _space.InverseTransformPoint(position);
            turn = Quaternion.Inverse(_space.rotation) * turn;
            BodyEstimate body = _body.Estimate;
            ArmPose arm = ArmPose.Solve(body, side, position, turn);

            Vector3 middle = (arm.Shoulder + arm.Wrist) * 0.5f;
            elbow = Vector3.Lerp(elbow, arm.Elbow - middle, elbowBlend);
            Vector3 bend = middle + elbow;
            _parts[part] = Limb(arm.Shoulder, bend, ArmPose.UpperArm, body.Size);
            _parts[part + 1] = Limb(bend, arm.Wrist, ArmPose.Forearm, body.Size);
            // A hanging hand has its thumb in front.
            Matrix4x4 glove = Matrix4x4.TRS(arm.Wrist,
                arm.HoldsHand ? turn * BodyMesh.HandTurn : Quaternion.LookRotation(arm.Wrist - bend, body.Facing * Vector3.forward), Vector3.one);
            _parts[part + 2] = glove;
            _parts[part + 3] = glove * GloveShape.Index(side, fingers.x);
            _parts[part + 4] = glove * GloveShape.Fingers(side, fingers.y);
        }

        // From one joint to the next, as long as they are apart.
        static Matrix4x4 Limb(Vector3 from, Vector3 to, float length, float size)
        {
            Vector3 way = to - from;
            float distance = Mathf.Max(0.001f, way.magnitude);
            return Matrix4x4.TRS(from, Quaternion.LookRotation(way / distance), new Vector3(size, size, distance / length));
        }
    }
}
