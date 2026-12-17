// 과외 HUD 프리팹(임시, 화면 위 가운데)을 만들어 UI_Root의 HudAnimated 층에 넣는다. 문구는 과외 설정(TutoringConfig) 데이터라 문구 표는 건드리지 않는다.
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.UI;

namespace VoxelMagic.Tools.EditorTools.UiWorkbench
{
    public static class UiHudTutoringBuilder
    {
        private const string HudName = "HUD_Tutoring";

        [MenuItem("VoxelMagic/UI/HUD 만들기/과외 (임시)")]
        public static void Build()
        {
            var theme = UiWidgetPresetBuilder.FillThemeDefaults();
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
            Debug.Log("[UI] 과외 HUD를 UI_Root에 넣었습니다.");
        }

        private static GameObject BuildHud(UiTheme theme)
        {
            var root = new GameObject(HudName, typeof(RectTransform));
            var title = Line(root.transform, "Title", theme);
            var guide = Line(root.transform, "Guide", theme);
            var demoBack = new GameObject("DemoBack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            demoBack.transform.SetParent(root.transform, false);
            demoBack.GetComponent<Image>().raycastTarget = false;
            var demo = new GameObject("Demo", typeof(RectTransform), typeof(CanvasRenderer), typeof(UiPolylineGraphic));
            demo.transform.SetParent(demoBack.transform, false);
            var line = demo.GetComponent<UiPolylineGraphic>();
            line.raycastTarget = false;
            line.ExtendEnds = false;
            demoBack.SetActive(false);
            var prompt = Line(root.transform, "Prompt", theme);
            var leave = Line(root.transform, "Leave", theme);

            var view = root.AddComponent<TutoringHudView>();
            UiHudBuilder.Assign(view, "_title", title);
            UiHudBuilder.Assign(view, "_guide", guide);
            UiHudBuilder.Assign(view, "_prompt", prompt);
            UiHudBuilder.Assign(view, "_leave", leave);
            UiHudBuilder.Assign(view, "_demoBack", demoBack.GetComponent<Image>());
            UiHudBuilder.Assign(view, "_demo", line);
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
            text.raycastTarget = false;
            var themed = go.GetComponent<ThemedText>();
            themed.SetTheme(theme);
            themed.SetStyle(UiTextStyle.HudLabel);
            go.SetActive(false);
            return themed;
        }
    }
}
