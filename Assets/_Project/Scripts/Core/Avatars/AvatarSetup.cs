// 아바타 한 벌의 데이터: 모델, 목표 키, Idle/Walk/Run 클립과 상태별 재생 속도, 동작(낚시·물 주기·주문·마법진) 클립, 생성된 Controller(공용 Controller의 Override)·프리팹.
// 새 아바타는 메뉴(VoxelMagic/아바타/1. 선택한 캐릭터 모델 준비)가 이 에셋을 만들고, 재생 속도는 플레이 중 바꿔도 바로 반영된다.
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Avatar Setup", fileName = "AvatarSetup")]
    public sealed class AvatarSetup : ScriptableObject
    {
        [Header("모델")]
        [Tooltip("Art/Characters/<이름>/ 의 Humanoid FBX")]
        [SerializeField] private GameObject _model;
        [Tooltip("임포트 배율을 이 키(유닛)에 맞춰 계산한다")]
        [SerializeField, Min(0.1f)] private float _targetHeight = 1.6f;
        [SerializeField, Min(0.01f)] private float _colliderRadius = 0.25f;
        [Tooltip("머리 뼈 크기 배율, 머리 뼈 축 기준 x = 좌우(귀~귀), y = 위아래, z = 앞뒤(얼굴~뒤통수). (1,1,1) = 모델 그대로. 플레이 중 바꾸면 바로 보임")]
        [SerializeField] private Vector3 _headScale = Vector3.one;

        [Header("상태별 클립 (Humanoid)")]
        [SerializeField] private AnimationClip _idle;
        [SerializeField] private AnimationClip _walk;
        [SerializeField] private AnimationClip _run;

        [Header("상태별 재생 속도 (플레이 중 바로 반영)")]
        [SerializeField, Range(0.1f, 3f)] private float _idleSpeed = 1f;
        [SerializeField, Range(0.1f, 3f)] private float _walkSpeed = 1f;
        [SerializeField, Range(0.1f, 3f)] private float _runSpeed = 1f;

        [Header("동작 클립 (Humanoid, 비우면 그 동작은 공용 Controller의 빈 클립)")]
        [SerializeField] private AnimationClip _fishCast;
        [SerializeField] private AnimationClip _fishWait;
        [SerializeField] private AnimationClip _fishReel;
        [Tooltip("올리기를 뒤집은 클립 (메뉴 '동작 클립 준비'가 만듦)")]
        [SerializeField] private AnimationClip _fishReelBack;
        [Tooltip("던지기를 뒤집은 클립")]
        [SerializeField] private AnimationClip _fishHook;
        [SerializeField] private AnimationClip _water;
        [Tooltip("주문: 손 당기기 / 유지(반복) / 뻗기 / 되돌리기(당기기를 뒤집은 클립)")]
        [SerializeField] private AnimationClip _spellRaise;
        [SerializeField] private AnimationClip _spellHold;
        [SerializeField] private AnimationClip _spellRelease;
        [SerializeField] private AnimationClip _spellLower;
        [Tooltip("마법진: 바닥 내리찍기 / 일어나기(내리찍기를 뒤집은 클립)")]
        [SerializeField] private AnimationClip _circleCast;
        [SerializeField] private AnimationClip _circleRise;
        [Tooltip("불꽃 마법진: 손을 머리 위로 뻗어 쏘아 올리기")]
        [SerializeField] private AnimationClip _fireworkCast;
        [Tooltip("바닥에 앉기 / 앉아 있기(반복) / 일어나기 (메뉴 '앉기 동작 클립 준비')")]
        [SerializeField] private AnimationClip _sitDown;
        [SerializeField] private AnimationClip _sitIdle;
        [SerializeField] private AnimationClip _standUp;

        [Header("2D 버전 (있으면 복도에서 2D/3D 전환)")]
        [SerializeField] private SpriteCharacterSet _sprites;

        [Header("소켓 (손 등 장착 위치, 아바타별 보정)")]
        [SerializeField] private SocketProfile _socketProfile;

        [Header("생성됨 (메뉴 3)")]
        [SerializeField] private RuntimeAnimatorController _controller;
        [SerializeField] private GameObject _characterPrefab;

        public GameObject Model => _model;
        public float TargetHeight => _targetHeight;
        public Vector3 HeadScale => _headScale;
        public float ColliderRadius => _colliderRadius;
        public SpriteCharacterSet Sprites => _sprites;
        public SocketProfile SocketProfile => _socketProfile;
        public RuntimeAnimatorController Controller => _controller;
        public GameObject CharacterPrefab => _characterPrefab;

        public AnimationClip ClipFor(CharacterStateId state) =>
            state == CharacterStateId.Run ? _run : state == CharacterStateId.Walk ? _walk : _idle;

        public AnimationClip ActionClip(CharacterActionId action)
        {
            switch (action)
            {
                case CharacterActionId.FishCast: return _fishCast;
                case CharacterActionId.FishWait: return _fishWait;
                case CharacterActionId.FishReel: return _fishReel;
                case CharacterActionId.FishReelBack: return _fishReelBack;
                case CharacterActionId.FishHook: return _fishHook;
                case CharacterActionId.Water: return _water;
                case CharacterActionId.SpellRaise: return _spellRaise;
                case CharacterActionId.SpellHold: return _spellHold;
                case CharacterActionId.SpellRelease: return _spellRelease;
                case CharacterActionId.SpellLower: return _spellLower;
                case CharacterActionId.CircleCast: return _circleCast;
                case CharacterActionId.CircleRise: return _circleRise;
                case CharacterActionId.FireworkCast: return _fireworkCast;
                case CharacterActionId.SitDown: return _sitDown;
                case CharacterActionId.SitIdle: return _sitIdle;
                case CharacterActionId.StandUp: return _standUp;
                default: return null;
            }
        }

        public float SpeedFor(CharacterStateId state) =>
            state == CharacterStateId.Run ? _runSpeed : state == CharacterStateId.Walk ? _walkSpeed : _idleSpeed;

        /// <summary>Animator Controller에서 상태별 재생 속도를 받는 float 파라미터 이름.</summary>
        public static string SpeedParameter(CharacterStateId state) => state + "Speed";
    }
}
