// 밤 광원 하나 (DESIGN_LOOKDEV 6장): 하늘 값의 "밤 광원 세기"(0~1)에 맞춰 반딧불 입자 수·빛 세기를 차오르게 한다. 낮에는 꺼진다.
// 반딧불은 HDR 발광 입자라 빛 번짐·보케 빛망울이 생긴다. 등불(점광원)이 생기면 같은 컴포넌트에 Light를 붙이면 된다.
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    public sealed class NightLight : MonoBehaviour
    {
        [SerializeField, Tooltip("세기 1일 때 1초에 나오는 입자 수")] private float _maxRate = 6f;
        [SerializeField, Tooltip("세기 1일 때 빛 세기 (Light가 있을 때만)")] private float _maxLightIntensity = 1f;

        private ParticleSystem _particles;
        private Light _light;
        private LookRig _rig;

        private void Awake()
        {
            _particles = GetComponent<ParticleSystem>();
            _light = GetComponent<Light>();
        }

        private void Update()
        {
            if (_rig == null) _rig = FindFirstObjectByType<LookRig>();
            float amount = _rig != null && _rig.HasSky && _rig.Settings.NightLights ? _rig.Sky.NightLights : 0f;
            if (_particles != null)
            {
                var emission = _particles.emission;
                emission.rateOverTime = _maxRate * amount;
                if (!VoxelMagic.Core.LookSettings.Shared.NightLights && _particles.particleCount > 0) _particles.Clear();
            }
            if (_light != null)
            {
                _light.intensity = _maxLightIntensity * amount;
                _light.enabled = amount > 0f;
            }
        }
    }
}
