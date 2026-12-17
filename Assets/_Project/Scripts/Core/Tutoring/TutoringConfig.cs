// 과외 설정 (DESIGN_TUTORING 6장): 진도 순서, 과외가 있는 날, 실기 점수, 크리처 안내 대사. 숫자·문구는 전부 여기서 조절한다.
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Tutoring/Config", fileName = "TutoringConfig")]
    public sealed class TutoringConfig : ScriptableObject
    {
        [Header("진도")]
        [Tooltip("가르치는 순서. 늘 아직 배우지 않은 첫 주문을 가르친다")]
        [SerializeField] private List<TutoringLesson> _lessons = new List<TutoringLesson>();
        [Tooltip("과외가 있는 첫날·마지막 날 (밤에만)")]
        [SerializeField, Min(1)] private int _firstDay = 1;
        [SerializeField, Min(1)] private int _lastDay = 6;

        [Header("보상")]
        [Tooltip("주문 하나를 배울 때 오르는 실기 점수 (다섯 주문 공통, 임시값)")]
        [SerializeField, Min(0)] private int _practicalScore = 10;

        [Header("과외 흐름")]
        [Tooltip("실패 표시 뒤 마법진 판을 다시 열 때까지 (실제 초)")]
        [SerializeField, Min(0f)] private float _retryDelaySeconds = 1.5f;

        [Header("음성 차례")]
        [Tooltip("과외 음성 판정 기준 (0~1, 0이면 평소 주문 설정 기준)")]
        [SerializeField, Range(0f, 1f)] private float _voiceThreshold = 0.75f;
        [Tooltip("차례 성공 뒤 시전 동작·효과를 보여 주고 다음 대사로 넘어갈 때까지 (초)")]
        [SerializeField, Min(0f)] private float _passDelaySeconds = 1.2f;

        [Header("자리 (방석에 앉기)")]
        [Tooltip("자리로 옮길 때 화면을 가리는 시간 / 가린 채 두는 시간 / 다시 보이는 시간 (초)")]
        [SerializeField, Min(0f)] private float _seatFadeOutSeconds = 0.35f;
        [SerializeField, Min(0f)] private float _seatHoldSeconds = 0.15f;
        [SerializeField, Min(0f)] private float _seatFadeInSeconds = 0.35f;
        [Tooltip("앉기·일어나기 동작이 끝났다고 볼 때까지 기다리는 최대 시간 (초, 클립이 없거나 멈췄을 때 대비)")]
        [SerializeField, Min(0.1f)] private float _seatActionTimeoutSeconds = 3f;

        [Header("크리처 안내 대사")]
        [SerializeField] private string _notNightLine = "과외는 밤에만 한다.";
        [SerializeField] private string _noTimeLeftLine = "이제 가르칠 시간이 없어.";
        [SerializeField] private string _doneTonightLine = "오늘 과외는 끝났다.";
        [SerializeField] private string _nothingToTeachLine = "오늘은 가르칠 게 없다.";
        [Tooltip("받은 의뢰가 없을 때 '의뢰 전달하기'를 고르면")]
        [SerializeField] private string _nothingBroughtLine = "가져온 게 없네.";
        [Tooltip("같은 밤 하다 만 과외를 이어 할 때 (설명·시범 대신)")]
        [SerializeField] private string _resumeLine = "어디까지 했더라… 이어서 하자.";
        [Tooltip("1일 밤 빛나라 과외를 시작할 때")]
        [SerializeField] private string _firstNightLine = "이제 네 빛은 네가 밝혀라.";
        [Tooltip("처음 음성 과외에서 첫 차례 앞에 한 번")]
        [SerializeField, TextArea(1, 2)] private string _firstVoiceGuideLine = "V를 누른 채로 또박또박 말하고, 다 말하면 떼라.";
        [Tooltip("음성을 끈 사람의 음성 주문 과외 (시범 뒤, 바로 배움)")]
        [SerializeField] private string _voiceOffLine = "소리 내지 않아도 된다. 손짓만 기억해 둬.";

        [Header("과외 HUD 문구")]
        [SerializeField] private string _turnTitleFormat = "{0} 과외 · {1}/{2}";
        [SerializeField] private string _voicePrompt = "V를 누르고 말해 보세요";
        [SerializeField] private string _drawPrompt = "마법진을 그려 보세요";
        [SerializeField] private string _drawRetry = "다시 그려 보세요";
        [SerializeField] private string _demoCaption = "이렇게 그린다";
        [SerializeField] private string _leaveHint = "Esc 나가기";
        [Tooltip("{0} 주문 이름, {1} 점수")]
        [SerializeField] private string _learnedToastFormat = "{0}을(를) 배웠다! 실기 +{1}";

        public IReadOnlyList<TutoringLesson> Lessons => _lessons;
        public int FirstDay => _firstDay;
        public int LastDay => Mathf.Max(_firstDay, _lastDay);
        public int PracticalScore => _practicalScore;
        public float RetryDelaySeconds => _retryDelaySeconds;
        public float VoiceThreshold => _voiceThreshold;
        public float PassDelaySeconds => _passDelaySeconds;
        public float SeatFadeOutSeconds => _seatFadeOutSeconds;
        public float SeatHoldSeconds => _seatHoldSeconds;
        public float SeatFadeInSeconds => _seatFadeInSeconds;
        public float SeatActionTimeoutSeconds => _seatActionTimeoutSeconds;

        public string NotNightLine => _notNightLine;
        public string NoTimeLeftLine => _noTimeLeftLine;
        public string DoneTonightLine => _doneTonightLine;
        public string NothingToTeachLine => _nothingToTeachLine;
        public string NothingBroughtLine => _nothingBroughtLine;
        public string ResumeLine => _resumeLine;
        public string FirstNightLine => _firstNightLine;
        public string FirstVoiceGuideLine => _firstVoiceGuideLine;
        public string VoiceOffLine => _voiceOffLine;

        public string TurnTitleFormat => _turnTitleFormat;
        public string VoicePrompt => _voicePrompt;
        public string DrawPrompt => _drawPrompt;
        public string DrawRetry => _drawRetry;
        public string DemoCaption => _demoCaption;
        public string LeaveHint => _leaveHint;

        public string LearnedToast(string spellName, int score) => string.Format(_learnedToastFormat, spellName, score);

        public bool IsTutoringDay(int day) => day >= FirstDay && day <= LastDay;

        /// <summary>판정에 해당하는 크리처 대사 (Ok면 null).</summary>
        public string LineFor(TutoringAvailability availability)
        {
            switch (availability)
            {
                case TutoringAvailability.NotTutoringDay: return _noTimeLeftLine;
                case TutoringAvailability.NotNight: return _notNightLine;
                case TutoringAvailability.DoneTonight: return _doneTonightLine;
                case TutoringAvailability.NothingToTeach: return _nothingToTeachLine;
                default: return null;
            }
        }

        public TutoringLesson FindLesson(string spellId)
        {
            foreach (var lesson in _lessons)
                if (lesson != null && lesson.Id == spellId) return lesson;
            return null;
        }
    }
}
