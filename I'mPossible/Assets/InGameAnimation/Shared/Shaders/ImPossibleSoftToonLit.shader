// The characters' toon shader for game environments (2026-11-19, user: the NPCs looked like 2D cut-outs in Ch2_Dev).
// "ImPossible/Soft Toon" paints with a fixed fake light and ignores the scene, which is right for a cutscene with its
// own look and wrong next to URP/Lit buildings under a real sun. This one is lit by the scene, like URP/Lit:
//   - the main light's direction, colour and intensity, and every additional light (Forward, Forward+ clusters,
//     light layers, cookies);
//   - the ambient light (SampleSH: flat colour, gradient or skybox), screen space ambient occlusion, fog;
//   - it receives the main light's shadow cascades and casts shadows (ShadowCaster pass);
//   - DepthOnly and DepthNormals passes, so the depth prepass and SSAO see the character.
// The toon part is only how the light falls off over the surface: _LightWrap softens it (faces), and _ToonAmount
// blends plain Lambert (every low-poly face its own brightness, like the Synty models) with _ToonBands flat steps.
// Same property names as "ImPossible/Soft Toon" (_MainTex, _Color, _Cull, _FaceOffTex, _FaceOffEnabled, _Environment,
// _EmissionColor, _EmissionStrength), so a material keeps its texture and colours when its shader is switched, and
// CharacterFacial52 keeps driving _FaceOff through a property block. _ShadeStrength is kept but not used here (the
// scene decides how dark the shade is), so switching back restores the old look.
Shader "ImPossible/Soft Toon Lit" {
Properties {
[Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2
_MainTex("Color Texture",2D)="white"{} _Color("Tint",Color)=(1,1,1,1)
_FaceOffTex("Face Off Skin",2D)="white"{} _FaceOffEnabled("Use Face Off Skin",Float)=0
[HideInInspector] _FaceOff("Face Off (CharacterFacial52)",Range(0,1))=0
[Header(Scene light)]
_DirectStrength("Sun and Lamp Strength",Range(0,2))=1
_AmbientStrength("Ambient Strength",Range(0,2))=1
_AmbientTint("Shade Tint",Color)=(1,1,1,1)
_LightWrap("Light Wrap (0 hard, 1 soft)",Range(0,1))=0
_Environment("Overall Brightness",Range(0,1))=1
[Header(Toon steps)]
_ToonAmount("Toon Amount (0 smooth, 1 steps)",Range(0,1))=0.5
[IntRange] _ToonBands("Steps",Range(1,4))=2
_ToonSoftness("Step Softness",Range(0.005,0.5))=0.08
[Header(Shadows)]
[ToggleUI] _ReceiveShadows("Receive Shadows",Float)=1
_ShadowOffset("Receive Offset (m)",Range(0,0.05))=0.01
_AOStrength("Ambient Occlusion",Range(0,1))=1
[Header(Emission)]
_EmissionColor("Emission",Color)=(0,0,0,1)
_EmissionStrength("Emission Strength",Range(0,4))=0
[HideInInspector] _ShadeStrength("Soft Toon Shade (unused here)",Range(0,1))=0.12
}
SubShader {
Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "IgnoreProjector"="True"}

HLSLINCLUDE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_FaceOffTex); SAMPLER(sampler_FaceOffTex);
// one block, the same in every pass: the SRP Batcher needs it
CBUFFER_START(UnityPerMaterial)
float4 _MainTex_ST;
half4 _Color, _AmbientTint, _EmissionColor;
half _Cull, _FaceOff, _FaceOffEnabled, _DirectStrength, _AmbientStrength, _LightWrap, _Environment;
half _ToonAmount, _ToonBands, _ToonSoftness, _ReceiveShadows, _ShadowOffset, _AOStrength, _EmissionStrength, _ShadeStrength;
CBUFFER_END
ENDHLSL

Pass {
    Name "ForwardLit"
    Tags {"LightMode"="UniversalForward"}
    Cull [_Cull] ZWrite On ZTest LEqual
    HLSLPROGRAM
    #pragma target 2.0
    #pragma vertex Vert
    #pragma fragment Frag
    // the keywords URP sets for a lit surface (same list as its Simple Lit, without the baked-lightmap ones)
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
    #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
    #pragma multi_compile _ _LIGHT_LAYERS
    #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
    #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
    #pragma multi_compile_fragment _ _SHADOWS_SOFT
    #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
    #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
    #pragma multi_compile_fragment _ _LIGHT_COOKIES
    #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
    #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
    #pragma multi_compile_instancing
    #pragma instancing_options renderinglayer
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

    struct Attributes {
        float4 positionOS : POSITION;
        float3 normalOS : NORMAL;
        float2 uv : TEXCOORD0;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };
    struct Varyings {
        float4 positionCS : SV_POSITION;
        float2 uv : TEXCOORD0;
        float3 positionWS : TEXCOORD1;
        half3 normalWS : TEXCOORD2;
        half4 fogAndVertexLight : TEXCOORD3;    // x: fog factor, yzw: per-vertex additional lights
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // How much of a light reaches a surface turned ndl towards it: Lambert, wrapped, then blended with flat steps.
    half ToonRamp(half ndl)
    {
        half lambert = saturate((ndl + _LightWrap) / (1.0 + _LightWrap));
        half x = lambert * _ToonBands;
        half band = floor(x);
        half stepped = saturate((band + smoothstep(0.5 - _ToonSoftness, 0.5 + _ToonSoftness, x - band)) / _ToonBands);
        return lerp(lambert, stepped, _ToonAmount);
    }

    Varyings Vert(Attributes input)
    {
        Varyings output = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_TRANSFER_INSTANCE_ID(input, output);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
        output.positionCS = position.positionCS;
        output.positionWS = position.positionWS;
        output.normalWS = TransformObjectToWorldNormal(input.normalOS);
        output.uv = TRANSFORM_TEX(input.uv, _MainTex);
        half fogFactor = ComputeFogFactor(position.positionCS.z);
        half3 vertexLight = half3(0, 0, 0);
        #if defined(_ADDITIONAL_LIGHTS_VERTEX)
        uint count = GetAdditionalLightsCount();
        for (uint i = 0u; i < count; ++i)
        {
            Light light = GetAdditionalLight(i, position.positionWS);
            vertexLight += light.color * (light.distanceAttenuation * ToonRamp(dot(output.normalWS, light.direction)));
        }
        #endif
        output.fogAndVertexLight = half4(fogFactor, vertexLight);
        return output;
    }

    void Frag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC
        , out half4 outColor : SV_Target0
    #ifdef _WRITE_RENDERING_LAYERS
        , out uint outRenderingLayers : SV_Target1
    #endif
    )
    {
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

        half faceOff = saturate(_FaceOff) * _FaceOffEnabled;
        half3 albedo = lerp(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).rgb,
                            SAMPLE_TEXTURE2D(_FaceOffTex, sampler_FaceOffTex, input.uv).rgb, faceOff) * _Color.rgb;

        half3 normalWS = NormalizeNormalPerPixel(input.normalWS) * IS_FRONT_VFACE(facing, 1.0, -1.0);
        float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);

        // the names the URP light loop macros expect
        InputData inputData = (InputData)0;
        inputData.positionWS = input.positionWS;
        inputData.positionCS = input.positionCS;
        inputData.normalWS = normalWS;
        inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
        inputData.normalizedScreenSpaceUV = screenUV;
        inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogAndVertexLight.x);
        inputData.shadowMask = half4(1, 1, 1, 1);

        // the shadow is looked up a little off the surface, so a low-poly face does not shadow itself in stripes
        float3 shadowPositionWS = input.positionWS + normalWS * _ShadowOffset;
        #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
        float4 shadowCoord = float4(screenUV, 0.0, 1.0);
        #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        float4 shadowCoord = TransformWorldToShadowCoord(shadowPositionWS);
        #else
        float4 shadowCoord = float4(0, 0, 0, 0);
        #endif
        inputData.shadowCoord = shadowCoord;

        AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screenUV);
        ao.directAmbientOcclusion = lerp(half(1.0), ao.directAmbientOcclusion, _AOStrength);
        ao.indirectAmbientOcclusion = lerp(half(1.0), ao.indirectAmbientOcclusion, _AOStrength);

        uint meshLayers = GetMeshRenderingLayer();
        half3 direct = half3(0, 0, 0);

        Light mainLight = GetMainLight(shadowCoord, shadowPositionWS, inputData.shadowMask);
        #ifdef _LIGHT_LAYERS
        if (IsMatchingLightLayer(mainLight.layerMask, meshLayers))
        #endif
        {
            half shadow = lerp(half(1.0), mainLight.shadowAttenuation, _ReceiveShadows);
            direct += mainLight.color * (mainLight.distanceAttenuation * shadow * ToonRamp(dot(normalWS, mainLight.direction)));
        }

        #if defined(_ADDITIONAL_LIGHTS)
        uint lightCount = GetAdditionalLightsCount();
        #if USE_CLUSTER_LIGHT_LOOP
        // Forward+: the directional lights other than the main one are not in the clusters
        [loop] for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
        {
            Light light = GetAdditionalLight(dirIndex, input.positionWS, inputData.shadowMask);
            #ifdef _LIGHT_LAYERS
            if (IsMatchingLightLayer(light.layerMask, meshLayers))
            #endif
            {
                half shadow = lerp(half(1.0), light.shadowAttenuation, _ReceiveShadows);
                direct += light.color * (light.distanceAttenuation * shadow * ToonRamp(dot(normalWS, light.direction)));
            }
        }
        #endif
        LIGHT_LOOP_BEGIN(lightCount)
            Light light = GetAdditionalLight(lightIndex, input.positionWS, inputData.shadowMask);
            #ifdef _LIGHT_LAYERS
            if (IsMatchingLightLayer(light.layerMask, meshLayers))
            #endif
            {
                half shadow = lerp(half(1.0), light.shadowAttenuation, _ReceiveShadows);
                direct += light.color * (light.distanceAttenuation * shadow * ToonRamp(dot(normalWS, light.direction)));
            }
        LIGHT_LOOP_END
        #endif
        #if defined(_ADDITIONAL_LIGHTS_VERTEX)
        direct += input.fogAndVertexLight.yzw;
        #endif

        half3 ambient = SampleSH(normalWS) * _AmbientTint.rgb;
        half3 light = direct * (ao.directAmbientOcclusion * _DirectStrength)
                    + ambient * (ao.indirectAmbientOcclusion * _AmbientStrength);

        half3 color = albedo * light * _Environment + _EmissionColor.rgb * _EmissionStrength;
        color = MixFog(color, inputData.fogCoord);
        outColor = half4(color, 1.0);
        #ifdef _WRITE_RENDERING_LAYERS
        outRenderingLayers = EncodeMeshRenderingLayer();
        #endif
    }
    ENDHLSL
}

