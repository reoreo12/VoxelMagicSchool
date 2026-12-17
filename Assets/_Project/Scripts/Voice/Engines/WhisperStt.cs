// 엔진 B: whisper.unity로 기기 안에서 변환하는 구현을 담는다. VOICESTT_WHISPER 정의가 있을 때만 컴파일된다.

#if VOICESTT_WHISPER
using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Whisper;

namespace VoxelMagic.Voice
{
    /// <summary>
    /// 엔진 B: Whisper 로컬 실행 (whisper.unity / whisper.cpp).
    /// MicrophoneRecorder로 녹음하고, 키를 떼면 녹음 전체를 한 번에 변환한다 (중간 결과 없음).
    /// 모델은 생성할 때 비동기로 불러오며, 다 불러오기 전에는 IsAvailable이 false다.
    /// keepMicrophoneOpen이면 마이크를 미리 열어 두고, 누르기 직전 preRoll초부터 뗀 뒤 postRoll초까지 잘라 쓴다
    /// (마이크 시작 지연으로 첫 음절이 잘리는 것을 막기 위해).
    /// 무음·너무 짧은 녹음은 변환하지 않는다 (Whisper가 무음에서 엉뚱한 문장을 만드는 것을 막기 위해).
    /// </summary>
    public sealed class WhisperStt : SpeechToTextEngineBase
    {
        private readonly string modelName; // 모델 이름 (확장자 제외, 예: ggml-tiny)
        private readonly bool useGpu; // GPU 사용 요청 여부
        private readonly string modelPath; // 모델 파일(.bin) 절대 경로
        private readonly string language; // 인식 언어 코드 (기본 ko)
        private readonly string initialPrompt; // Whisper 초기 프롬프트 (빈 문자열이면 쓰지 않음)
        private readonly float minSpeechLevel; // 이 최대 음량(0~1) 미만이면 무음으로 보고 변환하지 않음
        private readonly float minAudioSeconds; // 이보다 짧은 녹음(초)은 변환하지 않음
        private readonly bool keepMicrophoneOpen; // 마이크를 미리 열어 두는지
        private readonly double preRollSeconds; // 누르기 직전 포함할 길이 (초)
        private readonly double postRollMs; // 뗀 뒤 더 녹음할 길이 (ms)
        private readonly MicrophoneRecorder recorder; // 녹음기
        private readonly float warmUpSeconds; // 예열용 가짜 녹음 길이 (초). 0이면 예열하지 않음

        private WhisperWrapper whisper; // 불러온 Whisper 모델. 로딩 전이면 null
        private bool loading; // 모델 로딩 중인지
        private bool loadNotified; // 로딩 끝난 뒤 가용성 갱신을 이미 했는지
        private string loadError = ""; // 모델 파일 없음·로딩 실패 이유
        private string preferredDevice = ""; // 미리 열어 둘 마이크 장치 이름
        private TaskCompletionSource<bool> postRollSignal; // postRoll 대기가 끝나면 완료되는 신호
        private double postRollDeadlineMs; // postRoll 대기 종료 시각 (ms)

        public WhisperStt(ITimeSource time, float maxRecordSeconds, float transcribeTimeoutSeconds,
            string modelPath, string modelName, string language, bool useGpu, string initialPrompt,
            float minSpeechLevel, float minAudioSeconds,
            bool keepMicrophoneOpen, float preRollSeconds, float postRollSeconds, float warmUpSeconds, MicrophoneRecorder recorder)
            : base(time, maxRecordSeconds, transcribeTimeoutSeconds)
        {
            this.modelPath = modelPath ?? throw new ArgumentNullException(nameof(modelPath));
            this.modelName = modelName ?? "";
            this.useGpu = useGpu;
            this.language = string.IsNullOrEmpty(language) ? "ko" : language;
            this.initialPrompt = initialPrompt ?? "";
            this.minSpeechLevel = minSpeechLevel;
            this.minAudioSeconds = minAudioSeconds;
            this.keepMicrophoneOpen = keepMicrophoneOpen;
            this.preRollSeconds = Math.Max(0f, preRollSeconds);
            postRollMs = Math.Max(0f, postRollSeconds) * 1000.0;
            this.warmUpSeconds = Math.Max(0f, warmUpSeconds);
            this.recorder = recorder ?? throw new ArgumentNullException(nameof(recorder));

            if (File.Exists(modelPath)) LoadModel(useGpu);
            else loadError = $"모델 파일이 없습니다: {modelPath}";
        }

