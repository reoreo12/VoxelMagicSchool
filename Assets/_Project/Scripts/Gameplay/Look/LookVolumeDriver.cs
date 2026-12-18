// 시간대 후처리를 전역 볼륨에 쓰는 담당 (모든 씬 종류): 색 보정(화이트 밸런스·채도·대비·노출, 굴·2D 복도는 약하게), 빛 번짐, 비네트, 톤매핑, 마법 효과 밑 깔기 전역 값.
// 볼륨 프로필은 실행 중 복제본을 바꾼다 (에셋이 바뀌지 않음). 초점 흐림은 같은 볼륨의 FocusDriver가 맡는다.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(Volume))]
    public sealed class LookVolumeDriver : MonoBehaviour
    {
        private LookRig _rig;
        private WhiteBalance _whiteBalance;
        private ColorAdjustments _colorAdjustments;
        private Bloom _bloom;
        private Vignette _vignette;
        private Tonemapping _tonemapping;
        private TonemappingMode _tonemappingMode;
        private static readonly int MagicCoverOffId = Shader.PropertyToID("_VMMagicCoverOff");

        private void Awake()
        {
            _rig = GetComponentInParent<LookRig>();
            var profile = GetComponent<Volume>().profile; // 실행 중 복제본
            _whiteBalance = Ensure<WhiteBalance>(profile);
            _colorAdjustments = Ensure<ColorAdjustments>(profile);
            _bloom = Ensure<Bloom>(profile);
            _vignette = Ensure<Vignette>(profile);
            _tonemapping = Ensure<Tonemapping>(profile);
            _tonemappingMode = _tonemapping.mode.overrideState ? _tonemapping.mode.value : TonemappingMode.Neutral;
        }

        private void OnEnable()
        {
            if (_rig != null) _rig.SkyUpdated += Apply;
        }

        private void OnDisable()
        {
            if (_rig != null) _rig.SkyUpdated -= Apply;
            Shader.SetGlobalFloat(MagicCoverOffId, 0f);
        }

        private void Apply()
        {
            var sky = _rig.Sky;
            float w = _rig.Settings.ColorGrading ? _rig.Config.GradingWeight(_rig.Kind) : 0f;
            _whiteBalance.temperature.Override(sky.Temperature * w);
            _whiteBalance.tint.Override(sky.Tint * w);
            _colorAdjustments.saturation.Override(sky.Saturation * w);
            _colorAdjustments.contrast.Override(sky.Contrast * w);
            _colorAdjustments.postExposure.Override(sky.PostExposure * w);

            var config = _rig.Config;
            var settings = _rig.Settings;
            _bloom.intensity.Override(settings.Bloom ? sky.BloomIntensity : 0f);
            _bloom.threshold.Override(config.BloomThreshold);
            _bloom.scatter.Override(config.BloomScatter);
            _vignette.intensity.Override(settings.Vignette ? config.VignetteIntensity : 0f);
            _vignette.smoothness.Override(config.VignetteSmoothness);
            _tonemapping.mode.Override(!settings.Tonemapping ? TonemappingMode.None
                : settings.TonemapAces ? TonemappingMode.ACES : _tonemappingMode);
            Shader.SetGlobalFloat(MagicCoverOffId, settings.MagicCover ? 0f : 1f);
        }

        private static T Ensure<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component)) component = profile.Add<T>();
            component.active = true;
            return component;
        }
    }
}
