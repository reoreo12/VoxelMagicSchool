// 주문 시전 연출 (캐릭터에 붙음, 3D·복도 공용): SpellCaster를 보고 전신 동작을 튼다 — 시작 → 손 당기기·유지, 성공 → 뻗기, 실패·취소 → 되돌리기.
// 시전하는 동안 지팡이를 손에 꺼냈다가 동작이 끝나면 원래 들고 있던 것으로 되돌리고, 지팡이 끝 빛(WandGlow)을 켜고 뻗는 순간(클립 이벤트) 번쩍인다.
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
            Animator.StringToHash(nameof(CharacterActionId.SpellLower))
        };

        private bool _raised;          // 손을 당긴 채 판정을 기다리는 중
        private bool _wandTemporary;   // 지팡이를 임시로 꺼냈는지
        private AttachmentDefinition _previous; // 꺼내기 전에 그 손에 있던 것
        private WandGlow _glow;
        private float _sinceShown;     // 동작을 튼 뒤 지난 시간 (전환이 시작되기 전에 되돌리지 않게)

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
            ShowWand();
            _raised = true;
            Play(CharacterActionId.SpellRaise); // 끝나면 Controller가 SpellHold로
            if (Glow() != null) _glow.SetHolding(true);
        }

        private void OnResolved(SpellAttempt attempt)
        {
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

        private void OnAnimationEvent(string id)
        {
            if (id == CharacterAnimationEvents.SpellRelease && Glow() != null) _glow.Flash();
        }

        // 주문 동작이 다 끝나 이동 상태로 돌아가면 지팡이를 되돌린다.
        private void Update()
        {
            if (!_wandTemporary) return;
            _sinceShown += Time.deltaTime;
            if (_raised || (_caster != null && _caster.IsCasting) || _sinceShown < 0.1f) return;
            if (!InSpellState()) RestoreWand();
        }

        private void Play(CharacterActionId action)
        {
            if (_animator == null) return;
            _sinceShown = 0f;
            if (_actionConfig != null) _animator.SetFloat(ActionSpeedHash, _actionConfig.SpeedFor(action));
            _animator.CrossFadeInFixedTime(action.ToString(), _actionConfig != null ? _actionConfig.EnterBlendSeconds : 0.2f, 0);
        }

        private bool InSpellState()
        {
            if (_animator == null) return false;
            int current = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            int next = _animator.IsInTransition(0) ? _animator.GetNextAnimatorStateInfo(0).shortNameHash : 0;
            foreach (int hash in SpellStateHashes)
                if (hash == next || (hash == current && !_animator.IsInTransition(0))) return true;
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
