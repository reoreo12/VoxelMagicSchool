// 판정 요청: 입력이 계산한 주문별 유사도 목록과 판정 옵션. 입력 쪽은 점수만 만들고 규칙 검사는 SpellCastJudge가 한다.
// 과외는 후보를 그날 주문 하나로 두고 RequireLearned를 꺼서 같은 판정을 쓴다.
using System.Collections.Generic;

namespace VoxelMagic.Core
{
    public readonly struct SpellCandidate
    {
        public SpellCandidate(SpellDefinition spell, float similarity)
        {
            Spell = spell;
            Similarity = similarity;
        }

        public SpellDefinition Spell { get; }
        /// <summary>0~1</summary>
        public float Similarity { get; }
    }

    public sealed class SpellCastRequest
    {
        public SpellCastRequest(SpellInputKind input, IEnumerable<SpellCandidate> candidates, string transcript = null)
        {
            Input = input;
            Candidates = candidates != null ? new List<SpellCandidate>(candidates) : new List<SpellCandidate>();
            Transcript = transcript ?? string.Empty;
        }

        public SpellInputKind Input { get; }
        public IReadOnlyList<SpellCandidate> Candidates { get; }
        /// <summary>받아쓴 글자 (음성) 또는 짧은 요약 (마법진).</summary>
        public string Transcript { get; }
        /// <summary>배운 주문만 통과 (기본). 과외는 끈다.</summary>
        public bool RequireLearned { get; set; } = true;
        /// <summary>이벤트 허용 목록 검사 (기본). 과외는 끌 수 있다.</summary>
        public bool CheckAllowList { get; set; } = true;
        /// <summary>기준값을 이 요청에서만 바꿈 (null이면 SpellConfig).</summary>
        public float? ThresholdOverride { get; set; }
        /// <summary>입력이 덧붙이는 자료 (마법진: 그린 획·도안별 점수). 판정은 읽지 않고 SpellAttempt로 그대로 넘긴다.</summary>
        public object Payload { get; set; }
        /// <summary>판정 전에 이미 정해진 실패 (무음·시간 초과·엔진 오류·취소). null이면 판정한다.</summary>
        public SpellCastOutcome? PresetOutcome { get; set; }

        /// <summary>입력 단계에서 끝난 실패 (후보 없음).</summary>
        public static SpellCastRequest Failed(SpellInputKind input, SpellCastOutcome outcome, string transcript = null)
            => new SpellCastRequest(input, null, transcript) { PresetOutcome = outcome };
    }
}
