// LitDither 셰이더의 도트 구멍 (DESIGN_LOOKDEV 5-1): 화면 픽셀을 둥근 점 격자로 나누고, 가림 정도만큼 점 가운데부터 구멍을 낸다.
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
