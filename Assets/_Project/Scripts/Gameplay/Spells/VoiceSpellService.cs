// 음성 엔진 호스트 (씬 사이 유지, 중복이면 자기 삭제): Whisper 엔진을 만들어 불러오고(불러온 직후 엔진이 스스로 예열), 매 프레임 돌리고, 음성 켬/끔·마이크 장치를 적용한다.
// 음성을 끄면 엔진을 내려 마이크를 닫는다. UI는 Core의 IVoiceSettingsPort로만 부른다.
using System;
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Voice;
using PushToTalkMode = VoxelMagic.Core.PushToTalkMode;
using IVoiceSettingsPort = VoxelMagic.Core.IVoiceSettingsPort;

namespace VoxelMagic.Gameplay
{
    public sealed class VoiceSpellService : MonoBehaviour, IVoiceSettingsPort
    {
        [SerializeField] private SttSettings _settings;

        private static VoiceSpellService _current;
        private readonly StopwatchTimeSource _time = new StopwatchTimeSource();
        private readonly PushToTalkRelay _trigger = new PushToTalkRelay();
        private readonly List<string> _devices = new List<string>();
        private VoiceSpellInputSource _source;
        private VoiceSpellPrefs _prefs;

        /// <summary>지금 살아 있는 서비스 (씬마다 놓인 것 중 처음 것만 남는다).</summary>
        public static VoiceSpellService Current => _current;

        public SttSettings Settings => _settings;
        public PushToTalkRelay Trigger => _trigger;
        public ISpeechToText Engine => _source?.Engine;
        /// <summary>녹음·변환 중 (이전 시도가 아직 끝나지 않음).</summary>
        public bool IsBusy => _source != null && _source.IsBusy;

        /// <summary>성공·실패 모든 변환 결과.</summary>
        public event Action<SttResult> TranscriptionCompleted;
        public event Action Changed;

        public bool IsVoiceEnabled => _prefs != null && _prefs.Enabled;
        public bool IsReady => _source != null && _source.IsAvailable;
        public bool IsMicrophoneAvailable => Microphone.devices.Length > 0;
        public IReadOnlyList<string> Devices => _devices;
        public string CurrentDevice => _prefs != null ? _prefs.Device : "";
        public PushToTalkMode Mode => _prefs != null ? _prefs.Mode : PushToTalkMode.Hold;

        private void Awake()
        {
            if (_current != null && _current != this) { Destroy(gameObject); return; }
            _current = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            _prefs = VoiceSpellPrefs.Load();
            RefreshDevices();
            if (_prefs.Enabled) StartEngine();
        }

        private void Update() => _source?.Tick();

        private void OnDestroy()
        {
            if (_current != this) return;
            StopEngine();
            _current = null;
        }

        public void SetVoiceEnabled(bool enabled)
        {
            if (_prefs.Enabled == enabled) return;
            _prefs.SetEnabled(enabled);
            if (enabled) StartEngine();
            else StopEngine();
            Changed?.Invoke();
        }

        public void SetDevice(string device)
        {
            _prefs.SetDevice(device);
            _source?.SetMicDevice(_prefs.Device);
            Changed?.Invoke();
        }

        public void SetMode(PushToTalkMode mode)
        {
            _prefs.SetMode(mode);
            Changed?.Invoke();
        }

        public void RefreshDevices()
        {
            _devices.Clear();
            _devices.AddRange(Microphone.devices);
            _source?.RefreshAvailability();
            Changed?.Invoke();
        }

        private void StartEngine()
        {
            if (_source != null) return;
            if (_settings == null) { Debug.LogError("[음성 주문] VoiceSpellService에 SttSettings가 없습니다.", this); return; }
            var factory = new SttEngineFactory(_settings, _time);
            var option = factory.DefaultOption;
            if (!option.IsImplemented) { Debug.LogError($"[음성 주문] 엔진을 만들 수 없습니다: {option.DisplayName}", this); return; }
            _source = new VoiceSpellInputSource(factory.Create(option), new IPushToTalkSource[] { _trigger });
            _source.SetMicDevice(_prefs.Device);
            _source.TranscriptionCompleted += OnTranscribed;
            _source.AvailabilityChanged += OnAvailability;
        }

        private void StopEngine()
        {
            if (_source == null) return;
            _source.TranscriptionCompleted -= OnTranscribed;
            _source.AvailabilityChanged -= OnAvailability;
            _source.Dispose();
            _source = null;
            _trigger.Release();
        }

        private void OnTranscribed(SttResult result) => TranscriptionCompleted?.Invoke(result);
        private void OnAvailability(bool _) => Changed?.Invoke();
    }
}
