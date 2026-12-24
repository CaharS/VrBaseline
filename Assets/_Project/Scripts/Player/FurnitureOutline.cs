using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // The player's real seat and table as thin lines, so they find them without taking the headset off.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class FurnitureOutline : MonoBehaviour
    {
        const float Thickness = 0.006f;
        const float SeatWidth = 0.46f;
        const float BackHeight = 0.45f;
        // From the eyes to the front and the back of the seat. Nobody looks ahead from its middle.
        const float SeatFront = 0.17f;
        const float SeatBack = -0.29f;

        static readonly int[] s_Box =
        {
            0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4,
            2, 6, 7, 2, 7, 3, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5,
        };

        [SerializeField] RealFurniture _furniture;
        [SerializeField] FurnitureMeasuring _measuring;
        [SerializeField] PlayerSeating _seating;

        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<int> _triangles = new List<int>();
        MeshRenderer _renderer;
        Mesh _mesh;
        bool _isBuilt;

        void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _renderer.enabled = false;
            _mesh = new Mesh { name = "Furniture Outline", hideFlags = HideFlags.DontSave };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void OnEnable() => _furniture.Changed += OnChanged;

        void OnDisable()
        {
            _furniture.Changed -= OnChanged;
            _renderer.enabled = false;
        }

        void OnDestroy() => Destroy(_mesh);

        void LateUpdate()
        {
            bool shown = _measuring.ShowsLines || _seating.IsNextToRealSeat || _seating.MissesRealTable;
            if (shown && !_isBuilt)
                Build();
            if (shown != _renderer.enabled)
                _renderer.enabled = shown;
        }

        void OnChanged() => _isBuilt = false;

        void Build()
        {
            _isBuilt = true;
            _points.Clear();
            _triangles.Clear();
            RealRoom room = _furniture.Room;
            if (room.seat != null)
                AddSeat(room.seat);
            if (room.table != null)
                AddTable(room.table);
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetTriangles(_triangles, 0);
        }

        void AddSeat(RealSeat seat)
        {
            var floor = new Pose(new Vector3(seat.eyes.x, 0f, seat.eyes.z), Quaternion.Euler(0f, seat.turn, 0f));
            AddFurniture(floor, SeatWidth, SeatBack, SeatFront, seat.height);
            float half = SeatWidth * 0.5f;
            float top = seat.height + BackHeight;
            AddLine(floor, new Vector3(-half, seat.height, SeatBack), new Vector3(-half, top, SeatBack));
            AddLine(floor, new Vector3(half, seat.height, SeatBack), new Vector3(half, top, SeatBack));
            AddLine(floor, new Vector3(-half, top, SeatBack), new Vector3(half, top, SeatBack));
        }

        void AddTable(RealTable table) =>
            AddFurniture(new Pose(new Vector3(table.front.x, 0f, table.front.z), Quaternion.Euler(0f, table.turn, 0f)), table.width, 0f, table.depth, table.front.y);

        // A top on four legs.
        void AddFurniture(Pose floor, float width, float from, float to, float height)
        {
            float half = width * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                var front = new Vector3(side * half, height, from);
                var back = new Vector3(side * half, height, to);
                AddLine(floor, front, back);
                AddLine(floor, new Vector3(front.x, 0f, from), front);
                AddLine(floor, new Vector3(back.x, 0f, to), back);
            }
            AddLine(floor, new Vector3(-half, height, from), new Vector3(half, height, from));
            AddLine(floor, new Vector3(-half, height, to), new Vector3(half, height, to));
        }

        // Along one of the three axes, with its ends sticking out so that corners are closed.
        void AddLine(Pose floor, Vector3 from, Vector3 to)
        {
            Vector3 middle = (from + to) * 0.5f;
            Vector3 half = new Vector3(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y), Mathf.Abs(to.z - from.z)) * 0.5f + Vector3.one * (Thickness * 0.5f);
            int first = _points.Count;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y, (i & 4) == 0 ? -half.z : half.z);
                _points.Add(floor.position + floor.rotation * (middle + corner));
            }
            for (int i = 0; i < s_Box.Length; i++)
                _triangles.Add(first + s_Box[i]);
        }
    }
}