        public override string EngineName => "Whisper";
        public override string ModelName => modelName;
        public override string ComputeBackend => useGpu ? "GPU" : "CPU";
        public override float InputLevel => recorder.IsCapturing ? recorder.Level : -1f;

        /// <summary>모델을 불러오는 데 걸린 시간(ms). 아직이면 -1.</summary>
        public double ModelLoadMs { get; private set; } = -1;

        /// <summary>예열 변환에 걸린 시간(ms). 예열하지 않았거나 아직이면 -1.</summary>
        public double WarmUpMs { get; private set; } = -1;

        protected override bool CheckAvailability(out string reason)
        {
            if (loadError.Length > 0)
            {
                reason = loadError;
                return false;
            }
            if (loading || whisper == null)
            {
                reason = $"Whisper 모델({modelName}) 불러오는 중…";
                return false;
            }
            if (Microphone.devices.Length == 0)
            {
                reason = "연결된 마이크가 없습니다.";
                return false;
            }
            reason = "";
            return true;
        }

        protected override void OnPreferredDeviceChanged(string deviceName)
        {
            preferredDevice = deviceName;
            if (keepMicrophoneOpen && State != SttState.Listening && State != SttState.Transcribing) recorder.Open(deviceName);
        }

        protected override void OnStartListening(string deviceName)
        {
            if (!recorder.Open(deviceName)) throw new InvalidOperationException(recorder.LastError);
            recorder.BeginCapture(keepMicrophoneOpen ? preRollSeconds : 0);
            if (recorder.IsLive) MarkListeningStarted();
        }

        protected override Task<EngineTranscription> OnStopAndTranscribeAsync()
        {
            postRollSignal = new TaskCompletionSource<bool>();
            postRollDeadlineMs = Now + postRollMs;
            Task<bool> waitForPostRoll = postRollSignal.Task;
            if (postRollMs <= 0) ReleasePostRoll();
            return FinishAfterPostRollAsync(waitForPostRoll);
        }

        protected override void OnTick()
        {
            recorder.Tick();
            if (State == SttState.Listening && recorder.IsLive) MarkListeningStarted();
            if (postRollSignal != null && Now >= postRollDeadlineMs) ReleasePostRoll();

            if (!loading && !loadNotified)
            {
                loadNotified = true;
                RefreshAvailability();
                if (keepMicrophoneOpen) recorder.Open(preferredDevice);
            }
        }

        protected override void OnCancel()
        {
            postRollSignal = null;
            recorder.EndCapture();
            if (!keepMicrophoneOpen) recorder.Close();
        }

        protected override void OnDispose()
        {
            recorder.Dispose();
            whisper = null;
        }

        private void ReleasePostRoll()
        {
            TaskCompletionSource<bool> signal = postRollSignal;
            postRollSignal = null;
            signal?.TrySetResult(true);
        }

        private async Task<EngineTranscription> FinishAfterPostRollAsync(Task<bool> waitForPostRoll)
        {
            await waitForPostRoll;
            AudioSamples audio = recorder.EndCapture();
            if (!keepMicrophoneOpen) recorder.Close();

            if (audio == null || audio.Seconds < minAudioSeconds)
            {
                double seconds = audio == null ? 0 : audio.Seconds;
                return EngineTranscription.Failure($"녹음이 너무 짧습니다 ({seconds:0.00}초)", audio);
            }

            float peak = AudioLevel.Peak(audio);
            if (peak < minSpeechLevel)
            {
                return EngineTranscription.Failure($"음성이 감지되지 않음 (최대 음량 {peak:0.00} < 기준 {minSpeechLevel:0.00})", audio);
            }

            return await TranscribeAsync(audio);
        }

