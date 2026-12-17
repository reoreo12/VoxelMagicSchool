// 과외 규칙 검사 (DESIGN_TUTORING): "과외 받기" 판정 순서, 진도 밀림, 하룻밤 하나, 이어 하기, 날이 바뀌면 처음부터, 배움 결과, 과외 화면 정책.
using System.Collections.Generic;
using NUnit.Framework;
using VoxelMagic.Core;

namespace VoxelMagic.Tests
{
    public sealed class TutoringTests
    {
        private SpellDefinition _glow, _slow, _find;
        private TutoringLesson _lessonGlow, _lessonSlow, _lessonFind;
        private TutoringConfig _config;
        private LearnedSpells _learned;
        private ScoreBook _score;
        private TutoringProgress _progress;
        private TutoringSession _session;

        [SetUp]
        public void SetUp()
        {
            _glow = Spell("spell_glow", "빛나라", SpellInputKind.Voice);
            _slow = Spell("spell_slow", "느려져라", SpellInputKind.Voice);
            _find = Spell("spell_find", "찾아라", SpellInputKind.MagicCircle);
            _lessonGlow = Lesson(_glow, new TutoringTurn(true), new TutoringTurn(false));
            _lessonSlow = Lesson(_slow, new TutoringTurn(true), new TutoringTurn(false));
            _lessonFind = Lesson(_find, new TutoringTurn(true));
            _config = TestAssets.Create<TutoringConfig>(
                ("_lessons", new List<TutoringLesson> { _lessonGlow, _lessonSlow, _lessonFind }),
                ("_firstDay", 1), ("_lastDay", 6), ("_practicalScore", 10));
            _learned = new LearnedSpells();
            _score = new ScoreBook();
            _progress = new TutoringProgress();
            _session = new TutoringSession(_progress, _learned, _score);
        }

        [TearDown]
        public void TearDown() => TestAssets.DestroyAll();

        private static SpellDefinition Spell(string id, string phrase, SpellInputKind input)
            => TestAssets.Create<SpellDefinition>(("_id", id), ("_displayName", phrase), ("_phrase", phrase), ("_inputKind", input));

        private static TutoringLesson Lesson(SpellDefinition spell, params TutoringTurn[] turns)
            => TestAssets.Create<TutoringLesson>(("_spell", spell), ("_turns", new List<TutoringTurn>(turns)));

        private TutoringAvailability Check(int day, bool night, out TutoringLesson lesson)
            => _progress.Check(_config, day, night, _learned, out lesson);

        // 과외 한 번을 끝까지: 시작 → 차례 전부 통과 → 배움 → 끝.
        private void Complete(TutoringLesson lesson, int day)
        {
            Assert.IsTrue(_session.Begin(_config, lesson, day));
            while (!_session.PassTurn()) { }
            _session.Learn();
            _session.End();
        }

        // ── 판정 순서 ──

        [Test]
        public void 판정_7일부터는_과외가_없다()
        {
            Assert.AreEqual(TutoringAvailability.NotTutoringDay, Check(7, true, out _));
            Assert.AreEqual(TutoringAvailability.NotTutoringDay, Check(8, false, out _));
        }

        [Test]
        public void 판정_방과_후에는_밤에만_한다()
        {
            Assert.AreEqual(TutoringAvailability.NotNight, Check(2, false, out var lesson));
            Assert.IsNull(lesson);
        }

        [Test]
        public void 판정_밤이면_안_배운_첫_주문을_가르친다()
        {
            Assert.AreEqual(TutoringAvailability.Ok, Check(2, true, out var lesson));
            Assert.AreSame(_lessonGlow, lesson);
        }

        [Test]
        public void 판정_빠진_밤이_있으면_빠진_주문부터_밀린다()
        {
            Complete(_lessonGlow, 1);
            // 2일 밤을 빠지고 3일 밤: 원래 3일 진도(찾아라)가 아니라 느려져라
            Assert.AreEqual(TutoringAvailability.Ok, Check(3, true, out var lesson));
            Assert.AreSame(_lessonSlow, lesson);
        }

