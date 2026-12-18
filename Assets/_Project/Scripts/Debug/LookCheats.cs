// 룩·촬영 치트 (치트 패널 "룩·촬영" 탭): 지금은 fps·프레임 ms 표시와 성능 측정(기준 컷마다 재서 perf_log.md에 기록)만 있다.
// 시각 슬라이더·UI 숨기기·효과 켜고 끄기는 DESIGN_LOOKDEV 단계마다 이 탭에 붙인다. 기본 단축키는 두지 않는다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using UnityEngine;

namespace VoxelMagic.DebugTools
{
    public static class LookCheats
    {
        private static LookBenchmark _benchmark;
        private static string _stage = "0 기준";

        public static void Register(CheatPanel panel, DebugOverlay overlay)
        {
            var go = new GameObject("[Cheat] Look");
            Object.DontDestroyOnLoad(go);
            _benchmark = go.AddComponent<LookBenchmark>();
            _benchmark.SetPanelVisible = visible => panel.Visible = visible;
            _benchmark.IsPanelVisible = () => panel.Visible;
            panel.AddTab("룩·촬영", DrawTab);
            overlay.AddSection(AppendLines);
        }

        private static void DrawTab(CheatTargets t)
        {
            if (_benchmark == null) return;
            GUILayout.Label(_benchmark.CornerText());
            GUILayout.Label("GPU: " + SystemInfo.graphicsDeviceName);
            _benchmark.ShowCorner = GUILayout.Toggle(_benchmark.ShowCorner, " fps를 화면 왼쪽 위에 늘 표시");

            GUILayout.Space(6f);
            GUILayout.Label("성능 측정 (씬의 LookRig 기준 컷마다)");
            var rig = _benchmark.Rig;
            int cuts = rig != null ? rig.Cuts.Count : 0;
            GUILayout.Label(rig == null ? "이 씬에 LookRig가 없습니다 (지금 화면을 한 번 잽니다)." : $"기준 컷 {cuts}개");
            GUILayout.BeginHorizontal();
            GUILayout.Label("단계 이름", GUILayout.Width(70f));
            _stage = GUILayout.TextField(_stage);
            GUILayout.EndHorizontal();
            GUI.enabled = !_benchmark.IsRunning;
            if (GUILayout.Button(_benchmark.IsRunning ? "측정 중…" : "측정 시작 (치트 창은 잠시 닫힘)")) _benchmark.Begin(_stage);
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(_benchmark.LastResult))
            {
                GUILayout.Label("마지막 결과 (Docs/LookDev/perf_log.md에도 기록):");
                GUILayout.Label(_benchmark.LastResult);
            }
        }

        private static void AppendLines(StringBuilder sb, CheatTargets t)
        {
            if (_benchmark == null) return;
            if (sb.Length > 0 && sb[sb.Length - 1] != '\n') sb.AppendLine();
            sb.AppendLine(_benchmark.CornerText());
        }
    }
}
#endif
