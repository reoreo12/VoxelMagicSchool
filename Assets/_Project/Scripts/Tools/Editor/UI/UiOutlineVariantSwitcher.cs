// 책·가방 버튼과 점수 숫자·밑줄을 원본 ↔ 외곽선 v2 그림으로 바꿔 끼운다(배경과 구분되는지 화면 비교용). 테마의 스프라이트만 바꾼다.
// HUD 검은 선(2026-12-23): 그 v2 그림들과 퀵슬롯·상태 바·의뢰 종이 맨 바깥에 #2B1D22 선을 두른 그림을 켜고 끈다.
// 외곽선 v2: 버튼 20×20, 숫자 칸 13×14(피치 9), 밑줄 가로세로 +2. 밑줄은 외곽선 두께만큼 올린다(Scores › Outline Px).
using System.Linq;
using UnityEditor;
using UnityEngine;
using VoxelMagic.UI;

namespace VoxelMagic.Tools.EditorTools.UiWorkbench
{
    public static class UiOutlineVariantSwitcher
    {
        private const string Art = "Assets/_Project/Art/UI/";

        [MenuItem("VoxelMagic/UI/외곽선 버전/외곽선 v2 쓰기")]
        private static void UseOutline() => Apply(true);

        [MenuItem("VoxelMagic/UI/외곽선 버전/원본 쓰기")]
        private static void UseOriginal() => Apply(false);

        [MenuItem("VoxelMagic/UI/외곽선 버전/시간대: 외곽선 쓰기")]
        private static void UseTimeOutline() => ApplyTime(true);

        [MenuItem("VoxelMagic/UI/외곽선 버전/시간대: 원본 쓰기")]
        private static void UseTimeOriginal() => ApplyTime(false);

        [MenuItem("VoxelMagic/UI/외곽선 버전/HUD 검은 선: 쓰기")]
        private static void UseHudLine() => ApplyHudLine(true);

        [MenuItem("VoxelMagic/UI/외곽선 버전/HUD 검은 선: 이전 그림 쓰기")]
        private static void UseHudPrevious() => ApplyHudLine(false);

        /// <summary>책·가방, 점수, 퀵슬롯 바, 상태 바, 의뢰 바·목록의 맨 바깥 검은 선을 켜고 끈다. 끄면 외곽선 v2 그림으로 돌아간다.</summary>
        public static void ApplyHudLine(bool line)
        {
            foreach (var folder in LineFolders) Debug.Log(UiImportRuleApplier.ApplyAll(folder));
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiRootPrefabBuilder.ThemePath);

            if (line)
                theme.Scores.SetLineSprites(
                    Enumerable.Range(0, 10).Select(i => Load($"score_ui/outline/score_digit_{i}_line.png")).ToArray(),
                    Enumerable.Range(1, 4).Select(i => Load($"score_ui/outline/score_underline_written_{i}_line.png")).ToArray(),
                    Enumerable.Range(1, 4).Select(i => Load($"score_ui/outline/score_underline_practical_{i}_line.png")).ToArray());
            else ClearScoreLines(theme);

            var so = new SerializedObject(theme);
            SetMenuButtons(so, state => line ? $"menu_icons/buttons/outline/btn_{state}_outline.png" : $"menu_icons/buttons/btn_{state}_v2.png");

            var bars = so.FindProperty("_statusBars");
            bars.FindPropertyRelative("_outlinePx").intValue = line ? 1 : 0;
            bars.FindPropertyRelative("_manaIcon").objectReferenceValue = Load(line ? "bar_ui/outline/icon_mana_outline.png" : "bar_ui/icons/icon_mana_v2.png");
            bars.FindPropertyRelative("_staminaIcon").objectReferenceValue = Load(line ? "bar_ui/outline/icon_stamina_outline.png" : "bar_ui/icons/icon_stamina_v2.png");

            // 상태 바는 배치가 StatusBars의 Outline Px를 쓰므로 패널 쪽 두께는 0으로 둔다.
            SetPanel(so, UiPanelSkin.StatusBarFrame, Load(line ? "bar_ui/outline/bar_frame_vertical_outline.png" : "bar_ui/bar_frame_vertical_v2.png"), 0);
            SetPanel(so, UiPanelSkin.QuestBar, Load(line ? "quest_ui/outline/quest_bar_paper_outline.png" : "quest_ui/quest_bar_paper.png"), line ? 1 : 0);
            SetPanel(so, UiPanelSkin.QuestPanel, Load(line ? "quest_ui/outline/quest_panel_paper_outline.png" : "quest_ui/quest_panel_paper.png"), line ? 1 : 0);
            var quickSlot = line
                ? Load("Sprout Lands (수정본)/inventory/outline/inv_bar_dark_outline.png")
                : AssetDatabase.LoadAllAssetsAtPath(Art + "Sprout Lands - UI Pack - Basic packemojis-free/Inventory/Inventory_Spritesheet.png")
                    .OfType<Sprite>().FirstOrDefault(s => s.name == "inv_bar_dark");
            SetPanel(so, UiPanelSkin.QuickSlotBar, quickSlot, line ? 2 : 0);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            RefreshWidgets();
            Debug.Log($"[UI] HUD 맨 바깥 검은 선을 {(line ? "켰습니다" : "껐습니다(이전 그림)")}.");
        }

