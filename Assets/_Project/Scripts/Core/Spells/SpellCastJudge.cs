// 주문 판정 (입력 공통): 후보 중 1등 → 기준값 → 1·2등 점수 차 → 배움 → 이벤트 허용 순서로 검사한다.
// SpellDrawing 모듈의 SpellJudge(도안 유사도 계산)와 이름이 겹치지 않게 SpellCastJudge로 부른다.
namespace VoxelMagic.Core
{
    public sealed class SpellCastJudge
    {
        private readonly SpellConfig _config;

        public SpellCastJudge(SpellConfig config) => _config = config ?? throw new System.ArgumentNullException(nameof(config));

        /// <param name="learned">배운 주문 (RequireLearned가 꺼져 있으면 null 가능)</param>
        /// <param name="allow">지금 걸린 이벤트 허용 목록 (없으면 null = 모두 허용)</param>
        public SpellAttempt Judge(SpellCastRequest request, LearnedSpells learned, SpellAllowList allow)
        {
            if (request == null) throw new System.ArgumentNullException(nameof(request));
            var candidates = request.Candidates;

            SpellDefinition best = null, second = null;
            float bestScore = -1f, secondScore = -1f;
            foreach (var c in candidates)
            {
                if (c.Spell == null) continue;
                if (c.Similarity > bestScore)
                {
                    second = best; secondScore = bestScore;
                    best = c.Spell; bestScore = c.Similarity;
                }
                else if (c.Similarity > secondScore)
                {
                    second = c.Spell; secondScore = c.Similarity;
                }
            }
            float similarity = best != null ? bestScore : 0f;

            SpellAttempt Result(SpellCastOutcome outcome)
                => new SpellAttempt(request.Input, request.Transcript, best, similarity, candidates, outcome, request.Payload);

            if (request.PresetOutcome.HasValue) return Result(request.PresetOutcome.Value);
            if (best == null)
                return Result(string.IsNullOrWhiteSpace(request.Transcript) ? SpellCastOutcome.NoInput : SpellCastOutcome.LowSimilarity);

            float threshold = request.ThresholdOverride ?? _config.ThresholdFor(request.Input);
            if (similarity < threshold) return Result(SpellCastOutcome.LowSimilarity);
            float margin = _config.MarginFor(request.Input);
            if (margin > 0f && second != null && similarity - secondScore < margin)
                return Result(SpellCastOutcome.Ambiguous);
            if (request.RequireLearned && (learned == null || !learned.Has(best))) return Result(SpellCastOutcome.NotLearned);
            if (request.CheckAllowList && allow != null && !allow.Allows(best)) return Result(SpellCastOutcome.NotAllowed);
            return Result(SpellCastOutcome.Success);
        }
    }
}
