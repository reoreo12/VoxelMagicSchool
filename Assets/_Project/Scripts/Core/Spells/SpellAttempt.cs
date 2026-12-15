// 시전 시도 한 번의 판정 결과 (불변). HUD·시험·디버그 표시·기록이 읽는다.
using System.Collections.Generic;

namespace VoxelMagic.Core
{
    public sealed class SpellAttempt
    {
        public SpellAttempt(SpellInputKind input, string transcript, SpellDefinition best, float similarity,
            IReadOnlyList<SpellCandidate> candidates, SpellCastOutcome outcome)
        {
            Input = input;
            Transcript = transcript ?? string.Empty;
            Best = best;
            Similarity = similarity;
            Candidates = candidates ?? new List<SpellCandidate>();
            Outcome = outcome;
        }

        public SpellInputKind Input { get; }
        public string Transcript { get; }
        /// <summary>가장 가까운 주문 (후보가 없으면 null). 실패여도 채워져 있다.</summary>
        public SpellDefinition Best { get; }
        /// <summary>Best의 유사도 0~1 (시험 점수에 쓴다).</summary>
        public float Similarity { get; }
        public IReadOnlyList<SpellCandidate> Candidates { get; }
        public SpellCastOutcome Outcome { get; }
        public bool Succeeded => Outcome == SpellCastOutcome.Success;
    }
}
