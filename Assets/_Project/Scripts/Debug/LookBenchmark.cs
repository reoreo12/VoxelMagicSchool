// 룩 개발 성능 측정기 (에디터·개발 빌드): 늘 프레임 시간을 모아 fps를 보여 주고, 측정을 시작하면 씬 LookRig의 기준 컷마다
// 워밍업 뒤 정해진 프레임 수를 재 평균·95% 값을 낸다. 결과는 콘솔과 Docs/LookDev/perf_log.md(에디터) 또는 persistentDataPath(빌드)에 한 줄씩 붙인다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;

namespace VoxelMagic.DebugTools
{
    public sealed class LookBenchmark : MonoBehaviour
    {
        private const string LogHeader =
            "| 측정 시각 | 단계 | 씬 | 기준 컷 | 화면 | 평균 ms | 95% ms | 평균 fps | CPU ms | GPU ms | GPU | 실행 |\n" +
            "|---|---|---|---|---|---|---|---|---|---|---|---|\n";

        private readonly FrameStats _stats = new FrameStats();
        private readonly List<float> _samples = new List<float>();
        private LookRig _rig;

        public FrameStats Stats => _stats;
        public bool IsRunning { get; private set; }
        public string Progress { get; private set; } = "";
        public string LastResult { get; private set; } = "";
        /// <summary>측정하는 동안 치트 창을 닫았다가 되돌리기 위해 (IMGUI 비용을 빼고 잼).</summary>
        public Action<bool> SetPanelVisible { get; set; }
        public Func<bool> IsPanelVisible { get; set; }

        public LookRig Rig
        {
            get
            {
                if (_rig == null) _rig = FindFirstObjectByType<LookRig>();
                return _rig;
            }
        }

        private float WindowSeconds => Rig != null && Rig.Config != null ? Rig.Config.FpsWindowSeconds : 1f;

        /// <summary>화면 왼쪽 위에 fps를 늘 보인다 (치트 탭에서 켬).</summary>
        public bool ShowCorner { get; set; }

        private void Update() => _stats.Sample(Time.unscaledDeltaTime, WindowSeconds);

        private void OnGUI()
        {
            if (!ShowCorner && !IsRunning) return;
            string text = IsRunning ? "[측정 중] " + Progress : CornerText();
            GUI.Label(new Rect(9f, 9f, 600f, 24f), text, ShadowStyle);
            GUI.Label(new Rect(8f, 8f, 600f, 24f), text);
        }

        public string CornerText() =>
            $"{_stats.Fps:0} fps · {_stats.AverageMs:0.0} ms (최악 {_stats.WorstMs:0.0}) · CPU {FrameStats.Ms(_stats.CpuMs)} · GPU {FrameStats.Ms(_stats.GpuMs)} · {Screen.width}×{Screen.height}";

        private static GUIStyle _shadowStyle;
        private static GUIStyle ShadowStyle => _shadowStyle ??= new GUIStyle(GUI.skin.label) { normal = { textColor = Color.black } };

        public void Begin(string stage)
        {
            if (IsRunning) return;
            StartCoroutine(Run(string.IsNullOrWhiteSpace(stage) ? "(이름 없음)" : stage.Trim()));
        }

