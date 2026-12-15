// 모든 도안이 함께 쓰는 바깥 원과 안쪽 모양을 나눈다. 도안과 그린 그림에 같은 규칙을 써서 원·안쪽을 따로 채점할 수 있게 한다.
// 점 대부분이 원 띠 안에 있는 획은 원, 한 획으로 원을 그리다 안쪽으로 이어진 경우는 원 띠를 길게(각도) 따라간 구간만 원으로 떼어 낸다.
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.SpellDrawing
{
    public sealed class SharedCircleSplitter
    {
        private readonly Vector2 _center;
        private readonly float _radius;
        private readonly float _band;
        private readonly float _strokeRatio;
        private readonly float _minArcRadians;
        private const float DensifyStep = 0.01f; // 점이 듬성한 획(도안의 꼭짓점만 있는 선)도 띠 판정이 맞게 촘촘히 채운 뒤 나눈다

        /// <param name="band">원 띠 두께의 절반 (반지름 ± band 안이면 원 위의 점)</param>
        /// <param name="strokeRatio">획의 점 중 이 비율 이상이 원 띠 안이면 그 획 전체를 원으로 본다</param>
        /// <param name="minArcDegrees">섞인 획에서 원 띠를 이 각도 이상 따라간 구간만 원으로 떼어 낸다</param>
        public SharedCircleSplitter(Vector2 center, float radius, float band, float strokeRatio, float minArcDegrees)
        {
            _center = center;
            _radius = radius;
            _band = Mathf.Max(0.001f, band);
            _strokeRatio = Mathf.Clamp01(strokeRatio);
            _minArcRadians = Mathf.Max(0f, minArcDegrees) * Mathf.Deg2Rad;
        }

        public Vector2 Center => _center;
        public float Radius => _radius;

        public bool IsOnRing(Vector2 point) => Mathf.Abs(Vector2.Distance(point, _center) - _radius) <= _band;

        public void Split(StrokeSet strokes, out StrokeSet circle, out StrokeSet inner)
        {
            var circleList = new List<IReadOnlyList<Vector2>>();
            var innerList = new List<IReadOnlyList<Vector2>>();
            if (strokes != null)
            {
                for (int s = 0; s < strokes.StrokeCount; s++)
                    SplitStroke(strokes.GetStroke(s), circleList, innerList);
            }
            circle = new StrokeSet(circleList);
            inner = new StrokeSet(innerList);
        }

        private void SplitStroke(IReadOnlyList<Vector2> source, List<IReadOnlyList<Vector2>> circle, List<IReadOnlyList<Vector2>> inner)
        {
            var stroke = Densify(source);
            int onRing = 0;
            for (int i = 0; i < stroke.Count; i++)
                if (IsOnRing(stroke[i])) onRing++;
            if (stroke.Count > 0 && onRing >= _strokeRatio * stroke.Count)
            {
                circle.Add(stroke);
                return;
            }

            // 섞인 획: 원 띠 위 연속 구간 중 충분히 긴(각도) 것만 원으로, 나머지는 안쪽 조각으로.
            var piece = new List<Vector2>();
            bool pieceOnRing = false;
            for (int i = 0; i < stroke.Count; i++)
            {
                bool ring = IsOnRing(stroke[i]);
                if (piece.Count > 0 && ring != pieceOnRing)
                {
                    Flush(piece, pieceOnRing, circle, inner);
                    piece = new List<Vector2>();
                }
                pieceOnRing = ring;
                piece.Add(stroke[i]);
            }
            if (piece.Count > 0) Flush(piece, pieceOnRing, circle, inner);
        }

        private void Flush(List<Vector2> piece, bool onRing, List<IReadOnlyList<Vector2>> circle, List<IReadOnlyList<Vector2>> inner)
        {
            if (onRing && ArcSpan(piece) >= _minArcRadians) circle.Add(piece);
            else inner.Add(piece);
        }

        private static List<Vector2> Densify(IReadOnlyList<Vector2> stroke)
        {
            var dense = new List<Vector2>(stroke.Count);
            for (int i = 0; i < stroke.Count; i++)
            {
                if (i > 0)
                {
                    Vector2 a = stroke[i - 1], b = stroke[i];
                    int steps = Mathf.FloorToInt(Vector2.Distance(a, b) / DensifyStep);
                    for (int k = 1; k < steps; k++) dense.Add(Vector2.Lerp(a, b, k / (float)steps));
                }
                dense.Add(stroke[i]);
            }
            return dense;
        }

        // 중심에서 본 각도 변화량의 합 (조각이 원을 얼마나 따라갔는지).
        private float ArcSpan(List<Vector2> points)
        {
            float total = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = points[i - 1] - _center;
                Vector2 b = points[i] - _center;
                total += Mathf.Abs(Vector2.SignedAngle(a, b)) * Mathf.Deg2Rad;
            }
            return total;
        }
    }
}
