// 주문 공통 기반 검사 (DESIGN_VOICE_SPELL 9-3): 판정 순서·경계, 과외 요청, 시전 차단 이유·예외·허용 목록, 지속 효과의 게임 시간, 낚시 배율, 배운 주문 저장.
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Tests
{
    public sealed class SpellTests
    {
        private SpellDefinition _glow, _slow, _hide;
        private SpellConfig _config;
        private SpellCastJudge _judge;
        private LearnedSpells _learned;

        private sealed class TableSimilarity : IPhraseSimilarity
        {
            private readonly Dictionary<string, float> _scores;
            public TableSimilarity(Dictionary<string, float> scores) => _scores = scores;
            public float Similarity(string recognized, string target) => _scores.TryGetValue(target, out var s) ? s : 0f;
        }

        [SetUp]
        public void SetUp()
        {
            _glow = Spell("spell_glow", "빛나라", SpellEffectKind.Glow, 60f, 10f, 1f);
            _slow = Spell("spell_slow", "느려져라", SpellEffectKind.Slow, 10f, 2f, 0.5f);
            _hide = Spell("spell_hide", "숨어라", SpellEffectKind.Hide, 30f, 6f, 0.15f);
            _config = TestAssets.Create<SpellConfig>();
            _judge = new SpellCastJudge(_config);
            _learned = new LearnedSpells();
        }

        [TearDown]
        public void TearDown() => TestAssets.DestroyAll();

        private static SpellDefinition Spell(string id, string phrase, SpellEffectKind kind, float minutes, float endingSoon, float magnitude)
            => TestAssets.Create<SpellDefinition>(("_id", id), ("_displayName", phrase), ("_phrase", phrase),
                ("_effectKind", kind), ("_durationMinutes", minutes), ("_endingSoonMinutes", endingSoon), ("_magnitude", magnitude));

        private SpellCastRequest Voice(string transcript, params (SpellDefinition spell, float score)[] scores)
        {
            var list = new List<SpellCandidate>();
            foreach (var (spell, score) in scores) list.Add(new SpellCandidate(spell, score));
            return new SpellCastRequest(SpellInputKind.Voice, list, transcript);
        }

        // ── 판정 ──

        [Test]
        public void 판정_가장_가까운_주문을_고른다()
        {
            _learned.Learn(_glow);
            var attempt = _judge.Judge(Voice("빛나라", (_slow, 0.3f), (_glow, 0.95f), (_hide, 0.2f)), _learned, null);
            Assert.AreEqual(SpellCastOutcome.Success, attempt.Outcome);
            Assert.AreSame(_glow, attempt.Best);
            Assert.AreEqual(0.95f, attempt.Similarity, 1e-5f);
            Assert.AreEqual(3, attempt.Candidates.Count);
        }

        [Test]
        public void 판정_기준값_075는_통과_그_아래는_실패()
        {
            _learned.Learn(_glow);
            Assert.AreEqual(SpellCastOutcome.Success, _judge.Judge(Voice("빛나라", (_glow, 0.75f)), _learned, null).Outcome);
            var low = _judge.Judge(Voice("빛나", (_glow, 0.74f)), _learned, null);
            Assert.AreEqual(SpellCastOutcome.LowSimilarity, low.Outcome);
            Assert.AreSame(_glow, low.Best, "실패해도 가장 가까운 주문은 알려 준다");
        }

        [Test]
        public void 판정_안_배운_주문은_실패()
        {
            var attempt = _judge.Judge(Voice("숨어라", (_hide, 1f), (_glow, 0.1f)), _learned, null);
            Assert.AreEqual(SpellCastOutcome.NotLearned, attempt.Outcome);
            Assert.AreSame(_hide, attempt.Best);
        }

        [Test]
        public void 판정_허용_목록_밖은_실패_안은_통과()
        {
            _learned.Learn(_slow);
            _learned.Learn(_hide);
            var duel = TestAssets.Create<SpellAllowList>();
            duel.SetAllowed(new[] { _slow });
            Assert.AreEqual(SpellCastOutcome.NotAllowed, _judge.Judge(Voice("숨어라", (_hide, 1f)), _learned, duel).Outcome);
            Assert.AreEqual(SpellCastOutcome.Success, _judge.Judge(Voice("느려져라", (_slow, 1f)), _learned, duel).Outcome);
        }

        [Test]
        public void 판정_과외_요청은_안_배워도_그_주문이면_통과()
        {
            var request = Voice("숨어라", (_hide, 0.9f));
            request.RequireLearned = false;
            Assert.AreEqual(SpellCastOutcome.Success, _judge.Judge(request, null, null).Outcome);
        }

        [Test]
        public void 판정_점수_차_규칙은_마법진만_애매함으로_실패()
        {
            var config = TestAssets.Create<SpellConfig>(("_circleMinMargin", 0.1f));
            var judge = new SpellCastJudge(config);
            _learned.Learn(_glow);
            var circle = new SpellCastRequest(SpellInputKind.MagicCircle,
                new[] { new SpellCandidate(_glow, 0.8f), new SpellCandidate(_hide, 0.75f) });
            Assert.AreEqual(SpellCastOutcome.Ambiguous, judge.Judge(circle, _learned, null).Outcome);
            Assert.AreEqual(SpellCastOutcome.Success,
                judge.Judge(Voice("?", (_glow, 0.8f), (_hide, 0.75f)), _learned, null).Outcome, "음성은 점수 차를 보지 않음");
            var off = TestAssets.Create<SpellConfig>(("_circleMinMargin", 0f));
            Assert.AreEqual(SpellCastOutcome.Success, new SpellCastJudge(off).Judge(circle, _learned, null).Outcome, "0이면 끔");
        }

        [Test]
        public void 판정_입력의_덧붙인_자료는_결과로_그대로_넘어간다()
        {
            _learned.Learn(_glow);
            var payload = new object();
            var request = new SpellCastRequest(SpellInputKind.MagicCircle, new[] { new SpellCandidate(_glow, 0.9f) }) { Payload = payload };
            Assert.AreSame(payload, _judge.Judge(request, _learned, null).Payload);
        }

        [Test]
        public void 판정_빈_글자는_입력_없음_미리_정한_실패는_그대로()
        {
            Assert.AreEqual(SpellCastOutcome.NoInput, _judge.Judge(Voice(""), _learned, null).Outcome);
            var timeout = SpellCastRequest.Failed(SpellInputKind.Voice, SpellCastOutcome.Timeout);
            Assert.AreEqual(SpellCastOutcome.Timeout, _judge.Judge(timeout, _learned, null).Outcome);
        }

        [Test]
        public void 음성_후보는_모든_음성_주문과_비교한다()
        {
            var sim = new TableSimilarity(new Dictionary<string, float> { { "빛나라", 0.9f }, { "숨어라", 0.4f } });
            var list = VoiceSpellCandidates.Build(new[] { _glow, _slow, _hide }, "빛나라", sim);
            Assert.AreEqual(3, list.Count);
            Assert.AreEqual(0.9f, list[0].Similarity, 1e-5f);
            Assert.IsEmpty(VoiceSpellCandidates.Build(new[] { _glow }, "  ", sim), "빈 글자는 후보 없음");
        }

        // ── 시전 차단 ──

        private (SpellCastGate gate, TimePause pause, ScreenStack screens, DialogueChannel dialogue) NewGate(bool fishing = false)
        {
            var pause = new TimePause();
            var screens = new ScreenStack(pause);
            var dialogue = new DialogueChannel();
            var gate = new SpellCastGate(pause, screens, dialogue, () => null, () => fishing, () => false);
            return (gate, pause, screens, dialogue);
        }

        [Test]
        public void 차단_아무것도_없으면_열림()
        {
            var (gate, _, _, _) = NewGate();
            Assert.IsTrue(gate.CanBegin(SpellInputKind.Voice, out var block));
            Assert.AreEqual(SpellCastBlock.None, block);
        }

        [Test]
        public void 차단_화면_대사_시계멈춤()
        {
            var (gate, _, screens, dialogue) = NewGate();
            screens.Open(GameScreen.Book);
            Assert.AreEqual(SpellCastBlock.ScreenOpen, gate.Check(SpellInputKind.Voice, false));
            screens.Close(GameScreen.Book);

            dialogue.Play(new[] { new DialogueLine(null, "안녕") }, () => { });
            Assert.AreEqual(SpellCastBlock.Dialogue, gate.Check(SpellInputKind.Voice, false));

            var (gate2, pause2, _, _) = NewGate();
            pause2.Acquire(PauseLevel.GameClock, PauseCauses.Story);
            Assert.AreEqual(SpellCastBlock.ClockPaused, gate2.Check(SpellInputKind.Voice, false));
        }

        [Test]
        public void 차단_게임_시계가_잡혀_있어도_막는다()
        {
            var clock = new GameClock(TestAssets.Create<TimeConfig>(), TestAssets.Create<CalendarConfig>());
            var gate = new SpellCastGate(new TimePause(), null, null, () => clock, () => false, () => false);
            Assert.IsTrue(gate.CanBegin(SpellInputKind.Voice));
            clock.Holds.Acquire(PauseLevel.GameClock, PauseCauses.Story);
            Assert.IsFalse(gate.CanBegin(SpellInputKind.Voice, out var block));
            Assert.AreEqual(SpellCastBlock.ClockPaused, block);
        }

        [Test]
        public void 차단_예외_토큰이_있으면_대사창_안에서도_시전()
        {
            var (gate, _, screens, dialogue) = NewGate();
            screens.Open(GameScreen.Dialogue);
            dialogue.Play(new[] { new DialogueLine(null, "따라 말해 봐") }, () => { });
            Assert.IsFalse(gate.CanBegin(SpellInputKind.Voice));

            gate.Allow("과외");
            Assert.IsTrue(gate.CanBegin(SpellInputKind.Voice));
            gate.Release("과외");
            Assert.IsFalse(gate.CanBegin(SpellInputKind.Voice));
        }

        [Test]
        public void 차단_시전_중에는_다른_시전을_막고_진행은_계속()
        {
            var (gate, _, screens, _) = NewGate();
            Assert.IsTrue(gate.BeginCast(SpellInputKind.Voice));
            Assert.IsTrue(gate.IsCasting);
            Assert.IsFalse(gate.BeginCast(SpellInputKind.Hotkey));
            Assert.AreEqual(SpellCastBlock.Busy, gate.Check(SpellInputKind.Hotkey, false));
            Assert.AreEqual(SpellCastBlock.None, gate.CheckOngoing());

            screens.Open(GameScreen.Book);
            Assert.AreEqual(SpellCastBlock.ScreenOpen, gate.CheckOngoing(), "도중에 책을 열면 시전을 끊어야 함");
            gate.EndCast();
            Assert.IsFalse(gate.IsCasting);
        }

        [Test]
        public void 차단_낚시_중에는_마법진만_막는다()
        {
            var (gate, _, _, _) = NewGate(fishing: true);
            Assert.IsTrue(gate.CanBegin(SpellInputKind.Voice));
            Assert.AreEqual(SpellCastBlock.Fishing, gate.Check(SpellInputKind.MagicCircle, false));
        }

        [Test]
        public void 허용_목록은_가장_최근_것을_쓰고_내리면_돌아간다()
        {
            var (gate, _, _, _) = NewGate();
            var duel = TestAssets.Create<SpellAllowList>();
            var race = TestAssets.Create<SpellAllowList>();
            Assert.IsNull(gate.AllowList);
            gate.PushAllowList("대결", duel);
            gate.PushAllowList("레이스", race);
            Assert.AreSame(race, gate.AllowList);
            gate.PopAllowList("레이스");
            Assert.AreSame(duel, gate.AllowList);
            gate.PopAllowList("대결");
            Assert.IsNull(gate.AllowList);
        }

        // ── 지속 효과 ──

        private (GameClock clock, DayFlow days, ActiveSpellEffects effects) NewEffects()
        {
            var clock = new GameClock(TestAssets.Create<TimeConfig>(), TestAssets.Create<CalendarConfig>());
            var days = new DayFlow(clock);
            days.StartDay(2); // 자유 플레이 날 16시
            return (clock, days, new ActiveSpellEffects(clock, days));
        }

        [Test]
        public void 효과_시계가_흐르지_않으면_남은_시간도_그대로()
        {
            var (clock, _, effects) = NewEffects();
            effects.Start(_glow);
            Assert.AreEqual(60f, effects.RemainingMinutes(_glow), 0.01f);
            clock.Advance(26.25f); // 방과후 게임 30분
            Assert.AreEqual(30f, effects.RemainingMinutes(_glow), 0.05f);
            // 책·게시판으로 시계가 멈춘 동안은 Advance가 불리지 않는다 → 그대로
            Assert.AreEqual(30f, effects.RemainingMinutes(_glow), 0.05f);
            clock.Advance(26.25f);
            Assert.IsFalse(effects.IsActive(_glow));
        }

        [Test]
        public void 효과_다시_걸면_지속_시간만_새로()
        {
            var (clock, _, effects) = NewEffects();
            int started = 0, refreshed = 0;
            effects.Started += _ => started++;
            effects.Refreshed += _ => refreshed++;
            effects.Start(_glow);
            clock.Advance(26.25f);
            effects.Start(_glow);
            Assert.AreEqual(1, started);
            Assert.AreEqual(1, refreshed);
            Assert.AreEqual(1, effects.Count);
            Assert.AreEqual(60f, effects.RemainingMinutes(_glow), 0.05f);
        }

        [Test]
        public void 효과_끝나_감은_한_번만_알린다()
        {
            var (clock, _, effects) = NewEffects();
            int soon = 0;
            effects.EndingSoon += _ => soon++;
            effects.Start(_glow); // 60분, 끝나 감 10분
            clock.Advance(40f); // 약 45.7분
            Assert.AreEqual(0, soon);
            clock.Advance(3.5f); // 약 49.7분 — 아직 10분 넘게 남음
            Assert.AreEqual(0, soon);
            clock.Advance(3.5f); // 약 53.7분
            clock.Advance(1.75f);
            Assert.AreEqual(1, soon);
            Assert.IsTrue(effects.IsEndingSoon(_glow));
        }

        [Test]
        public void 효과_하루가_바뀌면_모두_끝난다()
        {
            var (_, days, effects) = NewEffects();
            var ended = new List<SpellDefinition>();
            effects.Ended += s => ended.Add(s);
            effects.Start(_glow);
            effects.Start(_hide);
            days.StartDay(3);
            Assert.AreEqual(0, effects.Count);
            CollectionAssert.AreEquivalent(new[] { _glow, _hide }, ended);
        }

        [Test]
        public void 효과_지속_0은_걸지_않는다()
        {
            var (_, _, effects) = NewEffects();
            var once = Spell("spell_once", "펑", SpellEffectKind.Firework, 0f, 0f, 1f);
            Assert.IsFalse(effects.Start(once));
            Assert.AreEqual(0, effects.Count);
        }

        // ── 낚시 ──

        [Test]
        public void 느려져라가_걸리면_물고기_배율이_바뀐다()
        {
            var (clock, days, _) = NewEffects();
            var book = new SpellBook();
            book.ConnectClock(clock, days);
            var modifier = new SlowSpellFishModifier(book);
            var fish = TestAssets.Fish("crucian");
            Assert.AreEqual(1f, modifier.SpeedMultiplier(fish));
            book.Effects.Start(_slow);
            Assert.AreEqual(0.5f, modifier.SpeedMultiplier(fish));
        }

        [Test]
        public void 물고기는_배율을_매_틱_읽는다()
        {
            var fish = TestAssets.Fish("crucian");
            float multiplier = 0f;
            var motion = new FishMotion(fish, new FixedRandom(0.9f), 0.5f, () => multiplier);
            motion.Tick(5f); // 목표를 0.9로 바꾸지만 배율 0이라 그대로
            Assert.AreEqual(0.5f, motion.Position, 1e-5f);
            multiplier = 1f; // 미니게임 도중 주문이 풀림
            motion.Tick(0.1f);
            Assert.Greater(motion.Position, 0.5f);
        }

        // ── 저장 ──

        [Test]
        public void 배운_주문은_저장하고_다시_불러온다()
        {
            var balance = TestAssets.Create<GameBalanceConfig>(("_inventorySlotCount", 5));
            var catalog = TestAssets.Create<DefinitionCatalog>();
            var source = PlayerProgress.CreateNew(balance);
            source.Spells.Learned.Learn(_glow);
            source.Spells.Learned.Learn(_slow);

            var data = SaveMapper.ToData(source);
            Assert.AreEqual(SaveData.CurrentVersion, data.Version);
            var loaded = PlayerProgress.CreateNew(balance);
            SaveMapper.Apply(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data)), loaded, catalog);
            CollectionAssert.AreEqual(new[] { "spell_glow", "spell_slow" }, loaded.Spells.Learned.Ids);
        }

        [Test]
        public void 옛_v2_파일은_배운_주문_없이_읽는다()
        {
            var balance = TestAssets.Create<GameBalanceConfig>(("_inventorySlotCount", 5));
            var catalog = TestAssets.Create<DefinitionCatalog>();
            var old = new SaveData { Version = 2, LearnedSpellIds = null };
            var loaded = PlayerProgress.CreateNew(balance);
            Assert.DoesNotThrow(() => SaveMapper.Apply(old, loaded, catalog));
            Assert.AreEqual(0, loaded.Spells.Learned.Count);
        }

        [Test]
        public void Save_TutoringRecordRoundTripsAndOldFileIsEmpty()
        {
            var balance = TestAssets.Create<GameBalanceConfig>(("_inventorySlotCount", 5));
            var catalog = TestAssets.Create<DefinitionCatalog>();
            var progress = PlayerProgress.CreateNew(balance);
            progress.Tutoring.RecordLearned(3, "spell_glow");
            progress.Tutoring.RecordPass(3, "spell_slow");
            var data = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(SaveMapper.ToData(progress)));
            Assert.AreEqual(SaveData.CurrentVersion, data.Version);
            var loaded = PlayerProgress.CreateNew(balance);
            SaveMapper.Apply(data, loaded, catalog);
            Assert.IsTrue(loaded.Tutoring.LearnedOn(3));
            Assert.IsFalse(loaded.Tutoring.LearnedOn(4));
            Assert.AreEqual(1, loaded.Tutoring.PassedFor(3, "spell_slow"));

            var old = JsonUtility.FromJson<SaveData>("{\"Version\":3}");
            var fresh = PlayerProgress.CreateNew(balance);
            SaveMapper.Apply(old, fresh, catalog);
            Assert.AreEqual(0, fresh.Tutoring.Day);
            Assert.IsNull(fresh.Tutoring.LessonId);
        }

        // ── 시전 기록 (B7) ──
        [Test]
        public void AttemptRecord_KeepsTopCandidatesSortedAndRoundTrips()
        {
            var attempt = new SpellAttempt(SpellInputKind.Voice, "빛나랴", _glow, 0.9f,
                new List<SpellCandidate> { new SpellCandidate(_slow, 0.2f), new SpellCandidate(_glow, 0.9f), new SpellCandidate(_hide, 0.4f) },
                SpellCastOutcome.Success);
            var record = SpellAttemptRecord.From(attempt, new System.DateTime(2026, 12, 15, 10, 0, 0), "Test", 2, "09:30", 2);
            record.SetVoice(1, 420, 600, 1.2, "Mic", null);
            var back = JsonUtility.FromJson<SpellAttemptRecord>(JsonUtility.ToJson(record));
            Assert.AreEqual(_glow.Id, back.spell);
            Assert.AreEqual(2, back.candidates.Count);
            Assert.AreEqual(_glow.Id, back.candidates[0].id);
            Assert.AreEqual(_hide.Id, back.candidates[1].id);
            Assert.IsTrue(back.IsVoice && back.IsSuccess);
            Assert.AreEqual(420, back.transcribeMs, 0.001);
            Assert.AreEqual("Mic", back.mic);
        }

        private static SpellAttemptRecord VoiceRecord(string spell, SpellCastOutcome outcome, int index, double ms)
        {
            var r = new SpellAttemptRecord { input = "Voice", spell = spell, outcome = outcome.ToString() };
            r.SetVoice(index, ms, ms, 1, "Mic", null);
            return r;
        }

        [Test]
        public void LogSummary_CountsRatesFailuresAndFirstCast()
        {
            var records = new List<SpellAttemptRecord>
            {
                VoiceRecord("glow", SpellCastOutcome.Success, 1, 900),
                VoiceRecord("glow", SpellCastOutcome.LowSimilarity, 2, 300),
                VoiceRecord("slow", SpellCastOutcome.Success, 3, 500),
                VoiceRecord("slow", SpellCastOutcome.Cancelled, 4, 100),
                new SpellAttemptRecord { input = "Hotkey", spell = "hide", outcome = "Success" },
            };
            var summary = SpellLogSummary.From(records);
            Assert.AreEqual(4, summary.Total);
            Assert.AreEqual(3, summary.VoiceAttempts);
            Assert.AreEqual(2, summary.VoiceSuccesses);
            Assert.AreEqual("glow", summary.Rows[0].Spell);
            Assert.AreEqual(0.5f, summary.Rows[0].Rate, 0.001f);
            Assert.AreEqual(1, summary.Failures["LowSimilarity"]);
            Assert.AreEqual(900, summary.FirstTranscribeMs, 0.001);
            Assert.AreEqual(400, summary.LaterAverageTranscribeMs, 0.001);
            Assert.AreEqual(900, summary.MaxTranscribeMs, 0.001);
            StringAssert.Contains("Mic", summary.ToReport());
        }
    }
}
