// 불꽃 효과 (플레이어에 붙음, 3D·복도 공용): 불꽃 마법진이 성공하면 손 뻗기 동작에서 손이 꼭대기에 닿는 순간(CircleLanded) 그 손에서 빛 덩어리를 쏘아 올리고,
// 꼭대기에서 그린 선 모양 그대로(카메라를 보는 면에) 획 순서대로 터뜨린다. 그리기 없이 성공한 시전(치트 강제)은 OneShotCast에서 바로, 하트 시범 도안으로.
// 일상은 카메라 화면 안에 다 들어오는 높이·크기로 맞추고, 장면 규칙(축제)이 높이를 정했으면 그 높이·크기로 쏜다 (PlayAt).
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.SpellDrawing;

namespace VoxelMagic.Gameplay
{
    public sealed class FireworkSpellEffect : MonoBehaviour, IGameContextBinder
    {
        [SerializeField] private SpellCaster _caster;
        [SerializeField] private SpellDrawingConfig _config;
        [Tooltip("손이 꼭대기에 닿는 순간을 알려 줌 (비우면 같은 오브젝트에서 찾음)")]
        [SerializeField] private DrawingSpellInput _drawing;

        private SpellGlowParticles _particles;
        private GameContext _context;
        private StrokeSet _launched; // 손 뻗기 순간에 이미 쏜 그림 (같은 시도의 OneShotCast에서 다시 쏘지 않게)
        private Transform _hand;

        public void Bind(GameContext context) => _context = context;
        private readonly List<Vector3> _points = new List<Vector3>();

        private void OnEnable()
        {
            if (_drawing == null) _drawing = GetComponent<DrawingSpellInput>();
            if (_caster != null) _caster.OneShotCast += OnOneShot;
            if (_drawing != null) _drawing.CircleLanded += OnLanded;
        }

        private void OnDisable()
        {
            if (_caster != null) _caster.OneShotCast -= OnOneShot;
            if (_drawing != null) _drawing.CircleLanded -= OnLanded;
        }

        // 손 뻗기 동작에서 손이 꼭대기에 닿음 (동작이 없으면 효과 직전) → 손에서 쏘아 올림
        private void OnLanded(SpellDefinition spell, StrokeSet drawn)
        {
            if (spell == null || spell.EffectKind != SpellEffectKind.Firework || _config == null) return;
            _launched = drawn;
            Fire(drawn, fromHand: true);
        }

        private void OnOneShot(SpellDefinition spell, SpellAttempt attempt)
        {
            if (spell == null || spell.EffectKind != SpellEffectKind.Firework || _config == null) return;
            var drawn = (attempt?.Payload as SpellDrawingResult)?.Drawn;
            if (drawn != null && drawn == _launched) { _launched = null; return; } // 이미 손 뻗는 순간에 쏨
            Fire(drawn, fromHand: false);
        }

        private void Fire(StrokeSet drawn, bool fromHand)
        {
            if (drawn == null || drawn.IsEmpty)
                drawn = _config.FindTemplate(_config.FireworkFallbackTemplateId)?.Strokes;
            if (drawn == null || drawn.IsEmpty) return;
            _start = fromHand ? HandStart() : DefaultStart();
            var rule = _context?.DrawingRules?.Current;
            if (rule != null && rule.FireworkHeight.HasValue)
                PlayAt(drawn, rule.FireworkHeight.Value, rule.FireworkSize ?? _config.FireworkSize);
            else Play(drawn);
        }

        private Vector3? _start; // 이번에 쏠 출발점 (비면 발밑 + 설정 높이)

        private Vector3 DefaultStart() => transform.position + Vector3.up * _config.FireworkStartHeight;

        // 손이 꼭대기에 닿은 순간의 오른손 위치 (설정이 꺼졌거나 Humanoid 손 뼈가 없으면 기본 출발점)
        private Vector3 HandStart()
        {
            if (!_config.FireworkFromHand) return DefaultStart();
            if (_hand == null)
            {
                var animator = GetComponentInChildren<Animator>();
                if (animator != null && animator.isHuman) _hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }
            return _hand != null ? _hand.position : DefaultStart();
        }

        private Vector3 LaunchOrigin() => _start ?? DefaultStart();

        /// <summary>획(0~1) 모양의 불꽃을 쏘아 올린다. 설정이 켜져 있으면 화면 안에 들어오는 높이·크기로 맞춘다.</summary>
        public void Play(StrokeSet drawn)
        {
            float height = _config.FireworkLaunchHeight, size = _config.FireworkSize;
            if (_config.FireworkFitToView) FitToView(drawn, ref height, ref size);
            PlayAt(drawn, height, size);
        }

        /// <summary>높이(출발점 기준 m)·크기(m)를 정해 쏜다 (축제처럼 높이 쏘는 장면, 화면 맞춤 없음).</summary>
        public void PlayAt(StrokeSet drawn, float height, float size)
        {
            if (drawn == null || drawn.IsEmpty) return;
            if (_particles == null || !_particles.IsAlive)
                _particles = new SpellGlowParticles(transform, "FireworkParticles", _config.GlowMaterial, _config.FireworkGravity);
            StartCoroutine(Launch(drawn, height, size, LaunchOrigin()));
            _start = null;
        }

