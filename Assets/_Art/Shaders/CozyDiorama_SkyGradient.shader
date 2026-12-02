Shader "EmeraldVR/CozyDiorama_SkyGradient"
{
    // Smooth, textureless teal-cyan atmospheric gradient skybox for Meta Quest 2 (Single-Pass Instanced).
    // Designed for elevated 3/4 floating-island dioramas where the camera pitches downward ~38 deg.
    Properties
    {
        _TopColor    ("Top Sky Color", Color)    = (0.098, 0.455, 0.529, 1) // #197487
        _MidColor    ("Mid Sky Color", Color)    = (0.145, 0.569, 0.639, 1) // #2591A3
        _BottomColor ("Bottom Sky Color", Color) = (0.243, 0.690, 0.741, 1) // #3EB0BD
        _Exponent    ("Gradient Curve", Range(0.4, 2.5)) = 1.05
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _BottomColor;
                float _Exponent;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction  : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Map vertical ray direction smoothly across the downward diorama frustum (-0.85 .. +0.65)
                float h = normalize(input.direction).y;
                float t = saturate((h + 0.85) / 1.50);
                t = pow(t, _Exponent);

                half3 col;
                if (t < 0.5)
                {
                    col = lerp(_BottomColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.5, t));
                }
                else
                {
                    col = lerp(_MidColor.rgb, _TopColor.rgb, smoothstep(0.5, 1.0, t));
                }

                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
