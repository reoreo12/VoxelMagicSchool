// 마법진 그리기 지휘자 (플레이어에 붙음, 3D·복도 공용): C키(배운 마법진을 먼저 고르고 그림)·과외 입구(ISpellDrawingCommands)로 그리기를 열고,
// 모듈 DrawingSession(판정 없이 끝내기)으로 카운트다운·그리기를 돌린 뒤 고른 도안과 비교(자유 그리기는 판정 없음) → SpellCaster.Judge → (성공이면 내리찍기 동작) → Complete 순서로 진행한다.
// 화면(SpellDrawingPadView)은 Core SpellDrawingPad만 보고, 획 입력·끝내기·취소도 패드를 거쳐 들어온다.
using System;
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.SpellDrawing;

namespace VoxelMagic.Gameplay
{
    public sealed class DrawingSpellInput : MonoBehaviour, IGameContextBinder, ISpellDrawingCommands
    {
        [SerializeField, Tooltip("C를 알리는 입력 리더 (ISpellCastInput: 3D GameInputReader / 복도 SideScrollInputReader)")]
        private MonoBehaviour _input;
        [SerializeField] private SpellCaster _caster;
        [SerializeField, Tooltip("비우면 성공 동작 없이 설정한 지연 뒤 효과")]
        private SpellCastPresenter _presenter;
        [SerializeField] private SpellDrawingConfig _config;

        private GameContext _context;
        private SpellDrawingPad _pad;
        private DrawingSession _session;
        private SpellCircleClassifier _classifier;
        private SpellDrawingRequest _request;
        private Action<SpellAttempt> _done;
        private SpellAttempt _pending;   // 판정은 끝났고 성공 연출이 끝나길 기다리는 결과
        private float _waitTimer;
        private bool _waitingMotion;
        private bool _openingEveryday;  // C키로 여는 중 (고르기 목록을 유지)
        private bool _landed;           // 이번 성공의 "손이 바닥에 닿음"을 이미 알림
        private bool _pausingClock;     // 이번 그리기가 게임 시계를 멈춤 (보스전 규칙·요청)
        private GameClock _clock;

        /// <summary>그리는 동안 시계를 멈출 때 쓰는 원인 이름 (TimePause·시전 차단 건너뛰기 공용).</summary>
        public const string PauseCause = "마법진 그리기";

        public bool IsOpen => _request != null;
        /// <summary>성공한 마법진의 손이 바닥에 닿는 순간 (동작이 없으면 판정 직후): 주문 + 그린 획(0~1). 바닥 마법진이 받는다.</summary>
        public event Action<SpellDefinition, StrokeSet> CircleLanded;
        /// <summary>마법진 설정 (바닥 마법진·불꽃이 같은 값을 읽음).</summary>
        public SpellDrawingConfig Config => _config;

        public void Bind(GameContext context)
        {
            Unbind();
            _context = context;
            _pad = context.SpellDrawing;
            if (_pad != null)
            {
                _pad.StrokeBegan += OnStrokeBegan;
                _pad.PointAdded += OnPointAdded;
                _pad.StrokeEnded += OnStrokeEnded;
                _pad.FinishRequested += RequestFinish;
                _pad.CancelRequested += RequestCancel;
                _pad.SelectRequested += OnSelectRequested;
            }
            context.SetSpellDrawingCommands(this);
            _clock = context.Clock;
            if (_clock != null) _clock.DayEndReached += OnDayEnd;
        }

        private void Unbind()
        {
            if (_pad != null)
            {
                _pad.StrokeBegan -= OnStrokeBegan;
                _pad.PointAdded -= OnPointAdded;
                _pad.StrokeEnded -= OnStrokeEnded;
                _pad.FinishRequested -= RequestFinish;
                _pad.CancelRequested -= RequestCancel;
                _pad.SelectRequested -= OnSelectRequested;
            }
            if (_context != null && ReferenceEquals(_context.SpellDrawingCommands, this)) _context.SetSpellDrawingCommands(null);
            if (_clock != null) _clock.DayEndReached -= OnDayEnd;
            _clock = null;
            _pad = null;
        }

