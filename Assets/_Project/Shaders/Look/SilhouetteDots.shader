// 가려짐 B 2단계 (DESIGN_LOOKDEV 5-2): 플레이어 중 다른 물체 뒤에 가려진 픽셀(깊이 "더 멂" + 보이는 표시 없음)에만 둥근 도트 실루엣을 그린다.
// 도트 격자는 가려짐 A와 같은 전역 값(_VMDitherGrid), 색·크기는 PlayerSilhouette가 전역 값으로 넣는다.
Shader "VoxelMagic/Look/Silhouette Dots"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+499" }
        Pass
        {
            Name "SilhouetteDots"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite Off
            ZTest Greater
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil
            {
                Ref 128
                ReadMask 128
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LitDither.hlsl"

            half4 _VMSilhouetteColor; // 알파 = 진하기
            float _VMSilhouetteDotSize; // 칸 대비 도트 지름 (1.414면 꽉 채움)

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                clip(_VMSilhouetteDotSize - VMDotDistance(positionCS));
                return _VMSilhouetteColor;
            }
            ENDHLSL
        }
    }
}
