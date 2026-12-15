// 주문 시전 HUD 프리팹(임시, 화면 아래 가운데)을 만들어 UI_Root의 HudAnimated 층에 넣고, 문구 표에 시전 문구를 채운다 (없는 키만).
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;
using VoxelMagic.UI;

namespace VoxelMagic.Tools.EditorTools.UiWorkbench
{
    public static class UiHudSpellCastBuilder
    {
        private const string HudName = "HUD_SpellCast";

        [MenuItem("VoxelMagic/UI/HUD 만들기/주문 시전 (임시)")]
        public static void Build()
        {
            var theme = UiWidgetPresetBuilder.FillThemeDefaults();
            SeedTexts();
            var prefab = UiHudBuilder.SavePrefab(BuildHud(theme));
            var path = UiRootPrefabBuilder.PrefabPath;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                UiHudBuilder.Replace(root.transform.Find("HudAnimated"), prefab);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[UI] 주문 시전 HUD를 UI_Root에 넣었습니다.");
        }

        private static void SeedTexts()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(UiRootPrefabBuilder.TextTablePath);
            if (table == null) return;
            void Seed(string key, string text) { if (!table.TryGet(key, out _)) table.Set(key, text); }
            Seed(UiTextKeys.SpellListening, "듣는 중…");
            Seed(UiTextKeys.SpellRecognizing, "알아듣는 중…");
            Seed(UiTextKeys.SpellSuccess, "{0}!");
            Seed(UiTextKeys.SpellTranscript, "「{0}」");
            Seed(UiTextKeys.SpellFail, "실패 · V로 다시 말하기");
            Seed(UiTextKeys.SpellNotLearned, "실패 · V로 다시 말하기");
            Seed(UiTextKeys.SpellNotAllowed, "지금은 쓸 수 없는 주문");
            Seed(UiTextKeys.SpellNoSpeech, "목소리가 들리지 않았어요 · V로 다시 말하기");
            Seed(UiTextKeys.SpellTimeout, "알아듣지 못했어요 · V로 다시 말하기");
            Seed(UiTextKeys.SpellFailKey, "실패");
            Seed(UiTextKeys.SpellVoiceOff, "음성 주문이 꺼져 있어요 · F1 빛나라  F2 느려져라  F3 숨어라");
            Seed(UiTextKeys.SpellNoMic, "마이크를 찾을 수 없어요 · 설정에서 음성을 끌 수 있어요");
            Seed(UiTextKeys.SpellLoading, "음성 주문 준비 중…");
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildHud(UiTheme theme)
        {
            var root = new GameObject(HudName, typeof(RectTransform));
            var detail = Line(root.transform, "Detail", theme);
            var message = Line(root.transform, "Message", theme);
            var back = NewImage(root.transform, "LevelBack");
            var fill = NewImage(back.transform, "LevelFill");

            var view = root.AddComponent<SpellCastHudView>();
            UiHudBuilder.Assign(view, "_message", message);
            UiHudBuilder.Assign(view, "_detail", detail);
            UiHudBuilder.Assign(view, "_barBack", back);
            UiHudBuilder.Assign(view, "_barFill", fill);
            view.SetTheme(theme);
            return root;
        }

        private static ThemedText Line(Transform parent, string name, UiTheme theme)
        {
            var go = UiHudBuilder.Instantiate("W_Text", parent, name);
            var text = go.GetComponent<TMP_Text>();
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            var themed = go.GetComponent<ThemedText>();
            themed.SetTheme(theme);
            themed.SetStyle(UiTextStyle.HudLabel);
            go.SetActive(false);
            return themed;
        }

        private static Image NewImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }
    }
}
