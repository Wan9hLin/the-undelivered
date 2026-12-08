#ifndef IMPOSSIBLE_SEASHORE_TREE_WIND_INCLUDED
#define IMPOSSIBLE_SEASHORE_TREE_WIND_INCLUDED

// This function matches the URP SpeedTree 8 subgraph's vertex interface.
// SM_Tree.FBX has its root at local Y=0 and its crown reaches local Y=7 m.
void SeashoreTreeWind_float(
    float3 positionOS, float3 normalOS,
    float4 uv0, float4 uv1, float4 uv2, float4 uv3,
    int windQuality, bool billboard, bool previousFrame, out float3 resultOS)
{
    resultOS = positionOS;
    if (windQuality == 0 || billboard)
        return;

    float height = saturate((positionOS.y - 0.55) / (7.0 - 0.55));
    float bendWeight = height * height;
    float time = previousFrame ? _LastTimeParameters.x : _TimeParameters.x;
    float3 originWS = GetAbsolutePositionWS(TransformObjectToWorld(float3(0, 0, 0)));
    float phase = dot(originWS.xz, float2(0.19, 0.13));

    float sway = 0.09 + 0.13 * sin(1.6 * time + phase);
    float flutter = 0.025 * sin(4.3 * time + phase + dot(positionOS.xz, float2(0.85, 0.70)));
    float3 windOS = TransformWorldToObjectDir(float3(0.91, 0.0, 0.42));

    resultOS += windOS * (bendWeight * (sway + flutter));
}

#endif