        private void OnEnable()
        {
            if (_input is ISpellCastInput input) input.DrawSpellPressed += OnDrawPressed;
            if (_presenter != null)
            {
                _presenter.CircleFinished += OnMotionFinished;
                _presenter.CircleImpacted += OnMotionImpact;
            }
        }

        private void OnDisable()
        {
            if (_input is ISpellCastInput input) input.DrawSpellPressed -= OnDrawPressed;
            if (_presenter != null)
            {
                _presenter.CircleFinished -= OnMotionFinished;
                _presenter.CircleImpacted -= OnMotionImpact;
            }
            if (IsOpen) RequestCancel();
        }

        private void OnDestroy() => Unbind();

        // C: 닫혀 있으면 일상 그리기를 열고, 그리는 중이면 일찍 끝낸다.
        private void OnDrawPressed()
        {
            if (IsOpen) RequestFinish();
            else OpenEveryday();
        }

        /// <summary>일상 그리기: 배운 마법진 목록을 왼쪽에 두고, 마지막으로 쓴 것(없으면 첫 번째)을 골라 연다.</summary>
        public bool OpenEveryday()
        {
            if (IsOpen || _pad == null || _config == null || _caster == null || !_caster.IsBound) return false;
            if (!_context.SpellGate.CanBegin(SpellInputKind.MagicCircle)) return false;
            if (_context.Tutoring != null && _context.Tutoring.IsActive) return false; // 과외 중 C는 무시 (과외가 판을 연다)
            var locked = _context.DrawingRules?.Current?.LockedSpell;
            var choices = locked != null ? new List<SpellDefinition> { locked } : new List<SpellDefinition>(EverydayChoices());
            if (choices.Count == 0)
            {
                _context.SpellChannel.ShowNotice(SpellNotice.NoCircleLearned);
                return false;
            }
            string last = _context.Spells?.LastCircleSpellId;
            int index = Mathf.Max(0, choices.FindIndex(s => s.Id == last));
            var pictures = new List<IReadOnlyList<Vector2[]>>();
            foreach (var spell in choices)
            {
                var template = _config.FindTemplate(spell.TemplateId);
                pictures.Add(template != null ? SpellDrawingConfig.ToArrays(template.Strokes) : new List<Vector2[]>());
            }
            _pad.SetChoices(choices, pictures, index, locked: locked != null);
            var request = ForSpell(choices[index]);
            if (locked != null) request.RequireLearned = false; // 장면이 정한 주문 (축제 불꽃)
            _openingEveryday = true;
            try { return Open(request); }
            finally { _openingEveryday = false; }
        }

        // 고른 주문으로 그리기 조건: 도안 주문은 그 도안과 비교, 자유 그리기(불꽃)는 판정 없음.
        private static SpellDrawingRequest ForSpell(SpellDefinition spell)
        {
            var request = SpellDrawingRequest.Everyday();
            request.Spell = spell;
            request.JudgeMode = spell.FreeDraw ? SpellDrawingJudgeMode.None : SpellDrawingJudgeMode.Template;
            return request;
        }

        private void OnSelectRequested(int index)
        {
            if (_request == null || _pending != null || index < 0 || index >= _pad.Choices.Count) return;
            var spell = _pad.Choices[index];
            _request.Spell = spell;
            _request.JudgeMode = spell.FreeDraw ? SpellDrawingJudgeMode.None : SpellDrawingJudgeMode.Template;
            _pad.SetSelected(index, BuildGuide(_request) ?? Array.Empty<Vector2[]>());
            if (_context.Spells != null) _context.Spells.LastCircleSpellId = spell.Id;
        }

