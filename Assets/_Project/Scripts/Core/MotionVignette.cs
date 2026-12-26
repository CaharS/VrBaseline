using UnityEngine;

namespace VrBaseline.Core
{
    // Darkens the edges of the view while something else moves the player. One ring mesh in front of the
    // eyes, drawn only while needed; no post-processing.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class MotionVignette : MonoBehaviour
    {
        const int Segments = 48;
        // Ring radii as tangents of the angle from the view centre.
        const float InnerRadius = 0.55f;
        const float FeatherRadius = 0.95f;
        const float OuterRadius = 6f;
        // At no motion the ring is this much larger, outside the view.
        const float OpenScale = 3f;

        [SerializeField] float _distance = 0.3f;
        [SerializeField] float _responseTime = 0.25f;

        MeshRenderer _renderer;
        Mesh _mesh;
        Transform _transform;
        float _target;
        float _strength;
        float _zoom = 1f;

        public float Strength => _strength;
        // Of the view behind it. The ring is as wide to the eyes as ever.
        public float Zoom
        {
            set
            {
                _zoom = value;
                Place();
            }
        }

        void Awake()
        {
            _transform = transform;
            _renderer = GetComponent<MeshRenderer>();
            _mesh = CreateRing("Motion Vignette", InnerRadius, FeatherRadius, OuterRadius);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer.enabled = false;
        }

        void OnDestroy() => Destroy(_mesh);

        // 0 = still, 1 = fast enough for the full effect.
        public void SetMotion(float amount) => _target = Mathf.Clamp01(amount);

        void Update()
        {
            if (_strength == _target)
                return;
            _strength = Mathf.MoveTowards(_strength, _target, Time.deltaTime / _responseTime);
            _renderer.enabled = _strength > 0f;
            Place();
        }

        void Place()
        {
            float scale = Mathf.Lerp(OpenScale, 1f, _strength) * _distance / _zoom;
            _transform.localPosition = new Vector3(0f, 0f, _distance);
            _transform.localScale = new Vector3(scale, scale, 1f);
        }

        // Black, and clear at the first radius.
        internal static Mesh CreateRing(string name, params float[] radii)
        {
            var vertices = new Vector3[Segments * radii.Length];
            var colors = new Color32[vertices.Length];
            for (int r = 0; r < radii.Length; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    float angle = 2f * Mathf.PI * s / Segments;
                    vertices[r * Segments + s] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radii[r];
                    colors[r * Segments + s] = new Color32(0, 0, 0, r == 0 ? (byte)0 : (byte)255);
                }
            }

            var triangles = new int[(radii.Length - 1) * Segments * 6];
            int t = 0;
            for (int r = 0; r < radii.Length - 1; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    int next = (s + 1) % Segments;
                    int a = r * Segments + s;
                    int b = r * Segments + next;
                    int c = a + Segments;
                    int d = b + Segments;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = c;
                    triangles[t++] = b;
                    triangles[t++] = d;
                    triangles[t++] = c;
                }
            }

            var mesh = new Mesh { name = name, vertices = vertices, colors32 = colors, triangles = triangles };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * radii[radii.Length - 1] * 2f);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