Pass {
    Name "ShadowCaster"
    Tags {"LightMode"="ShadowCaster"}
    Cull [_Cull] ZWrite On ZTest LEqual ColorMask 0
    HLSLPROGRAM
    #pragma target 2.0
    #pragma vertex Vert
    #pragma fragment Frag
    #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
    #pragma multi_compile_instancing
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

    // set by URP for the light whose shadow map is being drawn (ShadowUtils.SetupShadowCasterConstantBuffer)
    float3 _LightDirection;
    float3 _LightPosition;

    struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };

    Varyings Vert(Attributes input)
    {
        Varyings output;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_TRANSFER_INSTANCE_ID(input, output);
        float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
        float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
        #if _CASTING_PUNCTUAL_LIGHT_SHADOW
        float3 lightDirectionWS = normalize(_LightPosition - positionWS);
        #else
        float3 lightDirectionWS = _LightDirection;
        #endif
        output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
        return output;
    }
    half4 Frag(Varyings input) : SV_Target { return 0; }
    ENDHLSL
}

Pass {
    Name "DepthOnly"
    Tags {"LightMode"="DepthOnly"}
    Cull [_Cull] ZWrite On ColorMask R
    HLSLPROGRAM
    #pragma target 2.0
    #pragma vertex Vert
    #pragma fragment Frag
    #pragma multi_compile_instancing

    struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

    Varyings Vert(Attributes input)
    {
        Varyings output = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_TRANSFER_INSTANCE_ID(input, output);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
        return output;
    }
    half Frag(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        return input.positionCS.z;
    }
    ENDHLSL
}