        // 일상에서 고를 수 있는 마법진: 배움 + 평소 사용 + (자유 그리기이거나 도안이 있음).
        private IEnumerable<SpellDefinition> EverydayChoices()
        {
            var catalog = _caster.Catalog;
            var learned = _context?.Spells?.Learned;
            if (catalog == null || learned == null) yield break;
            foreach (var spell in catalog.ByInput(SpellInputKind.MagicCircle))
            {
                if (spell == null || !spell.EverydayCastable || !learned.Has(spell)) continue;
                if (spell.FreeDraw || _config.FindTemplate(spell.TemplateId) != null) yield return spell;
            }
        }

        public bool Open(SpellDrawingRequest request, Action<SpellAttempt> done = null)
        {
            if (request == null || IsOpen || _pad == null || _config == null || _config.Session == null) return false;
            if (_caster == null || !_caster.IsBound) return false;
            var guide = BuildGuide(request);
            if (guide == null) return false; // 지정한 주문의 도안이 없음
            if (!_caster.TryBegin(SpellInputKind.MagicCircle, SpellCastState.Drawing, out _)) return false;

            EnsureSession();
            if (!_openingEveryday) _pad.SetChoices(null, null, -1, locked: true); // 과외·장면: 목록 없음
            else if (_context.Spells != null && request.Spell != null) _context.Spells.LastCircleSpellId = request.Spell.Id;
            _request = request;
            _done = done;
            _session.SetAreaPixelSize(_pad.AreaPixels);
            float? limit = request.ResolveTimeLimit();
            _pad.Open(guide, _config.Session.GuideAlpha, limit ?? _config.Session.TimeLimitSec);
            if (!_session.Start(limit, request.UseCountdown))
            {
                _request = null;
                _done = null;
                _pad.SetPhase(SpellDrawingPhase.Closed);
                _caster.Cancel();
                return false;
            }
            if (request.PauseClock || (_context.DrawingRules?.Current?.PauseClockWhileDrawing ?? false)) PauseClock(true);
            SyncPad();
            return true;
        }

        // 보스전: 그리는 동안 게임 시계를 멈추고, 그 멈춤 때문에 시전이 끊기지 않게 시계 차단만 건너뜀.
        private void PauseClock(bool on)
        {
            if (on == _pausingClock || _context == null) return;
            _pausingClock = on;
            if (on)
            {
                _context.SpellGate.Allow(PauseCause, SpellGateBypass.ClockPause);
                _context.Pause.Acquire(PauseLevel.GameClock, PauseCause);
            }
            else
            {
                _context.Pause.Release(PauseCause);
                _context.SpellGate.Release(PauseCause);
            }
        }

        // 24시: 그리는 중·성공 동작 중이면 판정·효과 없이 바로 닫는다.
        private void OnDayEnd()
        {
            if (!IsOpen) return;
            if (_session != null && (_session.State == DrawingState.Countdown || _session.State == DrawingState.Drawing))
            {
                _session.Cancel(); // → OnSessionCancelled
                return;
            }
            if (_caster != null && _caster.IsCasting) _caster.Cancel();
            Close(new SpellAttempt(SpellInputKind.MagicCircle, null, null, 0f, null, SpellCastOutcome.Cancelled));
        }

        public void RequestFinish()
        {
            if (_session != null && _session.State == DrawingState.Drawing) _session.FinishNow();
        }

        public void RequestCancel()
        {
            if (_session != null && (_session.State == DrawingState.Countdown || _session.State == DrawingState.Drawing))
                _session.Cancel(); // → OnSessionCancelled
        }

        private void EnsureSession()
        {
            if (_session != null) return;
            _session = new DrawingSession(_config.Session, _config.Judge, null, null);
            _session.SetJudgeEnabled(false);
            _session.StateChanged += _ => SyncPad();
            _session.TimeChanged += SyncPad;
            _session.StrokesChanged += () => _pad?.SetStrokes(_session.CurrentStrokes);
            _session.StrokesFinished += OnStrokesFinished;
            _session.Cancelled += OnSessionCancelled;
            _classifier = _config.CreateClassifier();
        }

