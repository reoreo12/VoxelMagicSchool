// 룩·촬영 치트 (치트 패널 "룩·촬영" 탭): UI 숨기기, 보이는 시각 슬라이더(룩만 바꾸고 게임 시계는 그대로), 효과 켜고 끄기,
// fps·프레임 ms 표시, 성능 측정. 효과 토글은 DESIGN_LOOKDEV 단계마다 늘어난다. 기본 단축키는 두지 않는다 (숨긴 UI는 ` 키로 되돌림).
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.DebugTools
{
    public static class LookCheats
    {
        private const float SliderStep = 10f; // 슬라이더 눈금(게임 분)

        private static readonly List<Canvas> HiddenCanvases = new List<Canvas>();
        private static LookBenchmark _benchmark;
        private static CheatPanel _panel;
        private static string _stage = "1 시간대";

        public static void Register(CheatPanel panel, DebugOverlay overlay)
        {
            _panel = panel;
            var go = new GameObject("[Cheat] Look");
            Object.DontDestroyOnLoad(go);
            _benchmark = go.AddComponent<LookBenchmark>();
            _benchmark.SetPanelVisible = visible => panel.Visible = visible;
            _benchmark.IsPanelVisible = () => panel.Visible;
            CheatHub.PanelUnhidden += ShowUi;
            panel.AddTab("룩·촬영", DrawTab);
            overlay.AddSection(AppendLines);
        }

        private static void DrawTab(CheatTargets t)
        {
            if (_benchmark == null) return;
            var look = LookSettings.Shared;
            var rig = _benchmark.Rig;

            if (GUILayout.Button("화면 UI 모두 숨기기 (` 키로 되돌림)")) HideUi();

            GUILayout.Space(4f);
            DrawEffects(look);

            GUILayout.Space(4f);
            DrawTime(look, t.Clock, rig);
            if (rig == null) GUILayout.Label("이 씬에는 LookRig가 없어 효과가 적용되지 않습니다.");

            GUILayout.Space(4f);
            GUILayout.Label(_benchmark.CornerText());
            GUILayout.Label("GPU: " + SystemInfo.graphicsDeviceName);
            _benchmark.ShowCorner = GUILayout.Toggle(_benchmark.ShowCorner, " fps를 화면 왼쪽 위에 늘 표시");

            GUILayout.Space(4f);
            DrawBenchmark(rig);
        }

        private static void DrawTime(LookSettings look, GameClock clock, Gameplay.LookRig rig)
        {
            var profile = rig != null && rig.Config != null ? rig.Config.SkyProfile : null;
            float start = profile != null ? profile.StartMinute : 16 * 60;
            float end = profile != null ? profile.EndMinute : 24 * 60;
            float shown = rig != null && rig.HasSky ? rig.Minute : look.ResolveMinute(clock, start);

            GUILayout.Label(look.TimeOverride.HasValue
                ? $"보이는 시각 {Clock(shown)} (덮어씀 · 게임 시계 {(clock != null ? Clock(clock.Minute) : "없음")})"
                : $"보이는 시각 {Clock(shown)} (게임 시계를 따름){(rig != null && rig.HasSky && rig.Sky.IsMoon ? " · 달빛" : "")}");
            float picked = GUILayout.HorizontalSlider(shown, start, end);
            if (Mathf.Abs(picked - shown) > 0.5f) look.TimeOverride = Mathf.Round(picked / SliderStep) * SliderStep;

            GUILayout.BeginHorizontal();
            foreach (int hour in new[] { 16, 18, 19, 20, 22, 24 })
                if (GUILayout.Button(hour + "시")) look.TimeOverride = hour * 60f;
            GUILayout.EndHorizontal();
            GUI.enabled = look.TimeOverride.HasValue;
            if (GUILayout.Button("게임 시계로 돌아가기")) look.TimeOverride = null;
            GUI.enabled = true;
        }

        private static void DrawBenchmark(Gameplay.LookRig rig)
        {
            GUILayout.Label("성능 측정 (기준 컷 × 시각마다, 치트 창은 잠시 닫힘)");
            GUILayout.Label(rig == null ? "이 씬에 LookRig가 없습니다 (지금 화면을 한 번 잽니다)." : $"기준 컷 {rig.Cuts.Count}개");
            GUILayout.BeginHorizontal();
            GUILayout.Label("단계 이름", GUILayout.Width(70f));
            _stage = GUILayout.TextField(_stage);
            GUILayout.EndHorizontal();
            GUI.enabled = !_benchmark.IsRunning;
            if (GUILayout.Button(_benchmark.IsRunning ? "측정 중…" : "측정 시작")) _benchmark.Begin(_stage);
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(_benchmark.LastResult))
            {
                GUILayout.Label("마지막 결과 (Docs/LookDev/perf_log.md에도 기록):");
                GUILayout.Label(_benchmark.LastResult);
            }
        }

        // 효과 켜고 끄기: 좁은 창에서도 한눈에 보이게 두 개씩 한 줄
        private static void DrawEffects(LookSettings look)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("효과", GUILayout.Width(40f));
            if (GUILayout.Button("모두 켜기")) look.SetAllEffects(true);
            if (GUILayout.Button("모두 끄기")) look.SetAllEffects(false);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            look.FollowTime = GUILayout.Toggle(look.FollowTime, " 시간대 빛");
            look.ColorGrading = GUILayout.Toggle(look.ColorGrading, " 시간대 색 보정");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            look.Fog = GUILayout.Toggle(look.Fog, " 거리 안개");
            look.HeightFog = GUILayout.Toggle(look.HeightFog, " 높이 안개");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            look.Bloom = GUILayout.Toggle(look.Bloom, " 빛 번짐");
            look.Ssao = GUILayout.Toggle(look.Ssao, " SSAO");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            look.Vignette = GUILayout.Toggle(look.Vignette, " 비네트");
            int tone = !look.Tonemapping ? 0 : look.TonemapAces ? 2 : 1;
            int picked = GUILayout.Toolbar(tone, new[] { "톤매핑 끔", "Neutral", "ACES" });
            if (picked != tone) { look.Tonemapping = picked != 0; look.TonemapAces = picked == 2; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            look.WaterReflection = GUILayout.Toggle(look.WaterReflection, " 물 반사");
            look.MagicCover = GUILayout.Toggle(look.MagicCover, " 마법 효과 밑 깔기");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            look.GrassSway = GUILayout.Toggle(look.GrassSway, " 풀 흔들림");
            look.NightLights = GUILayout.Toggle(look.NightLights, " 밤 광원(반딧불)");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("초점 흐림", GUILayout.Width(70f));
            DofButton(look, null, "설정값");
            DofButton(look, DofMode.Bokeh, "Bokeh");
            DofButton(look, DofMode.Gaussian, "Gaussian");
            DofButton(look, DofMode.Off, "끔");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("가려짐", GUILayout.Width(70f));
            OcclusionButton(look, null, "설정값");
            OcclusionButton(look, OcclusionMode.DitherOccluder, "A 물체 도트");
            OcclusionButton(look, OcclusionMode.Silhouette, "B 플레이어 실루엣");
            OcclusionButton(look, OcclusionMode.Off, "끔");
            GUILayout.EndHorizontal();
        }

        private static void OcclusionButton(LookSettings look, OcclusionMode? mode, string label)
        {
            bool on = look.OcclusionOverride == mode;
            if (GUILayout.Toggle(on, label, "Button") && !on) look.OcclusionOverride = mode;
        }

        private static void DofButton(LookSettings look, DofMode? mode, string label)
        {
            bool on = look.DofOverride == mode;
            if (GUILayout.Toggle(on, label, "Button") && !on) look.DofOverride = mode;
        }

        private static void HideUi()
        {
            HiddenCanvases.Clear();
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.enabled) continue; // 안쪽 Canvas도 따로 그려지므로 모두 끈다
                canvas.enabled = false;
                HiddenCanvases.Add(canvas);
            }
            _panel.Hidden = true;
        }

        private static void ShowUi()
        {
            foreach (var canvas in HiddenCanvases)
                if (canvas != null) canvas.enabled = true;
            HiddenCanvases.Clear();
            _panel.Hidden = false;
        }

        private static string Clock(float minute)
        {
            int m = Mathf.FloorToInt(minute);
            return $"{m / 60:00}:{m % 60:00}";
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
