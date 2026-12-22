using UnityEngine;
using UnityEngine.Rendering;

namespace VrBaseline.Experiences
{
    // Puts an experience's sky, light and fog into the running scene.
    public class EnvironmentView : MonoBehaviour
    {
        [SerializeField] Light _sun;
        [SerializeField] Camera _camera;
        [SerializeField] Material _skybox;

        public void Apply(EnvironmentData data)
        {
            RenderSettings.skybox = _skybox;
            _camera.clearFlags = data.sky == SkyKind.Daylight ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            _camera.backgroundColor = data.skyColor;

            // A flat ambient colour needs no light probe update when experiences change.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = data.ambientColor;

            RenderSettings.fog = data.fog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = data.skyColor;
            RenderSettings.fogStartDistance = data.fogStart;
            RenderSettings.fogEndDistance = Mathf.Max(data.fogEnd, data.fogStart + 1f);

            _sun.color = data.sunColor;
            _sun.intensity = data.sunIntensity;
            _sun.transform.rotation = Quaternion.Euler(data.sunRotation);
        }
    }
}