        private void SyncPad()
        {
            if (_pad == null || _session == null || _request == null) return;
            if (_session.State == DrawingState.Countdown) _pad.SetPhase(SpellDrawingPhase.Countdown);
            else if (_session.State == DrawingState.Drawing) _pad.SetPhase(SpellDrawingPhase.Drawing);
            _pad.SetTimes(_session.CountdownRemaining, _session.TimeRemaining);
        }

        private void Update()
        {
            if (_session != null && (_session.State == DrawingState.Countdown || _session.State == DrawingState.Drawing))
            {
                // 책·대화·맵 이동 등으로 시전이 끊겼으면 그리기도 닫는다.
                if (_caster == null || !_caster.IsCasting) { _session.Cancel(); return; }
                _session.Tick(Time.unscaledDeltaTime);
                return;
            }
            if (_pending == null) return;
            if (!_caster.IsCasting) { Close(null); return; } // 연출 도중 끊김 (SpellCaster가 취소로 끝냄)
            _waitTimer -= Time.deltaTime; // 동작(Animator)과 같은 게임 시간으로 센다 (느리게 돌아도 동작보다 먼저 끝나지 않게)
            if (_waitTimer <= 0f) CompletePending();
        }

        // ── 화면의 획 입력 ──
        private void OnStrokeBegan(Vector2 p) => _session?.BeginStroke(p);
        private void OnPointAdded(Vector2 p) => _session?.AddPoint(p);
        private void OnStrokeEnded(Vector2 p) => _session?.EndStroke(p);

        private void OnSessionCancelled()
        {
            if (_caster != null && _caster.IsCasting) _caster.Cancel();
            Close(new SpellAttempt(SpellInputKind.MagicCircle, null, null, 0f, null, SpellCastOutcome.Cancelled));
        }

        private void OnStrokesFinished(StrokeSet drawn, float drawSeconds)
        {
            _pad.SetPhase(SpellDrawingPhase.Finishing);
            var attempt = _caster.Judge(BuildRequest(drawn, drawSeconds));
            if (attempt == null) { Close(null); return; }
            if (!attempt.Succeeded)
            {
                _caster.Complete(attempt);
                Close(attempt);
                return;
            }
            // 성공: 그 주문의 동작(내리찍기 → 일어나기, 불꽃은 손 뻗기)이 끝나면 효과 (동작이 없으면 설정한 지연 뒤).
            _pending = attempt;
            _landed = false;
            _waitingMotion = _presenter != null && _presenter.PlayCircle(attempt.Best);
            _waitTimer = _waitingMotion ? _config.MotionMaxWaitFor(attempt.Best) : _config.NoMotionDelaySeconds;
            if (!_waitingMotion) Land();
            if (_waitTimer <= 0f) CompletePending();
        }

        private void OnMotionImpact()
        {
            if (_pending != null && _waitingMotion) Land();
        }

        private void OnMotionFinished()
        {
            if (_pending != null && _waitingMotion) CompletePending();
        }

        // 효과 순간: 손이 바닥에 닿음 / 불꽃은 손이 꼭대기 (클립에 이벤트가 없으면 동작이 끝날 때) → 바닥 마법진·불꽃
        private void Land()
        {
            if (_landed || _pending == null) return;
            _landed = true;
            var drawn = (_pending.Payload as SpellDrawingResult)?.Drawn ?? StrokeSet.Empty;
            CircleLanded?.Invoke(_pending.Best, drawn);
        }

        private void CompletePending()
        {
            Land();
            var attempt = _pending;
            _pending = null;
            _waitingMotion = false;
            _caster.Complete(attempt);
            Close(attempt);
        }

        private void Close(SpellAttempt attempt)
        {
            var done = _done;
            _request = null;
            _done = null;
            _pending = null;
            _waitingMotion = false;
            PauseClock(false);
            _pad?.SetPhase(SpellDrawingPhase.Closed);
            done?.Invoke(attempt);
        }

