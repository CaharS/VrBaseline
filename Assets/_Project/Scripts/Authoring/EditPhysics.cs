using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // Weight while editing, for whoever switches it on: loose objects fall, pile up and get pushed by what the
    // hands carry. The document still says where everything is. Where things come to rest is written there as
    // part of the step that made them move, so undoing brings everything back.
    sealed class EditPhysics
    {
        // Less than this is only settling, not moving.
        const float LeastMove = 0.001f;
        const float LeastTurn = 0.2f;
        const string Label = "Let things fall";
        // Metres in one physics step. Faster than this something was put elsewhere and not moved there.
        const float LongestPush = 0.15f;

        sealed class Body
        {
            public ExperienceObject Object;
            public Rigidbody Rigidbody;
            // Has moved and not come to rest since.
            public bool Moves;
        }

        // Carried by the hands.
        struct Held
        {
            public ExperienceObject Object;
            public Rigidbody Rigidbody;
            public Pose Pushed;
        }

        readonly ExperienceLoader _loader;
        readonly List<Held> _held = new List<Held>();
        readonly List<Body> _bodies = new List<Body>();
        readonly Dictionary<string, Pose> _moved = new Dictionary<string, Pose>();
        ExperienceDocument _document;
        // What moves does so because of the last step in the document.
        bool _belongsToLast;
        bool _writing;

        public EditPhysics(ExperienceLoader loader) => _loader = loader;

        public bool IsOn { get; private set; }

        // The experience was built again. Everything rests until something is done to it.
        public void Open(ExperienceDocument document)
        {
            Close();
            _document = document;
            if (IsOn)
                AddAll();
            Sleep();
        }

        public void Close()
        {
            _document = null;
            _held.Clear();
            _bodies.Clear();
        }

        public void Switch(bool on)
        {
            if (on == IsOn)
                return;
            if (!on)
            {
                Rest();
                IsOn = false;
                // The bodies stay with their objects and stand still.
                foreach (Body body in _bodies)
                    body.Rigidbody.isKinematic = true;
                _bodies.Clear();
                return;
            }
            IsOn = true;
            AddAll();
            _belongsToLast = false;
            WakeAll();
        }

        // After an edit, an undo or a redo, when the objects are already rebuilt.
        public void OnDocumentChanged(IReadOnlyList<EditChange> changes)
        {
            if (!IsOn)
                return;
            bool matters = false;
            foreach (EditChange change in changes)
            {
                matters |= change.Target == EditTarget.Object || change.Target == EditTarget.Settings;
                if (change.Target == EditTarget.Settings)
                {
                    foreach (Body body in _bodies)
                        FollowRules(body.Rigidbody);
                    WakeAll();
                }
                if (change.Target != EditTarget.Object)
                    continue;
                // Writing down where something is does not stop it.
                bool moves = !_writing;
                for (int i = _bodies.Count - 1; i >= 0; i--)
                {
                    if (_bodies[i].Object.Id != change.Key)
                        continue;
                    moves |= _bodies[i].Moves;
                    _bodies.RemoveAt(i);
                }
                if (_loader.Objects.TryGetValue(change.Key, out ExperienceObject built))
                    Add(built, moves);
            }
            if (_writing)
                return;
            // The rebuilt ones are awake, and what lay on or against them wakes up. The rest is left alone.
            _belongsToLast = matters;
        }

        // The hands carry these: they go where the hands go and push what is in the way.
        public void Hold(EditSelection carried)
        {
            if (!IsOn)
                return;
            for (int i = 0; i < carried.Count; i++)
            {
                ExperienceObject target = carried.ObjectAt(i);
                if (!target.TryGetComponent(out Rigidbody body))
                    body = target.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.None;
                _held.Add(new Held { Object = target, Rigidbody = body, Pushed = new Pose(target.transform.position, target.transform.rotation) });
            }
            _belongsToLast = false;
        }

        public void Release()
        {
            if (_held.Count == 0)
                return;
            foreach (Body body in _bodies)
            {
                if (!IsHeld(body))
                    continue;
                FollowRules(body.Rigidbody);
                body.Rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            }
            _held.Clear();
        }

        bool IsHeld(Body body)
        {
            for (int i = 0; i < _held.Count; i++)
            {
                if (_held[i].Rigidbody == body.Rigidbody)
                    return true;
            }
            return false;
        }

        // Every physics step. The tools put the objects where they belong; here they travel there, because only
        // something that moves pushes.
        public void Push()
        {
            if (_held.Count == 0)
                return;
            // First, or it would undo the way back below.
            Physics.SyncTransforms();
            for (int i = 0; i < _held.Count; i++)
            {
                Held held = _held[i];
                Transform target = held.Object.transform;
                var goal = new Pose(target.position, target.rotation);
                if ((goal.position - held.Pushed.position).sqrMagnitude < LongestPush * LongestPush)
                {
                    held.Rigidbody.position = held.Pushed.position;
                    held.Rigidbody.rotation = held.Pushed.rotation;
                    held.Rigidbody.MovePosition(goal.position);
                    held.Rigidbody.MoveRotation(goal.rotation);
                }
                held.Pushed = goal;
                _held[i] = held;
            }
        }

        // Every frame. Writes down where things ended up as soon as they have come to rest.
        public void Watch()
        {
            if (!IsOn)
                return;
            float bottom = _document.Data.spawn.resetHeight;
            _moved.Clear();
            for (int i = 0; i < _bodies.Count; i++)
            {
                Body body = _bodies[i];
                if (body.Rigidbody.isKinematic)
                    continue;
                if (!body.Rigidbody.IsSleeping())
                {
                    body.Moves = true;
                    if (body.Rigidbody.position.y < bottom)
                        PutBack(body);
                }
                // What the held objects pushed away belongs to the step that is written when it is let go.
                else if (body.Moves && _held.Count == 0)
                {
                    body.Moves = false;
                    Note(body);
                }
            }
            Write();
        }

        // Stops everything where it is and writes that down.
        public void Rest()
        {
            WriteDown();
            Sleep();
        }

        // Writes down where everything is right now. What is falling goes on falling.
        public void WriteDown()
        {
            if (!IsOn || _document == null)
                return;
            _moved.Clear();
            foreach (Body body in _bodies)
            {
                if (body.Rigidbody.isKinematic || IsHeld(body))
                    continue;
                body.Moves = !body.Rigidbody.IsSleeping();
                Note(body);
            }
            Write();
        }

        void Note(Body body)
        {
            // The body, not the transform, which lags behind between two physics steps.
            Transform parent = body.Object.transform.parent;
            Vector3 position = parent.InverseTransformPoint(body.Rigidbody.position);
            Quaternion rotation = Quaternion.Inverse(parent.rotation) * body.Rigidbody.rotation;
            ObjectData written = body.Object.Data;
            if ((position - written.position).sqrMagnitude > LeastMove * LeastMove
                || Quaternion.Angle(Quaternion.Euler(written.rotation), rotation) > LeastTurn)
                _moved.Add(body.Object.Id, new Pose(position, rotation));
        }

        void Write()
        {
            if (_moved.Count == 0)
                return;
            _writing = true;
            using (_belongsToLast ? _document.GroupWithLast(Label) : _document.Group(Label))
                _document.Place(Label, _moved);
            _writing = false;
            // Whatever else falls on its own belongs to the same step.
            _belongsToLast = true;
        }

        // Things stay where they are, also in the air, until something is done to them.
        public void Sleep()
        {
            _belongsToLast = false;
            if (_bodies.Count == 0)
                return;
            // A body that was only just put somewhere would wake up again.
            Physics.SyncTransforms();
            foreach (Body body in _bodies)
            {
                body.Moves = false;
                if (!body.Rigidbody.isKinematic)
                    body.Rigidbody.Sleep();
            }
        }

        void WakeAll()
        {
            foreach (Body body in _bodies)
            {
                if (!body.Rigidbody.isKinematic)
                    body.Rigidbody.WakeUp();
            }
        }

        // Fell out of the experience.
        static void PutBack(Body body)
        {
            ObjectData written = body.Object.Data;
            body.Object.transform.SetLocalPositionAndRotation(written.position, Quaternion.Euler(written.rotation));
            Physics.SyncTransforms();
            body.Rigidbody.linearVelocity = Vector3.zero;
            body.Rigidbody.angularVelocity = Vector3.zero;
            body.Rigidbody.Sleep();
        }

        void AddAll()
        {
            foreach (ExperienceObject built in _loader.Objects.Values)
                Add(built, true);
        }

        void Add(ExperienceObject built, bool moves)
        {
            if (!ObjectBuilder.IsLoose(built.Data))
                return;
            if (!built.TryGetComponent(out Rigidbody body))
                body = ObjectBuilder.AddBody(built);
            FollowRules(body);
            _bodies.Add(new Body { Object = built, Rigidbody = body, Moves = moves });
            if (!moves && !body.isKinematic)
                body.Sleep();
        }

        static void FollowRules(Rigidbody body)
        {
            body.isKinematic = !ObjectRules.Simulate;
            body.useGravity = ObjectRules.Gravity;
        }
    }
}
