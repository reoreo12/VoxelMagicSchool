// 과외 진행 기록 (PlayerProgress 소속, 세이브 대상): 오늘 밤 배운 주문과 하다 만 주문의 통과 차례 수. 기록에 날짜를 붙여 두어 날이 바뀌면 저절로 무효가 된다.
// 다음에 가르칠 주문과 "과외 받기" 판정(4-2)도 여기서 계산한다. 배운 주문 자체는 LearnedSpells가 원본이다.
using System;

namespace VoxelMagic.Core
{
    public sealed class TutoringProgress
    {
        /// <summary>기록한 날 (0 = 기록 없음).</summary>
        public int Day { get; private set; }
        /// <summary>그날 배운 주문 id (없으면 null).</summary>
        public string LearnedTodayId { get; private set; }
        /// <summary>그날 하다 만 주문 id (없으면 null).</summary>
        public string LessonId { get; private set; }
        /// <summary>하다 만 주문에서 통과한 차례 수.</summary>
        public int PassedTurns { get; private set; }

        public event Action Changed;

        /// <summary>오늘 이미 한 주문을 배웠는지.</summary>
        public bool LearnedOn(int day) => Day == day && !string.IsNullOrEmpty(LearnedTodayId);

        /// <summary>오늘 이 주문에서 통과한 차례 수 (다른 날·다른 주문이면 0).</summary>
        public int PassedFor(int day, string lessonId) => Day == day && LessonId == lessonId ? PassedTurns : 0;

        /// <summary>차례 하나 통과.</summary>
        public void RecordPass(int day, string lessonId)
        {
            Touch(day);
            if (LessonId != lessonId) { LessonId = lessonId; PassedTurns = 0; }
            PassedTurns++;
            Changed?.Invoke();
        }

        /// <summary>주문을 배움: 오늘 배운 주문으로 남기고 하다 만 기록은 지운다.</summary>
        public void RecordLearned(int day, string lessonId)
        {
            Touch(day);
            LearnedTodayId = lessonId;
            LessonId = null;
            PassedTurns = 0;
            Changed?.Invoke();
        }

        public void Clear()
        {
            Day = 0;
            LearnedTodayId = null;
            LessonId = null;
            PassedTurns = 0;
            Changed?.Invoke();
        }

        /// <summary>저장 파일에서 되살린다.</summary>
        public void Restore(int day, string learnedTodayId, string lessonId, int passedTurns)
        {
            Day = Math.Max(0, day);
            LearnedTodayId = string.IsNullOrEmpty(learnedTodayId) ? null : learnedTodayId;
            LessonId = string.IsNullOrEmpty(lessonId) ? null : lessonId;
            PassedTurns = LessonId != null ? Math.Max(0, passedTurns) : 0;
            Changed?.Invoke();
        }

        // 다른 날의 기록이면 비우고 오늘로 바꾼다.
        private void Touch(int day)
        {
            if (Day == day) return;
            Day = day;
            LearnedTodayId = null;
            LessonId = null;
            PassedTurns = 0;
        }

        /// <summary>진도 순서에서 아직 배우지 않은 첫 과외 (다 배웠으면 null).</summary>
        public static TutoringLesson NextLesson(TutoringConfig config, LearnedSpells learned)
        {
            if (config == null) return null;
            foreach (var lesson in config.Lessons)
                if (lesson != null && lesson.Spell != null && (learned == null || !learned.Has(lesson.Spell))) return lesson;
            return null;
        }

        /// <summary>"과외 받기" 판정: 날 → 밤 → 오늘 배움 → 다 배움 순서. Ok면 lesson에 가르칠 과외.</summary>
        public TutoringAvailability Check(TutoringConfig config, int day, bool isNight, LearnedSpells learned, out TutoringLesson lesson)
        {
            lesson = null;
            if (config == null || !config.IsTutoringDay(day)) return TutoringAvailability.NotTutoringDay;
            if (!isNight) return TutoringAvailability.NotNight;
            if (LearnedOn(day)) return TutoringAvailability.DoneTonight;
            lesson = NextLesson(config, learned);
            return lesson != null ? TutoringAvailability.Ok : TutoringAvailability.NothingToTeach;
        }
    }
}
