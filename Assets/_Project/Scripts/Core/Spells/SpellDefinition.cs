// 주문 하나의 데이터 (음성·마법진 공통). 인식 목표 글자, 도안 id, 효과 종류·크기·지속 시간(게임 분)을 코드 대신 여기서 조절한다.
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Spells/Spell Definition", fileName = "Spell_")]
    public sealed class SpellDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private SpellInputKind _inputKind = SpellInputKind.Voice;
        [Tooltip("음성 주문: 인식 목표 글자 (예: 빛나라)")]
        [SerializeField] private string _phrase;
        [Tooltip("마법진 주문: 도안 id (SpellDrawing의 SpellTemplate.Id). 음성 주문은 비움")]
        [SerializeField] private string _templateId;
        [Tooltip("마법진 주문: 도안 없이 무엇을 그려도 되는 자유 그리기 (불꽃)")]
        [SerializeField] private bool _freeDraw;
        [Tooltip("일상 루프에서 시전할 수 있는지. 끄면 장면이 지정할 때만 (불꽃)")]
        [SerializeField] private bool _everydayCastable = true;
        [Tooltip("마법진 그리기 제한 시간 (초). 0이면 설정 기본(15초)")]
        [SerializeField, Min(0f)] private float _drawTimeLimit;
        [Tooltip("켜면 제한 시간 없이 C로 끝낼 때까지 그림 (불꽃처럼 자유 그리기, 사용자 결정 2026-12-16)")]
        [SerializeField] private bool _noDrawTimeLimit;
        [Tooltip("마법진 성공 때 캐릭터 동작 (CircleCast = 바닥 내리찍기, FireworkCast = 손을 머리 위로 뻗기)")]
        [SerializeField] private CharacterActionId _circleAction = CharacterActionId.CircleCast;
        [SerializeField] private SpellEffectKind _effectKind;
        [SerializeField] private SpellTargetRule _targetRule = SpellTargetRule.Self;
        [Tooltip("지속 시간 (게임 분). 0이면 한 번 터지고 끝나는 효과")]
        [SerializeField, Min(0f)] private float _durationMinutes = 30f;
        [Tooltip("끝나기 몇 게임 분 전부터 '끝나 감' (숨어라 깜빡임 등)")]
        [SerializeField, Min(0f)] private float _endingSoonMinutes = 5f;
        [Tooltip("효과 크기 (느려져라: 속도 배율, 빛나라: 빛 세기, 숨어라: 몸 투명도)")]
        [SerializeField] private float _magnitude = 1f;
        [Tooltip("효과 범위 (m). 빛나라 빛 범위, 찾아라 탐색 범위")]
        [SerializeField, Min(0f)] private float _range = 6f;
        [Tooltip("과외에서 배우기로 한 날 (참고용)")]
        [SerializeField, Min(1)] private int _learnDay = 1;
        [SerializeField] private Sprite _icon;
        [Tooltip("스킬 HUD 자세히 패널의 설명 (두세 줄)")]
        [SerializeField, TextArea(2, 4)] private string _description;
        [Tooltip("아이콘 그림이 없을 때의 임시 글자 아이콘: 바탕색, 글자 (비우면 이름 첫 글자)")]
        [SerializeField] private Color _placeholderColor = new Color(0.45f, 0.4f, 0.75f);
        [SerializeField] private string _placeholderLetter;

        public string Id => _id;
        public string DisplayName => string.IsNullOrEmpty(_displayName) ? _id : _displayName;
        public SpellInputKind InputKind => _inputKind;
        public string Phrase => string.IsNullOrEmpty(_phrase) ? DisplayName : _phrase;
        public string TemplateId => _templateId;
        public bool FreeDraw => _freeDraw;
        public bool EverydayCastable => _everydayCastable;
        /// <summary>마법진 그리기 제한 시간 (초, 0 = 설정 기본).</summary>
        public float DrawTimeLimit => _drawTimeLimit;
        public bool NoDrawTimeLimit => _noDrawTimeLimit;
        public CharacterActionId CircleAction => _circleAction;
        public SpellEffectKind EffectKind => _effectKind;
        public SpellTargetRule TargetRule => _targetRule;
        public float DurationMinutes => _durationMinutes;
        /// <summary>지속형 효과인지 (아니면 한 번 터지고 끝).</summary>
        public bool IsLasting => _durationMinutes > 0f;
        public float EndingSoonMinutes => _endingSoonMinutes;
        public float Magnitude => _magnitude;
        public float Range => _range;
        public int LearnDay => _learnDay;
        public Sprite Icon => _icon;
        public string Description => _description;
        public Color PlaceholderColor => _placeholderColor;
        public string PlaceholderLetter => !string.IsNullOrEmpty(_placeholderLetter) ? _placeholderLetter
            : DisplayName.Length > 0 ? DisplayName.Substring(0, 1) : "?";
    }
}
