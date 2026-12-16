// 아바타 Animator에 상태별 재생 속도(AvatarSetup 값 × 장면 이동 설정의 배율)를 매 프레임 넣고, 머리 뼈 크기(AvatarSetup.HeadScale)도 맞춘다.
// 복도·텃밭 공용. 플레이 중 값을 바꾸면 바로 보인다. 배율 설정을 비우면 AvatarSetup 값 그대로.
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(Animator))]
    public sealed class AvatarAnimationSpeed : MonoBehaviour
    {
        private static readonly CharacterStateId[] States = { CharacterStateId.Idle, CharacterStateId.Walk, CharacterStateId.Run };

        [SerializeField] private AvatarSetup _setup;
        [SerializeField] private Animator _animator;
        [Tooltip("장면별 재생 배율 (비우면 1)")]
        [SerializeField] private CharacterMoveConfig _moveConfig;

        private int[] _parameters;
        private Transform _head;

        private void Awake()
        {
            _parameters = new int[States.Length];
            for (int i = 0; i < States.Length; i++)
                _parameters[i] = Animator.StringToHash(AvatarSetup.SpeedParameter(States[i]));
            if (_animator != null && _animator.isHuman) _head = _animator.GetBoneTransform(HumanBodyBones.Head);
        }

        private void Update()
        {
            if (_setup == null) return;
            for (int i = 0; i < States.Length; i++)
            {
                float speed = _setup.SpeedFor(States[i]) * (_moveConfig != null ? _moveConfig.AnimationScaleFor(States[i]) : 1f);
                // 속도 치트가 켜지면 걷기·달리기 재생도 같은 배율로 (발 미끄러짐 줄이기)
                if (States[i] != CharacterStateId.Idle) speed *= MoveSpeedCheat.Multiplier;
                _animator.SetFloat(_parameters[i], speed);
            }
        }

        // Humanoid 애니메이션은 뼈 크기를 건드리지 않으므로 애니메이션 뒤에 머리 크기만 맞춘다 (머리에 단 장착물도 같이 커지고 작아짐).
        private void LateUpdate()
        {
            if (_setup == null || _head == null) return;
            float s = _setup.HeadScale;
            if (_head.localScale.x != s) _head.localScale = new Vector3(s, s, s);
        }
    }
}
