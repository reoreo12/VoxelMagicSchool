// 높이 안개 (DESIGN_LOOKDEV 4-4): 깊이 텍스처로 화면 픽셀의 월드 위치를 구해, 정한 높이보다 낮고 카메라에서 먼 곳일수록 안개색을 덮는다.
// URP Full Screen Pass 렌더 기능(PC_Renderer "HeightFog", 투명 물체 전)이 그린다. 값은 SkyDriver가 전역 셰이더 값으로 넣는다.
Shader "VoxelMagic/Look/Height Fog"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "HeightFog"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // x = 안개 윗면 높이(월드 y), y = 윗면에서 진해지기까지의 두께, z = 거리 밀도, w = 최대 불투명도
            float4 _VMHeightFog;
            half4 _VMHeightFogColor;

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float depth = SampleSceneDepth(uv);
            #if UNITY_REVERSED_Z
                if (depth <= 0.000001) return 0; // 배경(하늘)은 이미 안개색
            #else
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                if (depth >= 0.999999) return 0;
            #endif
                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float height = saturate((_VMHeightFog.x - world.y) / max(_VMHeightFog.y, 0.001));
                float distanceFog = 1.0 - exp(-_VMHeightFog.z * distance(world, _WorldSpaceCameraPos));
                return half4(_VMHeightFogColor.rgb, saturate(height * distanceFog) * _VMHeightFog.w);
            }
            ENDHLSL
        }
    }
}
