// 과외 치트 (치트 패널 "과외" 탭): 1일 밤 빛나라 과외(튜토리얼 전 임시 진입점), 판정대로 과외 시작, 차례 통과·실패·나가기, 오늘 기록·진도 초기화.
// 디버그 표시에는 지금 판정, 오늘 밤 기록(배운 주문·하다 만 차례), 진행 중인 과외 단계를 보인다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;

namespace VoxelMagic.DebugTools
{
    public static class TutoringCheats
    {
        private static TutoringRunner _runner;

        public static void Register(CheatPanel panel, DebugOverlay overlay)
        {
            panel.AddTab("과외", DrawTab);
            overlay.AddSection(AppendLines);
        }

        private static TutoringRunner Runner(CheatTargets t)
        {
            if (t.Context == null) return null;
            if (_runner == null || _runner.Context != t.Context) _runner = Object.FindFirstObjectByType<TutoringRunner>();
            return _runner;
        }

        private static void DrawTab(CheatTargets t)
        {
            var runner = Runner(t);
            if (runner == null || runner.Config == null)
            {
                GUILayout.Label("이 씬에는 과외 진행기(TutoringRunner)가 없습니다. (크리처 굴에서 쓰세요)");
                return;
            }
            var context = t.Context;
            var check = runner.Check(out var lesson);
            GUILayout.Label($"{runner.Day}일 · {(runner.IsNight ? "밤" : "방과 후")} · 판정 {check}{(lesson != null ? $" → {lesson.Spell.DisplayName}" : "")}");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1일 밤 빛나라 과외 (임시 진입점)"))
            {
                if (t.Days != null && t.Days.Day != 1) TimeCheats.GoToDay(t.Days, 1);
                runner.BeginFirstNight();
            }
            if (GUILayout.Button("밤으로 (20:00)")) TimeCheats.JumpTo(t.Clock, 20);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUI.enabled = !runner.IsActive && lesson != null;
            if (GUILayout.Button("판정대로 과외 시작")) runner.Begin(lesson);
            GUI.enabled = runner.IsActive;
            if (GUILayout.Button("차례 통과")) runner.PassTurn();
            if (GUILayout.Button("차례 실패")) runner.FailTurn();
            if (GUILayout.Button("나가기")) runner.Exit();
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("오늘 밤 기록 지우기")) context.Progress.Tutoring.Clear();
            if (GUILayout.Button("진도 초기화 (과외 주문 모두 잊기)"))
                foreach (var l in runner.Config.Lessons)
                    if (l != null) context.Spells.Learned.Forget(l.Spell);
            GUILayout.EndHorizontal();
        }

        private static void AppendLines(StringBuilder text, CheatTargets t)
        {
            var runner = Runner(t);
            if (runner == null || t.Context == null) return;
            var p = t.Context.Progress.Tutoring;
            text.AppendLine($"과외 기록: {p.Day}일 배움={p.LearnedTodayId ?? "-"} 진행={p.LessonId ?? "-"}({p.PassedTurns})");
            var s = runner.Session;
            if (s != null && s.IsActive)
                text.AppendLine($"과외 중: {s.Lesson.Spell.DisplayName} {s.Step} 차례 {s.TurnIndex + 1}/{s.Lesson.TurnCount}");
        }
    }
}
#endif
