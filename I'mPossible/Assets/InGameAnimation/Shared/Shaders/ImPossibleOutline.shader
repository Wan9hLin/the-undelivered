// The new characters' outline (docs/18 decision 5, 2026-11-06): the user's previous "FelixOld/Outline" and
// "Felix/Outline" (Unity_PREVIOUS_REFERENCE packages) in one shader. Same method: an inverted hull drawn on a copy of
// the body mesh (CharacterOutlineBuilder) whose vertex colour holds the rest position in the character's 1 m source
// frame (r = x + 0.5, g = height, b = depth + 0.5, depth > 0 in front) and, in alpha, the outline width factor (0 = no
// outline: the face, neck and collar). Around the mouth and the eyes no outline is drawn (ellipses in that frame).
// What the two previous copies hard-coded is a material property here; the defaults are Emilia's (FelixOld) values:
//   Emilia: mouth (0, 0.789) r (0.038, 0.025), eyes |x| 0.033 at 0.838 r (0.035, 0.030), front only 0.
//   Noa (Felix/Outline): mouth (0.03125, 0.522) r (0.035, 0.012), eyes |x| 0.030 at 0.565 r (0.045, 0.035), front only 1;
//   its x 0.03125 was the face's offset in the off-centre source; our Noa is centred (10_new_setup.py), so mouth x 0.
// _OutlineWidth is in world metres, so a character scaled to real size needs it scaled the same way.
Shader "ImPossible/Outline" {
Properties {
_OutlineColor("Outline Color",Color)=(0.055,0.023,0.016,1) _OutlineWidth("Width (meters)",Range(0,0.006))=0.00035
_MouthCentre("Mouth centre (x, height)",Vector)=(0,0.789,0,0) _MouthRadius("Mouth radius (x, height)",Vector)=(0.038,0.025,0,0)
_EyeCentre("Eye centre (|x|, height)",Vector)=(0.033,0.838,0,0) _EyeRadius("Eye radius (x, height)",Vector)=(0.035,0.030,0,0)
[Toggle] _FrontOnly("Clear mouth and eyes on the front only",Float)=0
}
SubShader {Tags {"RenderType"="Opaque" "Queue"="Geometry-1"} Cull Front ZWrite On
Pass {CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float _FaceOff;float _OutlineWidth;float4 _OutlineColor;float4 _MouthCentre,_MouthRadius,_EyeCentre,_EyeRadius;float _FrontOnly;
struct appdata {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;};
struct v2f {float4 pos:SV_POSITION;float mask:TEXCOORD0;float3 rest:TEXCOORD1;};
v2f vert(appdata v){v2f o;float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;world+=normalize(UnityObjectToWorldNormal(v.normal))*_OutlineWidth*v.color.a;o.pos=mul(UNITY_MATRIX_VP,float4(world,1));o.mask=v.color.a;o.rest=float3(v.color.r-.5,v.color.g,v.color.b-.5);return o;}
float4 frag(v2f i):SV_Target{clip(i.mask-.01);if(_FrontOnly<.5||i.rest.z>0){
 clip(length((i.rest.xy-_MouthCentre.xy)/_MouthRadius.xy)-1);
 clip(length((float2(abs(i.rest.x),i.rest.y)-_EyeCentre.xy)/_EyeRadius.xy)-1);}
 return _OutlineColor;}
ENDCG}
} FallBack Off
}
