// 찾아라 효과 규칙 (플레이어에 붙음): 찾아라(Reveal) 지속 효과가 걸린 동안 플레이어 주변 범위 안 RevealTarget을 드러내고,
// 끝나 가는 구간이면 "끝나 감", 효과가 끝나면 모두 끈다. 지속 시간은 ActiveSpellEffects가 게임 시계로 센다 (시계가 멈추면 같이 멈춤).
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class RevealSpellEffect : MonoBehaviour, IGameContextBinder
    {
        [SerializeField] private SpellDrawingConfig _config;

        private GameContext _context;
        private float _timer;
        private bool _anyRevealed;

        public void Bind(GameContext context) => _context = context;

        private void Update()
        {
            var effects = _context?.Spells?.Effects;
            if (effects == null || !effects.TryGet(SpellEffectKind.Reveal, out var spell))
            {
                if (_anyRevealed) HideAll();
                return;
            }
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            _timer = _config != null ? _config.RevealRefreshSeconds : 0.25f;

            bool endingSoon = effects.IsEndingSoon(spell);
            float rangeSqr = spell.Range * spell.Range;
            Vector3 me = transform.position;
            _anyRevealed = false;
            foreach (var target in RevealTarget.All)
            {
                Vector3 d = target.transform.position - me;
                d.y = 0f;
                bool inside = d.sqrMagnitude <= rangeSqr;
                target.Set(inside, endingSoon);
                _anyRevealed |= inside;
            }
        }

        private void OnDisable()
        {
            if (_anyRevealed) HideAll();
        }

        private void HideAll()
        {
            foreach (var target in RevealTarget.All) target.Set(false, false);
            _anyRevealed = false;
        }
    }
}
