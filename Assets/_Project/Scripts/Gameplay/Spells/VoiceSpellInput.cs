// 음성 주문 입력 (플레이어에 붙음): V 누름 → 시전 가능하면 SpellCaster 시작 + 녹음, V 뗌 → 알아듣는 중, 받아쓴 글자 → 음성 주문 전체와 비교한 후보로 판정.
// 과외 음성 차례면 그날 주문 하나로만 판정하고(TutoringSession.BuildVoiceRequest), 과외 중 다른 때의 V는 무시한다.
// 꾹 누르기 / 한 번 눌러 시작·다시 눌러 끝 두 방식. 시전이 도중에 끊기면(책·대화·시간 초과) 녹음·변환을 취소하고 늦게 온 결과는 버린다.
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.Voice;
using SpellInputKind = VoxelMagic.Core.SpellInputKind;

namespace VoxelMagic.Gameplay
{
    public sealed class VoiceSpellInput : MonoBehaviour, IGameContextBinder
    {
        [SerializeField, Tooltip("V 누름·뗌을 알리는 입력 리더 (ISpellCastInput: 3D GameInputReader / 복도 SideScrollInputReader)")]
        private MonoBehaviour _input;
        [SerializeField] private SpellCaster _caster;

        private readonly JamoSimilarityAdapter _similarity = new JamoSimilarityAdapter();
        private GameContext _context;
        private VoiceSpellService _service;
        private bool _awaiting;   // 이 입력이 시작한 시전의 결과를 기다리는 중
        private bool _recording;  // 아직 녹음 중 (뗌 전)

        public void Bind(GameContext context)
        {
            _context = context;
            if (_caster != null) _caster.Resolved += OnResolved;
            AttachService();
        }

        // 서비스(씬 사이 유지)의 Awake가 Bind보다 늦을 수 있어 Start와 V 누름에서도 다시 찾는다.
        private void Start() => AttachService();

        private void AttachService()
        {
            if (_service != null || _context == null) return;
            _service = VoiceSpellService.Current;
            if (_service == null) return;
            _service.TranscriptionCompleted += OnTranscribed;
            _context.SetVoiceSettings(_service);
        }

        private void OnEnable()
        {
            if (!(_input is ISpellCastInput input)) return;
            input.CastSpellPressed += OnPressed;
            input.CastSpellReleased += OnReleased;
        }

        private void OnDisable()
        {
            if (!(_input is ISpellCastInput input)) return;
            input.CastSpellPressed -= OnPressed;
            input.CastSpellReleased -= OnReleased;
        }

        private void OnDestroy()
        {
            // 서비스는 씬을 넘어 살아 있으므로 꼭 구독을 푼다.
            if (_service != null) _service.TranscriptionCompleted -= OnTranscribed;
            if (_caster != null) _caster.Resolved -= OnResolved;
            if (_awaiting) AbortEngine();
        }

        private void OnPressed()
        {
            if (_context == null || _caster == null) return;
            AttachService();
            if (_recording && _service != null && _service.Mode == PushToTalkMode.Toggle) { StopRecording(); return; }
            if (_caster.IsCasting || !_context.SpellGate.CanBegin(SpellInputKind.Voice, out _)) return;
            // 과외 중엔 음성 차례에만 말한다 (대사·마법진 차례 중 V는 무시).
            var tutoring = _context.Tutoring;
            if (tutoring != null && tutoring.IsActive && !tutoring.IsVoiceTurn) return;

            var channel = _context.SpellChannel;
            if (_service == null || !_service.IsVoiceEnabled) { channel.ShowNotice(SpellNotice.VoiceDisabled); return; }
            if (!_service.IsMicrophoneAvailable) { channel.ShowNotice(SpellNotice.NoMicrophone); return; }
            if (!_service.IsReady || _service.IsBusy) { channel.ShowNotice(SpellNotice.EngineLoading); return; }

            if (!_caster.TryBegin(SpellInputKind.Voice, SpellCastState.Listening, out _)) return;
            _awaiting = true;
            _recording = true;
            _service.Trigger.Press();
        }

        private void OnReleased()
        {
            if (_service != null && _service.Mode == PushToTalkMode.Hold) StopRecording();
        }

        private void StopRecording()
        {
            if (!_recording) return;
            _recording = false;
            _service.Trigger.Release();
            if (_awaiting) _caster.SetState(SpellCastState.Recognizing);
        }

        private void Update()
        {
            if (!_awaiting || _service == null) return;
            var engine = _service.Engine;
            if (engine == null) return;
            if (_recording)
            {
                // 최대 녹음 시간이 지나면 엔진이 스스로 변환을 시작한다 → 표시만 맞춘다.
                if (engine.State == SttState.Transcribing) StopRecording();
                else _caster.SetInputLevel(Mathf.Max(0f, engine.InputLevel));
            }
        }

        private void OnTranscribed(SttResult result)
        {
            if (!_awaiting) return; // 취소된 시도의 늦은 결과
            _awaiting = false;
            if (_recording) { _recording = false; _service.Trigger.Release(); }

            SpellCastRequest request;
            if (result.Succeeded)
            {
                // 과외 음성 차례면 그날 주문 하나로만 판정 (배움·허용 검사 끔).
                request = _context?.Tutoring?.BuildVoiceRequest(result.RawText, _similarity);
                if (request == null)
                {
                    var voiceSpells = _caster.Catalog != null ? _caster.Catalog.ByInput(SpellInputKind.Voice) : null;
                    request = new SpellCastRequest(SpellInputKind.Voice,
                        VoiceSpellCandidates.Build(voiceSpells, result.RawText, _similarity), result.RawText);
                }
            }
            else
            {
                request = SpellCastRequest.Failed(SpellInputKind.Voice, Classify(result));
            }
            _caster.Resolve(request);
        }

        // 엔진 실패를 주문 결과로 바꾼다: 소리가 없거나 짧으면 NoInput, 변환 시간 초과는 Timeout, 그 밖은 EngineError.
        private SpellCastOutcome Classify(SttResult result)
        {
            var settings = _service.Settings;
            var audio = result.Audio;
            if (audio == null || audio.Seconds < settings.MinAudioSeconds || AudioLevel.Peak(audio) < settings.MinSpeechLevel)
                return SpellCastOutcome.NoInput;
            return result.Error.Contains("시간 초과") ? SpellCastOutcome.Timeout : SpellCastOutcome.EngineError;
        }

        // SpellCaster가 시전을 끝냈는데(취소·시간 초과) 아직 기다리는 중이면 엔진을 멈춘다.
        private void OnResolved(SpellAttempt attempt)
        {
            if (!_awaiting || attempt.Input != SpellInputKind.Voice) return;
            _awaiting = false;
            AbortEngine();
        }

        private void AbortEngine()
        {
            _awaiting = false;
            _recording = false;
            if (_service == null) return;
            _service.Engine?.Cancel(); // 먼저 취소해야 아래 뗌이 변환을 시작하지 않는다
            _service.Trigger.Release();
        }
    }
}
