Shader "Perceptron/PortalVortex"
{
    // Dimensional stereo-parallax energy vortex for floating-island portals on Meta Quest 2/3.
    // Single-Pass Instanced + SRP Batcher safe; uses view-vector parallax so binocular VR sees depth inside the portal.
    Properties
    {
        _CoreColor   ("Inner Core Color", Color)   = (0.82, 0.99, 1.00, 1)
        _MidColor    ("Swirl Plasma Color", Color) = (0.16, 0.78, 0.98, 1)
        _DeepColor   ("Deep Void Color", Color)    = (0.03, 0.14, 0.30, 1)
        _RimColor    ("Event Horizon Rim", Color)  = (0.55, 0.96, 1.00, 1)
        _SwirlSpeed  ("Swirl Speed", Range(0.0, 4.0)) = 1.55
        _SpiralTight ("Spiral Tightness", Range(1.0, 12.0)) = 5.5
        _Parallax    ("VR Depth Parallax", Range(0.0, 0.5)) = 0.22
        _Intensity   ("Glow Intensity", Range(0.2, 2.5)) = 1.30
        _Opacity     ("Overall Opacity", Range(0.2, 1.0)) = 0.94
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _RimColor;
                float _SwirlSpeed;
                float _SpiralTight;
                float _Parallax;
                float _Intensity;
                float _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 centeredUV : TEXCOORD0;
                float3 viewDirOS  : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(posWS);
                output.centeredUV = input.uv * 2.0 - 1.0;

                float3 viewWS = GetWorldSpaceNormalizeViewDir(posWS);
                output.viewDirOS = TransformWorldToObjectDir(viewWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 p = input.centeredUV;
                float r = length(p);
                clip(1.0 - r);

                float t = _Time.y * _SwirlSpeed;

                // Binocular stereo depth offset inside the portal window (strongest at center, zero at stone rim)
                float depthMask = saturate(1.0 - r * r);
                float2 parallaxOffset = input.viewDirOS.xy * (_Parallax * depthMask);
                float2 deepP = p - parallaxOffset;
                float deepR = length(deepP);
                float angle = atan2(deepP.y, deepP.x);

                // Dual counter-rotating plasma spirals + radial energy ripples
                float spiralA = sin(angle * 3.0 - deepR * _SpiralTight + t * 2.1);
                float spiralB = cos(angle * 5.0 + deepR * (_SpiralTight * 1.35) - t * 1.45);
                float ripple  = sin(deepR * 15.0 - t * 3.2) * 0.5 + 0.5;
                float plasma  = saturate((spiralA * 0.5 + 0.5) * 0.58 + (spiralB * 0.5 + 0.5) * 0.42);

                // Deep parallax star-sparks inside the dimensional tunnel
                float2 starGrid = floor((deepP - parallaxOffset * 0.8) * 14.0 + float2(0.0, t * 0.35));
                float spark = step(0.93, Hash21(starGrid)) * smoothstep(0.85, 0.10, deepR);

                // Compose layers: Deep Void -> Swirling Mid Plasma -> Bright Inner Singularity -> Crispy Horizon Rim
                half3 col = lerp(_DeepColor.rgb, _MidColor.rgb, saturate(plasma * 0.85 + ripple * 0.25));
                float coreGlow = exp(-deepR * 3.6);
                col = lerp(col, _CoreColor.rgb, saturate(coreGlow * 0.92 + spark * 0.65));

                float rim = smoothstep(0.68, 0.98, r);
                float outerFade = smoothstep(1.0, 0.92, r);
                col = lerp(col, _RimColor.rgb, rim * 0.88);
                col *= _Intensity;

                half alpha = saturate((_Opacity * (0.78 + plasma * 0.22 + rim * 0.30)) * outerFade);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
