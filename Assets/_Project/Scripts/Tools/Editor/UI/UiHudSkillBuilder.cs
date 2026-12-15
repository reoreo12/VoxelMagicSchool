// 스킬 HUD 프리팹(퀵슬롯 오른쪽 주문 칸 3개)과 여러 줄 자세히 패널을 만들어 UI_Root(HudStatic·Overlay 층)에 넣고, 스킬·환경 설정 문구를 채운다 (없는 키만).
// 칸·바 그림은 퀵슬롯과 같은 테마 스킨을 쓴다. 다시 실행하면 같은 이름의 HUD를 바꾼다 (DESIGN_VOICE_SPELL 9-14).
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;
using VoxelMagic.UI;

namespace VoxelMagic.Tools.EditorTools.UiWorkbench
{
    public static class UiHudSkillBuilder
    {
        private const string BarName = "HUD_SkillBar";
        private const string CellName = "HUD_SkillCell";
        private const string DetailName = "UI_DetailTooltip";
        private const int SlotCount = 3;
        private const string OldVoiceOffText = "음성 주문이 꺼져 있어요 · F1 빛나라  F2 느려져라  F3 숨어라";

        [MenuItem("VoxelMagic/UI/HUD 만들기/스킬 (주문 칸·자세히 패널)")]
        public static void Build()
        {
            var theme = UiWidgetPresetBuilder.FillThemeDefaults();
            SeedTexts();
            var cell = UiHudBuilder.SavePrefab(BuildCell(theme));
            var bar = UiHudBuilder.SavePrefab(BuildBar(theme, cell));
            var detail = UiHudBuilder.SavePrefab(BuildDetail(theme));

            var path = UiRootPrefabBuilder.PrefabPath;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var detailInstance = UiHudBuilder.Replace(root.transform.Find("Overlay"), detail);
                var barInstance = UiHudBuilder.Replace(root.transform.Find("HudStatic"), bar);
                UiHudBuilder.Assign(barInstance.GetComponent<SpellSkillBarView>(), "_detail", detailInstance.GetComponent<UiDetailTooltipView>());
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[UI] 스킬 HUD·자세히 패널을 UI_Root에 넣었습니다.");
        }

        private static void SeedTexts()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(UiRootPrefabBuilder.TextTablePath);
            if (table == null) return;
            void Seed(string key, string text) { if (!table.TryGet(key, out _)) table.Set(key, text); }
            Seed(UiTextKeys.SkillKey, "F{0}");
            Seed(UiTextKeys.SkillKeyPhrase, "{0} · “{1}”");
            Seed(UiTextKeys.SkillDuration, "지속 {0}분");
            Seed(UiTextKeys.SkillRemaining, "남은 시간 {0}분");
            UiBookBuilder.SeedSettingsTexts(Seed);
            // V 안내: 음성 끔 = 스킬 방식이 됐으니 문구를 바꾼다 (사용자가 고친 문구는 그대로).
            if (table.TryGet(UiTextKeys.SpellVoiceOff, out var voiceOff) && voiceOff == OldVoiceOffText)
                table.Set(UiTextKeys.SpellVoiceOff, "지금은 스킬 방식이에요 · F1~F3 또는 스킬 아이콘으로 시전");
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildCell(UiTheme theme)
        {
            var root = new GameObject(CellName, typeof(RectTransform), typeof(CanvasGroup));
            var background = UiHudBuilder.Instantiate("W_PaperPanel", root.transform, "Background").GetComponent<ThemedPanel>();
            background.SetSkin(UiPanelSkin.QuickSlot);
            background.SetTheme(theme);
            SetRaycast(background, true); // 칸 클릭·마우스 올림

            var placeholder = NewImage(root.transform, "Placeholder");
            var icon = NewImage(root.transform, "Icon");
            var letter = Text(root.transform, "Letter", theme.Skills.LetterStyle, TextAlignmentOptions.Center, theme);
            var key = Text(root.transform, "Key", theme.Skills.KeyStyle, TextAlignmentOptions.Center, theme);
            var remainingBack = NewImage(root.transform, "RemainingBack");
            var remainingFill = NewImage(root.transform, "RemainingFill");
            placeholder.enabled = false;
            icon.enabled = false;
            remainingBack.enabled = false;
            remainingFill.enabled = false;
            letter.gameObject.SetActive(false);

            var view = root.AddComponent<SpellSkillSlotView>();
            UiHudBuilder.Assign(view, "_background", background);
            UiHudBuilder.Assign(view, "_icon", icon);
            UiHudBuilder.Assign(view, "_placeholder", placeholder);
            UiHudBuilder.Assign(view, "_letter", letter);
            UiHudBuilder.Assign(view, "_key", key);
            UiHudBuilder.Assign(view, "_remainingBack", remainingBack);
            UiHudBuilder.Assign(view, "_remainingFill", remainingFill);
            UiHudBuilder.Assign(view, "_group", root.GetComponent<CanvasGroup>());
            return root;
        }