        [Test]
        public void 판정_하룻밤에_한_주문만_배운다()
        {
            Complete(_lessonGlow, 2);
            Assert.AreEqual(TutoringAvailability.DoneTonight, Check(2, true, out _));
            Assert.AreEqual(TutoringAvailability.Ok, Check(3, true, out var next));
            Assert.AreSame(_lessonSlow, next);
        }

        [Test]
        public void 판정_다_배우면_가르칠_게_없다()
        {
            _learned.Learn(_glow);
            _learned.Learn(_slow);
            _learned.Learn(_find);
            Assert.AreEqual(TutoringAvailability.NothingToTeach, Check(5, true, out _));
        }

        [Test]
        public void 판정_치트로_배운_주문은_건너뛴다()
        {
            _learned.Learn(_glow);
            Check(2, true, out var lesson);
            Assert.AreSame(_lessonSlow, lesson);
        }

        // ── 차례 · 배움 ──

        [Test]
        public void 차례_음성은_두_번_통과해야_배울_차례()
        {
            _session.Begin(_config, _lessonGlow, 2);
            Assert.IsTrue(_session.CurrentTurn.ShowGuide);
            Assert.IsFalse(_session.PassTurn());
            Assert.IsFalse(_session.CurrentTurn.ShowGuide);
            Assert.IsTrue(_session.PassTurn());
            Assert.IsFalse(_session.HasTurnLeft);
        }

        [Test]
        public void 차례_마법진은_한_번이면_배울_차례()
        {
            _session.Begin(_config, _lessonFind, 3);
            Assert.IsTrue(_session.PassTurn());
        }

        [Test]
        public void 배움_주문_추가_실기_점수_오늘_기록()
        {
            TutoringLesson learnedLesson = null;
            int learnedScore = -1;
            _session.Learned += (l, s) => { learnedLesson = l; learnedScore = s; };
            Complete(_lessonGlow, 2);
            Assert.IsTrue(_learned.Has(_glow));
            Assert.AreEqual(10, _score.Practical);
            Assert.AreSame(_lessonGlow, learnedLesson);
            Assert.AreEqual(10, learnedScore);
            Assert.IsTrue(_progress.LearnedOn(2));
            Assert.IsFalse(_session.IsActive);
        }

        [Test]
        public void 음성_차례는_음성_과외의_Turn_단계에서만()
        {
            _session.Begin(_config, _lessonGlow, 2);
            Assert.IsFalse(_session.IsVoiceTurn);
            _session.SetStep(TutoringStep.Turn);
            Assert.IsTrue(_session.IsVoiceTurn);
            _session.End();
            _session.Begin(_config, _lessonFind, 3);
            _session.SetStep(TutoringStep.Turn);
            Assert.IsFalse(_session.IsVoiceTurn);
        }

        private sealed class SamePhrase : IPhraseSimilarity
        {
            public float Similarity(string recognized, string target) => recognized == target ? 1f : 0.1f;
        }

        [Test]
        public void 음성_판정요청_차례가_아니면_null()
        {
            _session.Begin(_config, _lessonGlow, 2);
            Assert.IsNull(_session.BuildVoiceRequest("빛나라", new SamePhrase()));
        }

        [Test]
        public void 음성_판정요청_그날_주문_하나만_배움_허용_검사_끔()
        {
            _session.Begin(_config, _lessonGlow, 2);
            _session.SetStep(TutoringStep.Turn);
            var request = _session.BuildVoiceRequest("빛나라", new SamePhrase());
            Assert.IsNotNull(request);
            Assert.AreEqual(1, request.Candidates.Count);
            Assert.AreSame(_glow, request.Candidates[0].Spell);
            Assert.AreEqual(1f, request.Candidates[0].Similarity);
            Assert.IsFalse(request.RequireLearned);
            Assert.IsFalse(request.CheckAllowList);
            Assert.AreEqual(0.75f, request.ThresholdOverride);
        }

