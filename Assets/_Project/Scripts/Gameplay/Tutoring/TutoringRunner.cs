// 과외 진행기 (크리처 굴에 하나): 크리처 메뉴·치트가 Begin을 부르면 설명 → 시범 → 차례 → 칭찬 → 배움을 대사창과 과외 화면으로 이어 간다.
// 규칙(차례 수·배움·점수·기록)은 Core TutoringSession. 음성 차례의 결과는 주문 창구(SpellChannel.Judged)로, 마법진 차례는 그리기 입구(SpellDrawingCommands.Open)의 끝 콜백으로 받는다.
// 마법진 차례: 앉아 있으면 화면을 가리고 일어선 자리로 → 그리기 판(과외 도안·판정) → 성공 동작이 끝나면 다시 앉혀 다음 대사. 시범 대사 동안 도안을 과외 HUD에 보여 준다.
// 과외 화면(GameScreen.Tutoring)은 대사창이 떠 있지 않을 때 연다: 대사창 입력은 대사창이 맨 위일 때만 받기 때문 (대사창이 닫히면 과외 화면이 시계를 이어서 멈춘다).
// 자리 연출(TutoringSeating)이 있으면 시작할 때 방석에 앉힌 뒤 설명을 시작하고, 끝나면 일어나 자리를 정리한 뒤 과외 화면을 닫는다.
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
        [Tooltip("방석에 앉히는 자리 연출 (비우면 선 채로 진행)")]
        [SerializeField] private TutoringSeating _seating;
        [Tooltip("마법진 도안 목록 (시범 도안을 찾음)")]
        [SerializeField] private SpellDrawingConfig _drawingConfig;

        private GameContext _context;
        private SpeakerProfile _currentSpeaker;
        private Coroutine _retry;
        private Coroutine _pass;
        private bool _closing;

        public TutoringConfig Config => _config;
        public GameContext Context => _context;
        public TutoringSession Session => _context?.Tutoring;
        public bool IsActive => Session != null && Session.IsActive;
        public TutoringSeating Seating => _seating;

        /// <summary>플레이어 차례가 시작될 때 (입력 쪽이 듣고 V 안내·그리기 판을 연다).</summary>
        public event Action<TutoringLesson, TutoringTurn> TurnStarted;
        /// <summary>과외가 끝날 때 (배움·나가기 모두). 입력 쪽이 진행 중인 차례를 정리한다.</summary>
        public event Action Ended;

        public void Bind(GameContext context)
        {
            _context = context;
            _context.Screens.Closed += OnScreenClosed;
            _context.SpellChannel.Judged += OnJudged;
        }

        private void OnDestroy()
        {
            if (_context == null) return;
            _context.Screens.Closed -= OnScreenClosed;
            _context.SpellChannel.Judged -= OnJudged;
            if (IsActive) Close();
            if (_seating != null) _seating.ResetNow();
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
                if (!lesson.IsVoice && SetDemoStrokes(lesson)) Session.SetStep(TutoringStep.Demo);
            }
            if (_seating != null && _seating.Creature != null) FocusRequests.Push(this, _seating.Creature, () => IsActive);
            if (_seating != null) StartCoroutine(SitThenSay(lines));
            else Say(lines, AfterIntro);
            return true;
        }

        // 크리처 메뉴에서 고른 직후엔 대사창이 닫히는 중이라 한 프레임 뒤 과외 화면을 열고, 앉기 동작이 끝나면 설명을 시작한다.
        private IEnumerator SitThenSay(List<string> lines)
        {
            yield return null;
            if (!IsActive) yield break;
            if (!_context.Dialogue.IsPlaying) EnsureScreen();
            _seating.Sit(() =>
            {
                if (IsActive) Say(lines, AfterIntro);
            });
        }

        // 시범 도안 획을 세션에 넣는다 (과외 HUD가 그림). 도안이 없으면 false.
        private bool SetDemoStrokes(TutoringLesson lesson)
        {
            var template = _drawingConfig != null ? _drawingConfig.FindTemplate(lesson.DemoTemplateId) : null;
            if (template == null) return false;
            Session.DemoStrokes = SpellDrawingConfig.ToArrays(template.Strokes);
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
            if (!Session.Lesson.IsVoice && _seating != null && _seating.IsSitting)
            {
                // 마법진은 서서 그린다: 가린 채 일어선 자리로 옮긴 뒤 차례 시작.
                _seating.StandForDrawing(() => { if (IsActive) EnterTurn(); });
                return;
            }
            Session.SetStep(TutoringStep.Turn);
            TurnStarted?.Invoke(Session.Lesson, Session.CurrentTurn);
            if (!Session.Lesson.IsVoice) OpenDrawing();
        }

        // ── 마법진 차례 ──

        private void OpenDrawing()
        {
            var commands = _context.SpellDrawingCommands;
            var spell = Session.Lesson.Spell;
            var request = new SpellDrawingRequest
            {
                Spell = spell,
                Guide = Session.CurrentTurn.ShowGuide ? SpellDrawingGuide.Full : SpellDrawingGuide.None,
                JudgeMode = spell.FreeDraw ? SpellDrawingJudgeMode.None : SpellDrawingJudgeMode.Template,
                RequireLearned = false,
                CheckAllowList = false,
                Cause = GateCause
            };
            if (commands == null || !commands.Open(request, OnDrawn))
            {
                Debug.LogWarning($"[과외] 마법진 그리기를 열지 못해 과외를 끝냅니다 ({spell.Id}).", this);
                Exit();
            }
        }

        // 그리기 끝 (성공이면 성공 동작·효과가 끝난 뒤): 취소(Esc) = 나가기, 성공 = 통과, 그 밖 = 다시.
        private void OnDrawn(SpellAttempt attempt)
        {
            if (!IsActive || Session.Step != TutoringStep.Turn) return;
            if (attempt != null && attempt.Outcome == SpellCastOutcome.Cancelled) { Exit(); return; }
            if (attempt != null && attempt.Succeeded) PassTurn();
            else FailTurn();
        }

        // 차례 중 시전 판정: 성공이면 시전 동작·효과를 잠깐 보여 준 뒤 통과, 실패면 실패 표시 뒤 같은 차례.
        private void OnJudged(SpellAttempt attempt)
        {
            if (!Session.Lesson.IsVoice || !Session.IsTurnAttempt(attempt) || _pass != null) return; // 마법진은 그리기 끝 콜백으로 받음
            if (attempt.Succeeded && attempt.Best == Session.Lesson.Spell)
            {
                Session.SetStep(TutoringStep.TurnResult);
                _pass = StartCoroutine(PassAfterDelay());
            }
            else FailTurn();
        }

        private IEnumerator PassAfterDelay()
        {
            yield return new WaitForSecondsRealtime(_config.PassDelaySeconds);
            _pass = null;
            PassTurn();
        }

        /// <summary>지금 차례 성공 (입력 쪽·치트). 남은 차례가 있으면 다음 차례, 없으면 칭찬 → 배움.</summary>
        public void PassTurn()
        {
            if (!IsActive || (Session.Step != TutoringStep.Turn && Session.Step != TutoringStep.TurnResult)) return;
            StopRetry();
            Session.SetStep(TutoringStep.Talking);
            bool last = Session.PassTurn();
            Action next = last ? (Action)Praise : StartTurn;
            // 마법진 차례로 일어서 있었으면 가린 채 다시 앉힌 뒤 대사.
            if (_seating != null && _seating.IsInPlace && !_seating.IsSitting) _seating.SitBack(() => { if (IsActive) next(); });
            else next();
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
            if (_pass != null)
            {
                StopCoroutine(_pass);
                _pass = null;
            }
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
            if (_context.Dialogue.IsPlaying)
            {
                _context.Dialogue.Abort(); // 끊김 콜백이 다시 Exit를 부른다
                // 대사창은 끊김을 따로 듣지 않으므로 화면도 여기서 닫는다.
                if (!_context.Dialogue.IsPlaying) _context.Screens.Close(GameScreen.Dialogue);
                return;
            }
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
            if (_seating != null && _seating.IsInPlace)
            {
                // 일어나는 동안에도 과외 화면으로 시계·입력을 막아 두었다가 정리가 끝나면 닫는다.
                EnsureScreen();
                _seating.Stand(() => _context.Screens.Close(GameScreen.Tutoring));
            }
            else _context.Screens.Close(GameScreen.Tutoring);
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
