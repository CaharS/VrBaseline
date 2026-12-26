using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VrBaseline.Authoring;
using VrBaseline.Player;

namespace VrBaseline.Admin
{
    // The camera of the monitor. It flies freely, or around the place it looks at.
    public sealed class MonitorView : IEditView
    {
        const int GroundLayers = 1;
        const float FieldOfView = 60f;
        const float DegreesPerPixel = 0.18f;
        const float SteepestLook = 89f;
        const float FlySpeed = 3f;
        const float FastFactor = 5f;
        // Of the distance to what is looked at.
        const float ZoomPerStep = 0.15f;
        const float ClosestPlace = 0.3f;
        const float FarthestPlace = 200f;
        const float UsualPlace = 4f;
        const float Margin = 2.2f;
        // A wall is not a place to stand on. The one in front of it is.
        const float FlattestWall = 0.5f;
        const float WallGap = 0.3f;

        readonly Camera _camera;
        readonly Transform _transform;
        float _pitch;
        float _yaw;
        float _distance = UsualPlace;

        public MonitorView(Transform parent, Camera like)
        {
            var target = new GameObject("Monitor Camera");
            target.transform.SetParent(parent, false);
            _transform = target.transform;
            _camera = target.AddComponent<Camera>();
            _camera.fieldOfView = FieldOfView;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = like.farClipPlane;
            // Over what the headset shows on the monitor.
            _camera.depth = like.depth + 10f;
            _camera.stereoTargetEye = StereoTargetEyeMask.None;
            _camera.enabled = false;
            _camera.GetUniversalAdditionalCameraData().allowXRRendering = false;
        }

        // It flies there instead of jumping, as far as the tools are concerned.
        public event Action Changing
        {
            add { }
            remove { }
        }

        public Camera Camera => _camera;
        public Transform Eye => _transform;
        public float Scale => 1f;
        public bool IsAbove => true;
        public bool CanHoldSpace => false;
        // What it flies around.
        public Vector3 Place => _transform.position + _transform.forward * _distance;

        // The sky belongs to the experience and is set on the camera of the headset.
        public void TakeSky(Camera from)
        {
            _camera.clearFlags = from.clearFlags;
            _camera.backgroundColor = from.backgroundColor;
        }

        public void ShowPlayer(bool shown) => _camera.cullingMask = shown ? ~0 : ~(1 << PlayerRig.Layer);

        public void Stand(Vector3 eye, float yaw, float pitch, float distance)
        {
            _distance = distance;
            _yaw = yaw;
            _pitch = pitch;
            _transform.SetPositionAndRotation(eye, Turned);
        }

        public void Look(Vector2 pixels)
        {
            Turn(pixels);
            _transform.rotation = Turned;
        }

        // Around the place it looks at.
        public void Orbit(Vector2 pixels)
        {
            Vector3 place = Place;
            Turn(pixels);
            _transform.rotation = Turned;
            _transform.position = place - _transform.forward * _distance;
        }

        // What is under the mouse stays under it.
        public void Pan(Vector2 pixels)
        {
            float metres = 2f * _distance * Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);
            _transform.position -= (_transform.right * pixels.x + _transform.up * pixels.y) * metres;
        }

        // Towards the place it looks at, and at the closest it pushes that ahead.
        public void Zoom(float steps)
        {
            float closer = _distance * (1f - Mathf.Pow(1f - ZoomPerStep, steps));
            _transform.position += _transform.forward * closer;
            _distance = Mathf.Clamp(_distance - closer, ClosestPlace, FarthestPlace);
        }

        // Along its own directions, and straight up and down.
        public void Fly(Vector3 way, bool fast, float deltaTime)
        {
            float speed = FlySpeed * (fast ? FastFactor : 1f) * deltaTime;
            _transform.position += (_transform.right * way.x + Vector3.up * way.y + _transform.forward * way.z) * speed;
        }

        // From where all of something this large can be seen.
        public void LookAt(Vector3 centre, float size)
        {
            _distance = Mathf.Clamp(size * Margin / Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad), ClosestPlace * 2f, FarthestPlace);
            _transform.position = centre - _transform.forward * _distance;
        }

        // The place in the middle of the picture.
        public bool TryFindPlace(out Vector3 place)
        {
            bool hits = Physics.Raycast(_transform.position, _transform.forward, out RaycastHit hit, FarthestPlace, GroundLayers, QueryTriggerInteraction.Ignore);
            Vector3 above = !hits ? Place : hit.normal.y < FlattestWall ? hit.point + hit.normal * WallGap : hit.point + Vector3.up * WallGap;
            bool found = Physics.Raycast(above, Vector3.down, out RaycastHit ground, Mathf.Infinity, GroundLayers, QueryTriggerInteraction.Ignore);
            place = found ? ground.point : above;
            return found;
        }

        public void HoldSpace(Transform hand)
        {
        }

        public void ReleaseSpace(Transform hand)
        {
        }

        Quaternion Turned => Quaternion.Euler(_pitch, _yaw, 0f);

        void Turn(Vector2 pixels)
        {
            _yaw = Mathf.Repeat(_yaw + pixels.x * DegreesPerPixel, 360f);
            _pitch = Mathf.Clamp(_pitch - pixels.y * DegreesPerPixel, -SteepestLook, SteepestLook);
        }
    }
}
