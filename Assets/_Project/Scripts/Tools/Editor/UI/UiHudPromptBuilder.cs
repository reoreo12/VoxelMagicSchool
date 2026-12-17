// 상호작용 안내 HUD(B안: 키캡 + 외곽선 글자) 프리팹을 만들어 UI_Root의 HudDynamic 층에 넣는다. 테마의 키캡 스프라이트가 비어 있으면 prompt_ui에서 채운다.
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.UI;

namespace VoxelMagic.Tools.EditorTools.UiWorkbench
{
    public static class UiHudPromptBuilder
    {
        private const string HudName = "HUD_InteractionPrompt";
        private const string KeyPath = "Assets/_Project/Art/UI/prompt_ui/prompt_key.png";
        private const string KeyBlockedPath = "Assets/_Project/Art/UI/prompt_ui/prompt_key_blocked.png";

        [MenuItem("VoxelMagic/UI/HUD 만들기/상호작용 안내")]
        public static void Build()
        {
            var theme = UiWidgetPresetBuilder.FillThemeDefaults();
            // 행동 글자: HudLabel(점수·시간 등에서 같이 씀)의 굵지 않은 판. 색·외곽선은 HudLabel과 같게.
            var label = theme.TextStyle(UiTextStyle.HudLabel);
            if (label != null)
                theme.AddMissing(new[] { new TextStyleValues(UiTextStyle.HudLabelRegular, false, label.SizeMultiplier, label.Color).WithOutline(label.OutlinePx, label.OutlineColor) },
                    new ButtonSkinValues[0], new PanelSkinValues[0]);
            theme.Prompt.SetSprites(AssetDatabase.LoadAssetAtPath<Sprite>(KeyPath), AssetDatabase.LoadAssetAtPath<Sprite>(KeyBlockedPath));
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();

            var prefab = UiHudBuilder.SavePrefab(BuildHud(theme));
            var path = UiRootPrefabBuilder.PrefabPath;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                UiHudBuilder.Replace(root.transform.Find("HudDynamic"), prefab);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[UI] 상호작용 안내 HUD를 UI_Root에 넣었습니다.");
        }

        private static GameObject BuildHud(UiTheme theme)
        {
            var root = new GameObject(HudName, typeof(RectTransform));
            var body = new GameObject("Body", typeof(RectTransform));
            body.transform.SetParent(root.transform, false);

            var key = new GameObject("Key", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            key.transform.SetParent(body.transform, false);
            var image = key.GetComponent<Image>();
            image.raycastTarget = false;
            image.sprite = theme.Prompt.Key;
            image.SetNativeSize();

            var keyText = Text(key.transform, "KeyText", theme, theme.Prompt.KeyStyle);
            var action = Text(body.transform, "Action", theme, theme.Prompt.ActionStyle);

            var view = root.AddComponent<InteractionPromptHud>();
            UiHudBuilder.Assign(view, "_body", body.GetComponent<RectTransform>());
            UiHudBuilder.Assign(view, "_key", image);
            UiHudBuilder.Assign(view, "_keyText", keyText);
            UiHudBuilder.Assign(view, "_action", action);
            body.SetActive(false);
            view.SetTheme(theme);
            return root;
        }

        private static ThemedText Text(Transform parent, string name, UiTheme theme, UiTextStyle style)
        {
            var go = UiHudBuilder.Instantiate("W_Text", parent, name);
            var text = go.GetComponent<TMP_Text>();
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            var themed = go.GetComponent<ThemedText>();
            themed.SetTheme(theme);
            themed.SetStyle(style);
            return themed;
        }
    }
}