        // ── 가이드·후보 ──
        private IReadOnlyList<Vector2[]> BuildGuide(SpellDrawingRequest request)
        {
            switch (request.Guide)
            {
                case SpellDrawingGuide.Full:
                    var template = request.Spell != null ? _config.FindTemplate(request.Spell.TemplateId) : null;
                    return template != null ? SpellDrawingConfig.ToArrays(template.Strokes) : null;
                case SpellDrawingGuide.None:
                    return Array.Empty<Vector2[]>();
                default:
                    if (request.Spell != null && request.Spell.FreeDraw) return Array.Empty<Vector2[]>(); // 자유 그리기: 빈 판
                    var list = new List<Vector2[]> { _config.SharedCircle() };
                    if (_config.EverydayShowsInnerGuide)
                    {
                        // 고른 마법진(분류 모드면 배운 마법진 전부)의 안쪽 모양만 (도안의 원 선은 공유 원과 겹치므로 뺌)
                        var splitter = _config.CreateSplitter();
                        foreach (var spell in request.Spell != null ? new[] { request.Spell } : CandidateSpells(request))
                        {
                            var t = _config.FindTemplate(spell.TemplateId);
                            if (t == null) continue;
                            splitter.Split(t.Strokes, out _, out var inner);
                            list.AddRange(SpellDrawingConfig.ToArrays(inner.IsEmpty ? t.Strokes : inner));
                        }
                    }
                    return list;
            }
        }

        private SpellCastRequest BuildRequest(StrokeSet drawn, float drawSeconds)
        {
            var input = SpellInputKind.MagicCircle;
            var matches = new List<CircleMatch>();
            SpellCastRequest request;
            if (drawn == null || drawn.IsEmpty)
                request = SpellCastRequest.Failed(input, SpellCastOutcome.NoInput);
            else if (_request.JudgeMode == SpellDrawingJudgeMode.None)
                request = _request.Spell != null
                    ? new SpellCastRequest(input, new[] { new SpellCandidate(_request.Spell, 1f) })
                    : SpellCastRequest.Failed(input, SpellCastOutcome.LowSimilarity);
            else
            {
                var bySpell = new Dictionary<string, SpellDefinition>();
                var templates = new List<SpellTemplate>();
                foreach (var spell in CandidateSpells(_request))
                {
                    var template = _config.FindTemplate(spell.TemplateId);
                    if (template == null || bySpell.ContainsKey(template.Id)) continue;
                    bySpell[template.Id] = spell;
                    templates.Add(template);
                }
                matches = _classifier.Classify(drawn, templates);
                var candidates = new List<SpellCandidate>();
                foreach (var match in matches) candidates.Add(new SpellCandidate(bySpell[match.TemplateId], match.Score));
                request = new SpellCastRequest(input, candidates);
                // 비교할 도안이 하나도 없으면(아무 마법진도 안 배움) 빈 그림이 아니라 "안 닮음"으로 실패.
                if (candidates.Count == 0) request.PresetOutcome = SpellCastOutcome.LowSimilarity;
            }
            request.RequireLearned = _request.RequireLearned;
            request.CheckAllowList = _request.CheckAllowList;
            request.ThresholdOverride = _request.ThresholdOverride;
            request.Payload = new SpellDrawingResult(drawn, drawSeconds, matches, _request.Cause);
            return request;
        }

        // 분류: 배운 + 평소 쓰는 마법진 (기획 5-1, 안 배운 도안은 비교 목록에 없음). 지정 모드: 그 주문 하나.
        private IEnumerable<SpellDefinition> CandidateSpells(SpellDrawingRequest request)
        {
            if (request.JudgeMode == SpellDrawingJudgeMode.Template)
            {
                if (request.Spell != null) yield return request.Spell;
                yield break;
            }
            var catalog = _caster.Catalog;
            if (catalog == null) yield break;
            var learned = _context?.Spells?.Learned;
            foreach (var spell in catalog.ByInput(SpellInputKind.MagicCircle))
            {
                if (spell == null || !spell.EverydayCastable) continue;
                if (learned == null || !learned.Has(spell)) continue;
                yield return spell;
            }
        }
    }
}