        [Test]
        public void 음성_판정요청을_평소_판정에_넣으면_안_배운_주문도_성공()
        {
            _session.Begin(_config, _lessonGlow, 2);
            _session.SetStep(TutoringStep.Turn);
            var request = _session.BuildVoiceRequest("빛나라", new SamePhrase());
            var config = TestAssets.Create<SpellConfig>();
            var attempt = new SpellCastJudge(config).Judge(request, _learned, null);
            Assert.AreEqual(SpellCastOutcome.Success, attempt.Outcome);
            Assert.AreSame(_glow, attempt.Best);
        }

        [Test]
        public void 차례_결과는_차례_중_같은_입력_방식만()
        {
            var voice = new SpellAttempt(SpellInputKind.Voice, "빛나라", _glow, 1f, null, SpellCastOutcome.Success);
            var circle = new SpellAttempt(SpellInputKind.MagicCircle, "", _find, 1f, null, SpellCastOutcome.Success);
            _session.Begin(_config, _lessonGlow, 2);
            Assert.IsFalse(_session.IsTurnAttempt(voice)); // 대사 중
            _session.SetStep(TutoringStep.Turn);
            Assert.IsTrue(_session.IsTurnAttempt(voice));
            Assert.IsFalse(_session.IsTurnAttempt(circle));
        }

        // ── 나가기 · 이어 하기 · 날 바뀜 ──

        [Test]
        public void 이어하기_1차_통과_후_나가면_같은_밤_2차부터()
        {
            _session.Begin(_config, _lessonGlow, 2);
            _session.PassTurn();
            _session.End(); // 나가기
            Assert.IsTrue(_session.Begin(_config, _lessonGlow, 2));
            Assert.IsTrue(_session.IsResuming);
            Assert.AreEqual(1, _session.TurnIndex);
            Assert.IsFalse(_session.CurrentTurn.ShowGuide);
        }

        [Test]
        public void 이어하기_다음_날에는_처음부터()
        {
            _session.Begin(_config, _lessonGlow, 2);
            _session.PassTurn();
            _session.End();
            Assert.IsTrue(_session.Begin(_config, _lessonGlow, 3));
            Assert.IsFalse(_session.IsResuming);
            Assert.AreEqual(0, _session.TurnIndex);
        }

        [Test]
        public void 날이_바뀌면_오늘_배움_기록이_무효()
        {
            Complete(_lessonGlow, 2);
            Assert.IsFalse(_progress.LearnedOn(3));
        }

        [Test]
        public void 진행_기록을_되살린다()
        {
            _progress.Restore(4, "spell_glow", "spell_slow", 1);
            Assert.IsTrue(_progress.LearnedOn(4));
            Assert.AreEqual(1, _progress.PassedFor(4, "spell_slow"));
            Assert.AreEqual(0, _progress.PassedFor(5, "spell_slow"));
            _progress.Restore(0, "", "", 3);
            Assert.IsFalse(_progress.LearnedOn(0));
            Assert.AreEqual(0, _progress.PassedTurns);
        }

        [Test]
        public void 이미_진행_중이면_새로_시작하지_않는다()
        {
            Assert.IsTrue(_session.Begin(_config, _lessonGlow, 2));
            Assert.IsFalse(_session.Begin(_config, _lessonSlow, 2));
            Assert.AreSame(_lessonGlow, _session.Lesson);
        }

        // ── 과외 화면 ──

        [Test]
        public void 과외_화면은_게임_시계만_멈추고_이동을_막는다()
        {
            var pause = new TimePause();
            var screens = new ScreenStack(pause);
            screens.Open(GameScreen.Tutoring);
            Assert.IsTrue(pause.IsClockPaused);
            Assert.IsFalse(pause.IsFullyPaused);
            Assert.IsTrue(screens.BlocksGameplay);
            Assert.IsTrue(screens.Cancel()); // Esc = 나가기
            Assert.IsFalse(pause.IsClockPaused);
        }

        [Test]
        public void 과외_문구_시범_대사에_주문_말이_들어간다()
        {
            Assert.AreEqual("따라 해 봐. 「빛나라」", _lessonGlow.DemoLine);
            Assert.AreEqual("이제 가르칠 시간이 없어.", _config.LineFor(TutoringAvailability.NotTutoringDay));
            Assert.IsNull(_config.LineFor(TutoringAvailability.Ok));
        }
    }
}
