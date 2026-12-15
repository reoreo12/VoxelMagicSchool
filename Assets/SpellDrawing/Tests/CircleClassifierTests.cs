// 게임 연결용 추가 기능 테스트: 공유 바깥 원 나누기, 여러 도안 분류(원·안쪽 가중 합), 일찍 끝내기, 판정 없이 끝내기.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace VoxelMagic.SpellDrawing.Tests
{
    public sealed class CircleClassifierTests
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private static SharedCircleSplitter Splitter() => new SharedCircleSplitter(Center, 0.4f, 0.05f, 0.8f, 90f);

        private static Vector2[] Circle(float radius = 0.4f, int segments = 72)
        {
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI * 2f / segments;
                points[i] = Center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
            return points;
        }

        private static Vector2[] Square(float half) => new[]
        {
            Center + new Vector2(-half, -half), Center + new Vector2(half, -half),
            Center + new Vector2(half, half), Center + new Vector2(-half, half), Center + new Vector2(-half, -half)
        };

        // 꼭짓점이 원에 닿는 삼각형 (자리표시 도안과 같은 모양)
        private static Vector2[] Triangle() => new List<Vector2>(PlaceholderTemplateFactory.CreateDefault().GetStroke(1)).ToArray();

        private SpellTemplate Template(string id, params Vector2[][] strokes)
        {
            var template = ScriptableObject.CreateInstance<SpellTemplate>();
            template.SetData(id, id, new StrokeSet(strokes), Color.white);
            _created.Add(template);
            return template;
        }

        private static SpellCircleClassifier Classifier(SharedCircleSplitter splitter = null)
            => new SpellCircleClassifier(new SpellJudge(new ChamferSimilarityMetric()), splitter ?? Splitter(), 0.2f, 64, 0.08f);

        [Test]
        public void Splitter_SeparatesSharedCircleFromInnerShape()
        {
            Splitter().Split(new StrokeSet(new[] { Circle(), Square(0.15f) }), out var circle, out var inner);
            Assert.AreEqual(1, circle.StrokeCount);
            Assert.AreEqual(1, inner.StrokeCount);
        }

        [Test]
        public void Splitter_KeepsInnerShapeTouchingTheRingAsInner()
        {
            // 꼭짓점이 원 위에 있는 삼각형도 원으로 빠지지 않는다 (원을 짧게만 스침)
            Splitter().Split(new StrokeSet(new[] { Circle(), Triangle() }), out var circle, out var inner);
            Assert.AreEqual(1, circle.StrokeCount, "원 획 하나만 원");
            Assert.Greater(inner.TotalLength, 1.5f, "삼각형 둘레(약 2.1) 대부분이 안쪽에 남아야 함");
        }

        [Test]
        public void Splitter_CutsCircleOutOfOneContinuousStroke()
        {
            // 원을 한 바퀴 그린 뒤 펜을 떼지 않고 안쪽 사각형으로 이어 그린 획
            var joined = new List<Vector2>(Circle());
            joined.AddRange(Square(0.15f));
            Splitter().Split(new StrokeSet(new[] { joined.ToArray() }), out var circle, out var inner);
            Assert.AreEqual(1, circle.StrokeCount);
            Assert.Greater(circle.TotalLength, 2.3f, "원 둘레(약 2.5) 대부분");
            Assert.Greater(inner.TotalLength, 1.0f, "사각형 둘레(1.2) 대부분");
        }

        [Test]
        public void Classify_PicksTheTemplateWithTheSameInnerShape()
        {
            var triangle = Template("triangle", Circle(), Triangle());
            var square = Template("square", Circle(), Square(0.15f));
            var drawn = new StrokeSet(new[] { Circle(0.39f), Square(0.14f) });

            var matches = Classifier().Classify(drawn, new[] { triangle, square });
            Assert.AreEqual("square", matches[0].TemplateId);
            Assert.IsTrue(matches[0].IsSplit);
            Assert.Greater(matches[0].Score, 0.75f);
            Assert.Less(matches[1].Score, 0.5f);
        }

        [Test]
        public void Classify_CircleOnlyScoresLowWhenSplit()
        {
            var square = Template("square", Circle(), Square(0.15f));
            var drawn = new StrokeSet(new[] { Circle() });

            var split = Classifier().Score(drawn, square.Strokes, square.Id);
            Assert.AreEqual(1f, split.CircleScore, 0.01f);
            Assert.AreEqual(0f, split.InnerScore, 0.01f);
            Assert.AreEqual(0.2f, split.Score, 0.01f, "원만 그리면 원 비중(0.2)만 받는다");
        }

        [Test]
        public void Classify_TemplateWithoutCircleUsesWholeScore()
        {
            var lone = Template("square_only", Square(0.2f));
            var match = Classifier().Score(new StrokeSet(new[] { Square(0.2f) }), lone.Strokes, lone.Id);
            Assert.IsFalse(match.IsSplit);
            Assert.AreEqual(match.WholeScore, match.Score, 1e-5f);
            Assert.Greater(match.Score, 0.99f);
        }

        private DrawingSession Session(SpellTemplate template)
        {
            var sessionSettings = ScriptableObject.CreateInstance<DrawingSessionSettings>();
            var judgeSettings = ScriptableObject.CreateInstance<JudgeSettings>();
            _created.Add(sessionSettings);
            _created.Add(judgeSettings);
            return new DrawingSession(sessionSettings, judgeSettings, new SpellJudge(new ChamferSimilarityMetric()), template);
        }

        [Test]
        public void FinishNow_EndsDrawingImmediately()
        {
            var session = Session(Template("t", Circle()));
            AttemptRecord completed = null;
            session.AttemptCompleted += r => completed = r;
            session.Start(15f, false);
            Assert.AreEqual(DrawingState.Drawing, session.State, "카운트다운 없이 바로 그리기");
            session.BeginStroke(new Vector2(0.5f, 0.9f));
            session.AddPoint(new Vector2(0.6f, 0.8f));
            session.EndStroke();
            Assert.IsTrue(session.FinishNow());
            Assert.AreEqual(DrawingState.Result, session.State);
            Assert.IsNotNull(completed);
        }

        [Test]
        public void FinishNow_IsIgnoredDuringCountdown()
        {
            var session = Session(Template("t", Circle()));
            session.Start(15f, true);
            Assert.IsFalse(session.FinishNow());
            Assert.AreEqual(DrawingState.Countdown, session.State);
        }

        [Test]
        public void JudgeDisabled_StartsWithoutTemplateAndReportsStrokes()
        {
            var session = Session(null);
            Assert.IsFalse(session.CanStart, "판정이 켜져 있으면 도안 없이 시작할 수 없다");
            session.SetJudgeEnabled(false);
            StrokeSet finished = null;
            AttemptRecord completed = null;
            session.StrokesFinished += (s, sec) => finished = s;
            session.AttemptCompleted += r => completed = r;

            Assert.IsTrue(session.Start(5f, false));
            Assert.AreEqual(5f, session.TimeLimit);
            session.BeginStroke(new Vector2(0.2f, 0.2f));
            session.AddPoint(new Vector2(0.8f, 0.8f));
            session.EndStroke();
            Assert.IsTrue(session.FinishNow());

            Assert.IsNotNull(finished);
            Assert.AreEqual(1, finished.StrokeCount);
            Assert.IsNull(completed, "판정을 껐으면 판정 기록을 만들지 않는다");
            Assert.AreEqual(DrawingState.Idle, session.State);
            Assert.IsTrue(session.CanStart);
        }
    }
}
