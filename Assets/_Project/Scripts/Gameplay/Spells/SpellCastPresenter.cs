// 주문 시전 연출 (캐릭터에 붙음, 3D·복도 공용): SpellCaster를 보고 전신 동작을 튼다 — 음성·키는 시작 → 손 당기기·유지, 성공 → 뻗기, 실패·취소 → 되돌리기.
// 마법진은 그리는 동안 가만히 있고, 성공하면 DrawingSpellInput이 PlayCircle(주문)로 그 주문의 동작(내리찍기 → 일어나기, 불꽃은 손 뻗기)을 튼다 (효과 순간·동작 끝을 이벤트로 알림).
// 앉아 있을 때(UpperBodyOnly) 음성·키 주문 손 동작은 상체 레이어에만 틀고, 끝나면 레이어 무게를 내린다.
// 시전하는 동안 지팡이를 손에 꺼냈다가 동작이 끝나면 원래 들고 있던 것으로 되돌리고, 지팡이 끝 빛(WandGlow)을 켜고 뻗는 순간(클립 이벤트) 번쩍인다.
using System;
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class SpellCastPresenter : MonoBehaviour
    {
        private const string ActionSpeedParameter = "ActionSpeed";

        [SerializeField] private SpellCaster _caster;
        [SerializeField] private Animator _animator;
        [Tooltip("클립 이벤트(SpellRelease)를 받는 모델의 부품")]
        [SerializeField] private CharacterAnimationEvents _events;
        [Tooltip("비우면 지팡이를 꺼내지 않는다")]
        [SerializeField] private CharacterEquipment _equipment;
        [SerializeField] private CharacterActionConfig _actionConfig;
        [SerializeField] private SpellPresentationConfig _config;

        private static readonly int ActionSpeedHash = Animator.StringToHash(ActionSpeedParameter);
        private static readonly int[] SpellStateHashes =
        {
            Animator.StringToHash(nameof(CharacterActionId.SpellRaise)),
            Animator.StringToHash(nameof(CharacterActionId.SpellHold)),
            Animator.StringToHash(nameof(CharacterActionId.SpellRelease)),
            Animator.StringToHash(nameof(CharacterActionId.SpellLower)),
            Animator.StringToHash(nameof(CharacterActionId.CircleCast)),
            Animator.StringToHash(nameof(CharacterActionId.CircleRise)),
            Animator.StringToHash(nameof(CharacterActionId.FireworkCast))
        };
        private static readonly int[] CircleStateHashes =
        {
            Animator.StringToHash(nameof(CharacterActionId.CircleCast)),
            Animator.StringToHash(nameof(CharacterActionId.CircleRise)),
            Animator.StringToHash(nameof(CharacterActionId.FireworkCast))
        };
        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> _overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();

        private bool _raised;          // 손을 당긴 채 판정을 기다리는 중
        private bool _wandTemporary;   // 지팡이를 임시로 꺼냈는지
        private AttachmentDefinition _previous; // 꺼내기 전에 그 손에 있던 것
        private WandGlow _glow;
        private float _sinceShown;     // 동작을 튼 뒤 지난 시간 (전환이 시작되기 전에 되돌리지 않게)
        private bool _circlePlaying;   // 마법진 성공 동작 중 (내리찍기·일어나기 또는 불꽃 손 뻗기)
        private bool _circleEntered;   // 애니메이터가 실제로 마법진 상태에 들어갔는지 (첫 프레임엔 아직 전환 전)
        private int _layer;            // 주문 손 동작을 튼 레이어 (0 = 전신, 상체 레이어 = 앉아 있을 때)
        private int _upperLayer = -2;  // 상체 레이어 번호 (-2 = 아직 안 찾음, -1 = 없음)
        private float _upperWeight;    // 상체 레이어 무게 (0~1)

        /// <summary>마법진 동작의 효과 순간: 내리찍기는 손이 바닥에 닿을 때(CircleImpact), 불꽃은 손이 머리 위 꼭대기에 닿을 때(CircleRelease).</summary>
        public event Action CircleImpacted;
        /// <summary>마법진 동작이 끝나 이동 상태로 돌아왔을 때.</summary>
        public event Action CircleFinished;
        public bool IsCirclePlaying => _circlePlaying;
        /// <summary>앉아 있는 동안 true (과외 자리): 음성·키 주문 손 동작을 상체 레이어에만 튼다. 마법진 동작은 해당 없음(서서 함).</summary>
        public bool UpperBodyOnly { get; set; }

        private void OnEnable()
        {
            if (_caster != null)
            {
                _caster.Began += OnBegan;
                _caster.Resolved += OnResolved;
            }
            if (_events != null) _events.Fired += OnAnimationEvent;
        }

        private void OnDisable()
        {
            if (_caster != null)
            {
                _caster.Began -= OnBegan;
                _caster.Resolved -= OnResolved;
            }
            if (_events != null) _events.Fired -= OnAnimationEvent;
            RestoreWand();
        }

        private void OnBegan(SpellInputKind input)
        {
            if (input == SpellInputKind.MagicCircle) return; // 마법진은 그리는 동안 가만히 서 있는다
            ShowWand();
            _raised = true;
            Play(CharacterActionId.SpellRaise); // 끝나면 Controller가 SpellHold로
            if (Glow() != null) _glow.SetHolding(true);
        }

        private void OnResolved(SpellAttempt attempt)
        {
            if (attempt.Input == SpellInputKind.MagicCircle) return; // 성공 동작은 DrawingSpellInput이 판정 직후 PlayCircle로 튼다
            if (attempt.Succeeded && attempt.Best != null && attempt.Best.InputKind == SpellInputKind.MagicCircle)
            {
                PlayCircle(attempt.Best); // 치트 강제 시전 등 그리기 없이 성공한 마법진
                return;
            }
            if (attempt.Succeeded)
            {
                ShowWand(); // 치트 강제 시전처럼 시작 없이 바로 성공한 경우
                Play(CharacterActionId.SpellRelease);
            }
            else if (_raised) Play(CharacterActionId.SpellLower);
            else return;
            _raised = false;
            if (!attempt.Succeeded && Glow() != null) _glow.SetHolding(false);
        }

        /// <summary>그 주문의 마법진 성공 동작(주문 데이터 CircleAction, 기본 내리찍기 → 일어나기)을 튼다. 애니메이터가 없거나 그 캐릭터에 클립이 없으면 false (부르는 쪽이 지연으로 대신함).</summary>
        public bool PlayCircle(SpellDefinition spell)
        {
            var action = spell != null ? spell.CircleAction : CharacterActionId.CircleCast;
            if (_animator == null || !isActiveAndEnabled || !HasClip(action)) return false;
            if (_config != null && _config.CircleShowsWand) ShowWand();
            _raised = false;
            _circlePlaying = true;
            _circleEntered = false;
            Play(action); // 끝나면 Controller가 Idle로 (내리찍기는 CircleRise를 거쳐)
            return true;
        }

        private void OnAnimationEvent(string id)
        {
            if (id == CharacterAnimationEvents.SpellRelease && Glow() != null) _glow.Flash();
            else if ((id == CharacterAnimationEvents.CircleImpact || id == CharacterAnimationEvents.CircleRelease) && _circlePlaying)
                CircleImpacted?.Invoke();
        }

        // 주문 동작이 다 끝나 이동 상태로 돌아가면 지팡이를 되돌리고, 마법진 동작 끝을 알린다.
        private void Update()
        {
            UpdateUpperBody();
            if (!_wandTemporary && !_circlePlaying) return;
            _sinceShown += Time.deltaTime;
            if (_circlePlaying)
            {
                // 전환이 실제로 시작된 뒤에 마법진 상태를 벗어나야 끝 (들어가지 못한 채 1초가 지나면 끝으로 봄).
                if (InStates(CircleStateHashes)) _circleEntered = true;
                else if (_circleEntered || _sinceShown > 1f)
                {
                    _circlePlaying = false;
                    CircleFinished?.Invoke();
                }
            }
            if (_sinceShown < 0.1f) return;
            if (!_wandTemporary || _raised || (_caster != null && _caster.IsCasting)) return;
            if (!InStates(SpellStateHashes)) RestoreWand();
        }

        // 공용 Controller의 Override에 그 동작 칸 클립이 들어 있는지 (빈 칸이면 빈 자리 클립이라 동작이 안 보임).
        private bool HasClip(CharacterActionId action)
        {
            if (!(_animator.runtimeAnimatorController is AnimatorOverrideController overrides)) return true;
            _overrides.Clear();
            overrides.GetOverrides(_overrides);
            string name = action.ToString();
            foreach (var pair in _overrides)
                if (pair.Key != null && pair.Key.name == name) return pair.Value != null;
            return false;
        }

        private void Play(CharacterActionId action)
        {
            if (_animator == null) return;
            _sinceShown = 0f;
            bool upper = UpperBodyOnly && IsHandAction(action) && UpperLayer() >= 0;
            _layer = upper ? UpperLayer() : 0;
            if (_actionConfig != null) _animator.SetFloat(ActionSpeedHash, _actionConfig.SpeedFor(action));
            _animator.CrossFadeInFixedTime(action.ToString(), _actionConfig != null ? _actionConfig.EnterBlendSeconds : 0.2f, _layer);
        }

        private static bool IsHandAction(CharacterActionId action) =>
            action == CharacterActionId.SpellRaise || action == CharacterActionId.SpellHold ||
            action == CharacterActionId.SpellRelease || action == CharacterActionId.SpellLower;

        private int UpperLayer()
        {
            if (_upperLayer == -2 && _animator != null && _animator.runtimeAnimatorController != null)
                _upperLayer = _animator.GetLayerIndex(CharacterLayers.UpperBody);
            return _upperLayer < 0 ? -1 : _upperLayer;
        }

        // 상체 레이어 무게: 손 동작 중이면 올리고, 뻗기·되돌리기가 끝났거나(마지막 프레임) 쓰지 않으면 내린 뒤 빈 상태로 돌려 둔다.
        private void UpdateUpperBody()
        {
            int layer = UpperLayer();
            if (layer < 0) return;
            bool active = _layer == layer && InStates(SpellStateHashes) && !Finished(layer);
            float fade = _actionConfig != null ? _actionConfig.UpperBodyFadeSeconds : 0.2f;
            float target = active ? 1f : 0f;
            if (Mathf.Approximately(_upperWeight, target)) return;
            _upperWeight = fade <= 0f ? target : Mathf.MoveTowards(_upperWeight, target, Time.deltaTime / fade);
            _animator.SetLayerWeight(layer, _upperWeight);
            if (_upperWeight <= 0f)
            {
                _layer = 0;
                _animator.Play(CharacterLayers.UpperBodyEmpty, layer, 0f);
            }
        }

        // 그 레이어의 지금 동작이 한 번 재생 동작(뻗기·되돌리기)이고 끝까지 갔는지.
        private bool Finished(int layer)
        {
            if (_animator.IsInTransition(layer)) return false;
            var info = _animator.GetCurrentAnimatorStateInfo(layer);
            return !info.loop && info.normalizedTime >= 1f &&
                   (info.shortNameHash == SpellStateHashes[2] || info.shortNameHash == SpellStateHashes[3]);
        }

        private bool InStates(int[] hashes)
        {
            if (_animator == null) return false;
            int layer = _layer;
            int current = _animator.GetCurrentAnimatorStateInfo(layer).shortNameHash;
            int next = _animator.IsInTransition(layer) ? _animator.GetNextAnimatorStateInfo(layer).shortNameHash : 0;
            foreach (int hash in hashes)
                if (hash == next || (hash == current && !_animator.IsInTransition(layer))) return true;
            return false;
        }

        private void ShowWand()
        {
            var wand = _config != null ? _config.WandAttachment : null;
            if (_equipment == null || wand == null || _wandTemporary) return;
            var state = _equipment.State;
            var held = state.Get(wand.Socket);
            if (held == wand) return; // 이미 지팡이를 들고 있음
            _previous = held;
            _wandTemporary = true;
            _glow = null;
            state.Equip(wand);
        }

        private void RestoreWand()
        {
            if (!_wandTemporary || _equipment == null) return;
            _wandTemporary = false;
            var wand = _config.WandAttachment;
            var state = _equipment.State;
            if (state.Get(wand.Socket) == wand)
            {
                if (_previous != null) state.Equip(_previous);
                else state.Unequip(wand.Socket);
            }
            _previous = null;
            _glow = null;
        }

        // 지금 손에 든 지팡이의 빛 (꺼낼 때마다 다시 찾는다).
        private WandGlow Glow()
        {
            if (_glow != null && _glow.isActiveAndEnabled) return _glow;
            _glow = null;
            var root = _equipment != null ? _equipment.transform : transform;
            foreach (var glow in root.GetComponentsInChildren<WandGlow>())
            {
                _glow = glow;
                break;
            }
            if (_glow != null) _glow.Configure(_config);
            return _glow;
        }
    }
}
