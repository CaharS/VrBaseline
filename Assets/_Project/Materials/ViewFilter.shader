// Draws the finished picture once more. Which filter it is follows the names in ViewFilter.cs.
Shader "VrBaseline/ViewFilter"
{
    Properties
    {
        _Filter ("Filter", Integer) = 0
        _Strength ("Strength", Float) = 1
        _Amount ("Amount", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "View Filter"
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            #define NIGHT_VISION 1
            #define PIXELS 2
            #define BLACK_AND_WHITE 3
            #define HUE_SHIFT 4
            #define HUE_CYCLE 5
            #define FISHEYE 6

            int _Filter;
            float _Strength;
            float _Amount;
            // Straight ahead of each eye, and from the tangent of an angle to half the picture.
            float4 _Eyes[2];
            float4 _Scales[2];

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            // Around grey, which keeps how bright a colour is.
            half3 Turn(half3 color, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                const half3 k = 0.57735;
                return saturate(color * c + cross(k, color) * s + k * dot(k, color) * (1.0 - c));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 middle = _Eyes[unity_StereoEyeIndex].xy;
                float2 scale = _Scales[unity_StereoEyeIndex].xy * 0.5;
                // The same for both eyes, so that what is laid over the world is one picture.
                float2 direction = (uv - middle) / scale;

                if (_Filter == PIXELS)
                {
                    // Smaller than this is less than what is drawn anyway.
                    if (_Amount > 0.001)
                        uv = middle + (floor(direction / _Amount) + 0.5) * _Amount * scale;
                    return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0);
                }
                if (_Filter == FISHEYE)
                {
                    // More of the world was drawn than fits. The middle keeps its size and the rest is squeezed into the edges.
                    float wide = max(scale.y / scale.x, 1.0);
                    float2 from = (uv - middle) * 2.0;
                    float2 round = from * float2(wide, 1.0);
                    float2 bent = from * (1.0 + _Amount * dot(round, round) / (wide * wide)) / (1.0 + _Amount);
                    uv = middle + bent * 0.5;
                    float2 over = max(-uv, uv - 1.0);
                    half inside = 1.0 - smoothstep(-0.01, 0.0, max(over.x, over.y));
                    return half4(SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb * inside, 1.0);
                }

                half3 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0).rgb;
                half3 result = color;
                half light = dot(color, half3(0.2126, 0.7152, 0.0722));
                if (_Filter == NIGHT_VISION)
                {
                    // Dark places come up, bright ones stay below white. The grain is fine and weak, never a flicker of the whole.
                    half grain = Hash(float3(floor(direction * 260.0), floor(_Time.y * 12.0))) - 0.5;
                    half seen = saturate(pow(light, 0.5) * 0.95 + 0.02 + grain * 0.07);
                    result = lerp(half3(0.0, 0.03, 0.005), half3(0.30, 1.0, 0.38), seen) * seen;
                }
                else if (_Filter == BLACK_AND_WHITE)
                {
                    result = light;
                }
                else if (_Filter == HUE_SHIFT)
                {
                    // Turned by less while it is weaker.
                    return half4(Turn(color, _Amount), 1.0);
                }
                else if (_Filter == HUE_CYCLE)
                {
                    result = Turn(color, _Amount);
                }
                return half4(lerp(color, result, _Strength), 1.0);
            }
            ENDHLSL
        }
    }
}
