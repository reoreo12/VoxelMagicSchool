// 마법진 그리기 한 번의 조건. C키 일상 시전은 Everyday, 과외·장면은 값을 바꿔 ISpellDrawingCommands.Open으로 연다.
namespace VoxelMagic.Core
{
    public sealed class SpellDrawingRequest
    {
        public SpellDrawingGuide Guide { get; set; } = SpellDrawingGuide.OuterCircle;
        public SpellDrawingJudgeMode JudgeMode { get; set; } = SpellDrawingJudgeMode.Classify;
        /// <summary>Template·None 모드에서 쓸 주문.</summary>
        public SpellDefinition Spell { get; set; }
        /// <summary>false면 안 배운 주문도 성공 (과외).</summary>
        public bool RequireLearned { get; set; } = true;
        public bool CheckAllowList { get; set; } = true;
        public float? ThresholdOverride { get; set; }
        /// <summary>그리기 제한 시간(초). null이면 주문 값·설정 값. 무한대(float.PositiveInfinity)면 제한 없음.</summary>
        public float? TimeLimitOverride { get; set; }
        /// <summary>null이면 설정 값.</summary>
        public bool? UseCountdown { get; set; }
        /// <summary>그리는 동안 게임 시계를 멈춤 (보스전).</summary>
        public bool PauseClock { get; set; }
        /// <summary>누가 열었는지 (기록용).</summary>
        public string Cause { get; set; } = "C키";

        /// <summary>제한 시간: 요청 값 → 주문의 "제한 없음"(무한대) → 주문 값 → null(설정 기본 15초).</summary>
        public float? ResolveTimeLimit()
        {
            if (TimeLimitOverride.HasValue) return TimeLimitOverride;
            if (Spell == null) return null;
            if (Spell.NoDrawTimeLimit) return float.PositiveInfinity;
            return Spell.DrawTimeLimit > 0f ? Spell.DrawTimeLimit : (float?)null;
        }

        /// <summary>일상 C키: 바깥 원만 보이고 배운 마법진 중에서 분류.</summary>
        public static SpellDrawingRequest Everyday() => new SpellDrawingRequest();
    }
}
