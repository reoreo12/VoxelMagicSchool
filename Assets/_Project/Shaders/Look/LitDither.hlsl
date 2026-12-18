// LitDither 셰이더의 도트 구멍 (DESIGN_LOOKDEV 5-1)과 풀 흔들림(5-5): 화면 픽셀을 둥근 점 격자로 나누고, 가림 정도만큼 점 가운데부터 구멍을 낸다.
// _VMDither는 렌더러별 값(OcclusionWatcher가 MaterialPropertyBlock으로, 0 = 그대로 ~ 1 = 다 비움), 격자 크기·회전은 전역 값.
#ifndef VM_LIT_DITHER_INCLUDED
#define VM_LIT_DITHER_INCLUDED

float _VMDither;      // 머티리얼 속성이 아니다: 평소 0, 가리는 동안만 렌더러별로 넣는다
float4 _VMDitherGrid; // x = 칸 크기(px), y = cos(회전), z = sin(회전)

// 화면 픽셀이 둥근 점 격자의 점 가운데에서 얼마나 먼지: 가운데 0 ~ 칸 모서리 1.414 (가려짐 A·B 공용)
float VMDotDistance(float4 positionCS)
{
    float cell = max(_VMDitherGrid.x, 1.0);
    float2 cs = any(_VMDitherGrid.yz != 0.0) ? _VMDitherGrid.yz : float2(1.0, 0.0);
    float2 p = positionCS.xy;
    p = float2(p.x * cs.x - p.y * cs.y, p.x * cs.y + p.y * cs.x);
    float2 f = frac(p / cell) - 0.5;
    return length(f) * 2.0;
}

// 풀 흔들림 (DESIGN_LOOKDEV 5-5): 물체 원점 기준 높이에 비례해 정점을 바람 방향으로 밀되, 이동량을 칸 크기로 반올림해 톡톡 움직인다.
// 키워드 _GRASS_SWAY가 켜진 머티리얼(GrassSway가 풀·화초에만 끼움)에서만, 값은 전역(GrassSway가 넣음, 시간도 C#에서 끊어 넣음).
float4 _VMGrassSway;  // x 흔들림(m, 0이면 끔), y 칸 크기(m), z 끊은 시간 위상, w 바람 물결 길이(m)
float4 _VMGrassSway2; // x 이 높이(m)에서 흔들림 최대

float3 VMSwayOS(float3 positionOS)
{
#if defined(_GRASS_SWAY)
    if (_VMGrassSway.x <= 0.0) return positionOS;
    float3 ws = TransformObjectToWorld(positionOS);
    float3 origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    float h = saturate((ws.y - origin.y) / max(_VMGrassSway2.x, 0.01));
    float phase = dot(origin.xz, float2(1.0, 0.7)) / max(_VMGrassSway.w, 0.1) * 6.2832 + _VMGrassSway.z;
    float2 offset = float2(sin(phase), sin(phase * 0.7 + 1.3) * 0.5) * (_VMGrassSway.x * h);
    float stepSize = max(_VMGrassSway.y, 0.001);
    ws.xz += round(offset / stepSize) * stepSize;
    return TransformWorldToObject(ws);
#else
    return positionOS;
#endif
}

void VMDitherClip(float4 positionCS)
{
    if (_VMDither <= 0.0) return;
    // 가림 1이면 모서리까지 모두 비움
    clip(VMDotDistance(positionCS) - _VMDither * 1.4143);
}
#endif

#if defined(VM_DITHER_FORWARD)
void LitPassFragmentDither(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out float4 outRenderingLayers : SV_Target1
#endif
)
{
    VMDitherClip(input.positionCS);
    LitPassFragment(input, outColor
#ifdef _WRITE_RENDERING_LAYERS
        , outRenderingLayers
#endif
    );
}
#endif

#if defined(VM_DITHER_DEPTH)
half DepthOnlyFragmentDither(Varyings input) : SV_TARGET
{
    VMDitherClip(input.positionCS);
    return DepthOnlyFragment(input);
}
#endif

#if defined(VM_DITHER_DEPTHNORMALS)
void DepthNormalsFragmentDither(
    Varyings input
    , out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out float4 outRenderingLayers : SV_Target1
#endif
)
{
    VMDitherClip(input.positionCS);
    DepthNormalsFragment(input, outNormalWS
#ifdef _WRITE_RENDERING_LAYERS
        , outRenderingLayers
#endif
    );
}
#endif

// 패스별 정점 감싸기: 풀 흔들림을 넣고 원래 URP 정점 함수를 부른다 (모든 패스가 같은 위치여야 깊이·그림자가 맞음)
#if defined(VM_DITHER_FORWARD)
Varyings LitPassVertexSway(Attributes input)
{
    input.positionOS.xyz = VMSwayOS(input.positionOS.xyz);
    return LitPassVertex(input);
}
#endif

#if defined(VM_DITHER_SHADOW)
Varyings ShadowPassVertexSway(Attributes input)
{
    input.positionOS.xyz = VMSwayOS(input.positionOS.xyz);
    return ShadowPassVertex(input);
}
#endif

#if defined(VM_DITHER_DEPTH)
Varyings DepthOnlyVertexSway(Attributes input)
{
    input.position.xyz = VMSwayOS(input.position.xyz);
    return DepthOnlyVertex(input);
}
#endif

#if defined(VM_DITHER_DEPTHNORMALS)
Varyings DepthNormalsVertexSway(Attributes input)
{
    input.positionOS.xyz = VMSwayOS(input.positionOS.xyz);
    return DepthNormalsVertex(input);
}
#endif
