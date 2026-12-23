// The player's own body: one mesh whose points move with one or two of its parts. Lit like the rest, per vertex.
Shader "VrBaseline/PlayerBody"
{
    Properties
    {
        [Toggle(_MIRRORED)] _Mirrored ("Seen in a mirror", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _MIRRORED
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Mirror.hlsl"

            // As many as BodyMesh.PartCount and BodyMesh.ColorCount.
            float4x4 _Parts[16];
            half4 _Colors[4];

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                // First part, second part, share of the second one, and which of the player's colours.
                float4 parts : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
                half fog : TEXCOORD1;
            #ifdef _MIRRORED
                float4 surface : TEXCOORD2;
            #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float4x4 part = _Parts[(int)input.parts.x] * (1 - input.parts.z) + _Parts[(int)input.parts.y] * input.parts.z;
                float3 position = mul(part, float4(input.positionOS.xyz, 1)).xyz;
                half3 normal = TransformObjectToWorldNormal(mul((float3x3)part, input.normalOS));
            #ifdef _MIRRORED
                output.positionCS = MirrorToClip(TransformObjectToWorld(position), output.surface);
            #else
                output.positionCS = TransformObjectToHClip(position);
            #endif

                Light sun = GetMainLight();
                output.color = input.color.rgb * _Colors[(int)input.parts.w].rgb * (SampleSH(normal) + sun.color * saturate(dot(normal, sun.direction)));
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            #ifdef _MIRRORED
                ClipToMirror(input.surface);
            #endif
                return half4(MixFog(input.color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
