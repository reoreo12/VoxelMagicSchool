// 낚시 HUD 프리팹 두 개(미니게임 패널, 입질 느낌표)를 만들어 UI_Root의 HudDynamic 층에 넣는다 (UI_SPEC 15장).
// 임포트 규칙을 먼저 적용하고, 테마의 비어 있는 스프라이트와 없는 문구만 채운다. 크기·색은 테마 값으로 화면이 직접 입힌다.
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;
using VoxelMagic.UI;

namespace VoxelMagic.Tools.EditorTools.UiWorkbench
{
    public static class UiHudFishingBuilder
    {
        private const string PanelName = "HUD_FishingMinigame";
        private const string BiteName = "HUD_BiteMark";
        private const string ArtFolder = "Assets/_Project/Art/UI/";

        [MenuItem("VoxelMagic/UI/HUD 만들기/낚시 (미니게임·입질)")]
        public static void Build()
        {
            Debug.Log(UiImportRuleApplier.ApplyAll("fishing_ui"));
            var theme = UiWidgetPresetBuilder.FillThemeDefaults();
            theme.Fishing.FillSprites(name => Load($"fishing_ui/{name}.png"), Load("confirm_ui/confirm_panel.png"));
            EditorUtility.SetDirty(theme);
            SeedTexts();
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(UiHudBuilder.HudFolder);

            var panel = UiHudBuilder.SavePrefab(BuildPanel(theme));
            var bite = UiHudBuilder.SavePrefab(BuildBite(theme));
            var path = UiRootPrefabBuilder.PrefabPath;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var layer = root.transform.Find("HudDynamic");
                UiHudBuilder.Replace(layer, bite);
                UiHudBuilder.Replace(layer, panel);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[UI] 낚시 미니게임 패널과 입질 느낌표를 UI_Root에 넣었습니다.");
        }

        private static Sprite Load(string file)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + file);
            if (sprite == null) Debug.LogWarning($"[UI] 스프라이트가 없습니다: {file}");
            return sprite;
        }

        private static void SeedTexts()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(UiRootPrefabBuilder.TextTablePath);
            if (table == null || table.TryGet(UiTextKeys.FishingHint, out _)) return;
            table.Set(UiTextKeys.FishingHint, "스크롤로 바를 움직여\n물고기를 잡아라!");
            EditorUtility.SetDirty(table);
        }

        private static GameObject BuildPanel(UiTheme theme)
        {
            var root = new GameObject(PanelName, typeof(RectTransform));
            var panel = NewImage(root.transform, "Panel", Image.Type.Simple);
            var track = NewRect(panel.transform, "Track");
            var catchBar = NewImage(track, "CatchBar", Image.Type.Sliced);
            var fish = NewImage(track, "Fish", Image.Type.Simple);
            var ring = NewImage(fish.transform, "Ring", Image.Type.Simple);
            var gauge = NewRect(panel.transform, "Gauge");
            var fill = NewImage(gauge, "Fill", Image.Type.Sliced);
            var hint = NewImage(panel.transform, "Hint", Image.Type.Sliced);
            var icon = NewImage(hint.transform, "Icon", Image.Type.Simple);

            var textObject = UiHudBuilder.Instantiate("W_Text", hint.transform, "Text");
            var label = textObject.GetComponent<TMP_Text>();
            label.alignment = TextAlignmentOptions.TopLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            var text = textObject.GetComponent<ThemedText>();
            text.SetTheme(theme);

            var view = root.AddComponent<FishingMinigameHud>();
            UiHudBuilder.Assign(view, "_body", panel.rectTransform);
            UiHudBuilder.Assign(view, "_panel", panel);
            UiHudBuilder.Assign(view, "_track", track);
            UiHudBuilder.Assign(view, "_catchBar", catchBar);
            UiHudBuilder.Assign(view, "_fish", fish);
            UiHudBuilder.Assign(view, "_fishRing", ring);
            UiHudBuilder.Assign(view, "_gauge", gauge);
            UiHudBuilder.Assign(view, "_gaugeFill", fill);
            UiHudBuilder.Assign(view, "_hint", hint);
            UiHudBuilder.Assign(view, "_hintIcon", icon);
            UiHudBuilder.Assign(view, "_hintText", text);
            view.SetTheme(theme);
            return root;
        }

        private static GameObject BuildBite(UiTheme theme)
        {
            var root = new GameObject(BiteName, typeof(RectTransform));
            var mark = NewImage(root.transform, "Mark", Image.Type.Simple);
            var view = root.AddComponent<BiteMarkHud>();
            UiHudBuilder.Assign(view, "_mark", mark);
            view.SetTheme(theme);
            return root;
        }

        private static RectTransform NewRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image NewImage(Transform parent, string name, Image.Type type)
        {
            var image = NewRect(parent, name).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.type = type;
            return image;
        }
    }
}
