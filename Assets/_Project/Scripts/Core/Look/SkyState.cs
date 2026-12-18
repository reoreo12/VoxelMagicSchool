// 어느 한 시각의 하늘·빛·공기·색 보정 값 묶음. 시간대 공급자(ISkySource)가 만들고, Gameplay의 SkyDriver가 빛·RenderSettings·Volume에 쓴다.
using UnityEngine;

namespace VoxelMagic.Core
{
    public struct SkyState
    {
        /// <summary>방향광(해 또는 달)의 높이각·방위각(도).</summary>
        public float LightPitch;
        public float LightYaw;
        public Color LightColor;
        public float LightIntensity;
        public float ShadowStrength;
        /// <summary>달빛으로 넘어갔는지 (표시용).</summary>
        public bool IsMoon;

        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        public float ReflectionIntensity;

        public Color FogColor;
        public float FogDensity;

        public float Temperature;
        public float Tint;
        public float Saturation;
        public float Contrast;
        public float PostExposure;

        /// <summary>높이 안개 진하기 배율 0~1 (색은 FogColor).</summary>
        public float HeightFogAmount;

        /// <summary>빛 번짐 세기 (URP Bloom intensity).</summary>
        public float BloomIntensity;

        /// <summary>밤의 작은 광원 세기 0~1 (7단계에서 씀).</summary>
        public float NightLights;
    }

    /// <summary>시각(하루 0시부터의 분) → SkyState. 실제 해·중간·고정 방식을 갈아 끼우는 자리.</summary>
    public interface ISkySource
    {
        SkyState Evaluate(float minute);
    }
}
