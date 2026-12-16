// 마법진 그리기 화면 프리팹(임시, 화면 가운데)을 만들어 UI_Root의 Popup 층에 넣고, 문구 표에 그리기 문구를 채운다 (없는 키만).
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;
using VoxelMagic.UI;

namespace VoxelMagic.Tools.EditorTools.UiWorkbench
{
    public static class UiHudSpellDrawingBuilder
    {
        private const string HudName = "HUD_SpellDrawing";
        private const string LayerName = "Popup";

        [MenuItem("VoxelMagic/UI/HUD 만들기/마법진 그리기 (임시)")]
        public static void Build()
        {
            var theme = UiWidgetPresetBuilder.FillThemeDefaults();
            SeedTexts();
            var prefab = UiHudBuilder.SavePrefab(BuildHud(theme));
            var path = UiRootPrefabBuilder.PrefabPath;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                UiHudBuilder.Replace(root.transform.Find(LayerName), prefab);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[UI] 마법진 그리기 화면을 UI_Root(Popup)에 넣었습니다.");
        }

        public static void SeedTexts()
        {
            var table = AssetDatabase.LoadAssetAtPath<TextTable>(UiRootPrefabBuilder.TextTablePath);
            if (table == null) return;
            void Seed(string key, string text) { if (!table.TryGet(key, out _)) table.Set(key, text); }
            Seed(UiTextKeys.SpellCircleFail, "실패 · C로 다시 그리기");
            table.Set(UiTextKeys.CircleHint, "1~5 고르기 · C 끝내기 · Esc 취소"); // C3-2에서 바뀜 (덮어씀)
            Seed(UiTextKeys.CircleTime, "남은 시간 {0}초");
            Seed(UiTextKeys.CirclePick, "마법진");
            Seed(UiTextKeys.SpellNoCircle, "배운 마법진이 없어요");
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildHud(UiTheme theme)
        {
            var root = new GameObject(HudName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var blocker = root.GetComponent<Image>();
            blocker.raycastTarget = true;
            blocker.enabled = false;

            var board = new GameObject("Board", typeof(RectTransform));
            board.transform.SetParent(root.transform, false);
            var paper = NewGraphic<Image>(board.transform, "Paper", raycast: true);
            var guide = NewGraphic<UiPolylineGraphic>(board.transform, "Guide", raycast: false);
            guide.ExtendEnds = false;
            var ink = NewGraphic<UiPolylineGraphic>(board.transform, "Ink", raycast: false);
            var time = Line(board.transform, "Time", theme);
            var hint = Line(board.transform, "Hint", theme);
            var countdown = Line(board.transform, "Countdown", theme);

            // 판 왼쪽 마법진 목록 + 한 줄 원본 (실행 중에 고를 수 있는 수만큼 복제)
            var list = new GameObject("List", typeof(RectTransform));
            list.transform.SetParent(board.transform, false);
            var listTitle = Line(list.transform, "Title", theme);
            var row = new GameObject("RowTemplate", typeof(RectTransform));
            row.transform.SetParent(list.transform, false);
            NewGraphic<Image>(row.transform, "Back", raycast: false);
            var picture = NewGraphic<UiPolylineGraphic>(row.transform, "Picture", raycast: false);
            picture.ExtendEnds = false;
            var label = Line(row.transform, "Label", theme);
            label.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Left;
            row.SetActive(false);
            board.SetActive(false);

            var view = root.AddComponent<SpellDrawingPadView>();
            UiHudBuilder.Assign(view, "_blocker", blocker);
            UiHudBuilder.Assign(view, "_board", board.GetComponent<RectTransform>());
            UiHudBuilder.Assign(view, "_paper", paper);
            UiHudBuilder.Assign(view, "_guide", guide);
            UiHudBuilder.Assign(view, "_ink", ink);
            UiHudBuilder.Assign(view, "_time", time);
            UiHudBuilder.Assign(view, "_hint", hint);
            UiHudBuilder.Assign(view, "_countdown", countdown);
            UiHudBuilder.Assign(view, "_list", list.GetComponent<RectTransform>());
            UiHudBuilder.Assign(view, "_listTitle", listTitle);
            UiHudBuilder.Assign(view, "_rowTemplate", row.GetComponent<RectTransform>());
            view.SetTheme(theme);
            return root;
        }

        private static T NewGraphic<T>(Transform parent, string name, bool raycast) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = go.GetComponent<T>();
            graphic.raycastTarget = raycast;
            return graphic;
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
            return themed;
        }
    }
}
