#ifndef VRBASELINE_MIRROR_INCLUDED
#define VRBASELINE_MIRROR_INCLUDED

// Draws a point as it is seen in a mirror. The mirror's own space: its surface is at z = 0 and whoever looks into
// it stands at a positive z. A mirror image faces the other way round, so these shaders cull the front.
float4x4 _WorldToMirror;
float4x4 _MirrorToWorld;
float4 _MirrorHalfSize;

// How deep behind the surface everything ends up, for each metre the eyes are in front of it.
#define MIRROR_DEPTH 0.004

// Surface: where the line of sight goes through it (xy divided by z) and how far in front of it the point is (w).
float4 MirrorToClip(float3 positionWS, out float4 surface)
{
    float3 at = mul(_WorldToMirror, float4(positionWS, 1)).xyz;
    float3 eye = mul(_WorldToMirror, float4(GetCameraPositionWS(), 1)).xyz;
    surface = float4(at.xy * eye.z + eye.xy * at.z, eye.z + at.z, at.z);
    if (eye.z < 0.01)
        return float4(2, 2, 2, 1);

    float4 clip = TransformWorldToHClip(mul(_MirrorToWorld, float4(at.xy, -at.z, 1)).xyz);
    // The image lies as far behind the wall as the player stands in front of it. Only its depth moves up to the
    // surface, towards the eye, so it looks the same and nothing behind the mirror covers it.
    clip.z += at.z / eye.z * (1 - MIRROR_DEPTH) * UNITY_MATRIX_P._m23;
    return clip;
}

void ClipToMirror(float4 surface)
{
    float2 inside = _MirrorHalfSize.xy - abs(surface.xy / surface.z);
    clip(min(surface.w, min(inside.x, inside.y)));
}

#endif