        /// <summary>지금 카메라로 볼 때 그린 모양 전체가 화면 여유 안에 들어오는 가장 높은 높이를 찾고, 안 되면 크기를 줄인다.</summary>
        private void FitToView(StrokeSet drawn, ref float height, ref float size)
        {
            var cam = Camera.main;
            if (cam == null) return;
            Rect bounds = drawn.GetBounds();
            Vector3 start = LaunchOrigin();
            Vector3 right = BurstRight(cam.transform);
            float margin = _config.FireworkViewMargin;
            for (float s = size; s >= _config.FireworkMinSize - 0.001f; s *= _config.FireworkFitShrink)
            {
                for (float h = height; h >= _config.FireworkMinHeight - 0.001f; h -= _config.FireworkFitStep)
                {
                    Vector3 top = start + Vector3.up * h;
                    if (InView(cam, top, right, bounds, s, margin)) { height = h; size = s; return; }
                }
            }
            height = _config.FireworkMinHeight; // 끝까지 안 맞으면 가장 낮고 작게
            size = _config.FireworkMinSize;
        }

        private static bool InView(Camera cam, Vector3 top, Vector3 right, Rect b, float size, float margin)
        {
            foreach (var corner in new[] { new Vector2(b.xMin, b.yMin), new Vector2(b.xMax, b.yMin), new Vector2(b.xMin, b.yMax), new Vector2(b.xMax, b.yMax) })
            {
                Vector3 v = cam.WorldToViewportPoint(top + (right * (corner.x - 0.5f) + Vector3.up * (corner.y - 0.5f)) * size);
                if (v.z <= 0f || v.x < margin || v.x > 1f - margin || v.y < margin || v.y > 1f - margin) return false;
            }
            return true;
        }

        private static Vector3 BurstRight(Transform cam)
        {
            Vector3 right = cam.right;
            right.y = 0f;
            return right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
        }

        private IEnumerator Launch(StrokeSet drawn, float height, float size, Vector3 start)
        {
            var config = _config;
            // 크기를 줄였으면 알갱이 크기·간격·퍼짐도 같은 비율로 (작은 불꽃이 뭉개지지 않게)
            float k = Mathf.Clamp01(size / Mathf.Max(0.01f, config.FireworkSize));
            float particle = config.FireworkParticleSize * k, spacing = config.FireworkSpacing * k;
            float spread = config.FireworkSpread * k, trail = config.FireworkTrailSize * Mathf.Max(k, 0.5f);
            Vector3 top = start + Vector3.up * height;
            var colors = config.FireworkColors;
            Color head = colors != null && colors.Count > 0 ? colors[0] : Color.white;

            // 1) 빛 덩어리가 꼬리를 남기며 올라간다 (끝에서 느려짐).
            for (float t = 0f; t < config.FireworkLaunchSeconds; t += Time.deltaTime)
            {
                float ease = 1f - (1f - t / config.FireworkLaunchSeconds) * (1f - t / config.FireworkLaunchSeconds);
                Vector3 at = Vector3.Lerp(start, top, ease);
                _particles.Emit(at, Vector3.zero, trail, config.FireworkLifetime * 0.35f, head);
                _particles.Emit(at + Random.insideUnitSphere * trail, Vector3.down * 0.3f,
                    trail * 0.5f, config.FireworkLifetime * 0.5f, Color.white);
                yield return null;
            }

            // 2) 꼭대기에서 그린 선 모양대로, 카메라를 보는 면에 획 순서대로 터진다.
            Vector3 right = BurstRight(Camera.main != null ? Camera.main.transform : transform);
            Vector3 up = Vector3.up;
            Vector3 ToWorld(Vector2 p) => top + (right * (p.x - 0.5f) + up * (p.y - 0.5f)) * size;

            var order = new List<(Vector3 point, Color color)>();
            for (int s = 0; s < drawn.StrokeCount; s++)
            {
                _points.Clear();
                SpellGlowParticles.Sample(drawn.GetStroke(s), ToWorld, spacing, _points);
                Color color = colors != null && colors.Count > 0 ? colors[s % colors.Count] : Color.white;
                foreach (var p in _points) order.Add((p, color));
            }
            if (order.Count == 0) yield break;

            int emitted = 0;
            for (float t = 0f; emitted < order.Count; t += Time.deltaTime)
            {
                int until = config.FireworkBurstSeconds <= 0f ? order.Count
                    : Mathf.Min(order.Count, Mathf.CeilToInt(order.Count * t / config.FireworkBurstSeconds));
                for (; emitted < until; emitted++)
                {
                    var (point, color) = order[emitted];
                    Vector3 away = (point - top).normalized + Random.insideUnitSphere * 0.5f;
                    _particles.Emit(point, away * spread, particle,
                        config.FireworkLifetime * Random.Range(0.8f, 1.1f), color);
                }
                yield return null;
            }
        }
    }
}
