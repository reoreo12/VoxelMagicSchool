// 마법진 그리기 창구(SpellDrawingPad) 테스트: 열림·단계, 그리기 중에만 획 입력이 넘어가는지, 좌표를 0~1로 자르는지, 끝내기·취소 요청.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Tests
{
    public sealed class SpellDrawingPadTests
    {
        [Test]
        public void 열면_카운트다운이고_닫으면_획이_비워진다()
        {
            var pad = new SpellDrawingPad();
            Assert.IsFalse(pad.IsOpen);
            pad.Open(new[] { new[] { Vector2.zero, Vector2.one } }, 0.35f, 15f);
            Assert.AreEqual(SpellDrawingPhase.Countdown, pad.Phase);
            Assert.IsTrue(pad.IsOpen);
            Assert.IsFalse(pad.IsAcceptingInput);
            Assert.AreEqual(1, pad.GuideStrokes.Count);
            Assert.AreEqual(15f, pad.TimeRemaining);

            pad.SetStrokes(new List<IReadOnlyList<Vector2>> { new[] { Vector2.zero } });
            pad.SetPhase(SpellDrawingPhase.Finishing);
            Assert.IsFalse(pad.IsOpen, "판정·연출을 기다리는 동안 화면은 닫힘");
            pad.SetPhase(SpellDrawingPhase.Closed);
            Assert.AreEqual(0, pad.Strokes.Count);
        }

        [Test]
        public void 획_입력은_그리기_중에만_넘어가고_0에서_1로_잘린다()
        {
            var pad = new SpellDrawingPad();
            var points = new List<Vector2>();
            pad.StrokeBegan += p => points.Add(p);
            pad.PointAdded += p => points.Add(p);
            pad.StrokeEnded += p => points.Add(p);

            pad.Open(null, 0.35f, 15f);
            pad.BeginStroke(new Vector2(0.5f, 0.5f));
            Assert.AreEqual(0, points.Count, "카운트다운 중에는 무시");

            pad.SetPhase(SpellDrawingPhase.Drawing);
            pad.BeginStroke(new Vector2(0.5f, 0.5f));
            pad.AddPoint(new Vector2(1.4f, -0.2f));
            pad.EndStroke(new Vector2(0.2f, 0.3f));
            Assert.AreEqual(3, points.Count);
            Assert.AreEqual(new Vector2(1f, 0f), points[1]);
        }

        [Test]
        public void 끝내기_취소_요청은_열려_있을_때만()
        {
            var pad = new SpellDrawingPad();
            int finish = 0, cancel = 0;
            pad.FinishRequested += () => finish++;
            pad.CancelRequested += () => cancel++;
            pad.RequestFinish();
            pad.RequestCancel();
            Assert.AreEqual(0, finish + cancel);

            pad.Open(null, 0.35f, 15f);
            pad.RequestCancel();
            pad.SetPhase(SpellDrawingPhase.Drawing);
            pad.RequestFinish();
            Assert.AreEqual(1, finish);
            Assert.AreEqual(1, cancel);
        }

        [Test]
        public void 일상_요청은_바깥_원과_분류()
        {
            var request = SpellDrawingRequest.Everyday();
            Assert.AreEqual(SpellDrawingGuide.OuterCircle, request.Guide);
            Assert.AreEqual(SpellDrawingJudgeMode.Classify, request.JudgeMode);
            Assert.IsTrue(request.RequireLearned);
            Assert.IsFalse(request.PauseClock);
        }

        [Test]
        public void 고르기는_열려_있고_잠기지_않았을_때만_요청된다()
        {
            var pad = new SpellDrawingPad();
            var a = ScriptableObject.CreateInstance<SpellDefinition>();
            var b = ScriptableObject.CreateInstance<SpellDefinition>();
            var asked = new List<int>();
            pad.SelectRequested += i => asked.Add(i);
            pad.SetChoices(new[] { a, b }, null, 5, locked: false);
            Assert.AreEqual(1, pad.SelectedIndex, "범위를 넘으면 마지막 줄");
            pad.Select(0);
            Assert.AreEqual(0, asked.Count, "닫혀 있으면 무시");

            pad.Open(null, 0.35f, 15f);
            pad.Select(1);
            Assert.AreEqual(0, asked.Count, "이미 고른 줄");
            pad.Select(0);
            pad.Select(7);
            CollectionAssert.AreEqual(new[] { 0 }, asked);
            pad.SetSelected(0, new[] { new[] { Vector2.zero } });
            Assert.AreSame(a, pad.Selected);
            Assert.AreEqual(1, pad.GuideStrokes.Count);

            pad.SetChoices(new[] { a, b }, null, 0, locked: true);
            pad.Select(1);
            Assert.AreEqual(1, asked.Count, "잠기면 무시");
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }

        [Test]
        public void 장면_규칙은_가장_최근_것이_적용되고_원인으로_내린다()
        {
            var rules = new SpellDrawingRules();
            int changed = 0;
            rules.Changed += () => changed++;
            var boss = new SpellDrawingRule { PauseClockWhileDrawing = true };
            var festival = new SpellDrawingRule { FireworkHeight = 12f };
            rules.Push("보스전", boss);
            rules.Push("축제", festival);
            Assert.AreSame(festival, rules.Current);
            rules.Push("보스전", boss); // 같은 원인은 맨 위로
            Assert.AreEqual("보스전", rules.CurrentCause);
            rules.Pop("보스전");
            Assert.AreSame(festival, rules.Current);
            rules.Pop("없는 원인");
            rules.Pop("축제");
            Assert.IsNull(rules.Current);
            Assert.AreEqual(5, changed);
        }

        [Test]
        public void 제한_시간은_요청_주문_없음_설정_순서로_정한다()
        {
            var spell = ScriptableObject.CreateInstance<SpellDefinition>();
            var request = new SpellDrawingRequest { Spell = spell };
            Assert.IsNull(request.ResolveTimeLimit(), "주문 값 0 → 설정 기본");

            var so = typeof(SpellDefinition).GetField("_noDrawTimeLimit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            so.SetValue(spell, true);
            Assert.IsTrue(float.IsPositiveInfinity(request.ResolveTimeLimit().Value), "제한 없음");
            request.TimeLimitOverride = 30f;
            Assert.AreEqual(30f, request.ResolveTimeLimit(), "요청 값이 먼저");

            var pad = new SpellDrawingPad();
            pad.Open(null, 0.35f, float.PositiveInfinity);
            Assert.IsFalse(pad.HasTimeLimit);
            pad.Open(null, 0.35f, 15f);
            Assert.IsTrue(pad.HasTimeLimit);
            Object.DestroyImmediate(spell);
        }
    }
}
