// Creeps in from the edges of the view, on a ring in front of the eyes. The strengths are of blood, dark, toxic and radiation.
Shader "VrBaseline/ViewEdges"
{
    Properties
    {
        _Strengths ("Strengths", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        // Over panels too: they are in the middle, which stays clear.
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+500" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Strengths;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xy;
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = p - cell;
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), f.x), f.y);
            }

            // How far it has come in at this place. Clear up to a radius that shrinks as it gets stronger.
            half Cover(float radius, half strength, float farthest, float closest, float soft)
            {
                float edge = lerp(farthest, closest, strength);
                return smoothstep(edge, edge + soft, radius) * saturate(strength * 5.0);
            }

            void Lay(inout half4 sum, half3 color, half alpha)
            {
                sum = half4(color * alpha, alpha) + sum * (1.0 - alpha);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.direction;
                float radius = length(p);
                float rough = Noise(p * 7.0) * 0.65 + Noise(p * 17.0) * 0.35;
                half4 sum = 0;

                if (_Strengths.z > 0.0)
                {
                    // Drifts slowly, as fog does.
                    float fog = Noise(p * 3.0 + float2(_Time.y * 0.15, _Time.y * -0.22)) * 0.6 + Noise(p * 6.5 - _Time.y * 0.2) * 0.4;
                    half cover = Cover(radius + (fog - 0.5) * 0.7, _Strengths.z, 1.15, 0.35, 0.7);
                    Lay(sum, lerp(half3(0.05, 0.22, 0.02), half3(0.42, 0.75, 0.08), fog), cover * 0.85);
                }
                if (_Strengths.w > 0.0)
                {
                    half cover = Cover(radius, _Strengths.w, 1.1, 0.3, 0.8);
                    // Specks that change eight times a second, each too small and faint to be a flash.
                    float specks = step(0.93, Hash(floor(p * 90.0) + floor(_Time.y * 8.0) * 17.0));
                    Lay(sum, half3(0.95, 0.62, 0.12), cover * 0.4);
                    Lay(sum, half3(1.0, 0.95, 0.75), cover * specks * 0.55);
                }
                if (_Strengths.x > 0.0)
                {
                    // Runs down from above.
                    float runs = Noise(float2(p.x * 9.0, p.y * 1.2)) * saturate(p.y + 0.3);
                    half cover = Cover(radius + (rough - 0.5) * 0.55 + runs * 0.3, _Strengths.x, 1.25, 0.45, 0.28);
                    Lay(sum, lerp(half3(0.10, 0.0, 0.0), half3(0.42, 0.01, 0.01), rough), cover * 0.92);
                }
                if (_Strengths.y > 0.0)
                    Lay(sum, 0.0, Cover(radius, _Strengths.y, 1.1, 0.15, 0.6));
                return sum;
            }
            ENDHLSL
        }
    }
}
