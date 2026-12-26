using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Sensors;
using VrBaseline.Core;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Both hands as editing tools: the trigger selects and pulls the handles of the selection, the grip
    // carries, and a second hand turns and resizes. Objects move freely while held; letting go writes one
    // step to the document, which rebuilds them. At the monitor the mouse does the work of both. Enabled only while
    // editing.
    public class EditTools : MonoBehaviour
    {
        const int ObjectLayers = 1;
        const float TouchRadius = 0.06f;
        const float BeamRange = 1000f;
        const float IdleBeam = 1.5f;
        // Larger things, as big as they look, are mostly floors and walls: they only move once selected.
        const float LooseSize = 3f;
        // Sweeping passes over things this large, which are mostly what stands behind the objects.
        const float BackdropSize = 2.5f;
        const float ReachSpeed = 1.5f;
        const float TurnSpeed = 90f;
        const float StickDeadZone = 0.3f;
        const float RightAngle = 90f;
        // Boxes around single objects of a group; more would only cost time.
        const int MostBoxes = 60;
        // On things that look smaller than this many handles, the handles would be all there is.
        const float FewestHandles = 6f;
        // In sizes of a cube: how far beside one it can still be held, and where the arrow it sits on takes over.
        const float HandleReach = 2f;
        const float CubeReach = 1.2f;
        const float ShaftReach = 1.5f;
        // Times the distance to it. Where a ray runs almost along an arrow, it would go on for ever.
        const float FarthestPull = 10f;
        // Of the size of the object, for parts that have no looks.
        const float PartMarker = 0.12f;
        const float LeastPartMarker = 0.02f;
        // Metres an area reaches beyond the object that gets it.
        const float AreaMargin = 0.1f;

        static readonly Color s_BeamColor = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color32 s_TargetColor = new Color32(255, 255, 255, 150);
        static readonly Color32 s_LargeTargetColor = new Color32(255, 255, 255, 60);
        static readonly Color32 s_SelectedColor = PanelUi.AccentColor;
        static readonly Color32 s_MemberColor = new Color32(242, 140, 38, 110);
        static readonly Color32 s_RemoveColor = new Color32(235, 0, 0, 255);
        static readonly Color32 s_HandleColor = new Color32(235, 238, 242, 255);
        static readonly Color32 s_PartColor = new Color32(80, 200, 255, 255);
        static readonly Color32 s_StartColor = new Color32(90, 220, 130, 255);
        static readonly Color32[] s_AxisColors = { new Color32(225, 40, 40, 255), new Color32(50, 185, 40, 255), new Color32(35, 100, 245, 255) };

        [SerializeField] ExperienceSession _session;
        [SerializeField] ExperienceLoader _loader;
        [SerializeField] PlayerRig _rig;
        [SerializeField] EditNavigation _navigation;
        [SerializeField, FormerlySerializedAs("_left")] ControllerHand _leftController = new ControllerHand();
        [SerializeField, FormerlySerializedAs("_right")] ControllerHand _rightController = new ControllerHand();
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Material _overlayMaterial;
        [SerializeField] Material _beamMaterial;

        readonly Collider[] _touched = new Collider[32];
        readonly RaycastHit[] _hits = new RaycastHit[32];
        // Where the tools are right now, and the hands that use them there.
        IEditView _view;
        EditHand _left;
        EditHand _right;
        EditOverlay _overlay;
        EditPhysics _physics;
        ExperienceDocument _document;

        readonly EditSelection _selection = new EditSelection();
        // The tools only work on the parts of this one. Null for the objects of the experience.
        ExperienceObject _open;
        Bounds _openBounds;
        // To be switched on again when no object is open any more.
        bool _physicsWaits;
        // Goes over objects with its trigger held, which adds them all or takes them all out.
        EditHand _sweeping;
        bool _sweepAdds;
        // The floor or wall a sweep started on. It is only meant when nothing else was swept.
        ExperienceObject _backdrop;
        // Added while pointing at it, so the hand is not there to take it out again.
        ExperienceObject _justAdded;

        // What a panel is about right now.
        readonly EditMarks _marks = new EditMarks();
        // Waits for the object the trigger is pressed on next, which is not selected then.
        Action<string> _onPicked;
        // While the rules are on a panel. Null otherwise.
        RuleCables _cables;
        // Pulls a new cable out of its plug.
        EditHand _plugged;

        ObjectDrag _drag;
        // By a cube or an arrow.
        HandlePull _pull;
        // The hand that carries or pulls, and the one that joined it.
        EditHand _lead;
        EditHand _helper;
        // Where the carried object is when snapped.
        Pose _landing;
        float _landingFactor;
        // Points at a panel, so it is not a tool.
        EditHand _onPanel;
        bool _pullsByTouch;
        float _pullStart;
        // Where the grid stands while going up and down. Decided once, so it does not jump around.
        Vector3 _gridSide;
        // Chosen by the player, one for life size and one for the model. 0 follows the view.
        float _step;
        float _modelStep;

        // The selection, the last step or the snapping is different now.
        public event Action Changed;

        // Not in the headset.
        public bool IsElsewhere => !ReferenceEquals(_view, _navigation);
        // From where new things are looked at and placed.
        public Transform Eye => _view.Eye;
        public bool IsAbove => _view.IsAbove;
        // Waits for an object to be pressed.
        public bool IsPicking => _onPicked != null;

        // Loose things fall and get pushed.
        public bool HasPhysics => _physics != null && _physics.IsOn;
        public bool Snaps { get; private set; } = true;
        public float SnapStep => ChosenStep > 0f ? ChosenStep : EditSnap.StepFor(_view.Scale);
        // The trigger adds to the selection instead of starting a new one.
        public bool SelectsSeveral { get; private set; }
        public bool HasSelection => _selection.Count > 0;
        // The path of the object whose parts the tools work on; empty for the objects of the experience.
        public string Inside { get; private set; } = "";
        // What panels are about: the selection, or the open object while nothing in it is selected.
        public IReadOnlyList<string> SubjectIds => _selection.Count > 0 || Inside.Length == 0 ? _selection.Ids : new[] { Inside };
        public bool HasSubject => _selection.Count > 0 || Inside.Length > 0;
        public string SubjectName => _selection.Count > 1 ? _selection.Count + (Inside.Length > 0 ? " parts" : " objects")
            : HasSubject ? _document.NameOf(SubjectIds[0]) : "";
        // The objects they belong to.
        public IReadOnlyList<string> SubjectRoots
        {
            get
            {
                if (Inside.Length == 0)
                    return _selection.Ids;
                RuleEdits.SplitPath(Inside, out string id, out _);
                return new[] { id };
            }
        }
        // Inside an object only what has parts, or there would be no way back out while a part is selected.
        public bool CanOpen => _selection.Single != null && (Inside.Length == 0 || _selection.Single.Parts.Count > 0);
        public bool CanJoin => _selection.Count > 1;
        public bool CanKeep => SubjectIds.Count == 1;
        public bool CanSplit => _selection.Single != null && _selection.Single.Parts.Count > 0;
        // What the last press did not do, and why; empty when there is nothing to say.
        public string Hint { get; private set; } = "";

        // As it looks right now, in metres.
        public Vector3 SelectedSize
        {
            get
            {
                if (_pull is ObjectStretch stretch && stretch.IsSingle)
                    return stretch.Size;
                return _selection.Bounds.size * (_drag != null ? _landingFactor : _pull != null ? _pull.Factor : 1f);
            }
        }

        public bool TryGetSelected(out Vector3 centre, out float longest)
        {
            bool any = _selection.Count > 0;
            centre = any ? _selection.ToWorld.MultiplyPoint3x4(_selection.Bounds.center) : default;
            longest = any ? LongestSide : 0f;
            return any;
        }

        float Step => Snaps ? SnapStep : 0f;
        ref float ChosenStep => ref (_view.IsAbove ? ref _modelStep : ref _step);

        void Awake()
        {
            _view = _navigation;
            _left = _leftController;
            _right = _rightController;
            _physics = new EditPhysics(_loader);
        }

        void OnEnable()
        {
            _overlay = new EditOverlay(_overlayMaterial);
            // Whatever is held down now was pressed in the game.
            _left.Read();
            _right.Read();
            _view.Changing += LetGo;
            _session.Changing += Finish;
            Restart();
        }

        void OnDisable()
        {
            _view.Changing -= LetGo;
            _session.Changing -= Finish;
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

        // Takes the tools elsewhere, or with null back into the headset.
        public void Use(IEditView view, EditHand hand)
        {
            view ??= _navigation;
            if (ReferenceEquals(view, _view))
                return;
            if (enabled)
            {
                LetGo();
                _sweeping = null;
                _plugged = null;
                _onPicked = null;
                _onPanel = null;
                _view.Changing -= LetGo;
                view.Changing += LetGo;
                _left.ClearTarget();
                _right.ClearTarget();
                _left.HideBeam();
                _right.HideBeam();
                _pointer.ShowBeam(true);
            }
            _view = view;
            _left = hand != null ? new IdleHand() : _leftController;
            _right = hand ?? _rightController;
            // What is held down already is not a press.
            _left.Read();
            _right.Read();
            Changed?.Invoke();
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
            _sweeping = null;
            _onPicked = null;
            _plugged = null;
            Enter("");
        }

        void Update()
        {
            _left.Read();
            _right.Read();
            float scale = _view.Scale;
            if (!IsElsewhere)
            {
                _onPanel = !_pointer.PointsAtPanel && !_pointer.HasQuestion ? null : _pointer.PanelsOnRight ? _left : _right;
                _pointer.ShowBeam(_onPanel != null);
            }
            if (HasPhysics && _drag == null && _pull == null)
                _selection.Measure();

            _cables?.Place(_loader.Objects, _view.Eye.position);
            Aim(_left, scale);
            Aim(_right, scale);
            if (_drag != null || _pull != null)
                Work(scale);
            Press(_left, _right);
            Press(_right, _left);
            if (_plugged != null && !_plugged.TriggerHeld)
                Plug();
            Sweep();
            _rig.SetTakenSticks(_drag != null && _lead == _leftController, _drag != null && _lead == _rightController);
            _physics.Watch();
        }

        void FixedUpdate() => _physics.Push();

        void LateUpdate()
        {
            float scale = _view.Scale;
            Vector3 eye = _view.Eye.position;
            _overlay.Begin(eye);
            SpawnData start = _document.Data.spawn;
            _overlay.AddStart(start.position, start.facing, s_StartColor);
            if (_drag == null && _pull == null)
            {
                AddTarget(_left);
                if (_right.Target != _left.Target)
                    AddTarget(_right);
            }
            if (_selection.Count > 0)
            {
                AddGrid(eye);
                if (_pull is ObjectStretch stretch && stretch.IsSingle)
                    _overlay.AddBox(_selection.ToWorld, new Bounds(_selection.Bounds.center, stretch.Size), s_SelectedColor);
                else if (_helper != null)
                    _overlay.AddBox(Matrix4x4.TRS(_landing.position, _landing.rotation, Vector3.one * _landingFactor), _selection.Bounds, s_SelectedColor);
                else
                    _overlay.AddBox(_selection.ToWorld, _selection.Bounds, s_SelectedColor);
                for (int i = 0; _selection.Count > 1 && i < _selection.Count && i < MostBoxes; i++)
                    _overlay.AddBox(_selection.ObjectAt(i).transform.localToWorldMatrix, _selection.BoundsAt(i), s_MemberColor);
                // The cubes on top: they can sit on an arrow.
                if (_drag == null && _onPicked == null)
                    AddArrows(eye, scale);
                if (_drag == null && _pull == null && _onPicked == null)
                    AddHandles(eye);
            }
            if (_open != null)
                _overlay.AddBox(_open.transform.localToWorldMatrix, _openBounds, s_PartColor);
            _marks.Draw(_overlay, _loader.Objects, s_PartColor);
            if (_cables != null && _drag == null && _pull == null)
                AddCables(eye, scale);
            AddRemoved(_left);
            AddRemoved(_right);
            _overlay.End();

            ShowBeam(_left, scale);
            ShowBeam(_right, scale);
        }

        // ---- Pointing

        void Aim(EditHand hand, float scale)
        {
            if (hand == _lead || hand == _helper)
                return;
            if (hand == _onPanel || hand.HoldsSpace || AimsTeleport(hand) || !hand.Points)
            {
                hand.ClearTarget();
                return;
            }

            Collider found = hand.CanTouch ? FindTouched(hand.Pose.position, TouchRadius * scale) : null;
            hand.Touches = found != null;
            hand.Distance = 0f;
            if (found == null && TryHit(hand.Ray, out RaycastHit hit))
            {
                found = hit.collider;
                hand.Distance = hit.distance;
            }
            hand.Handle = _selection.Count > 0 && _drag == null && _pull == null && _onPicked == null ? FindHandle(hand, scale) : -1;

            AimAtCables(hand, found != null, scale);

            if (found == hand.TargetCollider && (found == null || hand.Target != null))
                return;
            ExperienceObject target = found != null ? TargetOf(found) : null;
            hand.TargetCollider = found;
            if (target == hand.Target)
                return;
            hand.Target = target;
            if (target == null)
                return;
            ObjectBounds.TryMeasure(target.transform, out hand.TargetBounds);
            hand.Buzz(0.1f);
        }

        void AimAtCables(EditHand hand, bool hasTarget, float scale)
        {
            hand.OnPlug = false;
            hand.Cable = null;
            if (_cables == null || _plugged != null || _onPicked != null || _drag != null || _pull != null || SelectsSeveral || hand.Handle >= 0)
                return;
            float touch = TouchRadius * scale;
            hand.OnPlug = _cables.AimsAtPlug(hand.Ray, touch, out hand.CableDistance);
            if (!hand.OnPlug)
                hand.Cable = _cables.FindCable(hand.Ray, touch, hasTarget ? hand.Distance : float.MaxValue, _view.Eye.position, out hand.CableDistance);
        }

        bool TryHit(Ray ray, out RaycastHit nearest)
        {
            if (!IsInside)
                return Physics.Raycast(ray, out nearest, BeamRange, ObjectLayers, QueryTriggerInteraction.Collide);
            nearest = default;
            float best = float.MaxValue;
            int count = Physics.RaycastNonAlloc(ray, _hits, BeamRange, ObjectLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].distance >= best || TargetOf(_hits[i].collider) == null)
                    continue;
                best = _hits[i].distance;
                nearest = _hits[i];
            }
            return best < float.MaxValue;
        }

        // Rules can be about anything, whatever is open.
        bool IsInside => _open != null && _onPicked == null && _plugged == null;

        // What the hand works on when it touches this: an object, or a part of the one that is open.
        ExperienceObject TargetOf(Collider collider)
        {
            if (!IsInside)
                return _loader.ObjectOf(collider);
            for (var part = collider.GetComponentInParent<ExperienceObject>(); part != null;)
            {
                Transform parent = part.transform.parent;
                ExperienceObject above = parent != null ? parent.GetComponentInParent<ExperienceObject>() : null;
                if (above == _open)
                    return part;
                part = above;
            }
            return null;
        }

        // Large things around the hand do not count: it is always inside or near a floor.
        Collider FindTouched(Vector3 hand, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(hand, radius, _touched, ObjectLayers, QueryTriggerInteraction.Collide);
            Collider nearest = null;
            float best = float.MaxValue;
            float loose = LooseSize * _view.Scale;
            for (int i = 0; i < count; i++)
            {
                Collider collider = _touched[i];
                Bounds bounds = collider.bounds;
                if (Longest(bounds.size) > loose || IsInside && TargetOf(collider) == null)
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
            Matrix4x4 toWorld = _selection.ToWorld;
            Vector3 eye = _view.Eye.position;
            int found = -1;
            // Beside a handle the trigger is for the objects when it picks them one by one.
            float best = SelectsSeveral ? 1f : HandleReach * hand.Shakes;
            for (int i = 0; i < ObjectStretch.HandleCount; i++)
            {
                Vector3 position = toWorld.MultiplyPoint3x4(ObjectStretch.HandlePosition(_selection.Bounds, i));
                float size = EditOverlay.HandleSizeAt(Vector3.Distance(eye, position));
                if (HasHandle(i, size) && IsCloser(hand, position, size, scale, ref best))
                    found = i;
            }
            if (!TryMeasureArrows(eye, scale, out float length, out float arrowSize))
                return found;
            Vector3 origin = _selection.Pose.position;
            if (found < 0)
                best = HandleReach * hand.Shakes;
            for (int i = 0; i < MoveArrows.Count; i++)
            {
                if (IsCloser(hand, MoveArrows.Tip(origin, i, length, arrowSize), arrowSize, scale, ref best))
                    found = ObjectStretch.HandleCount + i;
            }
            if (found >= 0 && best <= CubeReach)
                return found;
            best = TouchRadius * scale;
            bool touches = false;
            for (int i = 0; i < MoveArrows.Count; i++)
            {
                float away = MoveArrows.FromShaft(hand.Ray.origin, origin, i, length);
                if (away >= best)
                    continue;
                best = away;
                found = ObjectStretch.HandleCount + i;
                touches = true;
            }
            if (touches)
            {
                hand.Touches = true;
                hand.Distance = 0f;
                return found;
            }
            best = ShaftReach * hand.Shakes * arrowSize;
            for (int i = 0; i < MoveArrows.Count; i++)
            {
                float miss = MoveArrows.MissShaft(hand.Ray, origin, i, length, out float distance);
                if (miss >= best)
                    continue;
                best = miss;
                found = ObjectStretch.HandleCount + i;
                hand.Distance = hand.Touches ? 0f : distance;
            }
            return found;
        }

        // Best is by how many sizes the ray misses, below 0 for what the hand itself is at.
        static bool IsCloser(EditHand hand, Vector3 position, float size, float scale, ref float best)
        {
            Ray ray = hand.Ray;
            Vector3 offset = position - ray.origin;
            float along = Vector3.Dot(offset, ray.direction);
            float touch = offset.magnitude / (TouchRadius * scale);
            bool touches = touch <= 1f;
            float miss = touches ? touch - 1f : along > 0f ? (offset - ray.direction * along).magnitude / size : float.MaxValue;
            if (miss >= best)
                return false;
            best = miss;
            hand.Touches |= touches;
            hand.Distance = hand.Touches ? 0f : along;
            return true;
        }

        // False while there are none. As long as it takes to end beyond the cubes; the size is that of a cube there.
        bool TryMeasureArrows(Vector3 eye, float scale, out float length, out float size)
        {
            Vector3 origin = _selection.Pose.position;
            float distance = Vector3.Distance(eye, origin);
            length = MoveArrows.LengthAt(distance, scale);
            size = EditOverlay.HandleSizeAt(distance);
            // The trigger takes a single one out again while it picks them one by one.
            if (_selection.Count == 0 || SelectsSeveral && _selection.Count == 1)
                return false;
            Matrix4x4 toWorld = _selection.ToWorld;
            // Twice: beyond one cube there can be the next.
            for (int i = 0; i < ObjectStretch.HandleCount * 2; i++)
            {
                int handle = i % ObjectStretch.HandleCount;
                Vector3 cube = toWorld.MultiplyPoint3x4(ObjectStretch.HandlePosition(_selection.Bounds, handle));
                if (HasHandle(handle, EditOverlay.HandleSizeAt(Vector3.Distance(eye, cube))))
                    length = MoveArrows.Past(cube - origin, length, size);
            }
            return true;
        }

        // Flat things have no thickness to change. While picking several, a single one has none at all: they would
        // be right where the trigger takes it out again.
        bool HasHandle(int handle, float handleSize) =>
            !(SelectsSeveral && _selection.Count == 1) && _selection.Bounds.size[handle / 2] > 0.001f && LongestSide > handleSize * FewestHandles;

        float LongestSide => Longest(_selection.Bounds.size);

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
            if (_pull != null || _plugged != null)
                return;

            // Pressed together, the grip wins.
            trigger &= !grip;
            if (grip && other.HoldsSpace)
                Hold(hand);
            else if (trigger && _onPicked != null)
                Pick(hand);
            else if (trigger && hand.OnPlug)
                TakePlug(hand);
            else if (trigger && hand.Cable != null)
                _cables.Pressed(hand.Cable);
            else if (trigger && hand.Handle >= 0)
                StartPull(hand);
            else if (trigger)
                Choose(hand);
            else if (hand.Handle >= 0 || hand.Target != null && CanCarry(hand))
                StartDrag(hand);
            else if (_view.CanHoldSpace)
                Hold(hand);
            else if (hand.Target != null)
                Say(_document.NameOf(hand.Target.Path) + (IsLarge(hand) ? $" is large: select it first ({hand.TriggerName.ToLowerInvariant()})" : $" is not selected ({hand.TriggerName.ToLowerInvariant()} adds it)"));
        }

        // A selection of several is not thrown away because the hand was a little off.
        bool CanCarry(EditHand hand) =>
            _selection.Contains(hand.Target) || !IsLarge(hand) && !(SelectsSeveral && _selection.Count > 0);

        void Choose(EditHand hand)
        {
            if (!SelectsSeveral && !hand.Adds)
            {
                Select(hand.Target == _selection.Single && hand.CanTouch ? null : hand.Target);
                return;
            }
            _sweeping = hand;
            _sweepAdds = !_selection.Contains(hand.Target);
            _backdrop = _sweepAdds && IsBackdrop(hand) ? hand.Target : null;
            if (hand.Target != null && _backdrop == null)
                Include(hand.Target);
        }

        void Pick(EditHand hand)
        {
            if (hand.Target == null)
                return;
            hand.Buzz(0.3f);
            Action<string> onPicked = _onPicked;
            _onPicked = null;
            onPicked(PathOf(hand.TargetCollider, hand.Target));
        }

        void TakePlug(EditHand hand)
        {
            _plugged = hand;
            hand.OnPlug = false;
            hand.Buzz(0.3f);
        }

        // Let go over an object, the cable goes there.
        void Plug()
        {
            EditHand hand = _plugged;
            _plugged = null;
            if (_cables == null || hand.Target == null)
                return;
            hand.Buzz(0.3f);
            _cables.Connected(_cables.PlugPath, PathOf(hand.TargetCollider, hand.Target));
        }

        static string PathOf(Collider collider, ExperienceObject root)
        {
            string path = "";
            for (var part = collider.GetComponentInParent<ExperienceObject>(); part != root; part = part.transform.parent.GetComponentInParent<ExperienceObject>())
                path = "/" + part.Id + path;
            return root.Id + path;
        }

        // Floors and walls behind the objects do not count, unless one is clicked.
        void Sweep()
        {
            if (_justAdded != null && _left.Target != _justAdded && _right.Target != _justAdded)
                _justAdded = null;
            if (_sweeping == null)
                return;
            ExperienceObject target = _sweeping.Target;
            if (target != _backdrop)
                _backdrop = null;
            if (!_sweeping.TriggerHeld)
            {
                _sweeping = null;
                if (_backdrop != null)
                    Include(_backdrop);
            }
            else if (target != null && !IsBackdrop(_sweeping) && _selection.Contains(target) != _sweepAdds)
            {
                Include(target);
            }
        }

        void Include(ExperienceObject target)
        {
            _justAdded = _sweepAdds ? target : null;
            if (_sweepAdds)
                _selection.Add(target);
            else
                _selection.Remove(target);
            Say("");
        }

        void Hold(EditHand hand)
        {
            hand.HoldsSpace = true;
            _view.HoldSpace(hand.Controller);
        }

        void Release(EditHand hand)
        {
            if (!hand.HoldsSpace)
                return;
            hand.HoldsSpace = false;
            _view.ReleaseSpace(hand.Controller);
        }

        void Select(ExperienceObject target)
        {
            _selection.Set(target);
            Say("");
        }

        // ---- Working on the selection

        // Carries the selection, or what the hand points at instead when that is something else.
        void StartDrag(EditHand hand)
        {
            string other = hand.Handle < 0 && !_selection.Contains(hand.Target) ? hand.Target.Path : null;
            Catch();
            if (other != null)
                Select(_loader.Find(other));
            _drag = new ObjectDrag(_selection.Pose, _selection.Bounds, hand.Pose, hand.Distance);
            Take(hand);
            ShowDrag();
        }

        // What fell until now belongs to the last step and not to the one that starts. Writing that down rebuilds
        // whatever moved.
        void Catch()
        {
            _physics.WriteDown();
            _selection.Measure();
        }

        void Take(EditHand hand)
        {
            _sweeping = null;
            _lead = hand;
            _physics.Hold(_selection);
            hand.Buzz(0.3f);
        }

        void Join(EditHand hand)
        {
            _helper = hand;
            // A hand that misses the object holds the space beside it.
            float ahead = hand.Target != null && _selection.Contains(hand.Target) ? hand.Distance : _drag.Ahead;
            hand.ClearTarget();
            _drag.StartBoth(_lead.Pose, hand.Pose, ahead, Step, LongestSide);
            ShowDrag();
            hand.Buzz(0.3f);
        }

        void StartPull(EditHand hand)
        {
            Catch();
            ExperienceObject single = _selection.Single;
            _pull = hand.Handle < ObjectStretch.HandleCount
                ? new ObjectStretch(_selection.Pose, _selection.Bounds, single != null ? single.Data : null, hand.Handle)
                : (HandlePull)new ObjectMove(_selection.Pose, _selection.Bounds, hand.Handle - ObjectStretch.HandleCount);
            _gridSide = EditGrid.SideBehind(_selection.ToWorld.MultiplyPoint3x4(_selection.Bounds.center) - _view.Eye.position,
                EditGrid.HalfSize(_selection.Bounds.extents, _selection.Pose.rotation));
            Take(hand);
            _pullsByTouch = hand.Touches;
            _pullStart = 0f;
            TryPull(out _pullStart);
        }

        void Work(float scale)
        {
            // Undone or rebuilt from somewhere else in the meantime.
            if (_selection.Count == 0)
            {
                Drop();
                return;
            }
            if (_drag != null)
                Carry(scale);
            else if (_lead.TriggerHeld)
                Pull();
            else
                LetGo();
        }

        void Carry(float scale)
        {
            if (_helper != null && !(_lead.GripHeld && _helper.GripHeld))
            {
                // The hand that still holds keeps it, now on the grid.
                bool isOther = !_lead.GripHeld;
                if (isOther)
                    _lead = _helper;
                _helper = null;
                _drag.EndBoth(_lead.Pose, isOther, Step, LongestSide);
                ShowDrag();
            }
            if (!_lead.GripHeld)
            {
                LetGo();
                return;
            }

            if (_helper != null)
            {
                _drag.FollowBoth(_lead.Pose, _helper.Pose, scale, ObjectSizing.Longest / Mathf.Max(LongestSide, ObjectSizing.Shortest));
            }
            else
            {
                Vector2 stick = _lead.Stick;
                float far = Mathf.Max(scale, Vector3.Distance(_drag.Exact.position, _lead.Pose.position));
                _drag.Follow(_lead.Pose, Push(stick.y) * ReachSpeed * far * Time.deltaTime, Push(stick.x) * TurnSpeed * Time.deltaTime, scale);
            }
            ShowDrag();
        }

        void ShowDrag()
        {
            _landing = _drag.Snapped(Step, LongestSide, out _landingFactor);
            // Between two hands it stays in them, and a box shows where it goes when they let go.
            _selection.Show(_helper != null ? _drag.Exact : _landing, _helper != null ? _drag.Factor : _landingFactor);
        }

        static float Push(float stick) =>
            Mathf.Abs(stick) < StickDeadZone ? 0f : (stick - Mathf.Sign(stick) * StickDeadZone) / (1f - StickDeadZone);

        void Pull()
        {
            if (!TryPull(out float pull))
                return;
            float most = FarthestPull * Mathf.Max(_view.Scale, Vector3.Distance(_lead.Pose.position, _pull.Origin));
            Vector3 before = _pull.Pose.position;
            _pull.Pull(Mathf.Clamp(pull - _pullStart, -most, most), Step);
            _selection.Show(_pull.Pose, _pull.Factor);
            if (_pull is ObjectStretch stretch && stretch.IsSingle)
            {
                Transform shape = _selection.Single.transform.Find(ObjectBuilder.ShapeName);
                shape.localScale = ObjectBuilder.ScaleFor(_selection.Single.Data.shape, stretch.Size, shape.GetComponent<MeshFilter>().sharedMesh);
            }
            // Each line of the grid can be felt.
            if (Snaps && _pull is ObjectMove && _pull.Pose.position != before)
                _lead.Buzz(0.15f);
        }

        bool TryPull(out float pull)
        {
            if (!_pullsByTouch)
                return HandlePull.TryAlongLine(_pull.Origin, _pull.Direction, _lead.Ray, out pull);
            pull = Vector3.Dot(_lead.Pose.position - _pull.Origin, _pull.Direction);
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
            if (_helper != null && _selection.Count > 0)
            {
                _helper = null;
                ShowDrag();
            }
            ObjectDrag drag = _drag;
            HandlePull pull = _pull;
            Drop();
            if (_selection.Count == 0 || drag == null && pull == null)
                return;

            float factor = _selection.Factor;
            bool turned = drag != null && Quaternion.Angle(drag.Start.rotation, _selection.Pose.rotation) > 0.02f;
            var stretch = pull as ObjectStretch;
            bool resized = factor != 1f || stretch != null && stretch.IsSingle;
            _document.Change(_selection.Ids, (resized ? "Resize " : turned ? "Turn " : "Move ") + SubjectName, (id, data) =>
            {
                // What is shown is what gets written.
                Transform target = _loader.Find(id).transform;
                data.position = target.localPosition;
                data.Turn(target.localRotation);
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
            _pull = null;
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
            _selection.Straighten();
            _physics.Sleep();
        }

        public void Redo()
        {
            Finish();
            _document.Redo();
            _selection.Straighten();
            _physics.Sleep();
        }

        public void ToggleSnap()
        {
            Snaps = !Snaps;
            Changed?.Invoke();
        }

        // Finer (-1) or coarser (+1). Choosing one also switches the snapping on.
        public void ChangeStep(int direction)
        {
            ChosenStep = EditSnap.NextStep(SnapStep, direction);
            Snaps = true;
            Changed?.Invoke();
        }

        // Switching it off lets go of the group.
        public void ToggleSeveral()
        {
            LetGo();
            _sweeping = null;
            SelectsSeveral = !SelectsSeveral;
            if (!SelectsSeveral && _selection.Count > 1)
                Select(null);
            else
                Say(SelectsSeveral ? _right.TriggerName + " adds or takes out (red), hold it to sweep" : "");
        }

        public void Deselect()
        {
            LetGo();
            _sweeping = null;
            Select(null);
        }

        public void TogglePhysics()
        {
            LetGo();
            if (Inside.Length > 0)
            {
                Say("Not while the parts of an object are open");
                return;
            }
            _physics.Switch(!_physics.IsOn);
            Say(_physics.IsOn && !ObjectRules.Simulate ? "This experience keeps objects still (see its settings)" : "");
        }

        // The game starts where the player is now, or in the model where they look, and in that direction.
        public void MoveStart()
        {
            LetGo();
            if (!_view.TryFindPlace(out Vector3 place))
            {
                Say("There is no ground here to start on");
                return;
            }
            float facing = Mathf.Repeat(EditSnap.Angle(_view.Eye.eulerAngles.y, Snaps), 360f);
            _document.ChangeSpawn("Move start", start => start.MoveTo(place, facing));
        }

        // In front of the player, facing them, on whatever is there.
        public void Add(ObjectShelf.Item item)
        {
            if (item.Problem != null)
            {
                Say(item.Problem);
                return;
            }
            LetGo();
            _physics.WriteDown();
            try
            {
                ObjectData data = _loader.Resolve(item.Object);
                float facing = Snaps ? Mathf.Round(_view.Eye.eulerAngles.y / RightAngle) * RightAngle : Mathf.Round(_view.Eye.eulerAngles.y);
                data.rotation = new Vector3(0f, Mathf.Repeat(facing + 180f, 360f), 0f);
                string label = "Add " + item.Name;
                string id;
                using (_document.Group(label))
                {
                    data.rotation = (Quaternion.Inverse(OpenTurn) * Quaternion.Euler(data.rotation)).eulerAngles;
                    id = Inside.Length > 0 ? _document.AddPart(Inside, data) : _document.Add(data);
                    ExperienceObject built = _loader.Find(id);
                    if (built == null)
                        return;
                    // How much room it takes is only known now. It must not be in its own way.
                    ObjectBounds.TryMeasure(built.transform, out Bounds bounds);
                    built.gameObject.SetActive(false);
                    Vector3? focus = null;
                    if (_view.IsAbove && _view.TryFindPlace(out Vector3 place))
                        focus = place;
                    Vector3 position = FreePlace.Ahead(_view.Eye, focus, bounds, OpenTurn * Quaternion.Euler(data.rotation), Step);
                    built.gameObject.SetActive(true);
                    if (_open != null)
                        position = _open.transform.InverseTransformPoint(position);
                    _document.Change(id, label, placed => placed.position = position);
                }
                Select(_loader.Find(id));
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is KeyNotFoundException)
            {
                Say(exception.Message);
            }
        }

        public void Delete()
        {
            LetGo();
            _physics.WriteDown();
            if (_selection.Count == 0)
                return;
            if (Inside.Length > 0)
                _document.DeleteParts(new List<string>(_selection.Ids));
            else
                _document.Delete(_selection.Ids);
        }

        // Changes the data of everything selected as one step. continues: it goes on with the last step, like a
        // number that is counted up press by press.
        public void Edit(string label, Action<ObjectData> edit, bool continues) => Change(label, () =>
        {
            if (HasSubject)
                _document.Change(SubjectIds, label, (_, data) => edit(data));
        }, continues);

        // Something in the document that is not about the selection, as one step. continues: see Edit.
        public void Change(string label, Action edit, bool continues = false)
        {
            LetGo();
            int revision = _document.Revision;
            _physics.WriteDown();
            using (continues && _document.Revision == revision ? _document.GroupWithLast(label) : _document.Group(label))
                edit();
            // Only now the step is complete.
            Say("");
        }

        // Shows which objects or parts are meant, as "door" or "door/lock".
        public void Mark(params string[] paths) => _marks.Set(paths);

        // The next press on an object tells its path, or that of the part that was hit, and leaves the selection alone.
        public void PickObject(Action<string> onPicked)
        {
            LetGo();
            _sweeping = null;
            _onPicked = onPicked;
        }

        public void StopPicking() => _onPicked = null;

        // Null for none.
        internal void ShowCables(RuleCables cables)
        {
            _cables = cables;
            _plugged = null;
            _left.OnPlug = _right.OnPlug = false;
            _left.Cable = _right.Cable = null;
        }

        // The copies appear to the right of the originals and are selected.
        public void Copy()
        {
            LetGo();
            Catch();
            if (_selection.Count == 0)
                return;
            Vector3 offset = FreePlace.Beside(_selection.Pose, _selection.Bounds, _view.Eye.right);
            try
            {
                _selection.Swap(Inside.Length > 0 ? _document.DuplicateParts(_selection.Ids, Quaternion.Inverse(OpenTurn) * offset) : _document.Duplicate(_selection.Ids, offset), _loader.Find);
                Say("");
            }
            catch (InvalidOperationException exception)
            {
                Say(exception.Message);
            }
        }

        // For a rule or a link that needs it.
        internal void AddBehaviour(string path, BehaviourDefinition definition) => _document.Change(path, "Add behaviour", data =>
        {
            ObjectBehaviours.Add(data, definition);
            ExperienceObject built = _loader.Find(path);
            if (definition.SettingsType != typeof(AreaSettings) || built == null || !ObjectBounds.TryMeasure(built.transform, out Bounds bounds))
                return;
            // Around the whole object, so that something can be in it.
            Vector3 far = Vector3.Max(bounds.max, -bounds.min);
            data.behaviours[definition.Id].ChangeSettings(definition, settings => ((AreaSettings)settings).size = 2f * (far + Vector3.one * AreaMargin));
        });

        // ---- Objects made of others

        // Everything selected becomes one object, which can still be taken apart.
        public void Join() => Arrange(ids => new[] { _document.Join(ids) }, "One object now. Parts opens it, Split takes it apart");

        public void Split()
        {
            if (CanSplit)
                Arrange(ids => _document.Split(ids[0]), "");
        }

        void Arrange(Func<IReadOnlyList<string>, IReadOnlyList<string>> edit, string hint)
        {
            LetGo();
            _physics.WriteDown();
            if (_selection.Count == 0)
                return;
            try
            {
                IReadOnlyList<string> made = edit(new List<string>(_selection.Ids));
                _sweeping = null;
                SelectsSeveral &= made.Count > 1;
                _selection.Swap(made, _loader.Find);
                _selection.Straighten();
                _physics.Sleep();
                Say(hint);
            }
            catch (InvalidOperationException exception)
            {
                Say(exception.Message);
            }
        }

        // Goes into the selected object, whose parts the tools work on then, or back out of the one that is open.
        public void ToggleOpen()
        {
            LetGo();
            _sweeping = null;
            if (CanOpen)
            {
                ExperienceObject single = _selection.Single;
                Enter(_selection.Ids[0]);
                Say(single.Parts.Count > 0 ? "Only the parts of this object now. Done goes back" : "It has no parts yet. Add puts things into it, Done goes back");
            }
            else if (Inside.Length > 0)
            {
                string left = Inside;
                Enter(ExperienceDocument.OwnerOf(left, out _));
                Select(_loader.Find(left));
            }
        }

        void Enter(string path)
        {
            // An open object would fall whenever a part of it is changed.
            if (path.Length > 0 && Inside.Length == 0)
            {
                _physicsWaits = _physics.IsOn;
                _physics.Switch(false);
            }
            bool wasOpen = Inside.Length > 0;
            Inside = path;
            Reopen();
            _selection.Clear();
            _left.ClearTarget();
            _right.ClearTarget();
            if (wasOpen && Inside.Length == 0 && _physicsWaits)
                _physics.Switch(true);
        }

        // It is built anew after every change, and undoing can take it away.
        void Reopen()
        {
            ExperienceObject open = null;
            while (Inside.Length > 0 && (open = _loader.Find(Inside)) == null)
                Inside = ExperienceDocument.OwnerOf(Inside, out _);
            if (open == _open)
                return;
            _open = open;
            if (open == null)
                return;
            ObjectBounds.TryMeasure(open.transform, out _openBounds);
            _loader.MakePartsReachable(open, Mathf.Clamp(Longest(_openBounds.size) * PartMarker, LeastPartMarker, ObjectBuilder.MarkerSize));
        }

        Quaternion OpenTurn => _open != null ? _open.transform.rotation : Quaternion.identity;

        internal void Say(string hint)
        {
            Hint = hint;
            Changed?.Invoke();
        }

        void OnDocumentChanged(IReadOnlyList<EditChange> changes)
        {
            Reopen();
            _selection.Refresh(_loader.Find);
            Say("");
            _physics.OnDocumentChanged(changes);
        }

        // ---- Drawing

        void AddTarget(EditHand hand)
        {
            if (hand.Target != null && hand.Handle < 0 && !hand.OnPlug && hand.Cable == null && (_onPicked != null || _plugged != null || !_selection.Contains(hand.Target)))
                _overlay.AddBox(hand.Target.transform.localToWorldMatrix, hand.TargetBounds, IsLarge(hand) ? s_LargeTargetColor : s_TargetColor);
        }

        void AddCables(Vector3 eye, float scale)
        {
            _cables.Place(_loader.Objects, eye);
            _cables.Draw(_overlay, eye, _right.Cable ?? _left.Cable, _left.OnPlug || _right.OnPlug);
            if (_plugged != null)
                _cables.DrawPulled(_overlay, eye, _plugged.Target != null
                    ? _plugged.Target.transform.TransformPoint(_plugged.TargetBounds.center) : _plugged.Ray.GetPoint(IdleBeam * scale));
        }

        // What the trigger would take out of the selection.
        void AddRemoved(EditHand hand)
        {
            if (!SelectsSeveral || _onPicked != null || _drag != null || _pull != null || _sweeping != null && _sweepAdds)
                return;
            if (hand.Target != null && hand.Handle < 0 && hand.Target != _justAdded && _selection.Contains(hand.Target))
                _overlay.AddBox(hand.Target.transform.localToWorldMatrix, hand.TargetBounds, s_RemoveColor);
        }

        void AddHandles(Vector3 eye)
        {
            Matrix4x4 toWorld = _selection.ToWorld;
            for (int i = 0; i < ObjectStretch.HandleCount; i++)
            {
                Vector3 position = toWorld.MultiplyPoint3x4(ObjectStretch.HandlePosition(_selection.Bounds, i));
                float size = EditOverlay.HandleSizeAt(Vector3.Distance(eye, position));
                if (!HasHandle(i, size))
                    continue;
                bool aimed = _left.Handle == i || _right.Handle == i;
                _overlay.AddHandle(position, _selection.Pose.rotation, aimed ? size * 1.4f : size, aimed ? s_SelectedColor : s_HandleColor);
            }
        }

        void AddArrows(Vector3 eye, float scale)
        {
            if (_pull is ObjectStretch || !TryMeasureArrows(eye, scale, out float length, out float size))
                return;
            for (int i = 0; i < MoveArrows.Count; i++)
            {
                if (_pull is ObjectMove move && move.Axis != i)
                    continue;
                int handle = ObjectStretch.HandleCount + i;
                bool aimed = _pull != null || _left.Handle == handle || _right.Handle == handle;
                _overlay.AddArrow(_selection.Pose.position, MoveArrows.Direction(i), length, aimed ? size * 1.4f : size,
                    aimed ? Color32.Lerp(s_AxisColors[i], s_HandleColor, 0.5f) : s_AxisColors[i]);
            }
        }

        // On the floor of what is moved, or on the side behind it while it goes up and down.
        void AddGrid(Vector3 eye)
        {
            var move = _pull as ObjectMove;
            if (!Snaps || _drag == null && move == null)
                return;
            Pose pose = _helper != null ? _landing : _selection.Pose;
            float factor = _helper != null ? _landingFactor : _selection.Factor;
            Vector3 side = move != null && move.Axis == 1 ? _gridSide : Vector3.down;
            Vector3 at = pose.position + pose.rotation * _selection.Bounds.center * factor
                         + Vector3.Scale(EditGrid.HalfSize(_selection.Bounds.extents, pose.rotation), side) * factor;
            EditGrid.Draw(_overlay, eye, at, side.y != 0f ? 1 : side.x != 0f ? 0 : 2, LongestSide * factor * 0.5f, SnapStep);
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
            bool aimsAtCable = hand.OnPlug || hand.Cable != null;
            bool aims = aimsAtCable || hand.Target != null || hand.Handle >= 0;
            hand.ShowBeam(_beamMaterial, aimsAtCable ? hand.CableDistance : aims ? hand.Distance : IdleBeam * scale, aims ? PanelUi.AccentColor : s_BeamColor, scale);
        }

        // Its real size, also in the model view: there the hands are always pointing at some floor or wall, and a
        // grip has to move the model.
        static bool IsLarge(EditHand hand) => Longest(hand.TargetBounds.size) > LooseSize;

        static bool IsBackdrop(EditHand hand) => Longest(hand.TargetBounds.size) > BackdropSize;

        bool AimsTeleport(EditHand hand) => hand == _rightController && _rig.IsAimingTeleport;

        static float Longest(Vector3 size) => Mathf.Max(size.x, Mathf.Max(size.y, size.z));

        // The mouse is only one.
        sealed class IdleHand : EditHand
        {
            public override Transform Controller => null;
            public override Pose Pose => Pose.identity;
            public override Ray Ray => default;
            public override bool Points => false;

            protected override void Read(out bool grip, out bool trigger) => grip = trigger = false;
        }
    }
}
