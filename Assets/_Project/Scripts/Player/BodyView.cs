using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // Draws the player's own body: one mesh that the shader bends. It only shows; nothing collides with it. Hidden
    // while editing, where it would stand between the player and the things being built. While the player is a vehicle, it
    // stays behind where they left it and is seen as anybody else, still doing all that they do. Which parts there are is
    // the player's choice, unless the experience asks for a certain body.
    // Runs after the hands have been put outside walls.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class BodyView : MonoBehaviour
    {
        const float ElbowTime = 0.05f;
        const int GroundLayers = 1;
        // How far above or below the floor of the rig a foot can stand.
        const float HighestGround = 0.4f;
        const float LowestGround = 0.35f;

        // The hand of a hanging arm: from its wrist, where z goes on along the arm, to the controller's pose.
        static readonly Matrix4x4 WristToHand =
            Matrix4x4.Rotate(Quaternion.Inverse(Quaternion.LookRotation(ArmPose.HandToPalm - ArmPose.HandToWrist))) * Matrix4x4.Translate(-ArmPose.HandToWrist);

        static readonly int PartsId = Shader.PropertyToID("_Parts");
        static readonly int ColorsId = Shader.PropertyToID("_Colors");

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
        readonly Vector4[] _colors = new Vector4[BodyMesh.ColorCount];
        Footwork _feet;
        Transform _transform;
        Transform _space;
        MeshRenderer _renderer;
        MaterialPropertyBlock _block;
        Mesh _mesh;
        bool _elbowsKnown;
        bool _hasTrunk;
        bool _hasBelt;
        bool _hasArms;
        bool _hasLegs;
        bool _hasHead;
        bool _handsShown = true;
        bool _leftBehind;

        public bool IsShown => _renderer.enabled;
        // What the player looks like instead; null while they are themselves.
        public Transform Vehicle => _rig.IsVehicle && _rig.Seat is IVehicleBody vehicle ? vehicle.Whole : null;
        public bool IsLeftBehind => _leftBehind;
        // What it goes on holding then.
        public List<Transform> StillHeld => _rig.StillHeld;
        public Mesh Mesh => _mesh;

        void Awake()
        {
            _transform = transform;
            _space = _rig.transform;
            _feet = new Footwork(FindGround);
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
            _body.LookChanged += Apply;
            Application.onBeforeRender += FollowHands;
            Apply();
        }

        void OnDisable()
        {
            _rig.SettingsApplied -= Apply;
            _body.LookChanged -= Apply;
            Application.onBeforeRender -= FollowHands;
        }

        // With the head on, for a mirror.
        public void WriteWholeBody(MaterialPropertyBlock block)
        {
            block.SetMatrixArray(PartsId, _parts);
            block.SetVectorArray(ColorsId, _colors);
        }

        void Apply()
        {
            PlayerSettings settings = _rig.Settings;
            BodyLook look = _body.Look;
            BodyKind kind = settings.body is BodyKind.PlayersChoice or >= BodyKind.Drone ? look.kind : settings.body;
            _hasTrunk = kind != BodyKind.HeadAndArms && kind != BodyKind.HandsOnly;
            _hasArms = kind != BodyKind.Armless && kind != BodyKind.HandsOnly;
            _hasLegs = _hasTrunk && kind != BodyKind.Legless;
            _hasHead = kind != BodyKind.HandsOnly;
            // Without a trunk only what is worn needs it.
            _hasBelt = _hasTrunk || settings.hipSockets && settings.grab;
            System.Array.Clear(_parts, 0, _parts.Length);

            _colors[(int)BodyColor.Fixed] = Color.white;
            _colors[(int)BodyColor.Shirt] = look.shirt.linear;
            _colors[(int)BodyColor.Trousers] = look.trousers.linear;
            _colors[(int)BodyColor.Head] = look.head.linear;
            _block.SetVectorArray(ColorsId, _colors);

            _leftBehind = _rig.OwnPlace.HasValue;
            if (!_leftBehind)
            {
                _transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                _transform.localScale = Vector3.one;
            }
            _renderer.enabled = !_rig.IsEditing && (!_rig.IsVehicle || _leftBehind);
            _elbowsKnown = false;
            _feet.Forget();
        }

        // A vehicle has no hands, but a panel needs the ones that work it.
        void Update()
        {
            bool shown = !_rig.IsVehicle || _pointer.IsInUse;
            if (shown == _handsShown)
                return;
            _handsShown = shown;
            _leftHand.SetShown(shown);
            _rightHand.SetShown(shown);
        }

        void LateUpdate()
        {
            if (!_renderer.enabled)
                return;
            BodyEstimate body = _body.Estimate;
            Vector3 scale = Vector3.one * body.Size;
            Matrix4x4 waist = Matrix4x4.TRS(body.Waist, body.WaistTurn, scale);
            if (_hasTrunk)
            {
                _parts[(int)BodyPart.Pelvis] = waist;
                _parts[(int)BodyPart.Chest] = Matrix4x4.TRS(body.Waist, body.ChestTurn, scale);
            }
            if (_hasBelt)
                _parts[(int)BodyPart.Belt] = waist;
            if (_hasLegs)
                DrawLegs(body);
            if (_hasHead)
                _parts[(int)BodyPart.Head] = Matrix4x4.TRS(_space.InverseTransformPoint(_head.position), Quaternion.Inverse(_space.rotation) * _head.rotation, scale);
            Draw(_elbowsKnown ? 1f - Mathf.Exp(-Time.deltaTime / ElbowTime) : 1f);
            _elbowsKnown = true;
        }

        void DrawLegs(BodyEstimate body)
        {
            ISeat seat = _leftBehind ? null : _rig.Seat;
            LegSupport support = seat != null ? LegSupport.Seat : _rig.IsClimbing ? LegSupport.Hands : _rig.IsFalling ? LegSupport.Nothing : LegSupport.Ground;
            float seatFloor = seat != null ? _space.InverseTransformPoint(seat.Frame.position).y : 0f;
            var hands = new ClimbingHands { LeftHolds = _rig.LeftHandHolds, RightHolds = _rig.RightHandHolds };
            if (support == LegSupport.Hands)
            {
                hands.Left = InRig(_leftHand);
                hands.Right = InRig(_rightHand);
            }
            Pose place = Place;
            if (_rig.OwnPlace == null)
                _feet.Ride(_rig.Step);
            _feet.Move(body, place, support, seatFloor, Time.deltaTime, hands);
            Leg(-1f, (int)BodyPart.LeftThigh, body, place);
            Leg(1f, (int)BodyPart.RightThigh, body, place);
        }

        // What the rig's own space is drawn at.
        Pose Place => _rig.OwnPlace ?? new Pose(_space.position, _space.rotation);

        Vector3 InRig(PhysicsHand hand)
        {
            hand.GetShownPose(out Vector3 position, out _);
            return _space.InverseTransformPoint(position);
        }

        void Leg(float side, int part, BodyEstimate body, Pose place)
        {
            Pose ankle = _feet.Ankle(side);
            Quaternion toBody = Quaternion.Inverse(place.rotation);
            LegPose leg = LegPose.Solve(body, side, toBody * (ankle.position - place.position), toBody * ankle.rotation);
            _parts[part] = Limb(leg.Hip, leg.Knee, LegPose.Thigh, body.Size);
            _parts[part + 1] = Limb(leg.Knee, leg.Ankle, LegPose.Shin, body.Size);
            _parts[part + 2] = Matrix4x4.TRS(leg.Ankle, leg.FootTurn, Vector3.one * body.Size);
        }

        bool FindGround(Vector3 at, out float height)
        {
            height = at.y;
            bool onStep = _body.TryGetStep(at, out float step);
            if (onStep)
                height = step;
            if (!Physics.Raycast(at + new Vector3(0f, HighestGround, 0f), Vector3.down, out RaycastHit hit, HighestGround + LowestGround, GroundLayers, QueryTriggerInteraction.Ignore))
                return onStep;
            // Not on top of what lies around. If the player really stands on it, the rig's own floor is up there too.
            if (hit.rigidbody == null || hit.rigidbody.isKinematic)
                height = onStep ? Mathf.Max(step, hit.point.y) : hit.point.y;
            return true;
        }

        // The controllers get their latest pose just before the picture is drawn, and the arms must not come loose.
        [BeforeRenderOrder(1000)]
        void FollowHands()
        {
            if (_renderer.enabled && _elbowsKnown)
                Draw(0f);
        }

        void Draw(float elbowBlend)
        {
            if (_hasArms)
            {
                Arm(-1f, _leftHand, (int)BodyPart.LeftUpperArm, ref _elbows[0], elbowBlend);
                Arm(1f, _rightHand, (int)BodyPart.RightUpperArm, ref _elbows[1], elbowBlend);
            }
            if (_leftBehind)
            {
                DrawLeftBehind();
                return;
            }

            for (int i = 0; i < _parts.Length; i++)
                _ownParts[i] = _parts[i];
            _ownParts[(int)BodyPart.Head] = Matrix4x4.zero;
            if (_pointer.PanelAtWrist)
            {
                int arm = (int)(_pointer.PanelsOnRight ? BodyPart.RightUpperArm : BodyPart.LeftUpperArm);
                _ownParts[arm] = _ownParts[arm + 1] = _ownParts[arm + 2] = Matrix4x4.zero;
            }
            _block.SetMatrixArray(PartsId, _ownParts);
            _renderer.SetPropertyBlock(_block);
        }

        // Life size and with its head on, wherever the rig has gone and however small it is.
        void DrawLeftBehind()
        {
            Pose place = Place;
            _transform.SetPositionAndRotation(place.position, place.rotation);
            _transform.localScale = Vector3.one / _space.lossyScale.x;
            ShowHand(_leftHand, (int)BodyPart.LeftHand);
            ShowHand(_rightHand, (int)BodyPart.RightHand);
            _block.SetMatrixArray(PartsId, _parts);
            _renderer.SetPropertyBlock(_block);
        }

        // Unless the arm has lost it and hangs down.
        void ShowHand(PhysicsHand hand, int part)
        {
            if (_hasArms && _parts[part] != Matrix4x4.zero)
                return;
            hand.GetShownPose(out Vector3 position, out Quaternion turn);
            _parts[part] = Matrix4x4.TRS(_space.InverseTransformPoint(position), Quaternion.Inverse(_space.rotation) * turn, Vector3.one);
        }

        void Arm(float side, PhysicsHand hand, int part, ref Vector3 elbow, float elbowBlend)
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
            // The controller itself looks like a hand. Only an arm that has lost it needs another one, thumb in front.
            _parts[part + 2] = arm.HoldsHand ? Matrix4x4.zero
                : Matrix4x4.TRS(arm.Wrist, Quaternion.LookRotation(arm.Wrist - bend, body.Facing * Vector3.forward), Vector3.one) * WristToHand;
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
