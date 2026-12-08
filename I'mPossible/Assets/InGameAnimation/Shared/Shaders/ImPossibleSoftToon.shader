// The new characters' toon shader (docs/18 decision 5, 2026-11-06): the user's previous "FelixOld/Soft Toon"
// (Unity_PREVIOUS_REFERENCE/Old_v060_PREVIOUS.unitypackage) unchanged but for its name. It is the superset of the two
// previous copies ("Felix/Soft Toon" for Noa only lacks the _Cull property). A fixed soft key light, a texture, the
// Face Off texture blend driven by CharacterFacial52 (_FaceOff), emission.
Shader "ImPossible/Soft Toon" {
Properties {
[Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2
_FaceOffTex("Face Off Skin",2D)="white"{} _FaceOffEnabled("Use Face Off Skin",Float)=0
_MainTex("Color Texture",2D)="white"{} _Color("Tint",Color)=(1,1,1,1)
_ShadeStrength("Soft Toon Shade",Range(0,1))=0.12
_Environment("Environment Brightness",Range(0,1))=1
_EmissionColor("Emission",Color)=(0,0,0,1)
_EmissionStrength("Emission Strength",Range(0,4))=0
}
SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry"} Cull [_Cull]
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;};
sampler2D _FaceOffTex;float _FaceOff,_FaceOffEnabled;sampler2D _MainTex;float4 _MainTex_ST,_Color,_EmissionColor;float _ShadeStrength,_Environment,_EmissionStrength;
v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);o.normal=UnityObjectToWorldNormal(v.normal);return o;}
float4 frag(v2f i):SV_Target {float3 c=lerp(tex2D(_MainTex,i.uv).rgb,tex2D(_FaceOffTex,i.uv).rgb,saturate(_FaceOff)*_FaceOffEnabled)*_Color.rgb;float nd=dot(normalize(i.normal),normalize(float3(-0.3,0.65,-0.7)));float ramp=smoothstep(-0.3,0.3,nd);float shade=lerp(lerp(1-_ShadeStrength,1,ramp),1,saturate(_FaceOff)*_FaceOffEnabled);return float4(c*shade*_Environment+_EmissionColor.rgb*_EmissionStrength,1);}
ENDCG }
} FallBack Off
}
