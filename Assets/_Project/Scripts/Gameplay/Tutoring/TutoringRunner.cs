// 과외 진행기 (크리처 굴에 하나): 크리처 메뉴·치트가 Begin을 부르면 설명 → 시범 → 차례 → 칭찬 → 배움을 대사창과 과외 화면으로 이어 간다.
// 규칙(차례 수·배움·점수·기록)은 Core TutoringSession, 입력별 차례(음성 V·마법진 판)는 TurnStarted를 듣는 쪽이 맡고 PassTurn/FailTurn으로 결과를 알린다.
// 과외 화면(GameScreen.Tutoring)은 대사창이 떠 있지 않을 때 연다: 대사창 입력은 대사창이 맨 위일 때만 받기 때문 (대사창이 닫히면 과외 화면이 시계를 이어서 멈춘다).
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class TutoringRunner : MonoBehaviour, IGameContextBinder
    {
        public const string GateCause = "과외";

        [SerializeField] private TutoringConfig _config;
        [Tooltip("크리처 없이 시작할 때(치트) 대사창에 쓸 화자. 크리처 메뉴에서 시작하면 그 크리처의 화자")]
        [SerializeField] private SpeakerProfile _speaker;

        private GameContext _context;
        private SpeakerProfile _currentSpeaker;
        private Coroutine _retry;
        private bool _closing;

        public TutoringConfig Config => _config;
        public GameContext Context => _context;
        public TutoringSession Session => _context?.Tutoring;
        public bool IsActive => Session != null && Session.IsActive;

        /// <summary>플레이어 차례가 시작될 때 (입력 쪽이 듣고 V 안내·그리기 판을 연다).</summary>
        public event Action<TutoringLesson, TutoringTurn> TurnStarted;
        /// <summary>과외가 끝날 때 (배움·나가기 모두). 입력 쪽이 진행 중인 차례를 정리한다.</summary>
        public event Action Ended;

        public void Bind(GameContext context)
        {
            _context = context;
            _context.Screens.Closed += OnScreenClosed;
        }

        private void OnDestroy()
        {
            if (_context == null) return;
            _context.Screens.Closed -= OnScreenClosed;
            if (IsActive) Close();
        }

        // ── 시작 판정 ──

        public int Day => _context?.Clock != null ? _context.Clock.Day : (_config != null ? _config.FirstDay : 1);
        public bool IsNight => _context?.Clock == null || _context.Clock.Period == TimeOfDay.Night;

        /// <summary>"과외 받기" 판정 (4-2).</summary>
        public TutoringAvailability Check(out TutoringLesson lesson)
        {
            lesson = null;
            if (_context == null || _config == null) return TutoringAvailability.NotTutoringDay;
            return _context.Progress.Tutoring.Check(_config, Day, IsNight, _context.Spells.Learned, out lesson);
        }

        // ── 진행 ──

        /// <summary>과외를 시작한다. openingLine은 설명 앞에 붙일 말(1일 밤 연결 대사 등). 이미 진행 중이면 false.</summary>
        public bool Begin(TutoringLesson lesson, SpeakerProfile speaker = null, string openingLine = null)
        {
            if (_context == null || _config == null || IsActive) return false;
            if (!Session.Begin(_config, lesson, Day)) return false;
            _currentSpeaker = speaker != null ? speaker : _speaker;
            _closing = false;
            _context.SpellGate.Allow(GateCause);
            if (!_context.Screens.IsOpen(GameScreen.Dialogue)) EnsureScreen();

            var lines = new List<string>();
            if (!string.IsNullOrEmpty(openingLine)) lines.Add(openingLine);
            if (Session.IsResuming)
            {
                lines.Add(_config.ResumeLine);
            }
            else
            {
                lines.AddRange(lesson.IntroLines);
                lines.Add(lesson.DemoLine);
                // 마법진은 시범 대사 동안 도안을 보여 준다.
                if (!lesson.IsVoice && lesson.DemoTemplateId != null) Session.SetStep(TutoringStep.Demo);
            }
            Say(lines, AfterIntro);
            return true;
        }

        /// <summary>1일 밤 임시 진입점: 진도 첫 과외(빛나라)를 연결 대사로 시작한다 (튜토리얼 본편이 생기면 거기서 부름).</summary>
        public bool BeginFirstNight()
        {
            if (_config == null || _config.Lessons.Count == 0) return false;
            return Begin(_config.Lessons[0], null, _config.FirstNightLine);
        }

        private void AfterIntro()
        {
            if (!IsActive) return;
            var lesson = Session.Lesson;
            if (lesson.IsVoice && !VoiceUsable())
            {
                // 음성을 끈 사람: 따라 하기 없이 설명만 듣고 배운다 (4-4).
                Say(new[] { _config.VoiceOffLine }, Praise);
                return;
            }
            StartTurn();
        }

        // 음성을 켰고 마이크가 있는지 (설정 창구가 없는 씬은 음성 사용 불가로 본다).
        private bool VoiceUsable()
        {
            var voice = _context.VoiceSettings;
            return voice != null && voice.IsVoiceEnabled && voice.IsMicrophoneAvailable;
        }

        private void StartTurn()
        {
            if (!IsActive) return;
            if (!Session.HasTurnLeft) { Praise(); return; }
            var lines = new List<string>();
            var turn = Session.CurrentTurn;
            if (!string.IsNullOrEmpty(turn.BeforeLine)) lines.Add(turn.BeforeLine);
            if (Session.Lesson.IsVoice && Session.TurnIndex == 0 && !Session.IsResuming && IsFirstVoiceLesson(Session.Lesson))
                lines.Add(_config.FirstVoiceGuideLine);
            Say(lines, EnterTurn);
        }

        // 진도에서 처음 나오는 음성 과외인지 (V 사용법을 한 번만 알려 준다).
        private bool IsFirstVoiceLesson(TutoringLesson lesson)
        {
            foreach (var l in _config.Lessons)
                if (l != null && l.IsVoice) return l == lesson;
            return false;
        }

        private void EnterTurn()
        {
            if (!IsActive) return;
            EnsureScreen();
            Session.SetStep(TutoringStep.Turn);
            TurnStarted?.Invoke(Session.Lesson, Session.CurrentTurn);
        }

        /// <summary>지금 차례 성공 (입력 쪽·치트). 남은 차례가 있으면 다음 차례, 없으면 칭찬 → 배움.</summary>
        public void PassTurn()
        {
            if (!IsActive || (Session.Step != TutoringStep.Turn && Session.Step != TutoringStep.TurnResult)) return;
            StopRetry();
            Session.SetStep(TutoringStep.Talking);
            if (Session.PassTurn()) Praise();
            else StartTurn();
        }

        /// <summary>지금 차례 실패: 결과 표시 뒤 같은 차례를 다시 연다 (음성은 V를 다시 누르면 되고, 마법진은 판을 다시 연다).</summary>
        public void FailTurn()
        {
            if (!IsActive || Session.Step != TutoringStep.Turn) return;
            Session.SetStep(TutoringStep.TurnResult);
            StopRetry();
            _retry = StartCoroutine(RetryAfterDelay());
        }

        private IEnumerator RetryAfterDelay()
        {
            yield return new WaitForSecondsRealtime(_config.RetryDelaySeconds);
            _retry = null;
            if (IsActive && Session.Step == TutoringStep.TurnResult) EnterTurn();
        }

        private void StopRetry()
        {
            if (_retry == null) return;
            StopCoroutine(_retry);
            _retry = null;
        }

        private void Praise()
        {
            if (!IsActive) return;
            Session.SetStep(TutoringStep.Talking);
            Say(Session.Lesson.PraiseLines, Learn);
        }

        private void Learn()
        {
            if (!IsActive) return;
            var spell = Session.Lesson.Spell;
            int gained = Session.Learn();
            _context.Messages.ShowToast(_config.LearnedToast(spell.DisplayName, gained));
            Close();
        }

        /// <summary>과외에서 나간다 (Esc·나가기 버튼·대사 끊김). 통과한 차례는 그날 밤 동안 기억한다.</summary>
        public void Exit()
        {
            if (!IsActive || _closing) return;
            if (_context.Dialogue.IsPlaying) { _context.Dialogue.Abort(); return; } // 끊김 콜백이 다시 Exit를 부른다
            Close();
        }

        private void Close()
        {
            if (_closing) return;
            _closing = true;
            StopRetry();
            Ended?.Invoke();
            Session.End();
            _context.SpellGate.Release(GateCause);
            _context.Screens.Close(GameScreen.Tutoring);
            _closing = false;
        }

        private void EnsureScreen()
        {
            if (!_context.Screens.IsOpen(GameScreen.Tutoring)) _context.Screens.Open(GameScreen.Tutoring);
        }

        // Esc로 과외 화면이 닫힘 → 나가기.
        private void OnScreenClosed(GameScreen screen)
        {
            if (screen == GameScreen.Tutoring && IsActive && !_closing) Exit();
        }

        // 크리처 대사를 이어 말한 뒤 next. 빈 줄은 건너뛰고, 말할 게 없거나 대사창이 없으면 바로 next.
        private void Say(IEnumerable<string> texts, Action next)
        {
            var lines = new List<DialogueLine>();
            if (texts != null)
                foreach (var text in texts)
                    if (!string.IsNullOrEmpty(text)) lines.Add(new DialogueLine(_currentSpeaker, text));
            if (lines.Count > 0 && _context.Dialogue.HasPresenter && _context.Dialogue.Play(lines, next, Exit)) return;
            next?.Invoke();
        }
    }
}
