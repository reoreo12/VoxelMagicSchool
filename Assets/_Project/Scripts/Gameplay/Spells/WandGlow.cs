// 지팡이 끝 빛 (지팡이 장착물 프리팹의 끝에 붙음): 점광원 + 카메라를 보는 빛 그림. 유지 중엔 은은하게 깜빡이고, Flash()면 밝게 번쩍였다 사라진다.
// 값은 SpellPresentationConfig. 켜고 끄는 시점은 SpellCastPresenter가 정한다.
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class WandGlow : MonoBehaviour
    {
        [SerializeField] private Light _light;
        [SerializeField] private SpriteRenderer _halo;

        private SpellPresentationConfig _config;
        private bool _holding;
        private float _hold;   // 0~1, 유지 빛이 차오른 정도
        private float _flash;  // 남은 번쩍임 (0~1)
        private Camera _camera;

        public void Configure(SpellPresentationConfig config) => _config = config;

        public void SetHolding(bool holding) => _holding = holding;

        public void Flash()
        {
            _holding = false;
            _flash = 1f;
        }

        private void OnEnable() => Apply(0f, 0f, 0f);

        private void OnDisable()
        {
            _holding = false;
            _hold = 0f;
            _flash = 0f;
        }

        private void LateUpdate()
        {
            if (_config == null) { Apply(0f, 0f, 0f); return; }
            float dt = Time.deltaTime;
            float fade = _config.FadeInSeconds > 0f ? dt / _config.FadeInSeconds : 1f;
            _hold = Mathf.Clamp01(_hold + (_holding ? fade : -fade));
            if (_flash > 0f) _flash = Mathf.Max(0f, _flash - dt / _config.FlashSeconds);

            float pulse = 1f + _config.PulseAmount * Mathf.Sin(Time.time * _config.PulseSpeed * Mathf.PI * 2f);
            float intensity = _hold * _config.HoldIntensity * pulse + _flash * _config.FlashIntensity;
            float range = Mathf.Max(_hold * _config.HoldRange, _flash * _config.FlashRange);
            float size = Mathf.Max(_hold * _config.HaloHoldSize * pulse, _flash * _config.HaloFlashSize);
            Apply(intensity, range, size);
        }

        private void Apply(float intensity, float range, float size)
        {
            bool on = intensity > 0.001f;
            if (_light != null)
            {
                _light.enabled = on;
                if (on)
                {
                    _light.color = _config.GlowColor;
                    _light.intensity = intensity;
                    _light.range = range;
                }
            }
            if (_halo != null)
            {
                _halo.enabled = on && size > 0.001f;
                if (!_halo.enabled) return;
                if (_camera == null) _camera = Camera.main;
                if (_camera != null) _halo.transform.rotation = _camera.transform.rotation; // 늘 카메라를 본다
                float spriteSize = _halo.sprite != null ? Mathf.Max(0.0001f, _halo.sprite.bounds.size.x) : 1f;
                _halo.transform.localScale = Vector3.one * (size / spriteSize) / Mathf.Max(0.0001f, transform.lossyScale.x);
                _halo.color = _config.GlowColor;
            }
        }
    }
}
