// 과외 자리 연출: 시작하면 화면을 가린 채 플레이어·크리처를 책상 양쪽 방석 자리로 옮기고, 플레이어는 앉기 동작 → 앉아 있기, 크리처는 앉은 반복 동작.
// 끝나면 일어나기 동작 뒤 화면을 가린 채 크리처를 원래 자리로 돌린다. 마법진 차례는 가린 채 일어선 자리로 옮겼다가(StandForDrawing) 다시 앉힌다(SitBack).
// 앉아 있는 동안 플레이어 이동을 끄고, 음성·키 주문 손 동작은 상체에만 틀게 한다. 시간 값은 과외 설정(TutoringConfig).
using System;
using System.Collections;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class TutoringSeating : MonoBehaviour
    {
        [SerializeField] private TutoringConfig _config;
        [SerializeField] private CharacterActionConfig _actionConfig;
        [Tooltip("화면 가리기에 빌려 쓰는 씬 이동 페이드 (비우면 가리지 않고 바로 옮김)")]
        [SerializeField] private SceneTransitionDirector _fade;
        [SerializeField] private QuarterViewCamera _camera;

        [Header("플레이어")]
        [SerializeField] private Transform _player;
        [SerializeField] private Animator _playerAnimator;
        [SerializeField] private PlayerMover _playerMover;
        [SerializeField] private SpellCastPresenter _playerPresenter;
        [Tooltip("플레이어가 앉을 방석 자리 (위치·방향 = 루트)")]
        [SerializeField] private Transform _playerSeat;
        [Tooltip("마법진 차례에 일어서 있을 자리")]
        [SerializeField] private Transform _drawingSpot;

        [Header("크리처")]
        [SerializeField] private Transform _creature;
        [SerializeField] private CreatureReactions _creatureReactions;
        [SerializeField] private Transform _creatureSeat;
        [Tooltip("크리처 Animator의 앉은 반복 상태 이름")]
        [SerializeField] private string _creatureSitState = "Cat_Sitting_Idle";

        private static readonly int ActionSpeedHash = Animator.StringToHash("ActionSpeed");
        private static readonly int SitIdleHash = Animator.StringToHash(nameof(CharacterActionId.SitIdle));
        private static readonly int IdleHash = Animator.StringToHash(nameof(CharacterStateId.Idle));

        private Vector3 _creatureHomePosition;
        private Quaternion _creatureHomeRotation;
        private Coroutine _routine;
        private int _version; // 진행 중인 연출이 다른 연출로 바뀌었는지

        /// <summary>과외 상대 크리처 (초점 흐림이 과외 중 초점으로 쓴다).</summary>
        public Transform Creature => _creature;

        /// <summary>자리에 있는 동안 true (앉아 있거나 마법진 자리에 서 있음).</summary>
        public bool IsInPlace { get; private set; }
        /// <summary>방석에 앉아 있는지 (마법진 자리에 서 있으면 false).</summary>
        public bool IsSitting { get; private set; }

        /// <summary>자리로 옮겨 앉힌다. 앉기 동작이 끝나면 done.</summary>
        public void Sit(Action done)
        {
            int version = ++_version;
            StopRoutine();
            Cover(() =>
            {
                if (version != _version) return;
                if (!IsInPlace)
                {
                    _creatureHomePosition = _creature != null ? _creature.position : Vector3.zero;
                    _creatureHomeRotation = _creature != null ? _creature.rotation : Quaternion.identity;
                }
                IsInPlace = true;
                SetPlayerControl(false);
                MovePlayer(_playerSeat);
                PlayPlayer(IdleHash, 0f);
                MoveCreature(_creatureSeat);
                if (_creatureReactions != null) _creatureReactions.PlayState(_creatureSitState);
            }, () =>
            {
                if (version != _version) return;
                _routine = StartCoroutine(PlayAndWait(CharacterActionId.SitDown, SitIdleHash, () =>
                {
                    IsSitting = true;
                    done?.Invoke();
                }));
            });
        }

        /// <summary>일어나 자리를 정리한다 (과외 끝). 일어나기 동작 → 가린 채 크리처를 원래 자리로 → done.</summary>
        public void Stand(Action done)
        {
            int version = ++_version;
            StopRoutine();
            if (!IsInPlace) { done?.Invoke(); return; }
            IEnumerator Routine()
            {
                if (IsSitting) yield return PlayAndWait(CharacterActionId.StandUp, IdleHash, null);
                if (version != _version) yield break;
                IsSitting = false;
                Cover(() =>
                {
                    if (version != _version) return;
                    MoveCreatureHome();
                    PlayPlayer(IdleHash, 0f);
                }, () =>
                {
                    if (version != _version) return;
                    IsInPlace = false;
                    SetPlayerControl(true);
                    done?.Invoke();
                });
            }
            _routine = StartCoroutine(Routine());
        }

        /// <summary>마법진 차례: 가린 채 일어선 자리로 옮긴다 (평소처럼 서서 그리고 시전).</summary>
        public void StandForDrawing(Action done)
        {
            int version = ++_version;
            StopRoutine();
            if (!IsInPlace) { done?.Invoke(); return; }
            Cover(() =>
            {
                if (version != _version) return;
                IsSitting = false;
                if (_playerPresenter != null) _playerPresenter.UpperBodyOnly = false;
                MovePlayer(_drawingSpot != null ? _drawingSpot : _playerSeat);
                PlayPlayer(IdleHash, 0f);
            }, () => { if (version == _version) done?.Invoke(); });
        }

        /// <summary>마법진 차례가 끝나면: 가린 채 방석에 다시 앉힌다.</summary>
        public void SitBack(Action done)
        {
            int version = ++_version;
            StopRoutine();
            if (!IsInPlace) { done?.Invoke(); return; }
            Cover(() =>
            {
                if (version != _version) return;
                IsSitting = true;
                if (_playerPresenter != null) _playerPresenter.UpperBodyOnly = true;
                MovePlayer(_playerSeat);
                PlayPlayer(SitIdleHash, 0f);
            }, () => { if (version == _version) done?.Invoke(); });
        }

        /// <summary>연출 없이 바로 원래대로 (씬이 내려갈 때 등).</summary>
        public void ResetNow()
        {
            ++_version;
            StopRoutine();
            if (!IsInPlace) return;
            MoveCreatureHome();
            PlayPlayer(IdleHash, 0f);
            IsSitting = false;
            IsInPlace = false;
            SetPlayerControl(true);
        }

        private void OnDisable() => ResetNow();

        private void Cover(Action covered, Action done)
        {
            if (_fade != null && _config != null)
            {
                _fade.Cover(_config.SeatFadeOutSeconds, _config.SeatHoldSeconds, _config.SeatFadeInSeconds, () =>
                {
                    covered?.Invoke();
                    if (_camera != null) _camera.Snap();
                }, done);
                return;
            }
            covered?.Invoke();
            if (_camera != null) _camera.Snap();
            done?.Invoke();
        }

        // 동작을 틀고 Controller가 target 상태에 머물 때까지(또는 시간 초과) 기다린다.
        private IEnumerator PlayAndWait(CharacterActionId action, int target, Action done)
        {
            if (_playerAnimator != null)
            {
                if (_actionConfig != null) _playerAnimator.SetFloat(ActionSpeedHash, _actionConfig.SpeedFor(action));
                PlayPlayer(Animator.StringToHash(action.ToString()), _actionConfig != null ? _actionConfig.EnterBlendSeconds : 0.2f);
                float timeout = _config != null ? _config.SeatActionTimeoutSeconds : 3f;
                yield return null;
                for (float t = 0f; t < timeout; t += Time.unscaledDeltaTime)
                {
                    if (!_playerAnimator.IsInTransition(0) && _playerAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash == target) break;
                    yield return null;
                }
                // 시간이 넘었으면 목표 상태로 바로
                if (_playerAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash != target) PlayPlayer(target, 0f);
            }
            _routine = null;
            done?.Invoke();
        }

        private void PlayPlayer(int stateHash, float blend)
        {
            if (_playerAnimator == null || !_playerAnimator.isActiveAndEnabled) return;
            if (blend > 0f) _playerAnimator.CrossFadeInFixedTime(stateHash, blend, 0);
            else _playerAnimator.Play(stateHash, 0, 0f);
        }

        // 앉아 있는 동안 이동을 끄고, 음성·키 주문 손 동작은 상체로만.
        private void SetPlayerControl(bool free)
        {
            if (_playerMover != null) _playerMover.enabled = free;
            if (_playerPresenter != null) _playerPresenter.UpperBodyOnly = !free;
        }

        private void MovePlayer(Transform spot)
        {
            if (_player == null || spot == null) return;
            var controller = _player.GetComponent<CharacterController>();
            bool wasEnabled = controller != null && controller.enabled;
            if (wasEnabled) controller.enabled = false; // CharacterController는 켜진 채로 옮기면 다음 Move에서 되돌린다
            _player.SetPositionAndRotation(spot.position, spot.rotation);
            if (wasEnabled) controller.enabled = true;
        }

        private void MoveCreature(Transform spot)
        {
            if (_creature == null || spot == null) return;
            _creature.SetPositionAndRotation(spot.position, spot.rotation);
        }

        private void MoveCreatureHome()
        {
            if (_creature == null) return;
            _creature.SetPositionAndRotation(_creatureHomePosition, _creatureHomeRotation);
            if (_creatureReactions != null) _creatureReactions.PlayState(_creatureReactions.IdleState);
        }

        private void StopRoutine()
        {
            if (_routine == null) return;
            StopCoroutine(_routine);
            _routine = null;
        }
    }
}
