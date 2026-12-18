// 시간대 색 보정을 전역 후처리 볼륨에 쓰는 담당 (모든 씬 종류): 화이트 밸런스·채도·대비·노출. 굴·2D 복도는 LookConfig의 세기만큼 약하게.
// 볼륨 프로필은 실행 중 복제본을 바꾼다 (에셋이 바뀌지 않음). 빛 번짐·초점 흐림 등은 다음 단계에서 여기에 붙는다.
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

        private void Awake()
        {
            _rig = GetComponentInParent<LookRig>();
            var profile = GetComponent<Volume>().profile; // 실행 중 복제본
            _whiteBalance = Ensure<WhiteBalance>(profile);
            _colorAdjustments = Ensure<ColorAdjustments>(profile);
        }

        private void OnEnable()
        {
            if (_rig != null) _rig.SkyUpdated += Apply;
        }

        private void OnDisable()
        {
            if (_rig != null) _rig.SkyUpdated -= Apply;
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
        }

        private static T Ensure<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component)) component = profile.Add<T>();
            component.active = true;
            return component;
        }
    }
}