        private IEnumerator Run(string stage)
        {
            IsRunning = true;
            bool panelWasVisible = IsPanelVisible != null && IsPanelVisible();
            SetPanelVisible?.Invoke(false);

            var config = Rig != null ? Rig.Config : null;
            int warmup = config != null ? config.BenchmarkWarmupFrames : 60;
            int frames = config != null ? config.BenchmarkFrames : 300;
            var expected = config != null ? config.BenchmarkResolution : new Vector2Int(1920, 1080);
            if (Screen.width != expected.x || Screen.height != expected.y)
                Debug.LogWarning($"[Look] 화면이 {Screen.width}×{Screen.height}입니다. 측정 기준은 {expected.x}×{expected.y}입니다 (Game 뷰 크기 확인).");

            var cuts = Rig != null ? new List<LookBenchmarkCut>(Rig.Cuts) : new List<LookBenchmarkCut>();
            if (cuts.Count == 0) cuts.Add(null); // 기준 컷이 없으면 지금 화면 그대로 한 번

            // 기준 컷 × 보이는 시각마다 잰다 (시각은 룩만 덮어쓰고 게임 시계는 그대로)
            var times = new List<float?>();
            if (config != null) foreach (var time in config.BenchmarkTimes) times.Add(time.TotalMinutes);
            if (times.Count == 0) times.Add(null);
            var settings = LookSettings.Shared;
            float? previousOverride = settings.TimeOverride;

            var lines = new StringBuilder();
            for (int i = 0; i < cuts.Count * times.Count; i++)
            {
                var cut = cuts[i / times.Count];
                float? minute = times[i % times.Count];
                settings.TimeOverride = minute ?? previousOverride;
                string label = (cut != null ? cut.Label : "지금 화면") + (minute.HasValue ? $" @{(int)minute / 60:00}:{(int)minute % 60:00}" : "");
                if (cut != null && !cut.Apply()) Debug.LogWarning($"[Look] 기준 컷 '{label}': 플레이어를 찾지 못해 지금 자리에서 잽니다.");

                for (int f = 0; f < warmup; f++)
                {
                    Progress = $"{label}: 워밍업 {f + 1}/{warmup}";
                    yield return null;
                }

                _samples.Clear();
                double cpuSum = 0, gpuSum = 0;
                int timingCount = 0;
                for (int f = 0; f < frames; f++)
                {
                    yield return null;
                    _samples.Add(Time.unscaledDeltaTime * 1000f);
                    if (_stats.CpuMs > 0 && _stats.GpuMs > 0)
                    {
                        cpuSum += _stats.CpuMs;
                        gpuSum += _stats.GpuMs;
                        timingCount++;
                    }
                    Progress = $"{label}: 측정 {f + 1}/{frames}";
                }

                lines.Append(Row(stage, label, cpuSum, gpuSum, timingCount));
            }

            settings.TimeOverride = previousOverride;
            string result = lines.ToString();
            LastResult = result;
            Debug.Log("[Look] 성능 측정 결과\n" + LogHeader + result);
            Append(result);

            Progress = "";
            SetPanelVisible?.Invoke(panelWasVisible);
            IsRunning = false;
        }

        private string Row(string stage, string label, double cpuSum, double gpuSum, int timingCount)
        {
            var sorted = new List<float>(_samples);
            sorted.Sort();
            float average = 0f;
            foreach (float ms in sorted) average += ms;
            average /= Mathf.Max(1, sorted.Count);
            float p95 = sorted.Count > 0 ? sorted[Mathf.Clamp(Mathf.CeilToInt(sorted.Count * 0.95f) - 1, 0, sorted.Count - 1)] : 0f;
            string cpu = timingCount > 0 ? FrameStats.Ms(cpuSum / timingCount) : "—";
            string gpu = timingCount > 0 ? FrameStats.Ms(gpuSum / timingCount) : "—";
            string run = Application.isEditor ? "에디터" : "빌드";
            return $"| {DateTime.Now:yyyy-MM-dd HH:mm} | {stage} | {SceneManager.GetActiveScene().name} | {label} | {Screen.width}×{Screen.height} | " +
                   $"{average:0.00} | {p95:0.00} | {1000f / Mathf.Max(0.001f, average):0.0} | {cpu} | {gpu} | {SystemInfo.graphicsDeviceName} | {run} |\n";
        }

        private static void Append(string rows)
        {
            string path = Application.isEditor
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "LookDev", "perf_log.md"))
                : Path.Combine(Application.persistentDataPath, "perf_log.md");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                bool fresh = !File.Exists(path);
                File.AppendAllText(path, (fresh ? "# 룩 개발 성능 측정 기록 (LookBenchmark가 자동으로 붙임)\n\n" + LogHeader : "") + rows, Encoding.UTF8);
                Debug.Log("[Look] 기록: " + path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Look] 기록 파일을 쓰지 못했습니다: " + e.Message);
            }
        }
    }
}
#endif
