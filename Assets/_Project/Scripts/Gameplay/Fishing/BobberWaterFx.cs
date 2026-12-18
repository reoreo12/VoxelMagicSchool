// 찌의 물 연출 (DESIGN_LOOKDEV 5-6): 찌가 물에 닿으면 큰 물결 + 물방울, 기다리는 동안 작은 물결을 일정 간격으로, 입질 때는 더 자주 + 작은 물방울.
// 낚시 상태는 FishingDriver에서 읽기만 하고, 물결은 연못의 PondRipples에, 숫자는 LookConfig에서 가져온다.
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(FishingDriver))]
    public sealed class BobberWaterFx : MonoBehaviour
    {
        [SerializeField, Tooltip("물결을 그릴 연못 물 (비우면 씬에서 찾음)")] private PondRipples _ripples;

        private FishingDriver _driver;
        private LookRig _rig;
        private ParticleSystem _splash;
        private FishingState _last = FishingState.Idle;
        private float _nextRipple;
        private float _followAt = -1f;

        private void Awake() => _driver = GetComponent<FishingDriver>();

        private void Update()
        {
            if (_rig == null) _rig = FindFirstObjectByType<LookRig>();
            if (_ripples == null) _ripples = FindFirstObjectByType<PondRipples>();
            var config = _rig != null ? _rig.Config : null;
            if (config == null || _ripples == null || _driver.Bobber == null) return;

            var state = _driver.State;
            var at = _driver.Bobber.position;
            if (state != _last)
            {
                if (_last == FishingState.Casting && state == FishingState.Waiting) Land(config, at);
                if (state == FishingState.Biting) Splash(config, at, config.BiteSplashCount);
                _nextRipple = Time.time + (state == FishingState.Biting ? config.BiteRippleInterval : config.WaitRippleInterval);
                _last = state;
            }

            if (_followAt > 0f && Time.time >= _followAt)
            {
                _followAt = -1f;
                Small(config, at);
            }

            bool waiting = state == FishingState.Waiting;
            bool biting = state == FishingState.Biting || state == FishingState.Minigame;
            if ((waiting || biting) && Time.time >= _nextRipple)
            {
                Small(config, at);
                _nextRipple = Time.time + (biting ? config.BiteRippleInterval : config.WaitRippleInterval);
            }
        }

        private void Land(LookConfig config, Vector3 at)
        {
            _ripples.Add(at, config.LandRippleRadius, config.LandRippleSeconds, 1f, config.LandRippleWidth);
            _followAt = Time.time + config.LandFollowDelay;
            Splash(config, at, config.LandSplashCount);
        }

        private void Small(LookConfig config, Vector3 at) =>
            _ripples.Add(at, config.SmallRippleRadius, config.SmallRippleSeconds, config.SmallRippleStrength, 1f);

        private void Splash(LookConfig config, Vector3 at, int count)
        {
            if (count <= 0 || config.SplashPrefab == null) return;
            if (_splash == null)
            {
                var go = Instantiate(config.SplashPrefab, transform);
                _splash = go.GetComponent<ParticleSystem>();
                if (_splash == null) return;
            }
            _splash.transform.position = at;
            _splash.Emit(count);
        }
    }
}
