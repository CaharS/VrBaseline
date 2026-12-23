using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace VrBaseline.Core.Lens
{
    // Makes the headset see wider or closer than its real lenses, at no extra cost. Unity's own XRDevice.fovZoomFactor
    // cannot see wider, and moves the middle of each eye's picture, which makes the player squint. This folder belongs to
    // the render pipeline's assembly, which lets nobody else change what the eyes see.
    public static class HeadsetLens
    {
        static readonly Plane[] s_Planes = new Plane[6];
        static float s_Zoom = 1f;
        static bool s_Fitted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            s_Zoom = 1f;
            s_Fitted = false;
        }

        // False when another version of the pipeline has moved what this needs.
        public static bool Fits => FindHook() != null;

        // 2 shows everything twice as big, 0.5 half as big and more of it.
        public static void SetZoom(float zoom)
        {
            s_Zoom = zoom;
            if (!s_Fitted && zoom != 1f)
                Fit();
        }

        static void Fit()
        {
            s_Fitted = true;
            MethodInfo change = FindHook();
            if (change != null)
                change.Invoke(null, new object[] { (Action<XRLayout, Camera>)Apply });
            else
                Debug.LogWarning("The render pipeline has changed: the view cannot be zoomed in a headset.");
        }

        // Unity has marked it to become public one day.
        static MethodInfo FindHook() =>
            typeof(XRSystem).GetMethod("SetLayoutOverride", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

        // Straight ahead stays where it is in each eye.
        public static Matrix4x4 Zoomed(Matrix4x4 projection, float zoom)
        {
            projection.m00 *= zoom;
            projection.m11 *= zoom;
            return projection;
        }

        // The pipeline has just read the real lenses again.
        static void Apply(XRLayout layout, Camera camera)
        {
            if (s_Zoom == 1f)
                return;
            List<(Camera, XRPass)> passes = layout.GetActivePasses();
            for (int i = 0; i < passes.Count; i++)
            {
                (Camera renders, XRPass pass) = passes[i];
                if (renders == camera && pass.enabled)
                    Apply(pass);
            }
        }

        static void Apply(XRPass pass)
        {
            for (int i = 0; i < pass.viewCount; i++)
            {
                pass.AssignView(i, new XRView(Zoomed(pass.GetProjMatrix(i), s_Zoom), pass.GetViewMatrix(i), pass.GetPrevViewMatrix(i),
                    pass.GetPrevViewValid(i), pass.GetViewport(i), pass.GetOcclusionMesh(i), pass.GetVisibleMesh(i), pass.GetTextureArraySlice(i)));
            }
            // What is left out of a closer view is not worth the risk that one eye misses something at its edge.
            if (s_Zoom > 1f)
                return;
            ScriptableCullingParameters culling = pass.cullingParams;
            Matrix4x4 projection = Zoomed(culling.stereoProjectionMatrix, s_Zoom);
            culling.stereoProjectionMatrix = projection;
            culling.cullingMatrix = projection * culling.stereoViewMatrix;
            GeometryUtility.CalculateFrustumPlanes(culling.cullingMatrix, s_Planes);
            for (int i = 0; i < s_Planes.Length; i++)
                culling.SetCullingPlane(i, s_Planes[i]);
            pass.AssignCullingParams(pass.cullingPassId, culling);
        }
    }
}