Pass {
    Name "DepthNormals"
    Tags {"LightMode"="DepthNormals"}
    Cull [_Cull] ZWrite On
    HLSLPROGRAM
    #pragma target 2.0
    #pragma vertex Vert
    #pragma fragment Frag
    #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
    #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
    #pragma multi_compile_instancing

    struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

    Varyings Vert(Attributes input)
    {
        Varyings output = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_TRANSFER_INSTANCE_ID(input, output);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
        output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
        output.normalWS = TransformObjectToWorldNormal(input.normalOS);
        return output;
    }
    void Frag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC
        , out half4 outNormalWS : SV_Target0
    #ifdef _WRITE_RENDERING_LAYERS
        , out uint outRenderingLayers : SV_Target1
    #endif
    )
    {
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float3 normalWS = normalize(input.normalWS) * IS_FRONT_VFACE(facing, 1.0, -1.0);
        #if defined(_GBUFFER_NORMALS_OCT)
        float2 oct = saturate(PackNormalOctQuadEncode(normalWS) * 0.5 + 0.5);
        outNormalWS = half4(PackFloat2To888(oct), 0.0);
        #else
        outNormalWS = half4(normalWS, 0.0);
        #endif
        #ifdef _WRITE_RENDERING_LAYERS
        outRenderingLayers = EncodeMeshRenderingLayer();
        #endif
    }
    ENDHLSL
}
}
FallBack Off
}
