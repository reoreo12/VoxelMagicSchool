// 씨앗 치트: 의뢰를 받지 않아도 원하는 씨앗을 골라 가방에 넣는다(에디터·개발 빌드만). 목록은 세이브 정의 목록의 씨앗 전부.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.DebugTools
{
    public static class SeedCheats
    {
        private static readonly int[] Amounts = { 1, 5 };

        public static void Register(CheatPanel panel) => panel.AddTab("씨앗", DrawTab);

        private static void DrawTab(CheatTargets t)
        {
            if (t.Context == null || t.Catalog == null)
            {
                GUILayout.Label("이 씬에는 게임 상태가 없습니다.");
                return;
            }

            GUILayout.Label("의뢰 없이 씨앗 받기");
            bool any = false;
            foreach (var item in t.Catalog.Items)
            {
                if (!(item is SeedDefinition seed)) continue;
                any = true;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{seed.DisplayName} ({seed.Footprint.x}×{seed.Footprint.y}, {GrowText(seed)})", GUILayout.Width(280f));
                foreach (int amount in Amounts)
                    if (GUILayout.Button($"+{amount}")) Give(t.Context, seed, amount);
                GUILayout.EndHorizontal();
            }
            if (!any) GUILayout.Label("  (세이브 정의 목록에 씨앗이 없음)");
        }

        private static void Give(GameContext context, SeedDefinition seed, int amount)
        {
            if (!context.Inventory.TryAdd(seed, amount)) context.Messages.ShowToast(GameTexts.InventoryFull);
        }

        private static string GrowText(SeedDefinition seed) => seed.GrowsNextDay ? "다음 날 아침" : $"{seed.GrowHours:0.#}시간";
    }
}
#endif
