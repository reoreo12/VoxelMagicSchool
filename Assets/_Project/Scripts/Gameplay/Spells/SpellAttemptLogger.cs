// 시전 기록기 (플레이어에 붙음): 판정이 끝날 때마다 한 줄을 persistentDataPath/SpellLogs/*.jsonl에 쓴다. 에디터·개발 빌드에서 SpellConfig가 켤 때만.
// 음성 시도에는 직전 받아쓰기 결과(ms·녹음 길이·마이크)를 붙인다. 게임 한 번 켤 때 파일 하나, 씬을 넘어가도 같은 파일.
using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using VoxelMagic.Core;
using SttResult = VoxelMagic.Voice.SttResult;

namespace VoxelMagic.Gameplay
{
    public sealed class SpellAttemptLogger : MonoBehaviour
    {
        public const string FolderName = "SpellLogs";

        [SerializeField] private SpellCaster _caster;
        [SerializeField, Min(0), Tooltip("후보 몇 개까지 적을지")] private int _maxCandidates = 3;

        // 실행 한 번에 파일 하나 (씬을 넘어가도 이어 씀)
        private static string _sessionPath;
        private static int _voiceCount;

        private VoiceSpellService _service;
        private SttResult _lastStt;

        public static string Folder => Path.Combine(Application.persistentDataPath, FolderName);
        public static string SessionPath => _sessionPath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            _sessionPath = null;
            _voiceCount = 0;
        }

        private bool Enabled => _caster != null && _caster.Config != null && _caster.Config.LoggingEnabled
                                && (Application.isEditor || Debug.isDebugBuild);

        private void Start()
        {
            if (!Enabled) return;
            _caster.Began += OnBegan;
            _caster.Resolved += OnResolved;
            _service = FindFirstObjectByType<VoiceSpellService>();
            if (_service != null) _service.TranscriptionCompleted += OnTranscribed;
        }

        private void OnDestroy()
        {
            if (_caster != null) { _caster.Began -= OnBegan; _caster.Resolved -= OnResolved; }
            // 서비스는 씬을 넘어 살아 있으므로 꼭 구독을 푼다.
            if (_service != null) _service.TranscriptionCompleted -= OnTranscribed;
        }

        private void OnBegan(SpellInputKind input) => _lastStt = null;

        private void OnTranscribed(SttResult result)
        {
            _lastStt = result;
            _voiceCount++;
        }

        private void OnResolved(SpellAttempt attempt)
        {
            if (attempt == null) return;
            var clock = _caster.Context?.Clock;
            string gameTime = clock != null ? $"{(int)clock.Minute / 60:00}:{(int)clock.Minute % 60:00}" : string.Empty;
            var record = SpellAttemptRecord.From(attempt, DateTime.Now, SceneManager.GetActiveScene().name,
                clock != null ? clock.Day : 0, gameTime, _maxCandidates);
            if (attempt.Input == SpellInputKind.Voice && _lastStt != null)
                record.SetVoice(_voiceCount, _lastStt.TranscribeMs, _lastStt.TotalLatencyMs, _lastStt.AudioSec,
                    _lastStt.MicDevice, _lastStt.Error);
            _lastStt = null;
            if (attempt.Payload is SpellDrawingResult circle) // 마법진: 그린 시간·획 수·가장 비슷한 도안 점수 (C5)
            {
                var best = circle.Matches.Count > 0 ? circle.Matches[0] : null;
                record.SetCircle(circle.Cause, circle.DrawSeconds, circle.Drawn.StrokeCount, best?.TemplateId,
                    best != null ? best.Score : -1f, best?.Circle != null ? best.Circle.Similarity : -1f,
                    best?.Inner != null ? best.Inner.Similarity : -1f);
            }
            Write(record);
        }

        private static void Write(SpellAttemptRecord record)
        {
            try
            {
                if (_sessionPath == null)
                {
                    Directory.CreateDirectory(Folder);
                    _sessionPath = Path.Combine(Folder, $"spell_{DateTime.Now:yyyyMMdd_HHmmss}.jsonl");
                }
                File.AppendAllText(_sessionPath, JsonUtility.ToJson(record) + "\n", new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[주문 기록] 쓰지 못했습니다: {e.Message}");
            }
        }
    }
}
