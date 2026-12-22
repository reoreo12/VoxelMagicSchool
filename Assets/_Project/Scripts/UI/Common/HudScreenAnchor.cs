// 월드의 점을 따라다니는 HUD의 위치 계산 (상호작용 안내·낚시 패널·입질 느낌표가 같이 씀).
// 화면 픽셀 단위로 맞춘 뒤 가상 px로 바꾼다. 가상 px로 반올림하면 배율만큼 툭툭 뛴다.
using UnityEngine;

namespace VoxelMagic.UI
{
    public static class HudScreenAnchor
    {
        /// <summary>월드 점의 캔버스 위치(가상 px, 왼쪽 아래 기준). 카메라 뒤면 false.</summary>
        public static bool TryProject(Camera camera, Canvas canvas, Vector3 world, out Vector2 point)
        {
            Vector3 screen = camera.WorldToScreenPoint(world);
            float scale = Mathf.Max(0.0001f, canvas.scaleFactor);
            point = new Vector2(Mathf.Round(screen.x) / scale, Mathf.Round(screen.y) / scale);
            return screen.z >= 0f;
        }

        /// <summary>캔버스 크기(가상 px).</summary>
        public static Vector2 VirtualSize(Canvas canvas) => ((RectTransform)canvas.transform).rect.size;

        /// <summary>크기 size인 상자의 왼쪽 아래를 화면 가장자리 margin 안쪽으로 밀어 넣는다. 아래쪽만 따로 bottomMargin을 쓴다.</summary>
        public static Vector2 ClampInside(Vector2 position, Vector2 size, Vector2 screen, int margin, int bottomMargin)
        {
            float maxX = Mathf.Max(margin, Mathf.Floor(screen.x) - margin - size.x);
            float maxY = Mathf.Max(bottomMargin, Mathf.Floor(screen.y) - margin - size.y);
            return new Vector2(Mathf.Clamp(position.x, margin, maxX), Mathf.Clamp(position.y, bottomMargin, maxY));
        }
    }
}
