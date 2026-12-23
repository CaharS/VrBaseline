using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;
using Object = UnityEngine.Object;

namespace VrBaseline.Authoring
{
    // Small pictures of things that are not in the experience yet. Each is built once, far below everything,
    // photographed and taken away again.
    public sealed class ObjectPictures : IDisposable
    {
        const int Size = 160;
        const float FieldOfView = 25f;
        const float Margin = 1.05f;
        static readonly Vector3 s_Studio = new Vector3(0f, -3000f, 0f);
        // Things look at whoever adds them, a little from above and from the side.
        static readonly Quaternion s_View = Quaternion.Euler(20f, 205f, 0f);

        readonly Dictionary<string, RenderTexture> _pictures = new Dictionary<string, RenderTexture>();
        readonly ExperienceLoader _loader;
        readonly Transform _studio;
        readonly Camera _camera;

        public ObjectPictures(ExperienceLoader loader, Color background)
        {
            _loader = loader;
            _studio = new GameObject("Picture Studio").transform;
            _studio.position = s_Studio;
            var target = new GameObject("Camera");
            target.transform.SetParent(_studio, false);
            _camera = target.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.stereoTargetEye = StereoTargetEyeMask.None;
            _camera.fieldOfView = FieldOfView;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = background;
        }

        public void Dispose()
        {
            Forget();
            if (_studio != null)
                Object.Destroy(_studio.gameObject);
        }

        // Another experience can have other templates under the same names.
        public void Forget()
        {
            foreach (RenderTexture picture in _pictures.Values)
                Object.Destroy(picture);
            _pictures.Clear();
        }

        public bool TryGet(string key, out RenderTexture picture) => _pictures.TryGetValue(key, out picture);

        // Takes long enough to do only one in a frame.
        public RenderTexture Take(ObjectShelf.Item item)
        {
            var picture = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = item.Name, antiAliasing = 4 };
            // Remembered first: something that cannot be built is not tried again every frame.
            _pictures.Add(item.Key, picture);
            ExperienceObject sample = null;
            try
            {
                sample = _loader.BuildSample(item.Object, _studio);
                ObjectBounds.TryMeasure(sample.transform, out Bounds bounds);
                float radius = Mathf.Max(bounds.extents.magnitude, 0.01f) * Margin;
                float distance = radius / Mathf.Sin(FieldOfView * 0.5f * Mathf.Deg2Rad);
                _camera.nearClipPlane = Mathf.Max(0.001f, distance - radius);
                _camera.farClipPlane = distance + radius;
                _camera.transform.SetPositionAndRotation(sample.transform.TransformPoint(bounds.center) - s_View * Vector3.forward * distance, s_View);
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is KeyNotFoundException)
            {
                Debug.LogWarning($"There is no picture of '{item.Name}': {exception.Message}");
            }
            _camera.targetTexture = picture;
            _camera.Render();
            _camera.targetTexture = null;
            if (sample != null)
            {
                sample.gameObject.SetActive(false);
                Object.Destroy(sample.gameObject);
            }
            return picture;
        }
    }
}
