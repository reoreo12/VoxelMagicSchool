// 낚시 패널의 위치·눈금 계산 (UI_SPEC 15-2·15-3). 화면 물체를 모르는 순수 계산이라 테스트할 수 있다. 단위는 가상 px, 왼쪽 아래 기준.
using UnityEngine;

namespace VoxelMagic.UI
{
    public static class FishingPanelLayout
    {
        /// <summary>찌가 캐릭터 오른쪽에 있으면 왼쪽에 둔다 (찌·줄을 가리지 않게).</summary>
        public static bool PlaceOnRight(float characterX, float bobberX) => bobberX <= characterX;

        /// <summary>패널 왼쪽 아래 위치. 안내판까지 합친 상자를 화면 안으로 밀어 넣는다.</summary>
        public static Vector2 PanelPosition(Vector2 character, float characterHalfWidth, bool onRight, Vector2 screen,
            FishingValues values, int bottomMargin)
        {
            var panel = values.PanelSize;
            float gap = Mathf.Max(values.PlayerGap, Mathf.Ceil(characterHalfWidth) + values.PlayerClearance);
            float x = onRight ? character.x + gap : character.x - gap - panel.x;
            float y = character.y - panel.y / 2;

            var size = new Vector2(Mathf.Max(panel.x, values.HintSize.x), panel.y + values.HintGap + values.HintSize.y);
            float left = onRight ? 0f : panel.x - size.x; // 패널 왼쪽 변 → 합친 상자 왼쪽 변
            var clamped = HudScreenAnchor.ClampInside(new Vector2(x + left, y), size, screen, values.ScreenMargin, bottomMargin);
            return new Vector2(clamped.x - left, clamped.y);
        }

        /// <summary>패널 왼쪽 변 기준 안내판의 x. 캐릭터 반대쪽으로 펼친다.</summary>
        public static int HintOffsetX(bool onRight, FishingValues values) => onRight ? 0 : values.PanelSize.x - values.HintSize.x;

        /// <summary>잡기 바의 (아래 끝, 높이). 움직여도 높이가 흔들리지 않게 높이를 먼저 정수로 정한다.</summary>
        public static Vector2Int CatchBar(float center, float size, int trackHeight)
        {
            int height = Mathf.RoundToInt(size * trackHeight);
            int bottom = Mathf.Clamp(Mathf.RoundToInt((center - size * 0.5f) * trackHeight), 0, Mathf.Max(0, trackHeight - height));
            return new Vector2Int(bottom, height);
        }

        /// <summary>물고기 그림의 아래 끝. 판정 위치는 그대로 두고 그림만 물 칸 안에서 멈춘다.</summary>
        public static int FishBottom(float position, int fishHeight, int trackHeight) =>
            Mathf.Clamp(Mathf.RoundToInt(position * trackHeight - fishHeight * 0.5f), 0, Mathf.Max(0, trackHeight - fishHeight));

        /// <summary>느낌표 튀기 높이 (정수 px). 한 번 튀는 데 seconds초.</summary>
        public static int Bounce(float elapsed, float seconds, int height) =>
            seconds <= 0f ? 0 : Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(elapsed / seconds * Mathf.PI)) * height);
    }
}