        private static readonly string[] LineFolders =
        {
            "menu_icons/buttons/outline", "score_ui/outline", "bar_ui/outline", "quest_ui/outline", "Sprout Lands (수정본)/inventory/outline"
        };

        private static void ClearScoreLines(UiTheme theme) =>
            theme.Scores.SetLineSprites(System.Array.Empty<Sprite>(), System.Array.Empty<Sprite>(), System.Array.Empty<Sprite>());

        private static void SetPanel(SerializedObject theme, UiPanelSkin id, Sprite sprite, int outlinePx)
        {
            if (sprite == null) return; // 그림이 없으면(Sprout 폴더는 git 제외) 지금 그림을 둔다
            var panels = theme.FindProperty("_panels");
            for (int i = 0; i < panels.arraySize; i++)
            {
                var entry = panels.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("_id").enumValueIndex != (int)id) continue;
                entry.FindPropertyRelative("_sprite").objectReferenceValue = sprite;
                entry.FindPropertyRelative("_outlinePx").intValue = outlinePx;
            }
        }

        // path는 "book_normal" 같은 이름을 받아 그림 경로를 준다.
        private static void SetMenuButtons(SerializedObject theme, System.Func<string, string> path)
        {
            var buttons = theme.FindProperty("_buttons");
            for (int i = 0; i < buttons.arraySize; i++)
            {
                var entry = buttons.GetArrayElementAtIndex(i);
                var id = (UiButtonSkin)entry.FindPropertyRelative("_id").enumValueIndex;
                string name = id == UiButtonSkin.MenuBook ? "book" : id == UiButtonSkin.MenuBag ? "bag" : null;
                if (name == null) continue;
                foreach (var state in new[] { "normal", "hover", "pressed" })
                    entry.FindPropertyRelative("_" + state).objectReferenceValue = Load(path($"{name}_{state}"));
            }
        }

        /// <summary>오른쪽 위 시간대 UI만 외곽선 그림 ↔ 원본으로 바꾼다.</summary>
        public static void ApplyTime(bool outline)
        {
            Debug.Log(UiImportRuleApplier.ApplyAll("Sprout Lands (수정본)/weather"));
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiRootPrefabBuilder.ThemePath);
            UiHudTimeBuilder.SetTimeSprites(theme, outline);
            AssetDatabase.SaveAssets();
            RefreshWidgets();
            Debug.Log($"[UI] 시간대 그림을 {(outline ? "외곽선" : "원본")}으로 바꿨습니다.");
        }

        // 열린 화면이 바로 따라오게 테마를 쓰는 위젯을 다시 적용한다.
        private static void RefreshWidgets()
        {
            foreach (var widget in Object.FindObjectsByType<ThemedWidget>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                widget.ApplyTheme();
        }

        public static void Apply(bool outline)
        {
            Debug.Log(UiImportRuleApplier.ApplyAll()); // 새 PNG도 UI 임포트 규칙(Point·PPU 16)으로
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(UiRootPrefabBuilder.ThemePath);
            string suffix = outline ? "_v2" : "";

            Sprite[] digits;
            if (outline)
                digits = Enumerable.Range(0, 10).Select(i => Load($"score_ui/v2/digits/score_digit_{i}_v2.png")).ToArray();
            else
            {
                var sheet = AssetDatabase.LoadAllAssetsAtPath(Art + "score_ui/v2/score_digits_sheet.png").OfType<Sprite>().ToDictionary(s => s.name);
                digits = Enumerable.Range(0, 10).Select(i => sheet.TryGetValue($"score_digits_sheet_{i}", out var s) ? s : null).ToArray();
            }
            var written = Enumerable.Range(1, 4).Select(i => Load($"score_ui/underline/score_underline_{i}{suffix}.png")).ToArray();
            var practical = Enumerable.Range(1, 4).Select(i => Load($"score_ui/v2/underline/score_underline_{i}{suffix}.png")).ToArray();
            theme.Scores.SetSprites(digits, written, practical);
            ClearScoreLines(theme); // 검은 선은 v2 그림 크기에 맞춘 것이라 끈다

            var so = new SerializedObject(theme);
            so.FindProperty("_scores._outlinePx").intValue = outline ? 1 : 0;
            SetMenuButtons(so, state => $"menu_icons/buttons/btn_{state}{suffix}.png");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();

            RefreshWidgets();
            Debug.Log($"[UI] 책·가방·점수 그림을 {(outline ? "외곽선 v2" : "원본")}로 바꿨습니다.");
        }

        private static Sprite Load(string relative)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + relative);
            if (sprite == null) Debug.LogWarning($"[UI] 스프라이트가 없습니다: {relative}");
            return sprite;
        }
    }
}
