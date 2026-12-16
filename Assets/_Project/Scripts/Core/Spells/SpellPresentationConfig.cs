// 주문 시전 연출 값: 시전 동안 꺼낼 지팡이, 지팡이 끝 빛(유지 중 은은한 깜빡임 · 뻗는 순간 번쩍)의 색·밝기·크기·시간.
// 동작 재생 속도·섞기는 CharacterActionConfig, 클립 구간은 ClipImportPlan에 있다.
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Spells/Presentation Config", fileName = "SpellPresentationConfig")]
    public sealed class SpellPresentationConfig : ScriptableObject
    {
        [Header("지팡이")]
        [Tooltip("시전하는 동안 손에 꺼낼 도구 (그 도구의 장착물을 씀). 이미 들고 있으면 그대로")]
        [SerializeField] private ToolDefinition _wand;

        [Header("지팡이 끝 빛")]
        [SerializeField] private Color _glowColor = new Color(0.65f, 0.85f, 1f);
        [Tooltip("유지 중 점광원 밝기·범위")]
        [SerializeField, Min(0f)] private float _holdIntensity = 1.5f;
        [SerializeField, Min(0f)] private float _holdRange = 1.2f;
        [Tooltip("유지 중 깜빡임 (초당 횟수, 밝기 흔들림 비율 0~1)")]
        [SerializeField, Min(0f)] private float _pulseSpeed = 3f;
        [SerializeField, Range(0f, 1f)] private float _pulseAmount = 0.3f;
        [Tooltip("뻗는 순간 번쩍임 밝기·범위·사라지는 시간(초)")]
        [SerializeField, Min(0f)] private float _flashIntensity = 6f;
        [SerializeField, Min(0f)] private float _flashRange = 3f;
        [SerializeField, Min(0.01f)] private float _flashSeconds = 0.4f;
        [Tooltip("빛 그림 크기 (월드 단위, 유지 / 번쩍)")]
        [SerializeField, Min(0f)] private float _haloHoldSize = 0.3f;
        [SerializeField, Min(0f)] private float _haloFlashSize = 0.8f;
        [Tooltip("손을 올리고 빛이 차오르는 시간(초)")]
        [SerializeField, Min(0f)] private float _fadeInSeconds = 0.3f;

        [Header("마법진")]
        [Tooltip("마법진 내리찍기 동작 동안 지팡이를 꺼낼지 (기본: 맨손으로 바닥을 짚음)")]
        [SerializeField] private bool _circleShowsWand;

        public ToolDefinition Wand => _wand;
        public bool CircleShowsWand => _circleShowsWand;
        public AttachmentDefinition WandAttachment => _wand != null ? _wand.Attachment : null;
        public Color GlowColor => _glowColor;
        public float HoldIntensity => _holdIntensity;
        public float HoldRange => _holdRange;
        public float PulseSpeed => _pulseSpeed;
        public float PulseAmount => _pulseAmount;
        public float FlashIntensity => _flashIntensity;
        public float FlashRange => _flashRange;
        public float FlashSeconds => _flashSeconds;
        public float HaloHoldSize => _haloHoldSize;
        public float HaloFlashSize => _haloFlashSize;
        public float FadeInSeconds => _fadeInSeconds;
    }
}
