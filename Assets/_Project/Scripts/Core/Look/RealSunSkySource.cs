// 실제 해 방식 시간대 공급자: 게임 시각에 맞춰 곡선을 그대로 읽는다. 해·달 각도만 SkyProfile.SunStepMinutes마다 끊어 그림자 떨림을 막는다.
using System;
using UnityEngine;

namespace VoxelMagic.Core
{
    public sealed class RealSunSkySource : ISkySource
    {
        private readonly SkyProfile _profile;

        public RealSunSkySource(SkyProfile profile) =>
            _profile = profile ? profile : throw new ArgumentNullException(nameof(profile));

        public SkyState Evaluate(float minute)
        {
            var p = _profile;
            float t = p.Normalize(minute);
            float step = p.SunStepMinutes;
            float angleT = p.Normalize(step > 0f ? Mathf.Floor(minute / step) * step : minute);
            bool moon = minute >= p.MoonSwitchMinute;

            return new SkyState
            {
                IsMoon = moon,
                LightPitch = moon ? p.MoonPitch.Evaluate(angleT) : p.SunPitch.Evaluate(angleT),
                LightYaw = moon ? p.MoonYaw.Evaluate(angleT) : p.SunYaw.Evaluate(angleT),
                LightColor = moon ? p.MoonColor.Evaluate(t) : p.SunColor.Evaluate(t),
                LightIntensity = Mathf.Max(0f, moon ? p.MoonIntensity.Evaluate(t) : p.SunIntensity.Evaluate(t)),
                ShadowStrength = Mathf.Clamp01(p.ShadowStrength.Evaluate(t)),
                AmbientSky = p.AmbientSky.Evaluate(t),
                AmbientEquator = p.AmbientEquator.Evaluate(t),
                AmbientGround = p.AmbientGround.Evaluate(t),
                ReflectionIntensity = Mathf.Max(0f, p.ReflectionIntensity.Evaluate(t)),
                FogColor = p.FogColor.Evaluate(t),
                FogDensity = Mathf.Max(0f, p.FogDensity.Evaluate(t)),
                HeightFogAmount = Mathf.Clamp01(p.HeightFogAmount.Evaluate(t)),
                Temperature = p.Temperature.Evaluate(t),
                Tint = p.Tint.Evaluate(t),
                Saturation = p.Saturation.Evaluate(t),
                Contrast = p.Contrast.Evaluate(t),
                PostExposure = p.PostExposure.Evaluate(t),
                BloomIntensity = Mathf.Max(0f, p.BloomIntensity.Evaluate(t)),
                NightLights = Mathf.Clamp01(p.NightLights.Evaluate(t)),
            };
        }
    }
}
