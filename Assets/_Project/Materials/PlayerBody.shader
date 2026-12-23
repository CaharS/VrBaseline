// The player's own body: one mesh whose points move with one or two of its parts. Lit like the rest, per vertex.
Shader "VrBaseline/PlayerBody"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // As many as BodyMesh.PartCount.
            float4x4 _Parts[8];

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float3 parts : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;
                half fog : TEXCOORD1;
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
                output.positionCS = TransformObjectToHClip(position);

                Light sun = GetMainLight();
                output.color = input.color.rgb * (SampleSH(normal) + sun.color * saturate(dot(normal, sun.direction)));
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return half4(MixFog(input.color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