        private static GameObject BuildBar(UiTheme theme, GameObject cellPrefab)
        {
            var root = new GameObject(BarName, typeof(RectTransform));
            var bar = new GameObject("Bar", typeof(RectTransform));
            bar.transform.SetParent(root.transform, false);
            var background = UiHudBuilder.Instantiate("W_PaperPanel", bar.transform, "Background").GetComponent<ThemedPanel>();
            background.SetSkin(UiPanelSkin.QuickSlotBar);
            background.SetTheme(theme);
            SetRaycast(background, true); // 바 위 클릭이 게임으로 새지 않게

            var view = root.AddComponent<SpellSkillBarView>();
            var so = new SerializedObject(view);
            var list = so.FindProperty("_slots");
            for (int i = 0; i < SlotCount; i++)
            {
                var cell = (GameObject)PrefabUtility.InstantiatePrefab(cellPrefab, bar.transform);
                cell.name = $"Skill{i + 1}";
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = cell.GetComponent<SpellSkillSlotView>();
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            UiHudBuilder.Assign(view, "_bar", bar.transform);
            UiHudBuilder.Assign(view, "_background", background);
            view.SetTheme(theme);
            bar.SetActive(false); // 배운 주문·스킬 방식이 확인되기 전엔 숨김
            return root;
        }

        private static GameObject BuildDetail(UiTheme theme)
        {
            var root = new GameObject(DetailName, typeof(RectTransform));
            var body = new GameObject("Body", typeof(RectTransform));
            body.transform.SetParent(root.transform, false);
            var background = UiHudBuilder.Instantiate("W_PaperPanel", body.transform, "Background").GetComponent<ThemedPanel>();
            background.SetSkin(UiPanelSkin.Tooltip);
            background.SetTheme(theme);
            var title = Text(body.transform, "Title", theme.Skills.DetailTitleStyle, TextAlignmentOptions.TopLeft, theme);
            var text = Text(body.transform, "Text", theme.Skills.DetailBodyStyle, TextAlignmentOptions.TopLeft, theme);

            var view = root.AddComponent<UiDetailTooltipView>();
            UiHudBuilder.Assign(view, "_body", body.transform);
            UiHudBuilder.Assign(view, "_background", background);
            UiHudBuilder.Assign(view, "_title", title);
            UiHudBuilder.Assign(view, "_text", text);
            view.SetTheme(theme);
            body.SetActive(false);
            return root;
        }

        private static ThemedText Text(Transform parent, string name, UiTextStyle style, TextAlignmentOptions alignment, UiTheme theme)
        {
            var go = UiHudBuilder.Instantiate("W_Text", parent, name);
            var label = go.GetComponent<TMP_Text>();
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            var themed = go.GetComponent<ThemedText>();
            themed.SetTheme(theme);
            themed.SetStyle(style);
            return themed;
        }

        private static Image NewImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static void SetRaycast(ThemedPanel panel, bool on)
        {
            var so = new SerializedObject(panel);
            so.FindProperty("_raycastTarget").boolValue = on;
            so.ApplyModifiedPropertiesWithoutUndo();
            panel.ApplyTheme();
        }
    }
}
