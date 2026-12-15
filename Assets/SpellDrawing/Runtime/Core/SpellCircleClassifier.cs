// 그린 그림을 여러 도안과 비교해 점수 높은 순으로 돌려준다 (게임의 마법진 분류).
// 공유 바깥 원이 있는 도안은 원·안쪽을 따로 채점해 가중 합(기본 원 20% + 안쪽 80%)을 점수로 쓰고, 원이 없는 도안은 전체를 한 번에 비교한다.
using System.Collections.Generic;

namespace VoxelMagic.SpellDrawing
{
    /// <summary>도안 하나와의 비교 결과.</summary>
    public sealed class CircleMatch
    {
        public CircleMatch(string templateId, float score, JudgeResult whole, JudgeResult circle, JudgeResult inner)
        {
            TemplateId = templateId;
            Score = score;
            Whole = whole;
            Circle = circle;
            Inner = inner;
        }

        public string TemplateId { get; }
        /// <summary>판정에 쓰는 점수 0~1 (원·안쪽 가중 합, 나누지 못하면 전체 점수).</summary>
        public float Score { get; }
        /// <summary>원·안쪽을 나누지 않고 한 번에 비교한 결과 (비교·기록용).</summary>
        public JudgeResult Whole { get; }
        /// <summary>바깥 원끼리 비교 (나누지 않았으면 null).</summary>
        public JudgeResult Circle { get; }
        /// <summary>안쪽 모양끼리 비교 (나누지 않았으면 null).</summary>
        public JudgeResult Inner { get; }
        public bool IsSplit => Circle != null && Inner != null;
        public float CircleScore => Circle?.Similarity ?? 0f;
        public float InnerScore => Inner?.Similarity ?? 0f;
        public float WholeScore => Whole?.Similarity ?? 0f;
    }

    public sealed class SpellCircleClassifier
    {
        private readonly SpellJudge _judge;
        private readonly SharedCircleSplitter _splitter;
        private readonly float _circleWeight;
        private readonly int _resampleCount;
        private readonly float _tolerance;

        /// <param name="splitter">null이면 원·안쪽을 나누지 않고 전체만 비교 (프로토타입 방식)</param>
        /// <param name="circleWeight">원 점수 비중 0~1 (나머지는 안쪽)</param>
        public SpellCircleClassifier(SpellJudge judge, SharedCircleSplitter splitter, float circleWeight, int resampleCount, float tolerance)
        {
            _judge = judge;
            _splitter = splitter;
            _circleWeight = circleWeight < 0f ? 0f : (circleWeight > 1f ? 1f : circleWeight);
            _resampleCount = resampleCount;
            _tolerance = tolerance;
        }

        /// <summary>도안마다 점수를 매겨 높은 순으로.</summary>
        public List<CircleMatch> Classify(StrokeSet drawn, IEnumerable<SpellTemplate> templates)
        {
            var list = new List<CircleMatch>();
            if (templates != null)
                foreach (var template in templates)
                    if (template != null) list.Add(Score(drawn, template.Strokes, template.Id));
            list.Sort((a, b) => b.Score.CompareTo(a.Score));
            return list;
        }

        public CircleMatch Score(StrokeSet drawn, StrokeSet template, string templateId)
        {
            drawn = drawn ?? StrokeSet.Empty;
            var whole = _judge.Judge(drawn, template, _resampleCount, _tolerance);
            if (_splitter == null) return new CircleMatch(templateId, whole.Similarity, whole, null, null);

            _splitter.Split(template, out var templateCircle, out var templateInner);
            if (templateCircle.IsEmpty || templateInner.IsEmpty)
                return new CircleMatch(templateId, whole.Similarity, whole, null, null);

            _splitter.Split(drawn, out var drawnCircle, out var drawnInner);
            var circle = _judge.Judge(drawnCircle, templateCircle, _resampleCount, _tolerance);
            var inner = _judge.Judge(drawnInner, templateInner, _resampleCount, _tolerance);
            float score = _circleWeight * circle.Similarity + (1f - _circleWeight) * inner.Similarity;
            return new CircleMatch(templateId, score, whole, circle, inner);
        }
    }
}
