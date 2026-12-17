// 주문 하나의 과외 데이터 (DESIGN_TUTORING 5-1): 설명 대사, 시범, 차례 목록, 칭찬 대사. 판정 방식은 주문 데이터(입력 종류·자유 그리기)에서 정한다.
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Tutoring/Lesson", fileName = "Lesson_")]
    public sealed class TutoringLesson : ScriptableObject
    {
        [SerializeField] private SpellDefinition _spell;
        [Tooltip("과외를 처음 시작할 때 크리처가 하는 설명 (원래 용도 개그 등)")]
        [SerializeField, TextArea(1, 3)] private string[] _introLines = new string[0];
        [Tooltip("시범 대사. 음성 주문은 {0} 자리에 주문 말이 들어간다")]
        [SerializeField, TextArea(1, 2)] private string _demoLine = "따라 해 봐. 「{0}」";
        [Tooltip("시범으로 보여 줄 도안 id (마법진만). 비우면 주문의 도안")]
        [SerializeField] private string _demoTemplateId;
        [Tooltip("플레이어 차례 순서. 음성은 보통 1차(가이드) → 2차(가이드 없음), 마법진은 한 번")]
        [SerializeField] private List<TutoringTurn> _turns = new List<TutoringTurn> { new TutoringTurn(true) };
        [Tooltip("배웠을 때 칭찬 대사")]
        [SerializeField, TextArea(1, 2)] private string[] _praiseLines = new string[0];

        public SpellDefinition Spell => _spell;
        public string Id => _spell != null ? _spell.Id : name;
        public bool IsVoice => _spell != null && _spell.InputKind == SpellInputKind.Voice;
        public IReadOnlyList<string> IntroLines => _introLines;
        public IReadOnlyList<TutoringTurn> Turns => _turns;
        public int TurnCount => _turns.Count;
        public IReadOnlyList<string> PraiseLines => _praiseLines;

        /// <summary>시범 대사 (음성 주문은 주문 말을 넣어서).</summary>
        public string DemoLine
        {
            get
            {
                if (string.IsNullOrEmpty(_demoLine)) return null;
                return _spell != null && _demoLine.Contains("{0}") ? string.Format(_demoLine, _spell.Phrase) : _demoLine;
            }
        }

        /// <summary>시범 도안 id: 따로 적은 것 → 주문의 도안 (음성 주문이면 null).</summary>
        public string DemoTemplateId
        {
            get
            {
                if (!string.IsNullOrEmpty(_demoTemplateId)) return _demoTemplateId;
                return _spell != null && !string.IsNullOrEmpty(_spell.TemplateId) ? _spell.TemplateId : null;
            }
        }
    }
}
