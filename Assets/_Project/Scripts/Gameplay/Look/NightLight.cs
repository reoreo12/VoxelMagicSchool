// 밤 광원 하나 (DESIGN_LOOKDEV 6장): 하늘 값의 "밤 광원 세기"(0~1)에 맞춰 반딧불 입자 수·빛 세기를 차오르게 한다. 낮에는 꺼진다.
// 넓게 퍼뜨리기(_spreadArea)를 쓰면 그 넓이 안 아무 곳에서 땅을 찾아 그 위에 입자를 낸다 (언덕 지형에서도 땅 위). 등불이 생기면 Light를 붙이면 된다.
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    public sealed class NightLight : MonoBehaviour
    {
        [SerializeField, Tooltip("세기 1일 때 1초에 나오는 입자 수")] private float _maxRate = 6f;
        [SerializeField, Tooltip("세기 1일 때 빛 세기 (Light가 있을 때만)")] private float _maxLightIntensity = 1f;
        [Header("넓게 퍼뜨리기 (0이면 입자 모양 그대로)")]
        [SerializeField, Tooltip("이 물체를 가운데로 입자를 낼 넓이 x·z(m)")] private Vector2 _spreadArea;
        [SerializeField, Tooltip("땅 위 높이 최소·최대(m)")] private Vector2 _heightAboveGround = new Vector2(0.4f, 1.8f);
        [SerializeField, Tooltip("땅을 찾을 때 이 물체 위 몇 m에서 아래로 쏠지")] private float _rayTop = 30f;
        [SerializeField, Tooltip("땅을 찾을 레이어")] private LayerMask _groundMask = ~0;
        [SerializeField, Tooltip("땅 충돌체가 없는 곳은 이 물체 높이를 땅으로 친다 (평평한 맵용). 끄면 그 자리는 건너뜀")] private bool _fallbackToOwnHeight;

        private float _pending;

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
                bool spread = _spreadArea.x > 0f && _spreadArea.y > 0f;
                emission.rateOverTime = spread ? 0f : _maxRate * amount;
                if (spread) EmitSpread(_maxRate * amount * Time.deltaTime);
                if (!VoxelMagic.Core.LookSettings.Shared.NightLights && _particles.particleCount > 0) _particles.Clear();
            }
            if (_light != null)
            {
                _light.intensity = _maxLightIntensity * amount;
                _light.enabled = amount > 0f;
            }
        }

        // 넓이 안 아무 xz에서 아래로 땅을 찾아 그 위 높이에 하나씩 낸다. 못 찾으면 건너뜀.
        private void EmitSpread(float count)
        {
            _pending += count;
            var origin = transform.position;
            while (_pending >= 1f)
            {
                _pending -= 1f;
                var top = origin + new Vector3((Random.value - 0.5f) * _spreadArea.x, _rayTop, (Random.value - 0.5f) * _spreadArea.y);
                Vector3 ground;
                if (Physics.Raycast(top, Vector3.down, out var hit, _rayTop * 2f, _groundMask, QueryTriggerInteraction.Ignore)) ground = hit.point;
                else if (_fallbackToOwnHeight) ground = new Vector3(top.x, origin.y, top.z);
                else continue;
                var p = new ParticleSystem.EmitParams
                {
                    position = ground + Vector3.up * Random.Range(_heightAboveGround.x, _heightAboveGround.y),
                    applyShapeToPosition = false
                };
                _particles.Emit(p, 1);
            }
        }
    }
}
