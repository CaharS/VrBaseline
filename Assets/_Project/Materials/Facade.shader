// House front without a texture: rows of windows drawn from the position in metres, so a wall of any size gets
// windows of the same size. Flat faces (roofs) stay plain, and far away the pattern fades into its average.
Shader "VrBaseline/Facade"
{
    Properties
    {
        _BaseColor ("Wall", Color) = (0.6, 0.6, 0.6, 1)
        _GlassColor ("Glass", Color) = (0.16, 0.2, 0.27, 1)
        _LitColor ("Lit window", Color) = (1, 0.86, 0.55, 1)
        _Lit ("Share of lit windows", Range(0, 1)) = 0.12
        _Cell ("Window spacing, storey height (m)", Vector) = (2.5, 3.125, 0, 0)
        _Window ("Window share of the spacing", Vector) = (0.62, 0.52, 0, 0)
        _OtherColor ("Other wall", Color) = (0.6, 0.6, 0.6, 1)
        _Variation ("Buildings differ in colour", Range(0, 1)) = 0
        _Block ("Block size of a city (m)", Float) = 25
    }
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

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _GlassColor;
                half4 _LitColor;
                half4 _OtherColor;
                float4 _Cell;
                float4 _Window;
                half _Lit;
                half _Variation;
                float _Block;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 wall : TEXCOORD0;
                half3 light : TEXCOORD1;
                half side : TEXCOORD2;
                half fog : TEXCOORD3;
                half3 color : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Random(float2 at)
            {
                return frac(sin(dot(at, float2(12.9898, 78.233))) * 43758.5453);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(world);

                // Metres along the object's own axes; the same for a stretched cube and for merged scenery.
                float4x4 toWorld = GetObjectToWorldMatrix();
                float3 scale = float3(length(toWorld._m00_m10_m20), length(toWorld._m01_m11_m21), length(toWorld._m02_m12_m22));
                float3 metres = input.positionOS.xyz * scale;
                output.wall = float2(abs(input.normalOS.x) > 0.5 ? metres.z : metres.x, metres.y);
                output.side = abs(input.normalOS.y) < 0.5 ? 1 : 0;

                // A whole city shares one material and is drawn at once; every block of it still gets its own colour.
                float2 block = floor(world.xz / _Block);
                half3 varied = lerp(_BaseColor.rgb, _OtherColor.rgb, Random(block)) * (0.7 + 0.45 * Random(block + 17));
                output.color = lerp(_BaseColor.rgb, varied, _Variation);

                Light sun = GetMainLight();
                output.light = SampleSH(normal) + sun.color * saturate(dot(normal, sun.direction));
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 grid = input.wall / _Cell.xy;
                float2 blur = max(fwidth(grid), 1e-4);
                float2 fromMiddle = abs(frac(grid) - 0.5);
                float2 edge = saturate((_Window.xy * 0.5 - fromMiddle) / blur + 0.5);
                float window = edge.x * edge.y;

                float random = Random(floor(grid));
                half3 glass = random < _Lit ? _LitColor.rgb : _GlassColor.rgb * (0.8 + 0.4 * random);

                // Smaller than two pixels per window the pattern would shimmer.
                float far = saturate(max(blur.x, blur.y) * 2 - 0.5);
                window = lerp(window, _Window.x * _Window.y, far);
                glass = lerp(glass, lerp(_GlassColor.rgb, _LitColor.rgb, _Lit), far);

                half3 color = lerp(input.color, glass, window * input.side) * input.light;
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
