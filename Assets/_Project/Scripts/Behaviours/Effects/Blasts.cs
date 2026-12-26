using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Sensors;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Effects
{
    // Carries out the explosions of all objects, one a frame. They share their fire, smoke, light and voices, so a
    // row of barrels costs hardly more than one.
    sealed class Blasts : MonoBehaviour
    {
        const int SampleRate = 22050;
        const float SoundSeconds = 1.4f;
        const int Voices = 4;
        const float LightSeconds = 0.35f;
        const float LightStrength = 6f;
        const int FirePieces = 20;
        const int SmokePieces = 10;
        // Together, of all explosions. The more there are already, the fewer another one adds.
        const int MostFire = 240;
        const int MostSmoke = 120;
        const float FewestPart = 0.25f;
        // Something this heavy gets the speed that is set; lighter things more and heavier ones less.
        const float UsualMass = 4f;
        const float Lift = 0.35f;
        const float MostSpin = 6f;
        // The hands still feel it this many times further away than it pushes.
        const float FeltFurther = 2.5f;

        static readonly int s_ColorId = Shader.PropertyToID("_Color");
        static Blasts s_Current;

        readonly Queue<Explosion> _queue = new Queue<Explosion>();
        readonly Collider[] _found = new Collider[256];
        readonly List<(Rigidbody Body, float Distance)> _bodies = new List<(Rigidbody, float)>(64);
        readonly List<HitSensor> _targets = new List<HitSensor>(32);
        readonly AudioSource[] _voices = new AudioSource[Voices];
        ParticleSystem _fire;
        ParticleSystem _smoke;
        Light _light;
        float _lightTime;
        AudioClip _sound;
        Mesh _ball;
        int _voice;
        Transform _head;
        HapticImpulsePlayer[] _haptics;

        // Its sound and its fire are made while the experience is loaded, and not when the first one goes off.
        public static void Prepare(Material material)
        {
            if (s_Current != null)
                return;
            s_Current = new GameObject("Blasts").AddComponent<Blasts>();
            s_Current._smoke = s_Current.CreateParticles("Smoke", material, MostSmoke, new Color(0.42f, 0.42f, 0.43f, 0.55f), new Color(0.16f, 0.16f, 0.17f, 0.5f), 0.9f, 1.8f, -0.05f);
            s_Current._fire = s_Current.CreateParticles("Fire", material, MostFire, new Color(1f, 0.85f, 0.35f, 0.9f), new Color(0.95f, 0.35f, 0.08f, 0.9f), 0.25f, 0.6f, 0f);
        }

        public static void Add(Explosion explosion) => s_Current._queue.Enqueue(explosion);

        void Awake()
        {
            _sound = CreateSound();
            _ball = CreateBall();
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = new GameObject("Voice").AddComponent<AudioSource>();
                _voices[i].transform.SetParent(transform, false);
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 1f;
                _voices[i].minDistance = 4f;
                _voices[i].maxDistance = 200f;
            }
            _light = new GameObject("Light").AddComponent<Light>();
            _light.transform.SetParent(transform, false);
            _light.type = LightType.Point;
            _light.shadows = LightShadows.None;
            _light.color = new Color(1f, 0.65f, 0.3f);
            _light.enabled = false;
            var rig = FindAnyObjectByType<PlayerRig>();
            _haptics = rig != null ? rig.GetComponentsInChildren<HapticImpulsePlayer>(true) : new HapticImpulsePlayer[0];
            if (Camera.main != null)
                _head = Camera.main.transform;
        }

        void OnDestroy()
        {
            Destroy(_sound);
            Destroy(_ball);
        }

        void Update()
        {
            if (_light.enabled)
            {
                _lightTime -= Time.deltaTime;
                _light.enabled = _lightTime > 0f;
                _light.intensity = LightStrength * Mathf.Clamp01(_lightTime / LightSeconds);
            }
            while (_queue.Count > 0)
            {
                Explosion next = _queue.Dequeue();
                if (next == null || !next.TakeTurn())
                    continue;
                Carry(next);
                break;
            }
        }

        void Carry(Explosion explosion)
        {
            ExplosionSettings settings = explosion.Settings;
            Vector3 center = Center(explosion);
            Show(center, settings);
            Find(center, settings.radius, explosion.transform);
            // Gone first, so what is thrown away does not bounce off it.
            explosion.Finish();
            Push(center, settings);
            var signal = new EventSignal(explosion.gameObject, center);
            for (int i = 0; i < _targets.Count; i++)
                ((IBlastTarget)_targets[i]).OnBlast(signal);
        }

        static Vector3 Center(Explosion explosion) =>
            explosion.TryGetComponent(out Rigidbody body) ? body.worldCenterOfMass : explosion.transform.position;

        void Find(Vector3 center, float radius, Transform itself)
        {
            _bodies.Clear();
            _targets.Clear();
            int count = Physics.OverlapSphereNonAlloc(center, radius, _found, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider part = _found[i];
                if (part.transform.IsChildOf(itself))
                    continue;
                var target = part.GetComponentInParent<HitSensor>();
                if (target != null && !_targets.Contains(target))
                    _targets.Add(target);
                Rigidbody body = part.attachedRigidbody;
                if (body == null || body.isKinematic || Contains(body))
                    continue;
                _bodies.Add((body, Vector3.Distance(center, body.worldCenterOfMass)));
            }
        }

        bool Contains(Rigidbody body)
        {
            for (int i = 0; i < _bodies.Count; i++)
            {
                if (_bodies[i].Body == body)
                    return true;
            }
            return false;
        }

        void Push(Vector3 center, ExplosionSettings settings)
        {
            if (_bodies.Count > settings.most)
                _bodies.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            for (int i = 0; i < _bodies.Count && i < settings.most; i++)
            {
                (Rigidbody body, float distance) = _bodies[i];
                float speed = SpeedAt(distance, body.mass, settings);
                Vector3 way = distance > 0.01f ? (body.worldCenterOfMass - center) / distance : Vector3.up;
                body.AddForce((way + Vector3.up * Lift).normalized * speed, ForceMode.VelocityChange);
                body.AddTorque(Random.insideUnitSphere * Mathf.Min(speed, MostSpin), ForceMode.VelocityChange);
            }
        }

        internal static float SpeedAt(float distance, float mass, ExplosionSettings settings) =>
            settings.strength * Mathf.Clamp01(1f - distance / settings.radius) * Mathf.Clamp(Mathf.Sqrt(UsualMass / Mathf.Max(0.01f, mass)), 0.1f, 1.5f);

        void Show(Vector3 center, ExplosionSettings settings)
        {
            Burst(_smoke, center, settings.radius, SmokePieces, 0.22f, 0.5f);
            Burst(_fire, center, settings.radius, FirePieces, 0.16f, 1.2f);
            _light.transform.position = center + Vector3.up * 0.3f;
            _light.range = settings.radius * 2.5f;
            _light.enabled = true;
            _lightTime = LightSeconds;
            AudioSource voice = _voices[_voice = (_voice + 1) % Voices];
            voice.transform.position = center;
            voice.pitch = Random.Range(0.9f, 1.1f);
            voice.PlayOneShot(_sound, settings.volume);
            if (_head == null)
                return;
            float felt = 1f - Vector3.Distance(center, _head.position) / (settings.radius * FeltFurther);
            for (int i = 0; felt > 0f && i < _haptics.Length; i++)
                _haptics[i].SendHapticImpulse(felt, 0.25f);
        }

        static void Burst(ParticleSystem particles, Vector3 center, float radius, int count, float size, float speed)
        {
            ParticleSystem.MainModule main = particles.main;
            main.startSize = new ParticleSystem.MinMaxCurve(radius * size * 0.5f, radius * size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(radius * speed * 0.3f, radius * speed);
            particles.transform.position = center;
            particles.Emit(PiecesFor(count, particles.particleCount, main.maxParticles));
        }

        internal static int PiecesFor(int count, int there, int most) =>
            Mathf.CeilToInt(count * Mathf.Clamp(1f - (float)there / most, FewestPart, 1f));

        ParticleSystem CreateParticles(string name, Material material, int most, Color from, Color to, float shortest, float longest, float gravity)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            var particles = holder.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(shortest, longest);
            main.startColor = new ParticleSystem.MinMaxGradient(from, to);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = particles.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 3f;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            // The material has a colour of its own, for lines.
            var block = new MaterialPropertyBlock();
            block.SetColor(s_ColorId, Color.white);
            renderer.SetPropertyBlock(block);
            // Squares would look like paper, balls look like clouds.
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = _ball;
            return particles;
        }

        // 80 triangles: there are hundreds of them. An icosahedron with every side cut into four.
        static Mesh CreateBall()
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var corners = new List<Vector3>
            {
                new Vector3(-1f, t, 0f), new Vector3(1f, t, 0f), new Vector3(-1f, -t, 0f), new Vector3(1f, -t, 0f),
                new Vector3(0f, -1f, t), new Vector3(0f, 1f, t), new Vector3(0f, -1f, -t), new Vector3(0f, 1f, -t),
                new Vector3(t, 0f, -1f), new Vector3(t, 0f, 1f), new Vector3(-t, 0f, -1f), new Vector3(-t, 0f, 1f),
            };
            int[] sides =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            var between = new Dictionary<(int, int), int>();
            int Middle(int a, int b)
            {
                (int, int) edge = a < b ? (a, b) : (b, a);
                if (!between.TryGetValue(edge, out int middle))
                {
                    between[edge] = middle = corners.Count;
                    corners.Add((corners[a] + corners[b]) * 0.5f);
                }
                return middle;
            }
            var triangles = new List<int>(240);
            for (int i = 0; i < sides.Length; i += 3)
            {
                int ab = Middle(sides[i], sides[i + 1]);
                int bc = Middle(sides[i + 1], sides[i + 2]);
                int ca = Middle(sides[i + 2], sides[i]);
                triangles.AddRange(new[] { sides[i], ab, ca, sides[i + 1], bc, ab, sides[i + 2], ca, bc, ab, bc, ca });
            }
            for (int i = 0; i < corners.Count; i++)
                corners[i] = corners[i].normalized * 0.5f;
            var mesh = new Mesh { name = "Ball" };
            mesh.SetVertices(corners);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        // A thump that turns into a rumble.
        static AudioClip CreateSound()
        {
            var samples = new float[(int)(SampleRate * SoundSeconds)];
            var random = new System.Random(7);
            float low = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / SampleRate;
                float fade = Mathf.Exp(-3.2f * time);
                // The noise gets duller while it fades.
                low += ((float)random.NextDouble() * 2f - 1f - low) * Mathf.Lerp(0.04f, 0.5f, Mathf.Exp(-6f * time));
                float thump = Mathf.Sin(2f * Mathf.PI * (38f * time + 14f * (1f - Mathf.Exp(-9f * time)))) * Mathf.Exp(-5f * time);
                samples[i] = Mathf.Clamp((low * 1.6f + thump * 0.8f) * fade, -1f, 1f) * Mathf.Clamp01((samples.Length - i) / 2000f);
            }
            AudioClip clip = AudioClip.Create("Explosion", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