        private async Task<EngineTranscription> TranscribeAsync(AudioSamples audio)
        {
            WhisperParams param = WhisperParams.GetDefaultParams();
            param.Language = language;
            param.Translate = false;
            param.NoContext = true;
            param.SingleSegment = true;
            if (initialPrompt.Length > 0) param.InitialPrompt = initialPrompt;

            WhisperResult result = await whisper.GetTextAsync(audio.ToArray(), audio.SampleRate, audio.Channels, param);
            if (result == null) return EngineTranscription.Failure("Whisper 변환 실패", audio);
            return EngineTranscription.Success((result.Result ?? "").Trim(), false, audio);
        }

        /// <summary>
        /// 예열: 약한 잡음 샘플을 한 번 변환하고 결과는 버린다. 첫 실제 변환이 수 초 걸리는 것(GPU 첫 실행 준비)을 미리 치른다.
        /// 로딩 중(loading=true)에 실행되므로 끝날 때까지 IsAvailable은 false("불러오는 중")다.
        /// </summary>
        private async Task WarmUpAsync()
        {
            // 무음·약한 잡음은 whisper가 1초 미만으로 보거나 디코딩을 건너뛰어 예열이 안 된다(2026-12-11 확인: 5 ms로 끝남).
            // 그래서 목소리와 비슷한 신호(기본음 + 배음, 음절처럼 세기가 오르내림)를 넣어 인코더와 디코더를 모두 한 번 돌린다.
            const int sampleRate = 16000; // Whisper 입력 기준 샘플레이트
            const double pitchHz = 180.0; // 기본음 높이
            const double syllableHz = 3.0; // 음절처럼 세기가 오르내리는 빠르기
            const float amplitude = 0.2f; // 최대 세기
            var samples = new float[Math.Max(1, (int)(sampleRate * warmUpSeconds))];
            for (int i = 0; i < samples.Length; i++)
            {
                double t = (double)i / sampleRate;
                double voice = Math.Sin(2 * Math.PI * pitchHz * t) + 0.5 * Math.Sin(4 * Math.PI * pitchHz * t) + 0.25 * Math.Sin(6 * Math.PI * pitchHz * t);
                double envelope = 0.5 - 0.5 * Math.Cos(2 * Math.PI * syllableHz * t);
                samples[i] = (float)(voice / 1.75 * envelope * amplitude);
            }

            WhisperParams param = WhisperParams.GetDefaultParams();
            param.Language = language;
            param.Translate = false;
            param.NoContext = true;
            param.SingleSegment = true;
            if (initialPrompt.Length > 0) param.InitialPrompt = initialPrompt;

            double startedAt = Now;
            try
            {
                await whisper.GetTextAsync(samples, sampleRate, 1, param);
                if (IsDisposed) return;
                WarmUpMs = Now - startedAt;
                UnityEngine.Debug.Log($"[VoiceSTT] 예열 완료 ({WarmUpMs:0} ms)");
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[VoiceSTT] 예열 실패 (첫 변환이 느릴 수 있음): " + e.Message);
            }
        }

        private async void LoadModel(bool useGpu)
        {
            loading = true;
            double startedAt = Now;
            try
            {
                WhisperContextParams contextParams = WhisperContextParams.GetDefaultParams();
                contextParams.UseGpu = useGpu;
                WhisperWrapper loaded = await WhisperWrapper.InitFromFileAsync(modelPath, contextParams);
                if (IsDisposed) return;

                whisper = loaded;
                ModelLoadMs = Now - startedAt;
                if (whisper == null) loadError = $"모델을 불러오지 못했습니다: {modelPath}";
                else
                {
                    UnityEngine.Debug.Log($"[VoiceSTT] Whisper 모델 {modelName} 불러옴 ({ModelLoadMs:0} ms, GPU={useGpu})");
                    if (warmUpSeconds > 0f) await WarmUpAsync();
                }
            }
            catch (Exception e)
            {
                loadError = "모델 로딩 오류: " + e.Message;
            }
            finally
            {
                loading = false;
            }
        }
    }
}
#endif
