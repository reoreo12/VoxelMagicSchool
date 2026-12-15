// 여러 줄 자세히 패널 (Overlay 층에 하나): 굵은 제목 + 작은 글씨 본문 여러 줄을 한 줄 툴팁과 같은 종이 바탕에 담아, 대상 위 가운데에 띄운다.
// 위로 넘치면 아래로, 좌우로 넘치면 화면 안으로 민다. 한 줄 툴팁(UiTooltipView)은 도트 맞춤이 한 줄 기준이라 따로 둔다. 값은 테마 Skills의 자세히 패널 묶음.
using TMPro;
using UnityEngine;

namespace VoxelMagic.UI
{
    public sealed class UiDetailTooltipView : ThemedWidget
    {
        [SerializeField] private RectTransform _body;
        [SerializeField] private ThemedPanel _background;
        [SerializeField] private ThemedText _title;
        [SerializeField] private ThemedText _text;

        private Vector2Int _size;

        public bool IsShown => _body != null && _body.gameObject.activeSelf;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_body != null && Application.isPlaying) _body.gameObject.SetActive(false);
        }

        /// <summary>screenPosition(대상 위 끝 가운데, 화면 px) 위쪽 가운데에 띄운다. offset.y = 대상과의 거리(확대 뒤 화면 기준 px).</summary>
        public void Show(string title, string body, Vector2 screenPosition, Vector2Int offset)
        {
            if (Theme == null || _body == null) return;
            _body.gameObject.SetActive(true);
            _title.SetText(title);
            _text.SetText(body);
            Resize();
            Move(screenPosition, offset);
        }

        public void Hide()
        {
            if (_body != null) _body.gameObject.SetActive(false);
        }

        protected override void Apply(UiTheme theme)
        {
            PixelLayout.Stretch((RectTransform)transform);
            if (_title != null) _title.SetStyle(theme.Skills.DetailTitleStyle);
            if (_text != null) _text.SetStyle(theme.Skills.DetailBodyStyle);
            if (IsShown) Resize();
        }

        // 상자 = 제목·본문 중 넓은 폭 + 좌우 여백, 높이 = 제목 줄 + 간격 + 본문 줄 수 × 줄 높이 + 위아래 여백. 모두 정수 px.
        private void Resize()
        {
            var values = Theme.Skills;
            var title = _title.GetComponent<TMP_Text>();
            var body = _text.GetComponent<TMP_Text>();
            title.alignment = TextAlignmentOptions.TopLeft;
            body.alignment = TextAlignmentOptions.TopLeft;
            body.lineSpacing = 0f;
            int titleLine = LineHeight(title);
            int bodyLine = LineHeight(body) + values.DetailLineGap;
            body.lineSpacing = values.DetailLineGap > 0 && body.fontSize > 0 ? values.DetailLineGap * 100f / body.fontSize : 0f; // em의 1/100 단위
            int lines = string.IsNullOrEmpty(body.text) ? 0 : body.text.Split('\n').Length;
            int titleWidth = Mathf.CeilToInt(title.GetPreferredValues(title.text).x);
            int bodyWidth = 0;
            if (lines > 0)
                foreach (var line in body.text.Split('\n'))
                    bodyWidth = Mathf.Max(bodyWidth, Mathf.CeilToInt(body.GetPreferredValues(line).x));
            int inner = Mathf.Max(titleWidth, bodyWidth);
            var pad = values.DetailPadding;
            int bodyHeight = lines * bodyLine;
            _size = new Vector2Int(inner + pad.x * 2, pad.y * 2 + titleLine + (lines > 0 ? values.DetailTitleGap + bodyHeight : 0));
            _body.sizeDelta = _size;
            PixelLayout.Stretch((RectTransform)_background.transform);
            PixelLayout.PlaceTopLeft((RectTransform)_title.transform, pad.x, pad.y, inner + 1, titleLine);
            PixelLayout.PlaceTopLeft((RectTransform)_text.transform, pad.x, pad.y + titleLine + values.DetailTitleGap, inner + 1, Mathf.Max(1, bodyHeight));
            _text.gameObject.SetActive(lines > 0);
        }

        private static int LineHeight(TMP_Text label)
            => Mathf.CeilToInt(label.fontSize * (label.font != null ? label.font.faceInfo.lineHeight / label.font.faceInfo.pointSize : 1.4f));

        /// <summary>내용은 그대로 두고 자리만 옮긴다.</summary>
        public void Move(Vector2 screenPosition, Vector2Int offset)
        {
            var parent = (RectTransform)transform;
            var canvas = GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPosition, camera, out var local)) return;
            var rect = parent.rect;
            float anchorX = local.x - rect.xMin + offset.x;
            float anchorY = local.y - rect.yMin;
            int margin = Theme.Tooltip.ScreenMargin;

            int x = Mathf.FloorToInt(anchorX - _size.x / 2f);
            x = Mathf.Clamp(x, margin, Mathf.Max(margin, Mathf.FloorToInt(rect.width) - margin - _size.x));
            int top = Mathf.FloorToInt(anchorY) + Mathf.Abs(offset.y) + _size.y; // 대상 위
            if (top > rect.height - margin) top = Mathf.FloorToInt(anchorY) - Mathf.Abs(offset.y); // 넘치면 아래로
            top = Mathf.Clamp(top, _size.y + margin, Mathf.Max(_size.y + margin, Mathf.FloorToInt(rect.height) - margin));
            _body.anchorMin = _body.anchorMax = Vector2.zero;
            _body.pivot = new Vector2(0f, 1f);
            _body.anchoredPosition = new Vector2(x, top);
        }
    }
}
