// Anim01 (docs/shots/anim01.md §14, 2026-11-13): soft light shafts through the windows (Anim01Shafts builds the
// sheets). Additive and unlit. A sheet fades in at the window, fades out along the light, is soft across its width,
// soft where it meets the floor, walls and furniture (scene depth), faded near the camera and when seen edge-on, so
// no sheet edge or intersection line shows. Colour = the sun's colour, alpha = strength (keyed by the Timeline).
Shader "Anim01/LightShaft"
{
    Properties
    {
        _Color ("Colour (rgb) and strength (a)", Color) = (1, 0.8, 0.6, 0.2)
        _Soft ("Soft where it meets things (m)", Float) = 0.35
        _Near ("Fade near the camera (m)", Float) = 1.0
        _Falloff ("Fade along the light (power)", Float) = 1.3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Shaft"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Soft;
                float _Near;
                float _Falloff;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float eye : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.eye = -TransformWorldToView(o.positionWS).z;
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float v = i.uv.x, u = i.uv.y;   // v across the sheet, u along the light (0 at the window)
                float along = smoothstep(0.0, 0.06, u) * pow(saturate(1.0 - u), _Falloff);
                float across = smoothstep(0.0, 0.25, v) * smoothstep(1.0, 0.75, v);
                float3 toCam = _WorldSpaceCameraPos - i.positionWS;
                float dist = length(toCam);
                float edge = smoothstep(0.05, 0.45, abs(dot(normalize(i.normalWS), toCam / max(dist, 1e-4))));
                float nearF = saturate((dist - 0.25) / max(_Near, 1e-3));
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float scene = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float soft = saturate((scene - i.eye) / max(_Soft, 1e-3));
                float k = along * across * edge * nearF * soft * _Color.a;
                return half4(_Color.rgb * k, 0);
            }
            ENDHLSL
        }
    }
}
