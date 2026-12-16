// 주문 시전 지휘자 (플레이어에 붙음). 입력(음성·임시 키·치트·마법진)과 상관없이 시작 → 판정 → 효과 → 결과 표시를 맡는다.
// 차단 판단은 Core SpellCastGate, 판정은 SpellCastJudge, 지속 시간은 ActiveSpellEffects에 맡기고, 여기서는 순서와 상태 알림만 한다.
using System;
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class SpellCaster : MonoBehaviour, IGameContextBinder, ISpellSkillCommands
    {
        [SerializeField] private SpellCatalog _catalog;
        [SerializeField] private SpellConfig _config;

        private GameContext _context;
        private SpellCastJudge _judge;
        private float _resultTimer;
        private float _castTimer;
        private readonly List<SpellDefinition> _skillSpells = new List<SpellDefinition>();

        public SpellCatalog Catalog => _catalog;
        public SpellConfig Config => _config;
        public GameContext Context => _context;
        public bool IsBound => _context != null && _judge != null;
        public bool IsCasting => _context != null && _context.SpellGate.IsCasting;

        /// <summary>시전을 시작했을 때 (입력 종류). 연출(SpellCastPresenter)이 손을 올린다.</summary>
        public event Action<SpellInputKind> Began;
        /// <summary>판정이 끝날 때마다 (성공·실패·취소 모두).</summary>
        public event Action<SpellAttempt> Resolved;
        /// <summary>지속 시간이 없는 주문이 성공했을 때 (불꽃 등, 효과 쪽이 받는다).</summary>
        public event Action<SpellDefinition, SpellAttempt> OneShotCast;

        public void Bind(GameContext context)
        {
            _context = context;
            if (_config == null) { Debug.LogError("[주문] SpellCaster에 SpellConfig가 없습니다.", this); return; }
            _judge = new SpellCastJudge(_config);
            _skillSpells.Clear();
            if (_catalog != null)
                foreach (var spell in _catalog.ByInput(SpellInputKind.Voice))
                    if (spell != null && spell.EverydayCastable) _skillSpells.Add(spell);
            context.SetSpellSkills(this);
        }

        /// <summary>스킬 칸 = 주문 목록의 평소 쓰는 음성 주문 순서 (F1 빛나라 · F2 느려져라 · F3 숨어라).</summary>
        public IReadOnlyList<SpellDefinition> SkillSpells => _skillSpells;

        public SpellAttempt CastSkill(SpellDefinition spell) => CastDirect(spell, SpellInputKind.Hotkey);

        /// <summary>시전을 시작한다 (듣기·그리기 시작). 막히면 false와 이유.</summary>
        public bool TryBegin(SpellInputKind input, SpellCastState state, out SpellCastBlock block)
        {
            block = SpellCastBlock.None;
            if (!IsBound) return false;
            if (!_context.SpellGate.CanBegin(input, out block)) return false;
            _context.SpellGate.BeginCast(input);
            _castTimer = 0f;
            _resultTimer = 0f;
            _context.SpellChannel.SetState(state, input);
            Began?.Invoke(input);
            return true;
        }

        /// <summary>진행 중인 시전의 상태를 바꾼다 (듣는 중 → 인식 중).</summary>
        public void SetState(SpellCastState state)
        {
            if (!IsCasting) return;
            _castTimer = 0f; // 응답 제한은 상태마다 새로 센다 (듣는 중 → 알아듣는 중)
            _context.SpellChannel.SetState(state, _context.SpellGate.CastingInput);
        }

        public void SetInputLevel(float level)
        {
            if (IsCasting) _context.SpellChannel.SetLevel(level);
        }

        /// <summary>입력이 만든 후보로 판정하고 결과를 적용한다. 시작하지 않은 채로 부르면 null.</summary>
        public SpellAttempt Resolve(SpellCastRequest request) => Complete(Judge(request));

        /// <summary>판정만 한다 (시전은 계속 진행 중). 마법진은 판정 → 바닥 마법진 연출 → Complete 순서로 쓴다. 시작하지 않았으면 null.</summary>
        public SpellAttempt Judge(SpellCastRequest request)
        {
            if (!IsCasting || request == null) return null;
            return _judge.Judge(request, _context.Spells?.Learned, _context.SpellGate.AllowList);
        }

        /// <summary>Judge 결과를 적용하고 시전을 끝낸다 (효과·결과 표시·Resolved). 시작하지 않았으면 null.</summary>
        public SpellAttempt Complete(SpellAttempt attempt)
        {
            if (!IsCasting || attempt == null) return null;
            Finish(attempt);
            return attempt;
        }

        /// <summary>진행 중인 시전을 표시 없이 끝낸다 (도중에 책을 열었을 때 등).</summary>
        public void Cancel()
        {
            if (!IsCasting) return;
            var input = _context.SpellGate.CastingInput;
            Finish(new SpellAttempt(input, null, null, 0f, null, SpellCastOutcome.Cancelled));
        }

        /// <summary>주문 하나를 곧바로 시전한다 (임시 키·스킬 HUD). 배움·허용 검사는 그대로 한다.</summary>
        public SpellAttempt CastDirect(SpellDefinition spell, SpellInputKind input = SpellInputKind.Hotkey)
        {
            if (spell == null || !TryBegin(input, SpellCastState.Recognizing, out _)) return null;
            return Resolve(new SpellCastRequest(input, new[] { new SpellCandidate(spell, 1f) }, spell.DisplayName));
        }

        /// <summary>치트: 차단·배움·허용 검사 없이 성공시킨다 (효과 확인용).</summary>
        public SpellAttempt ForceCast(SpellDefinition spell)
        {
            if (!IsBound || spell == null) return null;
            if (IsCasting) Cancel();
            var attempt = new SpellAttempt(SpellInputKind.Cheat, spell.DisplayName, spell, 1f,
                new[] { new SpellCandidate(spell, 1f) }, SpellCastOutcome.Success);
            Finish(attempt);
            return attempt;
        }

        private void Finish(SpellAttempt attempt)
        {
            _context.SpellGate.EndCast();
            _context.SpellChannel.Report(attempt);
            if (attempt.Succeeded) Apply(attempt);
            _resultTimer = attempt.Outcome == SpellCastOutcome.Cancelled ? 0f : _config.ResultSeconds;
            Resolved?.Invoke(attempt);
        }

        private void Apply(SpellAttempt attempt)
        {
            var spell = attempt.Best;
            if (spell == null) return;
            if (spell.IsLasting) _context.Spells?.Effects?.Start(spell);
            else OneShotCast?.Invoke(spell, attempt);
        }

        private void Update()
        {
            if (!IsBound) return;
            if (IsCasting)
            {
                // 도중에 책·대화·맵 이동이 생기면 표시 없이 끊는다.
                if (_context.SpellGate.CheckOngoing() != SpellCastBlock.None) { Cancel(); return; }
                // 마법진 그리기는 자체 제한 시간(DrawingSession)과 연출 대기 시간이 있어 응답 제한을 세지 않는다.
                if (_context.SpellChannel.State == SpellCastState.Drawing) return;
                _castTimer += Time.unscaledDeltaTime;
                if (_castTimer > _config.CastTimeoutSeconds)
                    Resolve(SpellCastRequest.Failed(_context.SpellGate.CastingInput, SpellCastOutcome.Timeout));
                return;
            }
            if (_resultTimer > 0f)
            {
                _resultTimer -= Time.unscaledDeltaTime;
                if (_resultTimer <= 0f) _context.SpellChannel.ClearResult();
            }
        }

        private void OnDestroy()
        {
            // 씬이 내려갈 때 시전 중이었으면 게이트를 풀어 둔다 (게이트도 씬 소속이라 같이 사라지지만 상태를 깨끗이).
            if (IsCasting) _context.SpellGate.EndCast();
            if (_context != null && ReferenceEquals(_context.SpellSkills, this)) _context.SetSpellSkills(null);
        }
    }
}
