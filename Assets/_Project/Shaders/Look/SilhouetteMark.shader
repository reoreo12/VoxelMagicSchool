// 가려짐 B 1단계 (DESIGN_LOOKDEV 5-2): 플레이어의 "보이는" 픽셀에 스텐실 표시만 한다 (색·깊이는 안 씀).
// PlayerSilhouette가 플레이어 렌더러에 덧붙이고, 다음 SilhouetteDots가 표시 없는 곳에만 도트를 그려 자기 팔이 몸 뒤로 가는 경우는 실루엣이 안 생긴다.
Shader "VoxelMagic/Look/Silhouette Mark"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+498" }
        Pass
        {
            Name "SilhouetteMark"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite Off
            ZTest LEqual
            ColorMask 0
            Stencil
            {
                Ref 128
                WriteMask 128
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
