// 조명 없는 빛 합성 (정점 색 × 알파): LineRenderer·파티클 빛에 쓴다. 마법진 바닥 선·솟는 복셀 빛·불꽃.
// _Cover 0이면 예전과 같은 순수 더하기, 올리면 알파만큼 배경을 덮고 더해 밝은 벽 앞에서도 색이 남는다. _Intensity로 HDR(빛 번짐)까지 올린다.
Shader "VoxelMagic/Additive Vertex Color"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Intensity ("Intensity (HDR)", Float) = 1
        _Cover ("Cover", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha // 프리멀티플라이: _Cover 0이면 SrcAlpha One과 같은 결과
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half _Intensity;
                half _Cover;
            CBUFFER_END
            half _VMMagicCoverOff; // 전역: 촬영 탭에서 밑 깔기를 끄면 1 (비교용, 기본 0)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                // 더할 빛 = 색 × 알파 × 세기, 덮는 양 = 알파 × _Cover
                return half4(c.rgb * c.a * _Intensity, c.a * _Cover * (1 - _VMMagicCoverOff));
            }
            ENDHLSL
        }
    }
}
