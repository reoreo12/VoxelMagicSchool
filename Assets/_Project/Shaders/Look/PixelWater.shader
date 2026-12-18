// 연못 물 (DESIGN_LOOKDEV 5-4): 수면에 고정된 칸마다 낮은 해상도 반사 화면을 한 점씩 읽어 큰 픽셀이 보이는 반사를 만든다.
// 윤슬(칸 단위 반짝임)·찌 물결 고리(PondRipples)도 같은 칸 격자로 그린다. 물결은 칸 줄을 띠로 묶어 통째로 밀고 시간도 끊어서 톡톡 움직이고, 가장자리(바닥과 가까운 곳)만 살짝 밝힌다. 반사 텍스처는 PondReflection이 넣는다.
Shader "VoxelMagic/PixelWater"
{
    Properties
    {
        [MainTexture] _BaseMap("물 색 (팔레트)", 2D) = "white" {}
        [MainColor] _BaseColor("색 · 알파(비침)", Color) = (1, 1, 1, 0.35)
        _ReflectionStrength("반사 세기", Range(0, 1)) = 0.45
        _ReflectionAlpha("반사가 있을 때 덜 비침", Range(0, 1)) = 0.25
        _ReflectionTint("반사에 물 색 입히기", Range(0, 1)) = 0.6
        _SpeckleClean("외톨이 반사 점 지우기 (0 끔, 낮을수록 많이 지움)", Range(0, 1)) = 0.12
        _PixelCell("반사 픽셀 크기(m, 수면에 고정)", Float) = 0.1
        _WaveRows("물결 띠 두께(칸 줄 수)", Float) = 3
        _WaveTexels("물결 흔들림 (1 미만이면 일부 띠만 1칸 밀림)", Float) = 0.6
        _WaveFrequency("물결 띠마다 어긋남", Float) = 0.5
        _WaveFps("물결 1초 바뀜 수", Float) = 2
        _EdgeWidth("가장자리 폭(m, 깊이 차)", Float) = 0.12
        _EdgeBrightness("가장자리 밝기", Range(0, 1)) = 0.2
        [Toggle] _FlipReflectionY("반사 위아래 뒤집기", Float) = 0
        _GlintDensity("윤슬 밀도 (가로 두 칸 짝 중 반짝이는 비율)", Range(0, 0.2)) = 0.007
        _GlintBrightness("윤슬 밝기 (HDR, 해·달빛 곱, 1 넘으면 빛 번짐)", Float) = 4
        _GlintFps("윤슬 1초에 나타났다 사라지는 횟수", Float) = 0.8
        _GlintLongChance("윤슬 중 가로 두 칸짜리 비율", Range(0, 1)) = 0.45
        _RippleGlint("찌 물결 안쪽 윤슬 늘림 배수", Float) = 25
        _GlintHalo("윤슬 옆 칸 십자 빛 (도트식 빛 번짐)", Range(0, 1)) = 0.12
        _GlintSunFocus("윤슬이 해 쪽에 몰리는 정도", Range(0, 1)) = 0.85
        _RippleBrightness("찌 물결 밝기", Range(0, 2)) = 1
        _RippleWidth("찌 물결 고리 굵기(m)", Float) = 0.1
        // [미정] 물고기 그림자 자리 (DESIGN_LOOKDEV 5-4): 정해지면 이 텍스처를 읽는다
        [NoScaleOffset] _FishShadowTex("물고기 그림자 (미정, 안 씀)", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "PixelWater"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            // 칸마다 반사를 부드럽게(겹선형) 읽는다: 점으로 읽으면 카메라가 움직일 때 경계 칸이 두 색 사이를 매 프레임 오가며 지직거림
            TEXTURE2D(_VMReflectionTex); SAMPLER(sampler_linear_clamp);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _ReflectionStrength;
                half _ReflectionAlpha;
                half _ReflectionTint;
                half _SpeckleClean;
                float _PixelCell;
                float _WaveRows;
                float _WaveTexels;
                float _WaveFrequency;
                float _WaveFps;
                float _EdgeWidth;
                half _EdgeBrightness;
                float _FlipReflectionY;
                half _GlintDensity;
                half _GlintBrightness;
                float _GlintFps;
                half _GlintLongChance;
                half _RippleGlint;
                half _GlintHalo;
                half _GlintSunFocus;
                half _RippleBrightness;
                float _RippleWidth;
            CBUFFER_END
            // PondReflection이 넣는 전역 값 (머티리얼 값이 아님)
            float4 _VMReflectionTexel; // xy 반사 화면 크기, z 켜짐(0/1)
            // 찌 물결 고리 (PondRipples가 넣음): xy 중심 xz, z 나이(초, 음수면 없음), w 최대 반지름 / 둘째: x 세기, y 수명(초), z 굵기 배율
            #define VM_MAX_RIPPLES 8
            float4 _VMRipples[VM_MAX_RIPPLES];
            float4 _VMRipples2[VM_MAX_RIPPLES];

            float VMHash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            // 윤슬 한 칸의 밝기(0~1): 가로 두 칸 짝마다 한 번(1/_GlintFps초)씩 난수로 켜지고, 그동안 sin 모양으로 밝아졌다 어두워짐.
            half VMGlint(float2 glintCell, float density)
            {
                float2 pairCell = float2(floor(glintCell.x * 0.5), glintCell.y);
                float glintTime = _Time.y * _GlintFps + VMHash(float3(pairCell, 7.0)) * 4.0;
                float glintStep = floor(glintTime);
                if (VMHash(float3(pairCell, glintStep)) >= density) return 0.0;
                bool isLong = VMHash(float3(pairCell, glintStep + 0.5)) < _GlintLongChance;
                float side = VMHash(float3(pairCell, glintStep + 0.25)) < 0.5 ? 0.0 : 1.0;
                if (!isLong && glintCell.x - pairCell.x * 2.0 != side) return 0.0;
                return sin(frac(glintTime) * 3.14159265);
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // 클립 좌표 → 화면 텍스처 uv (장면 깊이·반사 화면과 같은 규칙)
            float2 ScreenUVOf(float4 positionCS)
            {
                float4 sp = ComputeScreenPos(positionCS);
                return sp.xy / sp.w;
            }

            // 칸 격자는 연못 물체의 가로축·원점에 맞춘다 (복셀 블록과 같은 방향)
            float2 GridAxis() { return normalize(float2(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m20)); }
            float2 GridOrigin() { return float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23); }
            float2 ToGrid(float2 xz) { float2 a = GridAxis(); float2 d = xz - GridOrigin(); return float2(dot(d, a), dot(d, float2(-a.y, a.x))); }
            float3 CellCenterWS(float2 cell, float cellSize, float waterY)
            {
                float2 a = GridAxis();
                float2 g = (cell + 0.5) * cellSize;
                float2 xz = GridOrigin() + a * g.x + float2(-a.y, a.x) * g.y;
                return float3(xz.x, waterY, xz.y);
            }

            // 수면 칸 하나의 반사 색: 칸 가운데를 화면에 투영해 반사 화면에서 한 점을 읽는다
            half3 SampleReflection(float2 cell, float cellSize, float waterY)
            {
                float3 p = CellCenterWS(cell, cellSize, waterY);
                float2 uv = ScreenUVOf(TransformWorldToHClip(p));
                if (_FlipReflectionY > 0.5) uv.y = 1.0 - uv.y;
                return SAMPLE_TEXTURE2D_LOD(_VMReflectionTex, sampler_linear_clamp, uv, 0).rgb;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 baseCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;

                // 본래 물 색에 해·주변광 (밤에 물이 떠 보이지 않게)
                float3 n = normalize(i.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = sun.color * saturate(dot(n, sun.direction)) * sun.shadowAttenuation + SampleSH(n);
                half3 col = baseCol.rgb * light;
                half alpha = baseCol.a;

                // 반사 픽셀 격자를 화면이 아니라 수면(월드 xz)에 고정: 칸 가운데 점을 화면에 투영해 반사를 읽는다.
                // 카메라가 움직여도 칸 경계는 수면에 붙어 있어 외곽이 미끄러지며 자글거리지 않는다.
                float cellSize = max(_PixelCell, 0.01);
                float2 cell = floor(ToGrid(i.positionWS.xz) / cellSize);
                float waterY = i.positionWS.y;
                if (_VMReflectionTexel.z > 0.5)
                {
                    // 물결: 칸 몇 줄(z)씩 띠로 묶어 띠마다 x로 통째 밀기, 시간도 끊어서 (옛 도트 게임 물 반사처럼)
                    float band = floor(cell.y / max(_WaveRows, 1.0));
                    float t = floor(_Time.y * _WaveFps);
                    float2 sampleCell = cell + float2(round(sin(band * _WaveFrequency + t * 0.8) * _WaveTexels), 0.0);
                    half3 refl = SampleReflection(sampleCell, cellSize, waterY);
                    if (_SpeckleClean > 0.0)
                    {
                        // 이웃 칸과 혼자 다른 점(나뭇잎 틈 하늘 등)은 이웃 평균으로 메움
                        half3 n0 = SampleReflection(sampleCell + float2(1, 0), cellSize, waterY);
                        half3 n1 = SampleReflection(sampleCell - float2(1, 0), cellSize, waterY);
                        half3 n2 = SampleReflection(sampleCell + float2(0, 1), cellSize, waterY);
                        half3 n3 = SampleReflection(sampleCell - float2(0, 1), cellSize, waterY);
                        half3 avg = (n0 + n1 + n2 + n3) * 0.25;
                        half spread = max(max(distance(n0, avg), distance(n1, avg)), max(distance(n2, avg), distance(n3, avg)));
                        if (distance(refl, avg) > _SpeckleClean && spread < distance(refl, avg) * 0.5) refl = avg;
                    }
                    refl *= lerp(1.0, baseCol.rgb * 1.6, _ReflectionTint);
                    col = lerp(col, refl, _ReflectionStrength);
                    alpha = lerp(alpha, 1.0, _ReflectionAlpha * _ReflectionStrength);
                }

                float3 centerWS = CellCenterWS(cell, cellSize, waterY);
                if (_VMReflectionTexel.z > 0.5)
                {
                    // 찌 물결: 칸 가운데에서 고리까지 거리로 각진 고리, 퍼지며 빨리 옅어짐. 고리 안쪽은 흔들린 물(윤슬이 잦아짐).
                    half ripple = 0.0;
                    half disturb = 0.0;
                    [unroll] for (int r = 0; r < VM_MAX_RIPPLES; r++)
                    {
                        float age = _VMRipples[r].z;
                        float life = max(_VMRipples2[r].y, 0.01);
                        if (age < 0.0 || age >= life) continue;
                        float p = age / life;
                        float fade = (1.0 - p) * (1.0 - p);
                        float radius = _VMRipples[r].w * (1.0 - (1.0 - p) * (1.0 - p));
                        float d = distance(centerWS.xz, _VMRipples[r].xy);
                        float halfWidth = 0.5 * _RippleWidth * max(_VMRipples2[r].z, 0.1);
                        if (abs(d - radius) < halfWidth) ripple = max(ripple, _VMRipples2[r].x * fade);
                        if (d < radius + halfWidth) disturb = max(disturb, _VMRipples2[r].x * fade);
                    }

                    // 윤슬: 가로 두 칸을 한 짝으로 묶어 한 번(1/_GlintFps초)마다 난수를 뽑음. 짝마다 한 칸짜리 또는 두 칸짜리(긴 것).
                    // 반사 물결 띠와 같이 밀려 움직이고, 한 번 동안 sin 모양으로 서서히 밝아졌다 어두워짐 (뚝 끊기지 않게).
                    // 시선 반사가 해를 향하는 곳, 찌 물결이 지나간 곳에 잦다. HDR이라 화면 빛 번짐도 걸린다.
                    float3 viewDir = normalize(centerWS - GetCameraPositionWS());
                    float sunward = saturate(dot(reflect(viewDir, float3(0, 1, 0)), sun.direction));
                    float focus = lerp(1.0, pow(sunward, 6.0) * 4.0, _GlintSunFocus);
                    float glintBand = floor(cell.y / max(_WaveRows, 1.0));
                    float waveT = floor(_Time.y * _WaveFps);
                    float2 glintCell = cell + float2(round(sin(glintBand * _WaveFrequency + waveT * 0.8) * _WaveTexels), 0.0);
                    float density = _GlintDensity * focus * (1.0 + disturb * _RippleGlint);
                    half glint = VMGlint(glintCell, density);
                    // 작은 점은 화면 빛 번짐이 약하게 걸려서, 바로 옆 4칸에 십자로 은은한 빛을 더한다 (도트식 빛 번짐)
                    half halo = max(max(VMGlint(glintCell + float2(1, 0), density), VMGlint(glintCell - float2(1, 0), density)),
                                    max(VMGlint(glintCell + float2(0, 1), density), VMGlint(glintCell - float2(0, 1), density)));
                    half shine = max(glint, halo * _GlintHalo);
                    col += sun.color * _GlintBrightness * shine;
                    alpha = lerp(alpha, 1.0, shine);

                    col += ripple * _RippleBrightness * light;
                    alpha = max(alpha, ripple * _RippleBrightness);
                }

                // 가장자리: 칸 가운데에서 수면과 바로 밑 바닥 깊이 차가 작은 곳 (같은 칸 격자)
                float4 centerCS = TransformWorldToHClip(centerWS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(ScreenUVOf(centerCS)), _ZBufferParams);
                float edge = 1.0 - saturate((sceneEye - centerCS.w) / max(_EdgeWidth, 0.001));
                col += edge * _EdgeBrightness * light;
                alpha = max(alpha, edge * _EdgeBrightness);

                col = MixFog(col, i.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
