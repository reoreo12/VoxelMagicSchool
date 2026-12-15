// 복도 치트 (치트 패널 "복도" 탭): 복도 화면에 떠 있던 개발 패널(도트 렌더링·카메라 고정·밤)을 옮겨 온 곳. 세 가지 모두 이 탭에서만 바꾼다 (P·C·N 키는 2026-12-15 삭제).
// 디버그 표시에는 복도 캐릭터의 현재 상태(서 있기·걷기·달리기)를 보인다. 복도가 아닌 씬에서는 비어 있다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;

namespace VoxelMagic.DebugTools
{
    public static class CorridorCheats
    {
        private static CorridorBootstrap _bootstrap;

        public static void Register(CheatPanel panel, DebugOverlay overlay)
        {
            panel.AddTab("복도", DrawTab);
            overlay.AddSection(AppendLines);
        }

        private static SideScrollContext Context()
        {
            if (_bootstrap == null) _bootstrap = Object.FindFirstObjectByType<CorridorBootstrap>();
            return _bootstrap != null ? _bootstrap.Context : null;
        }

        private static void DrawTab(CheatTargets t)
        {
            var context = Context();
            if (context == null)
            {
                GUILayout.Label("복도 씬이 아닙니다.");
                return;
            }
            var pixel = context.PixelRender;
            bool on = GUILayout.Toggle(pixel.IsOn, SideScrollTexts.PixelToggle);
            if (on != pixel.IsOn) pixel.SetOn(on);
            int size = Mathf.RoundToInt(GUILayout.HorizontalSlider(pixel.Size, pixel.MinSize, pixel.MaxSize));
            if (size != pixel.Size) pixel.SetSize(size);
            GUILayout.Label(pixel.IsOn
                ? string.Format(SideScrollTexts.PixelOn, pixel.Size, Mathf.Max(1, Screen.width / pixel.Size), Mathf.Max(1, Screen.height / pixel.Size))
                : string.Format(SideScrollTexts.PixelOff, pixel.Size));

            var follow = context.CameraFollow;
            bool locked = GUILayout.Toggle(follow.IsLocked, SideScrollTexts.CameraToggle);
            if (locked != follow.IsLocked) follow.SetLocked(locked);

            var time = context.TimeOfDay;
            bool night = GUILayout.Toggle(time.IsNight, SideScrollTexts.NightToggle);
            if (night != time.IsNight) time.SetNight(night);
        }

        private static void AppendLines(StringBuilder sb, CheatTargets t)
        {
            var context = Context();
            if (context?.Character == null) return;
            if (sb.Length > 0 && sb[sb.Length - 1] != '\n') sb.AppendLine(); // 앞 줄이 줄바꿈 없이 끝나도 새 줄에서
            sb.AppendLine(string.Format(SideScrollTexts.StateFormat, SideScrollTexts.StateName(context.Character.CurrentId)));
        }
    }
}
#endif
