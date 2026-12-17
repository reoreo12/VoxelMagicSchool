// 과외 한 번의 상태 (GameContext 소속): 어떤 과외를 몇 번째 차례까지 했는지, 지금 단계. 순서 진행은 Gameplay의 TutoringRunner가 하고,
// 차례 통과·배움(배운 주문 추가, 실기 점수, 진행 기록)은 여기서 한 번에 처리해 규칙이 한 곳에 모이게 한다. UI는 StepChanged만 듣는다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.Core
{
    public sealed class TutoringSession
    {
        private readonly TutoringProgress _progress;
        private readonly LearnedSpells _learned;
        private readonly ScoreBook _score;

        public TutoringSession(TutoringProgress progress, LearnedSpells learned, ScoreBook score)
        {
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _learned = learned ?? throw new ArgumentNullException(nameof(learned));
            _score = score;
        }

        public TutoringStep Step { get; private set; }
        public bool IsActive => Lesson != null;
        public TutoringConfig Config { get; private set; }
        public TutoringLesson Lesson { get; private set; }
        public int Day { get; private set; }
        /// <summary>지금(또는 다음) 차례 번호, 0부터.</summary>
        public int TurnIndex { get; private set; }
        /// <summary>같은 밤 하다 만 과외를 이어 하는 중 (시작할 때 통과한 차례가 있었음).</summary>
        public bool IsResuming { get; private set; }
        public bool HasTurnLeft => IsActive && TurnIndex < Lesson.TurnCount;
        public TutoringTurn CurrentTurn => HasTurnLeft ? Lesson.Turns[TurnIndex] : default;
        /// <summary>플레이어가 음성 주문을 말할 차례 (VoiceSpellInput이 판정 후보를 이 주문 하나로 바꾼다).</summary>
        public bool IsVoiceTurn => IsActive && Step == TutoringStep.Turn && Lesson.IsVoice;

        /// <summary>
        /// 음성 차례의 판정 요청: 후보는 그날 주문 하나, 배움·허용 목록 검사는 끄고 기준값은 과외 설정(0이면 평소 기준).
        /// 음성 차례가 아니면 null (평소대로 판정).
        /// </summary>
        public SpellCastRequest BuildVoiceRequest(string transcript, IPhraseSimilarity similarity)
        {
            if (!IsVoiceTurn || similarity == null) return null;
            var spell = Lesson.Spell;
            var candidates = new List<SpellCandidate>();
            if (!string.IsNullOrWhiteSpace(transcript)) candidates.Add(new SpellCandidate(spell, similarity.Similarity(transcript, spell.Phrase)));
            var request = new SpellCastRequest(SpellInputKind.Voice, candidates, transcript)
            {
                RequireLearned = false,
                CheckAllowList = false
            };
            if (Config != null && Config.VoiceThreshold > 0f) request.ThresholdOverride = Config.VoiceThreshold;
            return request;
        }

        /// <summary>이 판정이 지금 과외 차례의 결과인지 (차례 중 + 과외 주문의 입력 방식).</summary>
        public bool IsTurnAttempt(SpellAttempt attempt) =>
            attempt != null && IsActive && Step == TutoringStep.Turn &&
            attempt.Input == (Lesson.IsVoice ? SpellInputKind.Voice : SpellInputKind.MagicCircle);

        /// <summary>시범·가이드로 보여 줄 도안 획 (0~1 좌표, 마법진 과외만). Gameplay가 도안을 찾아 넣고 과외 HUD가 그린다.</summary>
        public IReadOnlyList<Vector2[]> DemoStrokes { get; set; }

        public event Action StepChanged;
        /// <summary>주문을 배웠을 때 (과외, 오른 실기 점수).</summary>
        public event Action<TutoringLesson, int> Learned;

        /// <summary>과외를 시작한다. 같은 밤 같은 주문을 하다 나갔으면 남은 차례부터. 이미 진행 중이면 false.</summary>
        public bool Begin(TutoringConfig config, TutoringLesson lesson, int day)
        {
            if (IsActive || config == null || lesson == null || lesson.Spell == null) return false;
            Config = config;
            Lesson = lesson;
            Day = day;
            TurnIndex = Math.Min(_progress.PassedFor(day, lesson.Id), lesson.TurnCount);
            IsResuming = TurnIndex > 0;
            SetStep(TutoringStep.Talking);
            return true;
        }

        public void SetStep(TutoringStep step)
        {
            if (!IsActive || Step == step) return;
            Step = step;
            StepChanged?.Invoke();
        }

        /// <summary>지금 차례 통과 → 기록하고 다음 차례로. 남은 차례가 없으면 true(배울 차례).</summary>
        public bool PassTurn()
        {
            if (!HasTurnLeft) return IsActive; // 차례가 없는 과외(또는 이미 다 함)
            _progress.RecordPass(Day, Lesson.Id);
            TurnIndex++;
            return !HasTurnLeft;
        }

        /// <summary>주문을 배운다: 배운 주문에 추가, 실기 점수, 오늘 배움 기록. 오른 점수를 돌려준다.</summary>
        public int Learn()
        {
            if (!IsActive) return 0;
            _learned.Learn(Lesson.Spell);
            int gained = _score != null ? _score.AddPractical(Config.PracticalScore) : 0;
            _progress.RecordLearned(Day, Lesson.Id);
            Learned?.Invoke(Lesson, gained);
            return gained;
        }

        /// <summary>과외를 끝낸다 (다 배움·나가기 모두). 통과한 차례는 진행 기록에 남아 있다.</summary>
        public void End()
        {
            if (!IsActive) return;
            Lesson = null;
            Config = null;
            DemoStrokes = null;
            TurnIndex = 0;
            IsResuming = false;
            Step = TutoringStep.Idle;
            StepChanged?.Invoke();
        }
    }
}
