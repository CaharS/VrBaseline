using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Core;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Both hands as editing tools: the trigger selects and pulls the handles of the selected object, the grip
    // carries, and a second hand turns and resizes. Objects move freely while held; letting go writes one
    // step to the document, which rebuilds them. Enabled only while editing.
    public class EditTools : MonoBehaviour
    {
        const int ObjectLayers = 1;
        const float TouchRadius = 0.06f;
        const float BeamRange = 1000f;
        const float IdleBeam = 1.5f;
        // Larger things, as big as they look, are mostly floors and walls: they only move once selected.
        const float LooseSize = 3f;
        const float ReachSpeed = 1.5f;
        const float TurnSpeed = 90f;
        const float StickDeadZone = 0.3f;
        const float CopyGap = 0.05f;
        // On things that look smaller than this many handles, the handles would be all there is.
        const float FewestHandles = 6f;

        static readonly Color s_BeamColor = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color32 s_TargetColor = new Color32(255, 255, 255, 150);
        static readonly Color32 s_LargeTargetColor = new Color32(255, 255, 255, 60);
        static readonly Color32 s_SelectedColor = PanelUi.AccentColor;
        static readonly Color32 s_HandleColor = new Color32(235, 238, 242, 255);
        static readonly Color32 s_StartColor = new Color32(90, 220, 130, 255);

        [SerializeField] ExperienceSession _session;
        [SerializeField] ExperienceLoader _loader;
        [SerializeField] PlayerRig _rig;
        [SerializeField] EditNavigation _navigation;
        [SerializeField] Transform _head;
        [SerializeField] EditHand _left = new EditHand();
        [SerializeField] EditHand _right = new EditHand();
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Material _overlayMaterial;
        [SerializeField] Material _beamMaterial;

        readonly Collider[] _touched = new Collider[32];
        EditOverlay _overlay;
        EditPhysics _physics;
        ExperienceDocument _document;

        ExperienceObject _selected;
        string _selectedId;
        Bounds _bounds;

        ObjectDrag _drag;
        ObjectStretch _stretch;
        // The hand that carries or stretches, and the one that joined it.
        EditHand _lead;
        EditHand _helper;
        // Where the carried object is when snapped.
        Pose _landing;
        float _landingFactor;
        // Points at a panel, so it is not a tool.
        EditHand _onPanel;
        bool _stretchesByTouch;
        float _pullStart;

        // The selection, the last step or the snapping is different now.
        public event Action Changed;

        // Loose things fall and get pushed.
        public bool HasPhysics => _physics != null && _physics.IsOn;
        public bool Snaps { get; private set; } = true;
        public float SnapStep => EditSnap.StepFor(_navigation.ViewScale);
        public bool HasSelection => _selected != null;
        public string SelectedName => _selected == null || !_document.Data.objects.ContainsKey(_selectedId) ? "" : _document.NameOf(_selectedId);
        // What the last press did not do, and why; empty when there is nothing to say.
        public string Hint { get; private set; } = "";

        // As it looks right now, in metres.
        public Vector3 SelectedSize
        {
            get
            {
                if (_selected == null)
                    return Vector3.zero;
                if (_stretch != null)
                    return _stretch.IsSingle ? _stretch.Size : _bounds.size * _stretch.Factor;
                return _bounds.size * (_drag != null ? _landingFactor : _selected.transform.localScale.x);
            }
        }

        float Step => Snaps ? SnapStep : 0f;

        void Awake() => _physics = new EditPhysics(_loader);

        void OnEnable()
        {
            _overlay = new EditOverlay(_overlayMaterial);
            // Whatever is held down now was pressed in the game.
            _left.Read();
            _right.Read();
            _navigation.Changing += LetGo;
            Restart();
        }

        void OnDisable()
        {
            _navigation.Changing -= LetGo;
            Forget();
            _physics.Close();
            _document.Changed -= OnDocumentChanged;
            _document = null;
            _overlay.Dispose();
            _overlay = null;
            _left.HideBeam();
            _right.HideBeam();
            _onPanel = null;
            if (_pointer != null)
                _pointer.ShowBeam(true);
        }

        // The experience was built again: nothing pointed at or held is there any more.
        public void Restart()
        {
            Forget();
            if (_document != null)
                _document.Changed -= OnDocumentChanged;
            _document = _session.Document;
            _document.Changed += OnDocumentChanged;
            _physics.Open(_document);
            Hint = "";
            Changed?.Invoke();
        }

        void Forget()
        {
            Drop();
            Release(_left);
            Release(_right);
            _left.ClearTarget();
            _right.ClearTarget();
            _selected = null;
            _selectedId = null;
        }

        void Update()
        {
            _left.Read();
            _right.Read();
            float scale = _navigation.ViewScale;
            _onPanel = !_pointer.PointsAtPanel ? null : _pointer.PanelsOnRight ? _left : _right;
            _pointer.ShowBeam(_onPanel != null);

            Aim(_left, scale);
            Aim(_right, scale);
            if (_drag != null || _stretch != null)
                Work(scale);
            Press(_left, _right);
            Press(_right, _left);
            _rig.SetTakenSticks(_drag != null && _lead == _left, _drag != null && _lead == _right);
            _physics.Watch();
        }

        void FixedUpdate() => _physics.Push();

        void LateUpdate()
        {
            float scale = _navigation.ViewScale;
            Vector3 eye = _head.position;
            _overlay.Begin(eye);
            SpawnData start = _document.Data.spawn;
            _overlay.AddStart(start.position, start.facing, s_StartColor);
            if (_drag == null && _stretch == null)
            {
                AddTarget(_left);
                if (_right.Target != _left.Target)
                    AddTarget(_right);
            }
            if (_selected != null)
            {
                Transform target = _selected.transform;
                if (_stretch != null && _stretch.IsSingle)
                    _overlay.AddBox(target.localToWorldMatrix, new Bounds(_bounds.center, _stretch.Size), s_SelectedColor);
                else if (_helper != null)
                    _overlay.AddBox(Matrix4x4.TRS(_landing.position, _landing.rotation, Vector3.one * _landingFactor), _bounds, s_SelectedColor);
                else
                    _overlay.AddBox(target.localToWorldMatrix, _bounds, s_SelectedColor);
                if (_drag == null && _stretch == null)
                    AddHandles(target, eye);
            }
            _overlay.End();

            ShowBeam(_left, scale);
            ShowBeam(_right, scale);
        }

        // ---- Pointing

        void Aim(EditHand hand, float scale)
        {
            if (hand == _lead || hand == _helper)
                return;
            if (hand == _onPanel || hand.HoldsSpace || AimsTeleport(hand))
            {
                hand.ClearTarget();
                return;
            }

            Collider found = FindTouched(hand.Pose.position, TouchRadius * scale);
            hand.Touches = found != null;
            hand.Distance = 0f;
            if (found == null && Physics.Raycast(hand.Ray, out RaycastHit hit, BeamRange, ObjectLayers, QueryTriggerInteraction.Collide))
            {
                found = hit.collider;
                hand.Distance = hit.distance;
            }
            hand.Handle = _selected != null && _drag == null && _stretch == null ? FindHandle(hand, scale) : -1;

            if (found == hand.TargetCollider && (found == null || hand.Target != null))
                return;
            ExperienceObject target = found != null ? _loader.ObjectOf(found) : null;
            hand.TargetCollider = found;
            if (target == hand.Target)
                return;
            hand.Target = target;
            if (target == null)
                return;
            ObjectBounds.TryMeasure(target.transform, out hand.TargetBounds);
            hand.Buzz(0.1f);
        }

        // Large things around the hand do not count: it is always inside or near a floor.
        Collider FindTouched(Vector3 hand, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(hand, radius, _touched, ObjectLayers, QueryTriggerInteraction.Collide);
            Collider nearest = null;
            float best = float.MaxValue;
            float loose = LooseSize * _navigation.ViewScale;
            for (int i = 0; i < count; i++)
            {
                Collider collider = _touched[i];
                Bounds bounds = collider.bounds;
                if (Longest(bounds.size) > loose)
                    continue;
                float distance = bounds.SqrDistance(hand) + (bounds.center - hand).sqrMagnitude * 0.01f;
                if (distance >= best)
                    continue;
                best = distance;
                nearest = collider;
            }
            return nearest;
        }

        int FindHandle(EditHand hand, float scale)
        {
            Transform target = _selected.transform;
            Vector3 eye = _head.position;
            Ray ray = hand.Ray;
            int found = -1;
            float best = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                Vector3 position = target.TransformPoint(ObjectStretch.HandlePosition(_bounds, i));
                float size = EditOverlay.HandleSizeAt(Vector3.Distance(eye, position));
                if (!HasHandle(i, size))
                    continue;
                Vector3 offset = position - ray.origin;
                float along = Vector3.Dot(offset, ray.direction);
                float touch = offset.magnitude;
                float miss = touch <= TouchRadius * scale ? 0f : along > 0f ? (offset - ray.direction * along).magnitude / size : float.MaxValue;
                if (miss > 2f || miss >= best)
                    continue;
                best = miss;
                found = i;
                hand.Touches |= miss == 0f;
                hand.Distance = hand.Touches ? 0f : along;
            }
            return found;
        }

        // Flat things have no thickness to change.
        bool HasHandle(int handle, float handleSize) =>
            _bounds.size[handle / 2] > 0.001f && Longest(_bounds.size) > handleSize * FewestHandles;

        // ---- Pressing

        void Press(EditHand hand, EditHand other)
        {
            if (hand.HoldsSpace && !hand.GripHeld)
                Release(hand);
            if (hand == _onPanel || hand == _lead || hand == _helper || hand.HoldsSpace)
                return;

            bool grip = hand.GripPressed;
            bool trigger = hand.TriggerPressed;
            if (!grip && !trigger)
                return;
            if (_drag != null)
            {
                if (grip)
                    Join(hand);
                return;
            }
            if (_stretch != null)
                return;

            // Pressed together, the grip wins.
            trigger &= !grip;
            if (grip && other.HoldsSpace)
                Hold(hand);
            else if (trigger && hand.Handle >= 0)
                StartStretch(hand);
            else if (trigger)
                Select(hand.Target == _selected ? null : hand.Target);
            else if (hand.Handle >= 0)
                StartDrag(hand, _selected);
            else if (hand.Target != null
                     && (hand.Target == _selected || !IsLarge(hand)))
                StartDrag(hand, hand.Target);
            else if (_navigation.CanHoldSpace)
                Hold(hand);
            else if (hand.Target != null)
                Say(_document.NameOf(hand.Target.Id) + " is large: select it first (trigger)");
        }

        void Hold(EditHand hand)
        {
            hand.HoldsSpace = true;
            _navigation.HoldSpace(hand.Controller);
        }

        void Release(EditHand hand)
        {
            if (!hand.HoldsSpace)
                return;
            hand.HoldsSpace = false;
            _navigation.ReleaseSpace(hand.Controller);
        }

        void Select(ExperienceObject target)
        {
            _selected = target;
            _selectedId = target != null ? target.Id : null;
            if (target != null)
                ObjectBounds.TryMeasure(target.transform, out _bounds);
            Hint = "";
            Changed?.Invoke();
        }

        // ---- Working on the selected object

        void StartDrag(EditHand hand, ExperienceObject carried)
        {
            carried = Catch(carried);
            if (carried != _selected)
                Select(carried);
            Transform target = _selected.transform;
            _drag = new ObjectDrag(new Pose(target.position, target.rotation), _bounds, hand.Pose, hand.Distance);
            _lead = hand;
            _physics.Hold(_selected);
            ShowDrag(Longest(_bounds.size));
            hand.Buzz(0.3f);
        }

        // What fell until now belongs to the last step and not to the one that starts. Writing that down rebuilds
        // whatever moved, so this returns the object that is there now.
        ExperienceObject Catch(ExperienceObject target)
        {
            string id = target.Id;
            _physics.WriteDown();
            return _loader.Objects[id];
        }

        void Join(EditHand hand)
        {
            _helper = hand;
            // A hand that misses the object holds the space beside it.
            float ahead = hand.Target == _selected ? hand.Distance : _drag.Ahead;
            hand.ClearTarget();
            _drag.StartBoth(_lead.Pose, hand.Pose, ahead, Step, Longest(_bounds.size));
            ShowDrag(Longest(_bounds.size));
            hand.Buzz(0.3f);
        }

        void StartStretch(EditHand hand)
        {
            Catch(_selected);
            Transform target = _selected.transform;
            _stretch = new ObjectStretch(new Pose(target.position, target.rotation), _bounds, _selected.Data, hand.Handle);
            _lead = hand;
            _physics.Hold(_selected);
            _stretchesByTouch = hand.Touches;
            _pullStart = 0f;
            TryPull(out _pullStart);
            hand.Buzz(0.3f);
        }

        void Work(float scale)
        {
            // Undone or rebuilt from somewhere else in the meantime.
            if (_selected == null)
            {
                Drop();
                return;
            }
            if (_drag != null)
                Carry(scale);
            else if (_lead.TriggerHeld)
                Stretch();
            else
                LetGo();
        }

        void Carry(float scale)
        {
            float longest = Longest(_bounds.size);
            if (_helper != null && !(_lead.GripHeld && _helper.GripHeld))
            {
                // The hand that still holds keeps it, now on the grid.
                bool isOther = !_lead.GripHeld;
                if (isOther)
                    _lead = _helper;
                _helper = null;
                _drag.EndBoth(_lead.Pose, isOther, Step, longest);
                ShowDrag(longest);
            }
            if (!_lead.GripHeld)
            {
                LetGo();
                return;
            }

            if (_helper != null)
            {
                _drag.FollowBoth(_lead.Pose, _helper.Pose, scale, ObjectSizing.Longest / Mathf.Max(longest, ObjectSizing.Shortest));
            }
            else
            {
                Vector2 stick = _lead.Stick;
                float far = Mathf.Max(scale, Vector3.Distance(_drag.Exact.position, _lead.Pose.position));
                _drag.Follow(_lead.Pose, Push(stick.y) * ReachSpeed * far * Time.deltaTime, Push(stick.x) * TurnSpeed * Time.deltaTime, scale);
            }
            ShowDrag(longest);
        }

        void ShowDrag(float longest)
        {
            _landing = _drag.Snapped(Step, longest, out _landingFactor);
            // Between two hands it stays in them, and a box shows where it goes when they let go.
            Pose pose = _helper != null ? _drag.Exact : _landing;
            float factor = _helper != null ? _drag.Factor : _landingFactor;
            Transform target = _selected.transform;
            target.SetPositionAndRotation(pose.position, pose.rotation);
            target.localScale = Vector3.one * factor;
        }

        static float Push(float stick) =>
            Mathf.Abs(stick) < StickDeadZone ? 0f : (stick - Mathf.Sign(stick) * StickDeadZone) / (1f - StickDeadZone);

        void Stretch()
        {
            if (!TryPull(out float pull))
                return;
            _stretch.Pull(pull - _pullStart, Step);
            Transform target = _selected.transform;
            target.SetPositionAndRotation(_stretch.Pose.position, _stretch.Pose.rotation);
            if (_stretch.IsSingle)
                target.Find(ObjectBuilder.ShapeName).localScale = ObjectBuilder.ScaleFor(_selected.Data.shape, _stretch.Size);
            else
                target.localScale = Vector3.one * _stretch.Factor;
        }

        bool TryPull(out float pull)
        {
            if (!_stretchesByTouch)
                return ObjectStretch.TryAlongLine(_stretch.Origin, _stretch.Direction, _lead.Ray, out pull);
            pull = Vector3.Dot(_lead.Pose.position - _stretch.Origin, _stretch.Direction);
            return true;
        }

        // Everything stops, and the document says where it is.
        public void Finish()
        {
            LetGo();
            _physics.Rest();
        }

        // Writes what the hands did as one step. Does nothing when they hold nothing.
        void LetGo()
        {
            Release(_left);
            Release(_right);
            if (_helper != null && _selected != null)
            {
                _helper = null;
                ShowDrag(Longest(_bounds.size));
            }
            ObjectDrag drag = _drag;
            ObjectStretch stretch = _stretch;
            Drop();
            if (_selected == null || drag == null && stretch == null)
                return;

            // What is shown is what gets written.
            Transform target = _selected.transform;
            Vector3 position = target.localPosition;
            Quaternion rotation = target.localRotation;
            float factor = target.localScale.x;
            bool turned = drag != null && Quaternion.Angle(drag.Start.rotation, target.rotation) > 0.02f;
            bool resized = factor != 1f || stretch != null && stretch.IsSingle;
            _document.Change(_selectedId, (resized ? "Resize " : turned ? "Turn " : "Move ") + SelectedName, data =>
            {
                data.position = position;
                data.Turn(rotation);
                if (stretch != null && stretch.IsSingle)
                    data.size = Rounded(stretch.Size);
                else if (factor != 1f)
                    ObjectSizing.Scale(data, factor);
            });
        }

        void Drop()
        {
            _physics.Release();
            _drag = null;
            _stretch = null;
            _lead = null;
            _helper = null;
            if (_rig != null)
                _rig.SetTakenSticks(false, false);
        }

        static Vector3 Rounded(Vector3 metres) => new Vector3(
            Mathf.Round(metres.x * 10000f) / 10000f,
            Mathf.Round(metres.y * 10000f) / 10000f,
            Mathf.Round(metres.z * 10000f) / 10000f);

        // ---- Commands of the bar

        public void Undo()
        {
            Finish();
            _document.Undo();
            _physics.Sleep();
        }

        public void Redo()
        {
            Finish();
            _document.Redo();
            _physics.Sleep();
        }

        public void ToggleSnap()
        {
            Snaps = !Snaps;
            Changed?.Invoke();
        }

        public void TogglePhysics()
        {
            LetGo();
            _physics.Switch(!_physics.IsOn);
            Say(_physics.IsOn && !ObjectRules.Simulate ? "This experience keeps objects still (see its settings)" : "");
        }

        // The game starts where the player is now, or in the model where they look, and in that direction.
        public void MoveStart()
        {
            LetGo();
            if (!_navigation.TryFindPlace(out Vector3 place))
            {
                Say("There is no ground here to start on");
                return;
            }
            float facing = Mathf.Repeat(EditSnap.Angle(_head.eulerAngles.y, Snaps), 360f);
            _document.ChangeSpawn("Move start", start => start.MoveTo(place, facing));
        }

        // Beside the original as the player sees it, where nothing is in the way: things that overlap would be
        // thrown apart as soon as the game starts.
        Vector3 CopyOffset()
        {
            Vector3 right = _head.right;
            Vector3 side = Mathf.Abs(right.x) >= Mathf.Abs(right.z) ? new Vector3(Mathf.Sign(right.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(right.z));
            Vector3 away = Vector3.Cross(side, Vector3.up);
            Vector3 first = StepAside(side);
            Transform target = _selected.transform;
            Vector3 center = target.TransformPoint(_bounds.center);
            Physics.SyncTransforms();
            for (int i = 0; i < 5; i++)
            {
                Vector3 offset = i == 0 ? first : StepAside(i == 1 ? -side : i == 2 ? -away : i == 3 ? away : Vector3.up);
                if (!Physics.CheckBox(center + offset, _bounds.extents * 0.9f, target.rotation, ~0, QueryTriggerInteraction.Ignore))
                    return offset;
            }
            return first;
        }

        Vector3 StepAside(Vector3 direction)
        {
            Vector3 along = Quaternion.Inverse(_selected.transform.rotation) * direction;
            Vector3 size = _bounds.size;
            float width = Mathf.Abs(along.x) * size.x + Mathf.Abs(along.y) * size.y + Mathf.Abs(along.z) * size.z;
            return direction * (Mathf.Ceil((width + CopyGap) * 20f) / 20f);
        }

        public void Delete()
        {
            LetGo();
            _physics.WriteDown();
            if (_selected != null)
                _document.Delete(new[] { _selectedId });
        }

        // The copy appears to the right of the original and is selected.
        public void Copy()
        {
            LetGo();
            _physics.WriteDown();
            if (_selected == null)
                return;
            Vector3 offset = CopyOffset();
            try
            {
                IReadOnlyList<string> copies = _document.Duplicate(new[] { _selectedId }, offset);
                if (_loader.Objects.TryGetValue(copies[0], out ExperienceObject copy))
                    Select(copy);
            }
            catch (InvalidOperationException exception)
            {
                Say(exception.Message);
            }
        }

        void Say(string hint)
        {
            Hint = hint;
            Changed?.Invoke();
        }

        void OnDocumentChanged(IReadOnlyList<EditChange> changes)
        {
            // Rebuilt objects are new ones with the same id.
            ExperienceObject current = null;
            if (_selectedId != null)
                _loader.Objects.TryGetValue(_selectedId, out current);
            if (current != _selected)
                Select(current);
            else
                Say("");
            _physics.OnDocumentChanged(changes);
        }

        // ---- Drawing

        void AddTarget(EditHand hand)
        {
            if (hand.Target != null && hand.Target != _selected && hand.Handle < 0)
                _overlay.AddBox(hand.Target.transform.localToWorldMatrix, hand.TargetBounds, IsLarge(hand) ? s_LargeTargetColor : s_TargetColor);
        }

        void AddHandles(Transform target, Vector3 eye)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 position = target.TransformPoint(ObjectStretch.HandlePosition(_bounds, i));
                float size = EditOverlay.HandleSizeAt(Vector3.Distance(eye, position));
                if (!HasHandle(i, size))
                    continue;
                bool aimed = _left.Handle == i || _right.Handle == i;
                _overlay.AddHandle(position, target.rotation, aimed ? size * 1.4f : size, aimed ? s_SelectedColor : s_HandleColor);
            }
        }

        void ShowBeam(EditHand hand, float scale)
        {
            // Between two hands the beams show the points that stay where they are.
            if (_helper != null && _drag != null && (hand == _lead ? _drag.Ahead : _drag.OtherAhead) > 0f)
            {
                hand.ShowBeam(_beamMaterial, hand == _lead ? _drag.Ahead : _drag.OtherAhead, PanelUi.AccentColor, scale);
                return;
            }
            bool works = hand == _lead || hand == _helper;
            if (works || hand == _onPanel || AimsTeleport(hand) || hand.HoldsSpace || hand.Touches)
            {
                hand.HideBeam();
                return;
            }
            bool aims = hand.Target != null || hand.Handle >= 0;
            hand.ShowBeam(_beamMaterial, aims ? hand.Distance : IdleBeam * scale, aims ? PanelUi.AccentColor : s_BeamColor, scale);
        }

        // Its real size, also in the model view: there the hands are always pointing at some floor or wall, and a
        // grip has to move the model.
        static bool IsLarge(EditHand hand) => Longest(hand.TargetBounds.size) > LooseSize;

        bool AimsTeleport(EditHand hand) => hand == _right && _rig.IsAimingTeleport;

        static float Longest(Vector3 size) => Mathf.Max(size.x, Mathf.Max(size.y, size.z));
    }
}
