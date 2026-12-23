using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Makes a long fall felt: air rushing past, streaks, trembling hands, and on impact a thud and a blackout in which
    // nothing else can be heard. All of it grows with the speed, so stepping off a crate stays quiet.
    public class FallFeedback : MonoBehaviour
    {
        const float StartSpeed = 4f;
        const float FullSpeed = 45f;
        const int MaxStreaks = 80;
        const float StreaksPerSecond = 160f;
        const float StreakReach = 9f;
        const float StreakNear = 1.2f;
        const float StreakFar = 5f;
        const float HapticInterval = 0.08f;

        [SerializeField] FallDetector _detector;
        [SerializeField] PlayerRig _rig;
        [SerializeField] ScreenFader _fader;
        [SerializeField] Transform _head;
        [SerializeField] Material _streakMaterial;
        [SerializeField, Range(0f, 1f)] float _volume = 0.8f;
        [SerializeField, Range(0f, 1f)] float _streakOpacity = 0.35f;
        [SerializeField] float _blackoutTime = 0.5f;

        HapticImpulsePlayer[] _haptics;
        AudioSource _rush;
        AudioClip _rushClip;
        AudioSource _impact;
        AudioClip _impactClip;
        ParticleSystem _streaks;
        Transform _streakTransform;
        float _emit;
        float _nextHaptic;
        bool _active;
        bool _silent;

        void Awake()
        {
            _haptics = _rig.GetComponentsInChildren<HapticImpulsePlayer>(true);
            _rushClip = CreateRush();
            _impactClip = CreateImpact();
            _rush = AddSource(_rushClip);
            _rush.loop = true;
            _impact = AddSource(_impactClip);
            // It is the last thing to be heard, when everything else is silent already.
            _impact.ignoreListenerVolume = true;
            CreateStreaks();
        }

        void OnEnable() => _detector.Landed += OnLanded;

        void OnDisable()
        {
            _detector.Landed -= OnLanded;
            Stop();
            _silent = false;
            Loudness.Hush = 0f;
        }

        void OnDestroy()
        {
            Destroy(_rushClip);
            Destroy(_impactClip);
        }

        AudioSource AddSource(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.clip = clip;
            return source;
        }

        void LateUpdate()
        {
            if (_silent && !_rig.IsDown)
                HearAgain();
            float speed = _detector.FallSpeed;
            if (speed <= StartSpeed || !_rig.Settings.fallEffects)
            {
                Stop();
                return;
            }

            float strength = Mathf.InverseLerp(StartSpeed, FullSpeed, speed);
            if (!_active)
            {
                _active = true;
                _rush.Play();
            }
            _rush.volume = _volume * Mathf.Sqrt(strength);
            _rush.pitch = Mathf.Lerp(0.6f, 1.7f, strength);

            _streakTransform.position = _head.position;
            EmitStreaks(Mathf.Min(speed, FullSpeed), strength);

            if (Time.time < _nextHaptic)
                return;
            _nextHaptic = Time.time + HapticInterval;
            float shake = Mathf.Lerp(0.05f, 0.6f, strength) * Random.Range(0.5f, 1f);
            for (int i = 0; i < _haptics.Length; i++)
                _haptics[i].SendHapticImpulse(shake, HapticInterval);
        }

        void EmitStreaks(float speed, float strength)
        {
            _emit += StreaksPerSecond * strength * Time.deltaTime;
            for (; _emit >= 1f; _emit -= 1f)
            {
                float angle = Random.value * Mathf.PI * 2f;
                float radius = Random.Range(StreakNear, StreakFar);
                _streaks.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(Mathf.Cos(angle) * radius, -StreakReach, Mathf.Sin(angle) * radius),
                    velocity = Vector3.up * speed,
                    startLifetime = StreakReach * 2f / speed,
                    startSize = 0.008f * radius,
                    startColor = new Color(1f, 1f, 1f, _streakOpacity * strength),
                }, 1);
            }
        }

        void Stop()
        {
            if (!_active)
                return;
            _active = false;
            _emit = 0f;
            if (_rush != null)
                _rush.Stop();
            if (_streaks != null)
                _streaks.Clear();
        }

        // The sounds come back with the light.
        void HearAgain()
        {
            float dark = _fader != null ? _fader.Alpha : 0f;
            Loudness.Hush = dark;
            _silent = dark > 0f;
        }

        // The sudden stop is the part that would make a stomach turn, so it happens in the dark, and after one thud in silence.
        void OnLanded(float speed)
        {
            Stop();
            PlayerSettings settings = _rig.Settings;
            if (speed < FallDetector.HardLandingSpeed || !settings.fallEffects && !settings.restartAfterFall)
                return;
            _silent = true;
            Loudness.Hush = 1f;
            if (!settings.fallEffects)
                return;
            float strength = Mathf.InverseLerp(0f, FullSpeed, speed);
            _impact.volume = Mathf.Lerp(0.3f, 1f, strength) * Loudness.Level;
            _impact.Play();
            for (int i = 0; i < _haptics.Length; i++)
                _haptics[i].SendHapticImpulse(Mathf.Lerp(0.4f, 1f, strength), 0.3f);
            // Otherwise the dark lasts until the restart.
            if (_fader != null && !settings.restartAfterFall)
            {
                _fader.SetAlpha(1f);
                _fader.FadeTo(0f, _blackoutTime);
            }
        }

        void CreateStreaks()
        {
            var target = new GameObject("Fall Streaks");
            _streakTransform = target.transform;
            _streakTransform.SetParent(transform, false);
            _streaks = target.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = _streaks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = MaxStreaks;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule emission = _streaks.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = _streaks.shape;
            shape.enabled = false;

            var renderer = target.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _streakMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
        }

        // Low noise; the end is blended into the start so the loop has no click.
        static AudioClip CreateRush()
        {
            const int Rate = 22050;
            const int Length = Rate * 2;
            const int Blend = Rate / 4;
            var samples = new float[Length + Blend];
            var random = new System.Random(7);
            float low = 0f, lower = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                low += ((float)random.NextDouble() * 2f - 1f - low) * 0.12f;
                lower += (low - lower) * 0.12f;
                samples[i] = Mathf.Clamp(lower * 5f, -1f, 1f);
            }
            var data = new float[Length];
            for (int i = 0; i < Length; i++)
                data[i] = i < Blend ? Mathf.Lerp(samples[Length + i], samples[i], i / (float)Blend) : samples[i];
            return Clip("Fall Rush", data, Rate);
        }

        static AudioClip CreateImpact()
        {
            const int Rate = 22050;
            var data = new float[Rate / 2];
            var random = new System.Random(11);
            float low = 0f, phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += ((float)random.NextDouble() * 2f - 1f - low) * 0.2f;
                phase += Mathf.Lerp(90f, 35f, t * 4f) / Rate;
                data[i] = Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Exp(-t * 9f) * 0.8f + low * Mathf.Exp(-t * 25f);
            }
            return Clip("Fall Impact", data, Rate);
        }

        static AudioClip Clip(string name, float[] data, int rate)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
