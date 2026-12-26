using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // The things in the player's real room as obstacles, for a player who wants the world to bump into them. Only while the
    // player stays in one place: on the way they would sweep everything along. A child of the real room without an offset
    // and without a body, so even something fast does not fly through them.
    [DefaultExecutionOrder(180)]
    public class RealObstacles : MonoBehaviour
    {
        const float StaysFor = 0.2f;
        const float Moved = 0.001f;
        const float Turned = 0.2f;
        // What is in deeper than this would be thrown out.
        const float Deep = 0.02f;

        static readonly Collider[] s_Found = new Collider[32];

        [SerializeField] RealFurniture _furniture;
        [SerializeField] PlayerRig _rig;
        [SerializeField] RealTops _tops;

        readonly List<Collider> _obstacles = new List<Collider>();
        readonly List<Vector3> _halves = new List<Vector3>();
        Transform _transform;
        Vector3 _position;
        Quaternion _rotation = Quaternion.identity;
        float _since;
        bool _on;
        bool _isStale = true;

        void Awake() => _transform = transform;

        void OnEnable() => _furniture.Changed += OnChanged;

        void OnDisable()
        {
            _furniture.Changed -= OnChanged;
            TurnOff();
        }

        void OnChanged() => _isStale = true;

        void FixedUpdate()
        {
            Vector3 position = _transform.position;
            Quaternion rotation = _transform.rotation;
            if ((position - _position).sqrMagnitude > Moved * Moved || Quaternion.Angle(rotation, _rotation) > Turned)
            {
                _position = position;
                _rotation = rotation;
                _since = Time.time;
            }
            bool wanted = _furniture.Room.contact == RealThingsContact.Everything && !_rig.IsEditing && _rig.Settings.realThings != RealThingsLook.Hidden;
            if (!wanted || Time.time - _since < StaysFor)
            {
                TurnOff();
                return;
            }
            if (_isStale)
                Build();
            _on = true;
            for (int i = 0; i < _obstacles.Count; i++)
            {
                if (!_obstacles[i].enabled && IsFree(i))
                    _obstacles[i].enabled = true;
            }
        }

        void TurnOff()
        {
            if (!_on)
                return;
            _on = false;
            for (int i = 0; i < _obstacles.Count; i++)
            {
                if (_obstacles[i] != null)
                    _obstacles[i].enabled = false;
            }
        }

        // What has just come to lie at the same height belongs to the world, not to the player's table.
        internal void OnTouched(Rigidbody body)
        {
            if (_on && Time.time - _since > 2f * StaysFor)
                _tops.Accept(body);
        }

        bool IsFree(int index)
        {
            Transform obstacle = _obstacles[index].transform;
            Vector3 half = Vector3.Max(_halves[index] - Vector3.one * Deep, Vector3.one * 0.001f) * _transform.lossyScale.x;
            int count = Physics.OverlapBoxNonAlloc(obstacle.position, half, s_Found, obstacle.rotation, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody body = s_Found[i].attachedRigidbody;
                if (body != null && !body.isKinematic)
                    return false;
            }
            return true;
        }

        void Build()
        {
            _isStale = false;
            for (int i = 0; i < _obstacles.Count; i++)
                Destroy(_obstacles[i].gameObject);
            _obstacles.Clear();
            _halves.Clear();
            List<RealThing> things = _furniture.Room.things;
            for (int i = 0; i < things.Count; i++)
                Add(things[i]);
        }

        // As it is drawn, without the legs.
        void Add(RealThing thing)
        {
            Vector3 half = thing.size * 0.5f;
            switch (thing.kind)
            {
                case RealThingKind.Pole:
                    var pole = Create<CapsuleCollider>(thing, Vector3.zero, half);
                    pole.radius = half.x;
                    pole.height = thing.size.y;
                    break;
                case RealThingKind.Table:
                case RealThingKind.Chair:
                    float thick = Mathf.Min(half.y, RealThingsView.TopThickness * 0.5f);
                    AddBox(thing, new Vector3(0f, half.y - thick, 0f), new Vector3(half.x, thick, half.z));
                    if (thing.kind == RealThingKind.Chair)
                        AddBox(thing, new Vector3(0f, half.y + RealThingsView.ChairBack * 0.5f, half.z - RealThingsView.Leg * 0.5f), new Vector3(half.x, RealThingsView.ChairBack * 0.5f, RealThingsView.Leg * 0.5f));
                    break;
                default:
                    AddBox(thing, Vector3.zero, half);
                    break;
            }
        }

        void AddBox(RealThing thing, Vector3 middle, Vector3 half) => Create<BoxCollider>(thing, middle, half).size = 2f * half;

        T Create<T>(RealThing thing, Vector3 middle, Vector3 half) where T : Collider
        {
            var holder = new GameObject(thing.kind.ToString()) { layer = PlayerRig.RealThingsLayer };
            holder.transform.SetParent(_transform, false);
            holder.transform.SetLocalPositionAndRotation(thing.position + thing.Rotation * middle, thing.Rotation);
            holder.AddComponent<RealObstacle>().Owner = this;
            var obstacle = holder.AddComponent<T>();
            obstacle.enabled = false;
            // Their layer meets nothing by itself.
            obstacle.includeLayers = ~PlayerRig.LayerMask;
            _obstacles.Add(obstacle);
            _halves.Add(half);
            return obstacle;
        }
    }
}
